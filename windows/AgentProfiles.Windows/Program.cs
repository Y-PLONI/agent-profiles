using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;

namespace AgentProfiles.Windows;

/// <summary>
/// A tray app: no main window, one instance. The icon, the panel and Settings
/// all draw the same <see cref="AppState"/>.
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--snapshot", var path, .. var rest])
        {
            Snapshot(path, rest.FirstOrDefault(word => !word.StartsWith("--")), rest.Contains("--cost-history"));
            return;
        }
        if (args is ["--snapshot-settings", var target, .. var page])
        {
            Snapshot(target, page.FirstOrDefault(), costHistory: false, settingsWindow: true);
            return;
        }
        using var single = new Mutex(initiallyOwned: true, @"Local\AgentProfiles.Windows", out var first);
        if (!first) return;

        // The language is fixed for this run, before any text or window exists.
        L10n.Configure(Settings.Load().Language);
        Rtl.Initialize();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var state = new AppState();
        using var tray = new TrayIcon();
        using var foreground = new ForegroundWatcher();
        var panel = new PanelWindow(state);
        SettingsWindow? settings = null;

        void Fail(string title, string message) => tray.Notify(title, message, error: true);

        void ShowSettings()
        {
            if (settings is null)
            {
                settings = new SettingsWindow(state);
                settings.Failed += Fail;
                settings.Closed += (_, _) => settings = null;
            }
            settings.Show();
            settings.Activate();
        }

        void UpdateTray()
        {
            var id = state.DisplayedId;
            var (session, weekly) = state.Headline(id);
            var used = state.Settings.ShowUsed;
            var lines = string.Join("\n", L10n.Tr("Agent Profiles — {0}", state.Title(id)),
                                    L10n.Tr("Session: {0}", Format.Share(session, used)),
                                    L10n.Tr("Weekly: {0}", Format.Share(weekly, used)));
            if (state.Busy is { } busy) lines = busy + "…";
            tray.Update(session, weekly, lines, used, state.Settings.ShowPercent ? state.Settings.PercentMetric : null);
        }

        tray.Clicked += panel.Toggle;
        tray.OpenSettings += ShowSettings;
        tray.RefreshRequested += () => _ = state.RefreshAsync(force: true);
        tray.QuitRequested += app.Shutdown;
        panel.OpenSettings += ShowSettings;
        panel.QuitRequested += app.Shutdown;
        panel.Failed += Fail;
        foreground.ProviderActivated += provider =>
        {
            if (state.ActiveApp == provider) return;
            state.ActiveApp = provider;
            UpdateTray();
        };
        state.Changed += UpdateTray;
        state.ActiveApp = ForegroundWatcher.ProviderFor(ForegroundWatcher.GetForegroundWindow());

        state.Start();
        app.Run();
    }

    /// <summary>
    /// Reads everything once, saves the panel on <paramref name="tab"/> (or the
    /// Settings page of that name) as a PNG and quits, without a tray icon and
    /// alongside a running tray. For screenshots; AGENT_PROFILES_ENGINE can point
    /// it at sample data.
    /// </summary>
    static void Snapshot(string path, string? tab, bool costHistory, bool settingsWindow = false)
    {
        L10n.Configure(Settings.Load().Language);
        Rtl.Initialize();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var state = new AppState();
        state.Settings.CostHistoryShown = costHistory; // this run only; nothing is saved
        app.Dispatcher.InvokeAsync(async () =>
        {
            await state.LoadProviderInfosAsync();
            await state.RefreshAsync(force: true);
            if (settingsWindow) new SettingsWindow(state).SaveSnapshot(Path.GetFullPath(path), tab);
            else if (tab == "settings") new SettingsWindow(state).SaveSnapshot(Path.GetFullPath(path));
            else new PanelWindow(state).SaveSnapshot(Path.GetFullPath(path), tab);
            app.Shutdown();
        });
        app.Run();
    }
}
