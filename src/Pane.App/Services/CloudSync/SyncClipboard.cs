using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Pane.Contracts;

namespace Pane.Services.CloudSync;

internal sealed record PendingClip(Guid Entry, Guid MoveId, Guid WriteId, long CopiedAt, byte[] Cipher, Guid? Image)
{
    public bool IsImage => Image.HasValue;
}

internal sealed class SyncClipState
{
    public HashSet<Guid> Uploaded { get; init; } = [];
    public Dictionary<Guid, PendingClip> Pending { get; init; } = [];
}

[JsonSerializable(typeof(SyncClipState))]
internal partial class SyncClipStateJson : JsonSerializerContext;

internal sealed class SyncClipboard
{
    // Offline uploads follow the plan's 200-copy retention rule.
    const int QueueLimit = 200;
    readonly object gate = new();
    readonly string directory;
    readonly string path;
    readonly SyncClipState state;
    bool upload;
    bool images;

    internal SyncClipboard(string root, SyncProfile profile)
    {
        directory = Path.Combine(root, profile.Credentials.DeviceId.ToString());
        path = Path.Combine(directory, "clipboard.json");
        state = File.Exists(path)
            ? JsonSerializer.Deserialize(File.ReadAllBytes(path), SyncClipStateJson.Default.SyncClipState) ?? throw new JsonException()
            : new SyncClipState();
        // The profile is saved before queue cleanup, so apply it again after an interrupted pause.
        SetOptions(profile.UploadClipboard, profile.UploadImages);
    }

    internal bool Capture(SyncCredentials credentials, ClipEntry clip, bool capture, bool allowed)
    {
        if (!Guid.TryParse(clip.Id, out var id) || clip.Kind == ClipKind.Files) return false;
        lock (gate)
        {
            if (!allowed)
            {
                bool changed = state.Uploaded.Remove(id);
                if (state.Pending.Remove(id, out var item))
                {
                    if (item == sending) sendingCancellation?.Cancel();
                    Persist();
                    Cleanup(item);
                }
                else if (changed) Persist();
                return false;
            }
            if (!upload || clip.Kind == ClipKind.Image && !images ||
                !capture && !state.Uploaded.Contains(id) && !state.Pending.ContainsKey(id)) return false;
            var copiedAt = clip.CopiedAt.ToUnixTimeMilliseconds();
            if (state.Pending.TryGetValue(id, out var previous) && previous.CopiedAt >= copiedAt) return false;
            var value = new SyncClipContent(clip.Kind.ToString(), clip.Text, clip.Source);
            var plain = JsonSerializer.SerializeToUtf8Bytes(value, SyncLocalJson.Default.SyncClipContent);
            var cipher = SyncCrypto.Encrypt(credentials, plain, "clipboard", id.ToString(), "");
            // D1's BLOB and row sizes are capped at 2 MB. The Worker also checks the serialized row.
            if (cipher.Length > 2_000_000) throw new SyncRequestException(HttpStatusCode.RequestEntityTooLarge, new("cipher_too_large", null));
            var pending = new PendingClip(id, Guid.NewGuid(), Guid.NewGuid(), copiedAt, cipher,
                clip.Kind == ClipKind.Image ? Guid.NewGuid() : null);
            if (pending.Image is { } image)
            {
                var original = clip.ContentPath ?? throw new InvalidDataException("Clipboard image is missing");
                var thumbnail = clip.Thumbnail?.Path ?? throw new InvalidDataException("Clipboard thumbnail is missing");
                Directory.CreateDirectory(directory);
                try
                {
                    Spool(credentials, image, "original", original);
                    Spool(credentials, image, "thumbnail", thumbnail);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    Cleanup(pending);
                    throw;
                }
            }
            state.Pending[id] = pending;
            var trimmed = state.Pending.Values.OrderByDescending(item => item.CopiedAt).Skip(QueueLimit).ToArray();
            foreach (var removed in trimmed) state.Pending.Remove(removed.Entry);
            Persist();
            // A pending upload already in flight still owns its spool files until it finishes.
            Cleanup(previous);
            foreach (var removed in trimmed) Cleanup(removed);
            return true;
        }
    }

