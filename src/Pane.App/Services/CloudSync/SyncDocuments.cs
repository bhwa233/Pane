using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Pane.Services.CloudSync;

internal sealed record SyncDocumentState
{
    public long Cursor { get; init; }
    public bool Initialized { get; init; }
    public Dictionary<string, SyncRecord> Remote { get; init; } = [];
    public Dictionary<string, SyncWrite> Pending { get; init; } = [];
    public SyncReceivedBatch? Received { get; init; }
    public DateTimeOffset? SyncedAt { get; init; }
}

internal sealed record SyncReceivedBatch(List<SyncRecord> Records, long Cursor, bool Snapshot);

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(SyncDocumentState))]
internal partial class SyncStateJson : JsonSerializerContext;

internal sealed class SyncDocuments
{
    readonly SyncClient client;
    readonly SyncCredentials credentials;
    readonly SyncLocal local;
    readonly Action prepare;
    readonly string path;
    SyncDocumentState state;
    bool applying;

    internal SyncDocuments(SyncClient client, SyncCredentials credentials, SyncLocal local, string directory, Action prepare)
    {
        (this.client, this.credentials, this.local, this.prepare) = (client, credentials, local, prepare);
        // Each pairing owns its cursor and queue. Re-pairing reconciles from a fresh snapshot.
        path = Path.Combine(directory, credentials.DeviceId + ".json");
        state = File.Exists(path)
            ? JsonSerializer.Deserialize(File.ReadAllBytes(path), SyncStateJson.Default.SyncDocumentState) ?? throw new JsonException()
            : new SyncDocumentState();
    }

    internal DateTimeOffset? SyncedAt => state.SyncedAt;

    internal void MarkSynced(DateTimeOffset time)
    {
        state = state with { SyncedAt = time };
        Persist();
    }

    internal void Capture()
    {
        if (applying) return;
        var values = local.Snapshot();
        var received = state.Received?.Records.GroupBy(row => Key(row.Kind, row.Entity, row.Field))
            .ToDictionary(group => group.Key, group => group.MaxBy(row => row.Version)!);
        bool dirty = false;
        foreach (var (key, value) in values)
        {
            if (state.Pending.ContainsKey(key)) continue;
            state.Remote.TryGetValue(key, out var remote);
            if (remote?.Cipher != null && JsonNode.DeepEquals(Value(remote), value)) continue;
            // A received value may already be on disk after an interrupted batch.
            if (received?.GetValueOrDefault(key) is { Cipher: not null } incoming &&
                (remote == null || incoming.Version >= remote.Version) && JsonNode.DeepEquals(Value(incoming), value))
                continue;
            var (kind, entity, field) = Split(key);
            if (kind == "note" && field == "content" && remote is { Cipher: null })
                continue; // A known deletion may only be revived by a queued concurrent edit.
            var cipher = SyncCrypto.Encrypt(credentials, Encoding.UTF8.GetBytes(value?.ToJsonString() ?? "null"), kind, entity, field);
            state.Pending.Add(key, new(Guid.NewGuid(), kind, entity, field, remote?.Version ?? 0, cipher));
            dirty = true;
        }
        foreach (var (key, entry) in state.Remote)
        {
            if (entry.Kind != "note" || entry.Field != "content" || entry.Cipher == null ||
                values.ContainsKey(key) || state.Pending.ContainsKey(key)) continue;
            if (received != null && (received.TryGetValue(key, out var incoming)
                ? incoming.Cipher == null && incoming.Version >= entry.Version
                : state.Received!.Snapshot)) continue;
            state.Pending.Add(key, new(Guid.NewGuid(), entry.Kind, entry.Entity, entry.Field, entry.Version, null));
            dirty = true;
        }
        if (dirty) Persist();
    }

