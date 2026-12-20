using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AgentProfiles.Windows;

/// <summary>
/// Settings: what the tray icon shows, which More Providers are on, setting
/// Claude Desktop and Claude Code profiles up, adding Codex accounts, and
/// launching at sign-in.
/// </summary>
public sealed class SettingsWindow : Window
{
    readonly AppState state;
    readonly StackPanel content = new() { Margin = new Thickness(20) };

    public event Action<string, string>? Failed;

    public SettingsWindow(AppState state)
    {
        this.state = state;
        Title = L10n.Tr("Agent Profiles Settings");
        Rtl.Apply(this);
        Width = 520;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Window;
        Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        state.Changed += () => { if (IsVisible) Build(); };
        Build();
        _ = state.LoadProviderInfosAsync();
    }

    void Build()
    {
        content.Children.Clear();

        Section(L10n.Tr("Tray icon"));
        var showFor = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var id in new[] { "claude", "codex" }.Concat(state.Settings.EnabledProviders))
        {
            showFor.Items.Add(new ComboBoxItem { Content = state.Title(id), Tag = id });
            if (id == state.Settings.ShowUsageFor) showFor.SelectedIndex = showFor.Items.Count - 1;
        }
        showFor.SelectionChanged += (_, _) =>
        {
            if (showFor.SelectedItem is ComboBoxItem { Tag: string id }) Change(() => state.Settings.ShowUsageFor = id);
        };
        Row(L10n.Tr("Show usage for"), showFor);
        Check(L10n.Tr("Follow the active app"), state.Settings.FollowActiveApp, on => Change(() => state.Settings.FollowActiveApp = on));
        Check(L10n.Tr("Show used instead of left"), state.Settings.ShowUsed, on => Change(() => state.Settings.ShowUsed = on));
        Note(L10n.Tr("The top bar is the session window, the bottom bar the weekly one. When following the active app, bringing Claude, ChatGPT/Codex or Antigravity to the front switches the icon to it."));

        Section(L10n.Tr("More Providers"));
        if (state.ProviderInfos.Count == 0) Note(state.Errors.GetValueOrDefault("providers") ?? L10n.Tr("Looking for providers…"));
        foreach (var provider in state.ProviderInfos)
        {
            var on = state.Settings.EnabledProviders.Contains(provider.Id);
            Check(provider.SignedIn ? provider.Name : L10n.Tr("{0} (not signed in)", provider.Name), on, enabled => Change(() =>
            {
                state.Settings.EnabledProviders.Remove(provider.Id);
                if (enabled) state.Settings.EnabledProviders.Add(provider.Id);
            }, refreshProviders: true));
        }
        Note(L10n.Tr("Each reads the sign-in its own app or CLI keeps on this PC, and sends it only to its own service."));

        Section("Claude Desktop");
        var claudeProfiles = state.Lists?.Claude ?? [];
        if (claudeProfiles.Count == 0)
        {
            Note(L10n.Tr("Save the Claude account signed in now as your first profile. Claude closes and opens again."));
            NameAction(L10n.Tr("Name"), "main", L10n.Tr("Set up profiles"), name =>
                state.PerformAsync(L10n.Tr("Setting up Claude Desktop profiles"), "setup", "claude", name));
        }
        else
        {
            Note(L10n.Tr("Profiles: {0}", string.Join(", ", claudeProfiles.Select(profile =>
                profile.Active ? L10n.Tr("{0} (in use)", L10n.Latin(profile.Name)) : L10n.Latin(profile.Name)))));
            NameAction(L10n.Tr("New profile"), "", L10n.Tr("Create"), name => state.PerformAsync(L10n.Tr("Creating a profile"), "new", "claude", name));
            Check(L10n.Tr("Shared session history"), state.SharedHistory, async on =>
            {
                var failure = await state.PerformAsync(on ? L10n.Tr("Turning shared history on") : L10n.Tr("Turning shared history off"),
                                                       "shared-history", on ? "on" : "off");
                if (failure is not null) Failed?.Invoke(L10n.Tr("{0} failed", L10n.Tr("Shared session history")), failure);
            });
            Note(L10n.Tr("One list of Claude Code and Cowork sessions in Claude Desktop for every profile. Claude closes and opens again; the sessions are backed up first."));
        }

        Section("Claude Code");
        Note(L10n.Tr("Each Claude Code profile is its own config folder. A small claude.cmd placed first on your PATH picks the one chosen in the panel."));
        var install = new Button { Content = L10n.Tr("Install the claude profile shim"), Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Left };
        install.Click += async (_, _) => await InstallShimAsync();
        content.Children.Add(install);
        NameAction(L10n.Tr("New Claude Code profile"), "", L10n.Tr("Create"), name => state.PerformAsync(L10n.Tr("Creating a profile"), "new", "claude-cli", name));

