using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Pane.Services.Notes;
using Pane.Settings;

namespace Pane.Services.CloudSync;

internal sealed record SyncNoteContent(string Title, string Body);
internal sealed record SyncClipContent(string Kind, string? Text, string? Source);

[JsonSerializable(typeof(SyncNoteContent))]
[JsonSerializable(typeof(SyncClipContent))]
[JsonSerializable(typeof(string[]))]
internal partial class SyncLocalJson : JsonSerializerContext;

internal sealed class SyncLocal(SettingsStore settings, NoteStore notes, NoteSessions sessions)
{
    // Export also contains machine-specific preferences. Sync only these explicit paths.
    static readonly Dictionary<string, string[]> SettingFields = new(StringComparer.Ordinal)
    {
        [nameof(PaneSettings.General)] =
        [
            nameof(GeneralSettings.Theme), nameof(GeneralSettings.AccentColor), nameof(GeneralSettings.PanelRadius),
            nameof(GeneralSettings.MotionSpeed), nameof(GeneralSettings.GlassLight), nameof(GeneralSettings.GlassDark),
            nameof(GeneralSettings.UiLanguage)
        ],
        [nameof(PaneSettings.Launcher)] =
        [
            nameof(LauncherSettings.HideOnBlur), nameof(LauncherSettings.KeepInput), nameof(LauncherSettings.FileResultCount),
            nameof(LauncherSettings.Home), nameof(LauncherSettings.Width)
        ],
        [nameof(PaneSettings.Words)] =
        [
            nameof(WordsSettings.CloseAfterCopy), nameof(WordsSettings.DragPunctuation), nameof(WordsSettings.Join)
        ],
        [nameof(PaneSettings.Update)] = [nameof(UpdateSettings.AutoUpdate), nameof(UpdateSettings.Source)]
    };

    internal Dictionary<string, JsonNode?> Snapshot()
    {
        var values = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        var configuration = JsonSerializer.SerializeToNode(settings.Current, SettingsJson.Default.PaneSettings)!;
        foreach (var (group, fields) in SettingFields)
            foreach (var field in fields)
                values.Add($"setting/{group}/{field}", configuration[group]![field]?.DeepClone());
        foreach (var note in notes.DocumentsInStorage)
        {
            var prefix = $"note/{note.Id}/";
            values.Add(prefix + "content", JsonSerializer.SerializeToNode(new SyncNoteContent(note.Title, note.Body), SyncLocalJson.Default.SyncNoteContent));
            values.Add(prefix + "category", JsonValue.Create(note.Category));
            values.Add(prefix + "tags", JsonSerializer.SerializeToNode(note.Tags, SyncLocalJson.Default.StringArray));
            values.Add(prefix + "recycled", JsonValue.Create(note.Recycled));
        }
        return values;
    }

    internal static bool AcceptsSetting(string entity, string field) =>
        SettingFields.TryGetValue(entity, out var fields) && fields.Contains(field);

    internal void ApplySettings(IEnumerable<(string Entity, string Field, JsonNode? Value)> updates)
    {
        var known = updates.Where(update => AcceptsSetting(update.Entity, update.Field)).ToArray();
        if (known.Length == 0) return;
        settings.Update(current =>
        {
            var configuration = JsonSerializer.SerializeToNode(current, SettingsJson.Default.PaneSettings)!;
            foreach (var (entity, field, value) in known)
                configuration[entity]![field] = value?.DeepClone();
            return configuration.Deserialize(SettingsJson.Default.PaneSettings) ?? throw new JsonException();
        });
    }

    internal void ApplyNote(Guid id, IReadOnlyDictionary<string, JsonNode?> fields, bool delete)
    {
        if (delete)
        {
            notes.ApplySync(id, null);
            settings.Update(current =>
            {
                if (current.NoteReminders?.ContainsKey(id) != true && current.NoteTaskReminders?.ContainsKey(id) != true)
                    return current;
                return current with
                {
                    NoteReminders = current.NoteReminders?.Where(pair => pair.Key != id).ToDictionary(),
                    NoteTaskReminders = current.NoteTaskReminders?.Where(pair => pair.Key != id).ToDictionary()
                };
            });
            return;
        }

        var current = notes.DocumentsInStorage.FirstOrDefault(note => note.Id == id);
        var content = fields.TryGetValue("content", out var contentValue)
            ? contentValue?.Deserialize(SyncLocalJson.Default.SyncNoteContent)
            : null;
        if (current == null && content == null) return; // An incremental page may carry metadata before content.
        var title = content?.Title ?? current!.Title;
        var body = content?.Body ?? current!.Body;
        var category = fields.TryGetValue("category", out var categoryValue) ? categoryValue!.GetValue<string>() : current?.Category ?? "";
        var tags = fields.TryGetValue("tags", out var tagsValue) ? tagsValue?.Deserialize(SyncLocalJson.Default.StringArray) : current?.Tags;
        var recycled = fields.TryGetValue("recycled", out var recycledValue) ? recycledValue!.GetValue<bool>() : current?.Recycled ?? false;
        var result = notes.ApplySync(id, new NoteDocument(id, title, body, current?.Updated ?? default)
        {
            Category = category, Tags = tags, Recycled = recycled
        });
        if (result) sessions.ApplySync(id);
    }
}