    // The caller marshals storage and queue mutations to Pane's UI dispatcher.
    internal async Task Synchronize(Func<Action, Task> dispatch, CancellationToken token)
    {
        if (state.Received != null)
            await dispatch(() => Apply(null)).ConfigureAwait(false);

        var snapshot = !state.Initialized;
        for (;;)
        {
            var incoming = new List<SyncRecord>();
            long cursor;
            try
            {
                cursor = await PullPages(snapshot ? 0 : state.Cursor, snapshot, incoming, token).ConfigureAwait(false);
                // Overwritten snapshot rows can move past its watermark while pages are read.
                // Fetch those changes before interpreting missing notes as deletions.
                if (snapshot)
                    cursor = await PullPages(cursor, false, incoming, token).ConfigureAwait(false);
            }
            catch (SyncRequestException error) when (error.Failure.Error == "snapshot_required")
            {
                snapshot = true;
                continue;
            }
            await dispatch(() => Apply(new SyncReceivedBatch(incoming, cursor, snapshot))).ConfigureAwait(false);
            break;
        }

        KeyValuePair<string, SyncWrite>[] pending = [];
        await dispatch(() => pending = state.Pending.OrderBy(pair => pair.Value.Field == "content" ? 0 : 1).ToArray()).ConfigureAwait(false);
        foreach (var (key, entry) in pending)
        {
            token.ThrowIfCancellationRequested();
            SyncWrite? write = null;
            await dispatch(() => write = NextWrite(key, entry)).ConfigureAwait(false);
            if (write == null) continue;
            SyncWrite submitted = write;
            var version = await client.Write(credentials, submitted, token).ConfigureAwait(false);
            await dispatch(() =>
            {
                state.Remote[key] = new(submitted.Kind, submitted.Entity, submitted.Field, submitted.Cipher, version, submitted.Base, submitted.Id);
                state.Pending.Remove(key);
                Persist();
            }).ConfigureAwait(false);
        }
        await dispatch(Capture).ConfigureAwait(false);
    }

    async Task<long> PullPages(long cursor, bool snapshot, List<SyncRecord> incoming, CancellationToken token)
    {
        long? through = null;
        SyncPage page;
        do
        {
            page = await client.Pull(credentials, cursor, through, snapshot, token).ConfigureAwait(false);
            incoming.AddRange(page.Records);
            cursor = page.Next;
            through = page.Through;
        }
        while (page.More);
        return cursor;
    }

    void Apply(SyncReceivedBatch? received)
    {
        prepare();
        Capture();
        if (received != null && received.Records.Count == 0 && !received.Snapshot)
        {
            if (received.Cursor != state.Cursor)
            {
                var advanced = state with { Cursor = received.Cursor };
                Persist(advanced);
                state = advanced;
            }
            return;
        }
        if (received != null)
        {
            // Keep the batch durable until every local write has succeeded.
            var staged = state with { Received = received };
            Persist(staged);
            state = staged;
        }
        var batch = state.Received!;
        var current = local.Snapshot();
        var firstPairing = !state.Initialized;
        var cleared = batch.Snapshot ? state.Remote.Values.Where(row => row.Kind == "note" && row.Field == "content").ToArray() : [];
        var next = new SyncDocumentState
        {
            Cursor = batch.Cursor,
            Initialized = true,
            Remote = batch.Snapshot ? [] : new(state.Remote),
            Pending = new(state.Pending),
            SyncedAt = state.SyncedAt
        };
        var changed = new Dictionary<string, SyncRecord>();
        foreach (var record in batch.Records)
        {
            var key = Key(record.Kind, record.Entity, record.Field);
            if (next.Remote.TryGetValue(key, out var previous) && previous.Version >= record.Version) continue;
            next.Remote[key] = record;
            changed[key] = record;
            if (!next.Pending.TryGetValue(key, out var pending)) continue;
            if (firstPairing && record.Kind == "setting")
                next.Pending.Remove(key);
            else if (record.OperationId == pending.Id)
            {
                next.Pending.Remove(key);
                if (current.TryGetValue(key, out var newer) && !JsonNode.DeepEquals(Value(record), newer))
                {
                    var cipher = SyncCrypto.Encrypt(credentials, Encoding.UTF8.GetBytes(newer?.ToJsonString() ?? "null"),
                        record.Kind, record.Entity, record.Field);
                    next.Pending[key] = pending with { Id = Guid.NewGuid(), Base = record.Version, Cipher = cipher };
                }
            }
        }
        applying = true;
        try
        {
            local.ApplySettings(changed.Where(pair => pair.Value.Kind == "setting" && !next.Pending.ContainsKey(pair.Key))
                .Select(pair => (pair.Value.Entity, pair.Value.Field, Value(pair.Value))));
            foreach (var entity in changed.Values.Concat(cleared).Where(row => row.Kind == "note").Select(row => row.Entity).Distinct())
            {
                var contentKey = Key("note", entity, "content");
                if (!next.Remote.TryGetValue(contentKey, out var head) || head.Cipher == null)
                {
                    if (next.Pending.TryGetValue(contentKey, out var pending) && pending.Cipher != null) continue;
                    DropNoteMetadata(entity, next);
                    local.ApplyNote(Guid.Parse(entity), EmptyFields, delete: true);
                }
                else
                    ApplyNote(entity, next);
            }
            Persist(next);
            state = next;
        }
        finally { applying = false; }
    }

