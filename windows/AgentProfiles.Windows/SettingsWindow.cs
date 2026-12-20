using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AgentProfiles.Windows;

/// <summary>
/// Settings: what the tray icon shows, which More Providers are on, setting
/// Claude Desktop and Claude Code profiles up, adding Codex accounts, and
/// launching at sign-in. Drawn with the panel's parts: grouped cards of rows,
/// switches, provider tiles and pop-up menus, the way the Mac app's grouped
/// settings look.
/// </summary>
public sealed class SettingsWindow : Window
{
    const double ContentWidth = 500;

    readonly AppState state;
    readonly StackPanel content = new() { Margin = new Thickness(22, 18, 22, 22) };

    public event Action<string, string>? Failed;

    public SettingsWindow(AppState state)
    {
        this.state = state;
        Title = L10n.Tr("Agent Profiles Settings");
        Rtl.Apply(this);
        Width = ContentWidth + 60;
        Height = 760;
        MinWidth = 440;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Window;
        Content = PanelParts.Scroller(content);
        SourceInitialized += (_, _) => DarkTitleBar(this);
        state.Changed += () => { if (IsVisible) Build(); };
        Build();
        _ = state.LoadProviderInfosAsync();
    }

    void Build()
    {
        content.Children.Clear();
        content.Children.Add(Header());

        // Tray icon
        var tray = Group(L10n.Tr("Tray icon"));
        tray.Add(TrayPreview());
        tray.Add(ProviderTiles());
        tray.Add(SwitchRow(L10n.Tr("Follow the active app"),
            L10n.Tr("Bringing Claude, ChatGPT/Codex or Antigravity to the front switches the icon to it."),
            state.Settings.FollowActiveApp, on => Change(() => state.Settings.FollowActiveApp = on)));
        tray.Add(SwitchRow(L10n.Tr("Show used instead of left"),
            L10n.Tr("The panel, the icon's bars and its tooltip show how much is used."),
            state.Settings.ShowUsed, on => Change(() => state.Settings.ShowUsed = on)));
        tray.Add(SwitchRow(L10n.Tr("Show provider status incidents"),
            L10n.Tr("From each provider's public status page. Hide one with its ✕ until it is resolved."),
            state.Settings.ShowIncidents, on => Change(() =>
            {
                state.Settings.ShowIncidents = on;
                _ = state.RefreshIncidentsAsync();
            })));
        tray.Close();

        // More Providers
        var more = Group(L10n.Tr("More Providers"),
            L10n.Tr("Each reads the sign-in its own app or CLI keeps on this PC, and sends it only to its own service."));
        if (state.ProviderInfos.Count == 0)
            more.Add(TextRow(state.Errors.GetValueOrDefault("providers") ?? L10n.Tr("Looking for providers…")));
        foreach (var provider in state.ProviderInfos)
        {
            var on = state.Settings.EnabledProviders.Contains(provider.Id);
            var logo = PanelParts.LogoBadge(provider.Id, provider.Name, Theme.Hex(provider.BrandHex), 26, 15);
            more.Add(SwitchRow(provider.Name, provider.SignedIn ? null : L10n.Tr("Not signed in"), on, enabled => Change(() =>
            {
                state.Settings.EnabledProviders.Remove(provider.Id);
                if (enabled) state.Settings.EnabledProviders.Add(provider.Id);
            }, refreshProviders: true), leading: logo));
        }
        more.Close();

        // Claude Desktop
        var claudeBrand = Theme.Hex("#D97757");
        var claudeProfiles = state.Lists?.Claude ?? [];
        var desktop = Group("Claude Desktop");
        if (claudeProfiles.Count == 0)
        {
            desktop.Add(TextRow(L10n.Tr("Save the Claude account signed in now as your first profile. Claude closes and opens again.")));
            desktop.Add(NameRow(L10n.Tr("Name"), "main", L10n.Tr("Set up profiles"), name =>
                state.PerformAsync(L10n.Tr("Setting up Claude Desktop profiles"), "setup", "claude", name)));
        }
        else
        {
            foreach (var profile in claudeProfiles)
                desktop.Add(ProfileRow(profile.Name ?? "", profile.Active, claudeBrand));
            desktop.Add(NameRow(L10n.Tr("New profile"), "", L10n.Tr("Create"), name =>
                state.PerformAsync(L10n.Tr("Creating a profile"), "new", "claude", name)));
            desktop.Add(SwitchRow(L10n.Tr("Shared session history"),
                L10n.Tr("One list of Claude Code and Cowork sessions in Claude Desktop for every profile. Claude closes and opens again; the sessions are backed up first."),
                state.SharedHistory, async on =>
                {
                    var failure = await state.PerformAsync(on ? L10n.Tr("Turning shared history on") : L10n.Tr("Turning shared history off"),
                                                           "shared-history", on ? "on" : "off");
                    if (failure is not null) Failed?.Invoke(L10n.Tr("{0} failed", L10n.Tr("Shared session history")), failure);
                }, enabled: state.Busy is null));
        }
        desktop.Close();

        // Claude Code
        var code = Group("Claude Code",
            L10n.Tr("Each Claude Code profile is its own config folder. A small claude.cmd placed first on your PATH picks the one chosen in the panel."));
        if (state.Lists?.ClaudeCode is { Count: > 0 } cliProfiles)
        {
            static string Title(NamedProfile profile) => profile.Name is { } name ? L10n.Latin(name) : L10n.Tr("Default");
            var items = cliProfiles.Select(profile => (Title(profile), profile.Active, (Action)(async () =>
            {
                if (await state.PerformAsync(L10n.Tr("Switching Claude Code"), "switch", "claude-cli", profile.Name ?? "default") is { } failure)
                    Failed?.Invoke(L10n.Tr("{0} failed", "Claude Code"), failure);
            }))).ToArray();
            var active = cliProfiles.FirstOrDefault(profile => profile.Active);
            code.Add(ControlRow(L10n.Tr("Claude Code uses"), null,
                PanelParts.MenuButton(active is null ? "—" : Title(active), items, state.Busy is null)));
        }
        code.Add(ControlRow(L10n.Tr("Profile shim"), null,
            PanelParts.PillButton(L10n.Tr("Install the claude profile shim"), async () => await InstallShimAsync())));
        code.Add(NameRow(L10n.Tr("New Claude Code profile"), "", L10n.Tr("Create"), name =>
            state.PerformAsync(L10n.Tr("Creating a profile"), "new", "claude-cli", name)));
        code.Close();

        // Codex
        var codex = Group("Codex");
        codex.Add(ControlRow(L10n.Tr("Codex accounts"),
            L10n.Tr("Add an account: a console opens to sign in with codex login. The account in use stays saved and comes back if you cancel."),
            PanelParts.PillButton(L10n.Tr("Add Codex account…"), () => CodexSignIn.Start(state, Failed), state.Busy is null, primary: true),
            leading: PanelParts.LogoBadge("codex", "Codex", Theme.Hex("#4C6EF5"), 26, 15)));
        codex.Close();

        // Language
        var language = Group(L10n.Tr("Language"));
        var chosen = L10n.Parse(state.Settings.Language);
        var languages = new[] { AppLanguage.System, AppLanguage.English, AppLanguage.Hebrew }
            .Select(option => (L10n.Title(option), option == chosen, (Action)(() => Change(() => state.Settings.Language = L10n.Code(option)))))
            .ToArray();
        language.Add(ControlRow(L10n.Tr("Language"), L10n.Tr("Language changes take effect after restarting Agent Profiles."),
            PanelParts.MenuButton(L10n.Title(chosen), languages)));
        language.Close();

        // Startup
        var startup = Group(L10n.Tr("Startup"));
        startup.Add(SwitchRow(L10n.Tr("Launch at sign-in"), null, Startup.IsEnabled, on => Startup.Set(on)));
        startup.Close();

        var engine = PanelParts.Secondary(L10n.Tr("Engine: {0}", L10n.Latin(state.Engine.Executable)), 10.5);
        engine.Foreground = Theme.Tertiary;
        engine.Margin = new Thickness(4, 2, 4, 0);
        content.Children.Add(engine);
    }