        Section("Codex");
        Note(L10n.Tr("Add an account: a console opens to sign in with codex login. The account in use stays saved and comes back if you cancel."));
        var add = new Button { Content = L10n.Tr("Add Codex account…"), Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Left };
        add.Click += (_, _) => AddCodexAccount();
        content.Children.Add(add);

        Section(L10n.Tr("Language"));
        var language = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
        var chosen = L10n.Parse(state.Settings.Language);
        foreach (var option in new[] { AppLanguage.System, AppLanguage.English, AppLanguage.Hebrew })
        {
            language.Items.Add(new ComboBoxItem { Content = L10n.Title(option), Tag = option });
            if (option == chosen) language.SelectedIndex = language.Items.Count - 1;
        }
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedItem is ComboBoxItem { Tag: AppLanguage option })
                Change(() => state.Settings.Language = L10n.Code(option));
        };
        Row(L10n.Tr("Language"), language);
        Note(L10n.Tr("Language changes take effect after restarting Agent Profiles."));

        Section(L10n.Tr("Startup"));
        Check(L10n.Tr("Launch at sign-in"), Startup.IsEnabled, on => Startup.Set(on));
        Note(L10n.Tr("Engine: {0}", L10n.Latin(state.Engine.Executable)));
    }

    async System.Threading.Tasks.Task InstallShimAsync()
    {
        try
        {
            var setup = await state.Engine.RunAsync<ShimSetup>("setup", "claude-cli");
            var folder = Path.GetDirectoryName(setup.Shim)!;
            if (UserPath.StartsWith(folder))
            {
                Rtl.Show(this, L10n.Tr("The claude profile shim is installed and first on your PATH."), "Claude Code");
                return;
            }
            var answer = Rtl.Show(this,
                L10n.Tr("Installed {0}.", L10n.Latin(setup.Shim)) + "\n\n"
                + L10n.Tr("Put its folder first on your PATH now? Terminals opened afterwards use it."),
                "Claude Code", MessageBoxButton.YesNo);
            if (answer == MessageBoxResult.Yes) UserPath.Prepend(folder);
        }
        catch (EngineException exception)
        {
            Failed?.Invoke(L10n.Tr("Claude Code setup failed"), exception.Message);
        }
    }

    void AddCodexAccount()
    {
        // In its own console, so codex can show its sign-in link and wait.
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            UseShellExecute = true,
            Arguments = $"/d /c title Agent Profiles - Codex sign-in & \"{state.Engine.Executable}\" login codex & pause",
        };
        try
        {
            using var process = Process.Start(start);
            process?.WaitForExitAsync().ContinueWith(_ => Dispatcher.Invoke(() => _ = state.RefreshAsync(force: true)));
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            Failed?.Invoke(L10n.Tr("Codex sign-in could not start"), exception.Message);
        }
    }

    void Change(Action change, bool refreshProviders = false)
    {
        change();
        state.Settings.Save();
        if (refreshProviders) _ = state.RefreshProvidersAsync().ContinueWith(_ => Dispatcher.Invoke(Build));
        else Build();
    }

    void NameAction(string label, string initial, string action, Func<string, System.Threading.Tasks.Task<string?>> perform)
    {
        var box = new TextBox { Text = initial, Width = 180, Margin = new Thickness(0, 0, 8, 0) };
        var button = new Button { Content = action, Padding = new Thickness(10, 2, 10, 2) };
        button.Click += async (_, _) =>
        {
            var name = box.Text.Trim();
            if (name.Length == 0) return;
            if (await perform(name) is { } failure) Failed?.Invoke(L10n.Tr("{0} failed", label), failure);
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(box);
        row.Children.Add(button);
        Row(label, row);
    }

    void Section(string title) => content.Children.Add(new TextBlock
    {
        Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text,
        Margin = new Thickness(0, content.Children.Count == 0 ? 0 : 18, 0, 8),
    });

    void Row(string label, UIElement control)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var text = new TextBlock { Text = label, Width = 170, Foreground = Theme.Text, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(text, Dock.Left);
        row.Children.Add(text);
        row.Children.Add(control);
        content.Children.Add(row);
    }

    void Check(string label, bool on, Action<bool> changed)
    {
        var box = new CheckBox { Content = label, IsChecked = on, Foreground = Theme.Text, Margin = new Thickness(0, 4, 0, 4) };
        box.Checked += (_, _) => changed(true);
        box.Unchecked += (_, _) => changed(false);
        content.Children.Add(box);
    }

    void Note(string text) => content.Children.Add(new TextBlock
    {
        Text = text, FontSize = 11, Foreground = Theme.Secondary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6),
    });
}
