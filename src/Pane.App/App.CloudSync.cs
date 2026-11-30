using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.UI.Dispatching;
using Pane.Contracts;
using Pane.Localization;
using Pane.Services.Ai;
using Pane.Services.CloudSync;

namespace Pane;

public sealed partial class App
{
    const string SyncProfileFile = "profile.dpapi";
    readonly SyncClient syncClient = new();
    SecretStore? syncSecrets;
    SyncDocuments? syncDocuments;
    SyncClipboard? syncClipboard;
    DispatcherQueueTimer? syncTimer;
    CancellationTokenSource? syncing;
    bool syncRequested;
    internal SyncProfile? CloudProfile { get; private set; }
    internal string? CloudSyncError { get; private set; }
    internal bool CloudSyncAvailable => syncSecrets != null;
    internal event Action? CloudSyncChanged;

    string SyncDirectory => Path.Combine(Store.DirectoryPath, "cloud-sync");

    void StartCloudSync()
    {
        if (demo) return;
        syncSecrets = new SecretStore(SyncDirectory);
        try
        {
            if (syncSecrets.Read(SyncProfileFile) is { } saved)
                AttachCloudSync(JsonSerializer.Deserialize(saved, SyncJson.Default.SyncProfile) ?? throw new JsonException());
        }
        catch (Exception error) when (SyncError(error))
        {
            CloudSyncError = error.Message;
        }
    }

    internal async Task PairCloudSync(string endpoint, string code, string password, bool clipboard)
    {
        var credentials = await SyncClient.Pair(endpoint, code, password, cancellation.Token).ConfigureAwait(false);
        await OnCloudDispatcher(() =>
        {
            var profile = new SyncProfile(credentials, clipboard, true);
            SaveCloudProfile(profile);
            AttachCloudSync(profile);
        }, cancellation.Token).ConfigureAwait(false);
    }

    void AttachCloudSync(SyncProfile profile)
    {
        var notes = GetNotes();
        notes.Load();
        var sessions = GetNoteSessions();
        syncDocuments = new SyncDocuments(syncClient, profile.Credentials, new SyncLocal(Store, notes, sessions), SyncDirectory, () =>
        {
            if (!sessions.FlushAll()) throw new IOException("Save pending note edits before syncing");
        });
        syncClipboard = new SyncClipboard(SyncDirectory, profile);
        CloudProfile = profile;
        Store.Changed += CloudLocalChanged;
        notes.Changed += CloudLocalChanged;
        if (shell != null) shell.PowerTimeChanged += CloudWake;
        syncTimer = queue.CreateTimer();
        syncTimer.Interval = TimeSpan.FromMinutes(1); // Poll for edits made on other devices.
        syncTimer.Tick += (_, _) => RequestCloudSync();
        syncTimer.Start();
        RequestCloudSync();
    }

    internal void UpdateCloudClipboard(bool upload, bool images)
    {
        if (CloudProfile is not { } profile) return;
        var updated = profile with { UploadClipboard = upload, UploadImages = images };
        SaveCloudProfile(updated);
        CloudProfile = updated;
        syncClipboard!.SetOptions(upload, images);
        CloudSyncChanged?.Invoke();
    }

    internal void DisconnectCloudSync()
    {
        syncSecrets!.Write(SyncProfileFile, null);
        StopCloudSync();
        CloudProfile = null;
        CloudSyncError = null;
        CloudSyncChanged?.Invoke();
    }

    void SaveCloudProfile(SyncProfile profile) =>
        syncSecrets!.Write(SyncProfileFile, JsonSerializer.Serialize(profile, SyncJson.Default.SyncProfile));

    void CloudLocalChanged(object? sender, EventArgs args) => queue.TryEnqueue(RequestCloudSync);
    void CloudWake() => queue.TryEnqueue(RequestCloudSync);
    void CloudClipboardCandidate(ClipEntry entry, bool capture, bool allowed)
    {
        if (CloudProfile is not { } profile || syncClipboard is not { } clipboard) return;
        try
        {
            if (clipboard.Capture(profile.Credentials, entry, capture, allowed))
                queue.TryEnqueue(RequestCloudSync);
        }
        catch (Exception error) when (SyncError(error))
        {
            queue.TryEnqueue(() => UpdateClipboardStatus(error is SyncRequestException request ? request.Failure.Error : error.Message));
        }
    }

    internal void RequestCloudSync()
    {
        if (closing || syncDocuments == null || CloudProfile == null) return;
        if (syncing != null)
        {
            syncRequested = true;
            return;
        }
        _ = RunCloudSync(syncDocuments, syncClipboard!, CloudProfile.Credentials);
    }

    async Task RunCloudSync(SyncDocuments documents, SyncClipboard clipboard, SyncCredentials credentials)
    {
        var run = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
        syncing = run;
        try
        {
            documents.Capture();
            await documents.Synchronize(action => OnCloudDispatcher(action, run.Token), run.Token).ConfigureAwait(false);
            var skipped = await clipboard.Synchronize(syncClient, credentials, run.Token).ConfigureAwait(false);
            if (skipped != null)
                await OnCloudDispatcher(() => UpdateClipboardStatus(skipped), run.Token).ConfigureAwait(false);
            await OnCloudDispatcher(() => UpdateCloudStatus(null), run.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested) { }
        catch (Exception error) when (SyncError(error))
        {
            if (!run.IsCancellationRequested)
                await OnCloudDispatcher(() =>
                {
                    if (syncing == run) UpdateCloudStatus(error.Message);
                }, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            if (!queue.TryEnqueue(() =>
            {
                run.Dispose();
                if (syncing != run) return;
                syncing = null;
                if (syncRequested)
                {
                    syncRequested = false;
                    RequestCloudSync();
                }
            })) run.Dispose();
        }
    }

    void UpdateCloudStatus(string? error)
    {
        if (CloudSyncError == error) return;
        CloudSyncError = error;
        CloudSyncChanged?.Invoke();
    }

    internal void ReportCloudSyncError(Exception error) => UpdateCloudStatus(error.Message);

    internal string? CloudClipboardWarning { get; private set; }
    void UpdateClipboardStatus(string error)
    {
        CloudClipboardWarning = error switch
        {
            "request_too_large" => Strings.CloudSync_ImageTooLarge,
            "cipher_too_large" => Strings.CloudSync_TextTooLarge,
            _ => error
        };
        CloudSyncChanged?.Invoke();
    }

    Task OnCloudDispatcher(Action action, CancellationToken token)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(() =>
            {
                if (token.IsCancellationRequested) { done.TrySetCanceled(token); return; }
                try { action(); done.TrySetResult(); }
                catch (Exception error) { done.TrySetException(error); }
            }))
            done.TrySetCanceled();
        return done.Task;
    }

    void StopCloudSync()
    {
        syncTimer?.Stop();
        syncTimer = null;
        syncing?.Cancel();
        syncing = null;
        syncRequested = false;
        Store.Changed -= CloudLocalChanged;
        if (notes != null) notes.Changed -= CloudLocalChanged;
        if (shell != null) shell.PowerTimeChanged -= CloudWake;
        syncDocuments = null;
        syncClipboard = null;
        CloudClipboardWarning = null;
    }

    internal static bool SyncError(Exception error) =>
        error is HttpRequestException or IOException or UnauthorizedAccessException or JsonException or InvalidDataException or TaskCanceledException
            or CryptographicException or ArgumentException or AiCredentialException;
}
