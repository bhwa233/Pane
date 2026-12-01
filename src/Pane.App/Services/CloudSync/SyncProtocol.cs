using System.Text.Json.Serialization;

namespace Pane.Services.CloudSync;

internal sealed record SyncPairRequest(string Code, string Name);
internal sealed record SyncPairResult(string Space, Guid Id, string Token, Guid KeyId, byte[] Key, string Endpoint);
internal sealed record SyncCredentials(string Endpoint, string Space, Guid DeviceId, string Token, Guid KeyId, byte[] Key);
internal sealed record SyncProfile(SyncCredentials Credentials, bool UploadClipboard, bool UploadImages)
{
    // Profiles paired before the site became configurable were redeemed at the built-in site.
    public string Site { get; init; } = SyncClient.DefaultSite;
}
internal sealed record SyncWrite(Guid Id, string Kind, string Entity, string Field, long Base, byte[]? Cipher)
{
    public bool Delete => Cipher is null;
}
internal sealed record SyncRevision(long Version);
internal sealed record SyncRecord(string Kind, string Entity, string Field, byte[]? Cipher, long Version, long Base, Guid? OperationId);
internal sealed record SyncPage(SyncRecord[] Records, long Next, long Through, bool More);
internal sealed record SyncClipboardWrite(Guid Id, Guid Entry, long CopiedAt, bool Move, byte[]? Cipher, Guid? ObjectId);
internal sealed record SyncClipboardEntry(Guid Entry);
internal sealed record SyncFailure(string Error, SyncConflict? Current);
internal sealed record SyncConflict(long Version, long Base, int Deleted);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(SyncPairRequest))]
[JsonSerializable(typeof(SyncPairResult))]
[JsonSerializable(typeof(SyncProfile))]
[JsonSerializable(typeof(SyncWrite))]
[JsonSerializable(typeof(SyncRevision))]
[JsonSerializable(typeof(SyncPage))]
[JsonSerializable(typeof(SyncClipboardWrite))]
[JsonSerializable(typeof(SyncClipboardEntry))]
[JsonSerializable(typeof(SyncFailure))]
internal partial class SyncJson : JsonSerializerContext;