    PendingClip? sending;
    CancellationTokenSource? sendingCancellation;

    internal void SetOptions(bool enabled, bool uploadImages)
    {
        lock (gate)
        {
            (upload, images) = (enabled, uploadImages);
            var removed = state.Pending.Values.Where(item => !upload || item.IsImage && !images).ToArray();
            foreach (var item in removed) state.Pending.Remove(item.Entry);
            if (sending != null && (!upload || sending.IsImage && !images)) sendingCancellation?.Cancel();
            if (removed.Length == 0) return;
            Persist();
            foreach (var item in removed) Cleanup(item);
        }
    }

    internal async Task<string?> Synchronize(SyncClient client, SyncCredentials credentials, CancellationToken token)
    {
        string? skipped = null;
        while (true)
        {
            using var operation = CancellationTokenSource.CreateLinkedTokenSource(token);
            PendingClip entry;
            lock (gate)
            {
                token.ThrowIfCancellationRequested();
                if (!upload || state.Pending.Values.MaxBy(item => item.CopiedAt) is not { } next) return skipped;
                entry = next;
                sending = entry;
                sendingCancellation = operation;
            }
            try
            {
                try
                {
                    await client.WriteClipboard(credentials, new(entry.MoveId, entry.Entry, entry.CopiedAt, true, null, null), operation.Token).ConfigureAwait(false);
                }
                catch (SyncRequestException error) when (error.Failure.Error == "clipboard_evicted")
                {
                    if (entry.Image is { } image)
                        foreach (var variant in new[] { "original", "thumbnail" })
                        {
                            if (!MaySend(entry)) break;
                            await client.PutImage(credentials, image, variant, SpoolPath(image, variant), operation.Token).ConfigureAwait(false);
                        }
                    if (!MaySend(entry)) continue;
                    await client.WriteClipboard(credentials,
                        new(entry.WriteId, entry.Entry, entry.CopiedAt, false, entry.Cipher, entry.Image), operation.Token).ConfigureAwait(false);
                }
                Complete(entry, uploaded: true);
            }
            catch (SyncRequestException error) when (error.StatusCode == HttpStatusCode.RequestEntityTooLarge)
            {
                skipped = entry.IsImage ? "request_too_large" : "cipher_too_large";
                Complete(entry, uploaded: false);
            }
            catch (OperationCanceledException) when (operation.IsCancellationRequested && !token.IsCancellationRequested) { }
            finally
            {
                lock (gate)
                {
                    sending = null;
                    sendingCancellation = null;
                    if (state.Pending.GetValueOrDefault(entry.Entry)?.WriteId != entry.WriteId) Cleanup(entry);
                }
            }
        }
    }

    bool MaySend(PendingClip entry)
    {
        lock (gate) return upload && (!entry.IsImage || images) && state.Pending.GetValueOrDefault(entry.Entry)?.WriteId == entry.WriteId;
    }

    void Complete(PendingClip entry, bool uploaded)
    {
        lock (gate)
            if (state.Pending.GetValueOrDefault(entry.Entry)?.WriteId == entry.WriteId)
            {
                state.Pending.Remove(entry.Entry);
                if (uploaded) state.Uploaded.Add(entry.Entry);
                Persist();
            }
    }

    void Spool(SyncCredentials credentials, Guid id, string variant, string source)
    {
        var plain = File.ReadAllBytes(source);
        var cipher = SyncCrypto.Encrypt(credentials, plain, "image", id.ToString(), variant);
        File.WriteAllBytes(SpoolPath(id, variant), cipher);
    }

    string SpoolPath(Guid image, string variant) => Path.Combine(directory, $"{image}.{variant}.bin");

    void Cleanup(PendingClip? entry)
    {
        if (entry?.Image is not { } image || entry == sending) return;
        File.Delete(SpoolPath(image, "original"));
        File.Delete(SpoolPath(image, "thumbnail"));
    }

    void Persist()
    {
        Directory.CreateDirectory(directory);
        var temporary = path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            JsonSerializer.Serialize(stream, state, SyncClipStateJson.Default.SyncClipState);
            stream.Flush(true);
        }
        File.Move(temporary, path, overwrite: true);
    }
}
