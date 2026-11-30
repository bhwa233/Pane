using System.Security.Cryptography;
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
        var site = Button(Strings.CloudSync_OpenSite, "external", () => OpenUrl("https://own.bhwa233.com/pane"));
        if (app.CloudProfile is { } profile)
        {
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 220 };
            void Subscribe(object sender, RoutedEventArgs args) => app.CloudSyncChanged += Refresh;
            void Unsubscribe(object sender, RoutedEventArgs args) => app.CloudSyncChanged -= Refresh;
            void Refresh() => status.Text = app.CloudSyncError ?? app.CloudClipboardWarning ?? Strings.CloudSync_Connected;
            Refresh();
            status.Loaded += Subscribe;
            status.Unloaded += Unsubscribe;
            Group(Strings.CloudSync_Title,
                Row(Strings.CloudSync_Status, profile.Credentials.Endpoint, status,
                    Button(Strings.CloudSync_Sync, "refresh", app.RequestCloudSync), site),
                Row(Strings.CloudSync_Clipboard, null, Switch(profile.UploadClipboard, value =>
                    SaveCloudChange(() => app.UpdateCloudClipboard(value, app.CloudProfile!.UploadImages)))),
                Row(Strings.CloudSync_Images, null, Switch(profile.UploadImages, value =>
                    SaveCloudChange(() => app.UpdateCloudClipboard(app.CloudProfile!.UploadClipboard, value)))),
                Row(Strings.CloudSync_Disconnect, null, Button(Strings.CloudSync_Disconnect, null, () =>
                    SaveCloudChange(app.DisconnectCloudSync))));
            return;
        }

        var endpoint = Field("https://pane-sync-production.404174262.workers.dev", 260);
        endpoint.Text = "https://pane-sync-production.404174262.workers.dev";
        var code = Field(Strings.CloudSync_PairCode, 260);
        var scope = new InputScope();
        scope.Names.Add(new InputScopeName { NameValue = InputScopeNameValue.Number });
        code.InputScope = scope;
        var password = new PasswordBox { Width = 260, PasswordRevealMode = PasswordRevealMode.Hidden };
        var clipboard = new CheckBox { Content = Strings.CloudSync_Clipboard };
        var result = new TextBlock { Text = app.CloudSyncError, TextWrapping = TextWrapping.Wrap };
        Button? pair = null;
        pair = Button(Strings.CloudSync_Pair, null, () => _ = Pair());
        Group(Strings.CloudSync_Title,
            [Row(Strings.CloudSync_Worker, null, endpoint),
                Row(Strings.CloudSync_PairCode, null, code, site),
                Row(Strings.CloudSync_Password, null, password),
                Row(Strings.CloudSync_Clipboard, null, clipboard),
                Row(Strings.CloudSync_Pair, null, result, pair)], Strings.CloudSync_Merge);

        async Task Pair()
        {
            Enable(pair!, false);
            result.Text = Strings.CloudSync_Pairing;
            var entered = password.Password;
            password.Password = "";
            try
            {
                await app.PairCloudSync(endpoint.Text.Trim(), code.Text, entered, clipboard.IsChecked == true);
                if (IsLoaded && current.Id == "data") Render();
            }
            catch (Exception error) when (App.SyncError(error))
            {
                result.Text = error switch
                {
                    CryptographicException => Strings.CloudSync_PasswordError,
                    SyncRequestException { Failure.Error: "invalid_pairing_code" } => Strings.CloudSync_PairCodeRejected,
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