    // MARK: Header and preview

    UIElement Header()
    {
        var row = new DockPanel { Margin = new Thickness(2, 0, 0, 16) };
        var mark = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(9), Background = Theme.Faint(Theme.Accent, 40),
            Child = PanelParts.Glyph(Glyphs.Sliders, 17, Theme.Accent), Margin = new Thickness(0, 0, 10, 0),
        };
        DockPanel.SetDock(mark, Dock.Left);
        row.Children.Add(mark);
        row.Children.Add(PanelParts.Label(L10n.Tr("Agent Profiles Settings"), 18, FontWeights.SemiBold));
        return row;
    }

    /// <summary>The tray icon drawn large with what each bar means, as the Mac's preview does, following "used instead of left".</summary>
    UIElement TrayPreview()
    {
        const double session = 72, weekly = 41;
        var used = state.Settings.ShowUsed;
        var row = new DockPanel();

        var icon = new StackPanel { Width = 58, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        icon.Children.Add(PanelParts.Bar(session, Theme.Text, 12, used));
        var lower = PanelParts.Bar(weekly, Theme.Text, 12, used);
        lower.Margin = new Thickness(0, 7, 0, 0);
        icon.Children.Add(lower);
        var tile = new Border
        {
            Child = icon, Background = Theme.Track, CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 12, 12, 12),
            Margin = new Thickness(0, 0, 14, 0), FlowDirection = FlowDirection.LeftToRight,
        };
        icon.Margin = new Thickness(0);
        DockPanel.SetDock(tile, Dock.Left);
        row.Children.Add(tile);

        var legend = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        legend.Children.Add(LegendLine(L10n.Tr("Top bar"), L10n.Tr("Session") + " · " + Format.Share(session, used)));
        var second = LegendLine(L10n.Tr("Bottom bar"), L10n.Tr("Weekly") + " · " + Format.Share(weekly, used));
        second.Margin = new Thickness(0, 6, 0, 0);
        legend.Children.Add(second);
        row.Children.Add(legend);
        return Padded(row);
    }

    static FrameworkElement LegendLine(string title, string meaning)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new Border { Width = 14, Height = 2, CornerRadius = new CornerRadius(1), Background = Theme.Tertiary, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 7, 0) });
        line.Children.Add(PanelParts.Label(title, 12.5, FontWeights.Medium));
        var text = PanelParts.Secondary(meaning, 12, wrap: false);
        text.Margin = new Thickness(7, 0, 0, 0);
        line.Children.Add(text);
        return line;
    }

    /// <summary>"Show usage for": a tile per provider with its logo, a check on the one picked.</summary>
    UIElement ProviderTiles()
    {
        var panel = new StackPanel();
        var title = PanelParts.Label(L10n.Tr("Show usage for"), 12.5, FontWeights.Medium);
        title.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(title);
        var tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        var ids = new[] { "claude", "codex" }.Concat(state.Settings.EnabledProviders).Distinct().ToList();
        var picked = ids.Contains(state.Settings.ShowUsageFor) ? state.Settings.ShowUsageFor : "claude";
        foreach (var id in ids)
        {
            var name = state.Title(id);
            var hex = id switch
            {
                "claude" => "#D97757",
                "codex" => "#4C6EF5",
                _ => state.ProviderInfos.FirstOrDefault(info => info.Id == id)?.BrandHex ?? "#808080",
            };
            var on = id == picked;
            var line = new DockPanel();
            var badge = PanelParts.LogoBadge(id, name, Theme.Hex(hex), 22, 13);
            badge.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(badge, Dock.Left);
            line.Children.Add(badge);
            var check = PanelParts.Glyph(Glyphs.Check, 11, Theme.Accent);
            check.Opacity = on ? 1 : 0;
            check.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(check, Dock.Right);
            line.Children.Add(check);
            line.Children.Add(PanelParts.Label(name, 12, on ? FontWeights.SemiBold : FontWeights.Normal));
            var tile = PanelParts.Clickable(line, () => Change(() => state.Settings.ShowUsageFor = id), radius: 8, padding: new Thickness(8, 6, 8, 6));
            var rest = on ? Theme.Faint(Theme.Accent, 30) : Theme.Hover;
            tile.Background = rest;
            tile.MouseLeave += (_, _) => tile.Background = rest;
            tile.BorderBrush = on ? Theme.Accent : Theme.CardBorder;
            tile.BorderThickness = new Thickness(on ? 1.5 : 1);
            tile.Margin = new Thickness(0, 0, 6, 6);
            tiles.Children.Add(tile);
        }
        panel.Children.Add(tiles);
        return Padded(panel, bottom: 6);
    }

    // MARK: Rows

    /// <summary>A titled group: a small heading over one card of rows with hairlines between them, and an optional footnote.</summary>
    GroupBuilder Group(string title, string? footnote = null)
    {
        var heading = PanelParts.Label(title, 12, FontWeights.SemiBold, Theme.Secondary);
        heading.Margin = new Thickness(4, content.Children.Count <= 1 ? 0 : 18, 0, 7);
        content.Children.Add(heading);
        var rows = new StackPanel();
        content.Children.Add(PanelParts.Card(rows, padding: 0));
        return new GroupBuilder(rows, () =>
        {
            if (footnote is null) return;
            var note = PanelParts.Secondary(footnote, 11);
            note.Margin = new Thickness(4, 6, 4, 0);
            content.Children.Add(note);
        });
    }

    sealed class GroupBuilder(StackPanel rows, Action close)
    {
        public void Add(UIElement row)
        {
            if (rows.Children.Count > 0) rows.Children.Add(PanelParts.Divider(new Thickness(14, 0, 0, 0)));
            rows.Children.Add(row);
        }

        public void Close() => close();
    }

    static Border Padded(UIElement child, double bottom = 11) => new() { Child = child, Padding = new Thickness(14, 11, 14, bottom) };

    /// <summary>A title and, under it, a line of explanation: the start side of every row.</summary>
    static StackPanel Texts(string title, string? subtitle)
    {
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var label = PanelParts.Label(title, 12.5, FontWeights.Medium);
        label.TextWrapping = TextWrapping.Wrap;
        texts.Children.Add(label);
        if (subtitle is not null)
        {
            var note = PanelParts.Secondary(subtitle, 11);
            note.Margin = new Thickness(0, 2, 0, 0);
            texts.Children.Add(note);
        }
        return texts;
    }

    static UIElement ControlRow(string title, string? subtitle, FrameworkElement control, FrameworkElement? leading = null)
    {
        var row = new DockPanel();
        if (leading is not null)
        {
            leading.Margin = new Thickness(0, 0, 10, 0);
            leading.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(leading, Dock.Left);
            row.Children.Add(leading);
        }
        control.Margin = new Thickness(14, 0, 0, 0);
        control.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(control, Dock.Right);
        row.Children.Add(control);
        row.Children.Add(Texts(title, subtitle));
        return Padded(row);
    }

    static UIElement SwitchRow(string title, string? subtitle, bool on, Action<bool> changed, bool enabled = true, FrameworkElement? leading = null) =>
        ControlRow(title, subtitle, PanelParts.Switch(on, changed, enabled), leading);

    static UIElement TextRow(string text)
    {
        var note = PanelParts.Secondary(text, 11.5);
        return Padded(note);
    }

    /// <summary>A Claude Desktop profile: initials on its color, the name, and "In use" on the one signed in.</summary>
    static UIElement ProfileRow(string name, bool active, Brush tint)
    {
        var row = new DockPanel();
        var avatar = new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Theme.Faint(tint, 40),
            Child = PanelParts.Label(AccountEntry.Initials(name), 10, FontWeights.Bold, tint), Margin = new Thickness(0, 0, 10, 0),
        };
        ((TextBlock)avatar.Child).HorizontalAlignment = HorizontalAlignment.Center;
        DockPanel.SetDock(avatar, Dock.Left);
        row.Children.Add(avatar);
        if (active)
        {
            var chip = new Border
            {
                Child = PanelParts.Label(L10n.Tr("In use"), 10.5, FontWeights.SemiBold, Theme.Green),
                Background = Theme.Faint(Theme.Green, 30), CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 1, 7, 2),
                VerticalAlignment = VerticalAlignment.Center,
            };
            DockPanel.SetDock(chip, Dock.Right);
            row.Children.Add(chip);
        }
        row.Children.Add(PanelParts.Label(L10n.Latin(name), 12.5, active ? FontWeights.SemiBold : FontWeights.Medium));
        return new Border { Child = row, Padding = new Thickness(14, 8, 14, 8) };
    }

    /// <summary>A name to type and a button that acts on it.</summary>
    UIElement NameRow(string title, string initial, string action, Func<string, System.Threading.Tasks.Task<string?>> perform)
    {
        var (field, box) = PanelParts.TextField(initial, L10n.Tr("Name"), 140);
        async void Run()
        {
            var name = box.Text.Trim();
            if (name.Length == 0) { box.Focus(); return; }
            if (await perform(name) is { } failure) Failed?.Invoke(L10n.Tr("{0} failed", title), failure);
        }
        box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Run(); };
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        controls.Children.Add(field);
        var button = PanelParts.PillButton(action, Run, state.Busy is null, primary: true);
        button.Margin = new Thickness(8, 0, 0, 0);
        controls.Children.Add(button);
        return ControlRow(title, null, controls);
    }

    // MARK: Actions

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

    /// <summary>Saves, tells the tray icon and the panel, and redraws (through <see cref="AppState.Changed"/>).</summary>
    void Change(Action change, bool refreshProviders = false)
    {
        change();
        state.SettingsChanged();
        if (!IsVisible) Build();
        if (refreshProviders) _ = state.RefreshProvidersAsync().ContinueWith(_ => Dispatcher.Invoke(Build));
    }

    // MARK: Window chrome and snapshots

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    /// <summary>A dark title bar in dark mode, so the window doesn't wear a white strip over a dark page.</summary>
    static void DarkTitleBar(Window window)
    {
        if (Theme.IsLight) return;
        var handle = new WindowInteropHelper(window).Handle;
        var on = 1;
        // DWMWA_USE_IMMERSIVE_DARK_MODE: 20 on current Windows, 19 on early Windows 10 builds.
        if (DwmSetWindowAttribute(handle, 20, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref on, sizeof(int));
    }

    /// <summary>For screenshots and checks: the whole page as a PNG, without showing the window.</summary>
    public void SaveSnapshot(string path)
    {
        Build();
        var scroller = (ScrollViewer)Content;
        scroller.Content = null;
        var image = PanelWindow.Render(content, ContentWidth + 44, padding: 0);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
