using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Pane.Localization;
using Pane.Services.CloudSync;

namespace Pane.Views;

public sealed partial class SettingsView
{
    void RenderCloudSync()
    {
        if (!app.CloudSyncAvailable) return;
        if (app.CloudProfile is { } profile)
        {
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 220 };
            var sync = Button(Strings.CloudSync_Sync, "refresh", app.RequestCloudSync);
            void Subscribe(object sender, RoutedEventArgs args) => app.CloudSyncChanged += Refresh;
            void Unsubscribe(object sender, RoutedEventArgs args) => app.CloudSyncChanged -= Refresh;
            void Refresh()
            {
                Enable(sync, !app.CloudSyncing);
                status.Text = app.CloudSyncing ? Strings.CloudSync_Syncing
                    : app.CloudSyncError ?? app.CloudClipboardWarning
                    ?? (app.CloudSyncedAt is { } time ? string.Format(Strings.CloudSync_SyncedAt, time.LocalDateTime) : Strings.CloudSync_Connected);
            }
            Refresh();
            status.Loaded += Subscribe;
            status.Unloaded += Unsubscribe;
            Button? disconnect = null;
            disconnect = Button(Strings.CloudSync_Disconnect, null, () => _ = Disconnect());
            Group(Strings.CloudSync_Title,
                Row(Strings.CloudSync_Site, profile.Site,
                    Button(Strings.CloudSync_OpenSite, "external", () => OpenUrl(profile.Site + "/pane"))),
                Row(Strings.CloudSync_Status, profile.Credentials.Endpoint, status, sync),
                Row(Strings.CloudSync_Clipboard, null, Switch(profile.UploadClipboard, value =>
                    SaveCloudChange(() => app.UpdateCloudClipboard(value, app.CloudProfile!.UploadImages)))),
                Row(Strings.CloudSync_Images, null, Switch(profile.UploadImages, value =>
                    SaveCloudChange(() => app.UpdateCloudClipboard(app.CloudProfile!.UploadClipboard, value)))),
                Row(Strings.CloudSync_Disconnect, null, disconnect));
            return;

            async Task Disconnect()
            {
                Enable(disconnect!, false);
                try { await app.DisconnectCloudSync(); }
                catch (Exception error) when (App.SyncError(error)) { app.ReportCloudSyncError(error); }
                if (IsLoaded && current.Id == "data") Render();
            }
        }

        var site = Field(SyncClient.DefaultSite, 260);
        site.Text = SyncClient.DefaultSite;
        var code = Field(Strings.CloudSync_PairCode, 260);
        var scope = new InputScope();
        scope.Names.Add(new InputScopeName { NameValue = InputScopeNameValue.Number });
        code.InputScope = scope;
        var clipboard = new CheckBox { Content = Strings.CloudSync_Clipboard };
        var result = new TextBlock { Text = app.CloudSyncError, TextWrapping = TextWrapping.Wrap };
        Button? pair = null;
        pair = Button(Strings.CloudSync_Pair, null, () => _ = Pair());
        Group(Strings.CloudSync_Title,
            [Row(Strings.CloudSync_Site, null, site, Button(Strings.CloudSync_OpenSite, "external", OpenSite)),
                Row(Strings.CloudSync_PairCode, null, code),
                Row(Strings.CloudSync_Clipboard, null, clipboard),
                Row(Strings.CloudSync_Pair, null, result, pair)], Strings.CloudSync_Merge);

        void OpenSite()
        {
            try { OpenUrl(SyncClient.Address(site.Text) + "/pane"); }
            catch (ArgumentException error) { result.Text = error.Message; }
        }

        async Task Pair()
        {
            Enable(pair!, false);
            result.Text = Strings.CloudSync_Pairing;
            try
            {
                await app.PairCloudSync(site.Text, code.Text, clipboard.IsChecked == true);
                if (IsLoaded && current.Id == "data") Render();
            }
            catch (Exception error) when (App.SyncError(error))
            {
                result.Text = error switch
                {
                    SyncRequestException { Failure.Error: "invalid_pairing_code" } => Strings.CloudSync_PairCodeRejected,
                    SyncRequestException { Failure.Error: "pane_key_rewrap_required" } => Strings.CloudSync_RewrapRequired,
                    _ => error.Message
                };
            }
            finally { Enable(pair!, true); }
        }
    }

    void SaveCloudChange(Action change)
    {
        try { change(); }
        catch (Exception error) when (App.SyncError(error)) { app.ReportCloudSyncError(error); }
        Render();
    }
}