    SyncWrite? NextWrite(string key, SyncWrite original)
    {
        if (!state.Pending.TryGetValue(key, out var pending) || pending.Id != original.Id) return null;
        if (pending.Kind == "setting") return pending;
        var contentKey = Key("note", pending.Entity, "content");
        state.Remote.TryGetValue(contentKey, out var head);
        if (pending.Field != "content")
        {
            if (head?.Cipher != null) return pending;
            state.Pending.Remove(key);
            Persist();
            return null;
        }
        if (head?.Version == pending.Base || head == null && pending.Base == 0 ||
            head is { Cipher: null } && pending.Cipher != null && head.Base == pending.Base)
            return pending;

        applying = true;
        try
        {
            if (pending.Cipher != null && (head?.Cipher == null || !JsonNode.DeepEquals(Value(head), Value(pending))))
            {
                // The original operation ID gives this conflict copy a stable ID across local retries.
                var prefix = $"note/{pending.Entity}/";
                var copy = local.Snapshot().Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                    .ToDictionary(pair => Split(pair.Key).Field, pair => pair.Value);
                if (!copy.ContainsKey("content")) copy.Add("content", Value(pending));
                local.ApplyNote(pending.Id, copy, delete: false);
            }
            state.Pending.Remove(key);
            if (head?.Cipher != null) ApplyNote(pending.Entity, state);
            else
            {
                DropNoteMetadata(pending.Entity, state);
                local.ApplyNote(Guid.Parse(pending.Entity), EmptyFields, delete: true);
            }
            Persist();
        }
        finally { applying = false; }
        return null;
    }

    void ApplyNote(string entity, SyncDocumentState source)
    {
        var fields = source.Remote.Where(pair => pair.Value.Kind == "note" && pair.Value.Entity == entity &&
            !source.Pending.ContainsKey(pair.Key))
            .ToDictionary(pair => pair.Value.Field, pair => Value(pair.Value));
        if (fields.Count != 0) local.ApplyNote(Guid.Parse(entity), fields, delete: false);
    }

    static void DropNoteMetadata(string entity, SyncDocumentState source)
    {
        foreach (var field in new[] { "category", "tags", "recycled" })
            source.Pending.Remove(Key("note", entity, field));
    }

    JsonNode? Value(SyncRecord entry) =>
        entry.Cipher == null ? null : JsonNode.Parse(SyncCrypto.Decrypt(credentials, entry.Cipher, entry.Kind, entry.Entity, entry.Field));

    JsonNode? Value(SyncWrite entry) =>
        entry.Cipher == null ? null : JsonNode.Parse(SyncCrypto.Decrypt(credentials, entry.Cipher, entry.Kind, entry.Entity, entry.Field));

    static readonly Dictionary<string, JsonNode?> EmptyFields = [];
    static string Key(string kind, string entity, string field) => $"{kind}/{entity}/{field}";
    static (string Kind, string Entity, string Field) Split(string key)
    {
        var parts = key.Split('/');
        return (parts[0], parts[1], parts[2]);
    }

    void Persist(SyncDocumentState? checkpoint = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            JsonSerializer.Serialize(stream, checkpoint ?? state, SyncStateJson.Default.SyncDocumentState);
            stream.Flush(true);
        }
        File.Move(temporary, path, overwrite: true);
    }
}
