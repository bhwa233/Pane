using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Pane.Localization;

namespace Pane.Services.CloudSync;

internal sealed class SyncRequestException(HttpStatusCode status, SyncFailure failure)
    : HttpRequestException(failure.Error, null, status)
{
    internal SyncFailure Failure { get; } = failure;
}

internal sealed class SyncClient
{
    const string Space = "pane";
    static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false });

    internal static async Task<SyncCredentials> Pair(string endpoint, string code, string password, CancellationToken token)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !(uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)) ||
            uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath != "/")
            throw new ArgumentException("Enter the HTTPS address of the Pane sync Worker", nameof(endpoint));
        code = code.Trim();
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            throw new ArgumentException(Strings.CloudSync_PairCodeFormat, nameof(code));
        var origin = uri.GetLeftPart(UriPartial.Authority);
        var keyId = Guid.NewGuid();
        var contentKey = RandomNumberGenerator.GetBytes(32);
        try
        {
            var wrapper = await Task.Run(() => SyncCrypto.Wrap(Space, keyId, contentKey, password), token).ConfigureAwait(false);
            var request = new SyncPairRequest(code, Environment.MachineName, wrapper);
            using var response = await Send(origin, null, HttpMethod.Post, "/v1/pair",
                JsonContent.Create(request, SyncJson.Default.SyncPairRequest), token).ConfigureAwait(false);
            var result = await Read(response, SyncJson.Default.SyncPairResult, token).ConfigureAwait(false);
            var key = await Task.Run(() => SyncCrypto.Unwrap(result.Space, result.Wrapped, password), token).ConfigureAwait(false);
            return new(origin, result.Space, result.Id, result.Token, result.Wrapped.KeyId, key);
        }
        finally { CryptographicOperations.ZeroMemory(contentKey); }
    }

    internal async Task<SyncPage> Pull(SyncCredentials credentials, long after, long? through, bool snapshot, CancellationToken token)
    {
        var path = FormattableString.Invariant($"/v1/records?after={after}&snapshot={(snapshot ? 1 : 0)}");
        if (through is { } mark) path += FormattableString.Invariant($"&through={mark}");
        using var response = await Send(credentials.Endpoint, credentials.Token, HttpMethod.Get, path, null, token).ConfigureAwait(false);
        return await Read(response, SyncJson.Default.SyncPage, token).ConfigureAwait(false);
    }

    internal async Task<long> Write(SyncCredentials credentials, SyncWrite value, CancellationToken token)
    {
        using var response = await Send(credentials.Endpoint, credentials.Token, HttpMethod.Post, "/v1/records",
            JsonContent.Create(value, SyncJson.Default.SyncWrite), token).ConfigureAwait(false);
        return (await Read(response, SyncJson.Default.SyncRevision, token).ConfigureAwait(false)).Version;
    }

    internal async Task WriteClipboard(SyncCredentials credentials, SyncClipboardWrite value, CancellationToken token)
    {
        using var response = await Send(credentials.Endpoint, credentials.Token, HttpMethod.Post, "/v1/clipboard",
            JsonContent.Create(value, SyncJson.Default.SyncClipboardWrite), token).ConfigureAwait(false);
        await Read(response, SyncJson.Default.SyncClipboardEntry, token).ConfigureAwait(false);
    }

    internal async Task PutImage(SyncCredentials credentials, Guid id, string variant, string file, CancellationToken token)
    {
        using var data = new StreamContent(File.OpenRead(file));
        data.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var response = await Send(credentials.Endpoint, credentials.Token, HttpMethod.Put, $"/v1/images/{id}/{variant}",
            data, token).ConfigureAwait(false);
    }

    static async Task<HttpResponseMessage> Send(string endpoint, string? credential, HttpMethod method, string path,
        HttpContent? content, CancellationToken token)
    {
        using var request = new HttpRequestMessage(method, endpoint + path) { Content = content };
        if (credential != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
        var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        if (response.IsSuccessStatusCode) return response;
        using (response)
        {
            var failure = response.Content.Headers.ContentType?.MediaType == "application/json"
                ? await response.Content.ReadFromJsonAsync(SyncJson.Default.SyncFailure, token).ConfigureAwait(false)
                : null;
            throw new SyncRequestException(response.StatusCode, failure ?? new SyncFailure(
                response.StatusCode == HttpStatusCode.RequestEntityTooLarge ? "request_too_large" : "sync_unavailable", null));
        }
    }

    static async Task<T> Read<T>(HttpResponseMessage response, JsonTypeInfo<T> type, CancellationToken token) =>
        await response.Content.ReadFromJsonAsync(type, token).ConfigureAwait(false) ?? throw new JsonException("Missing sync response");
}
