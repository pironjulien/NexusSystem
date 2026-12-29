using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Nexus.Core;

namespace Nexus.App.Pages;

/// <summary>
/// A product's page, the same for every product: a banner in the product's color (icon, name, one sentence, the one
/// button and its state), then the whole window used: on the left the product's own page of julienpiron.fr (its video
/// and explanations, read live) or what it may do on this PC, on the right "On this PC" (ready, or what is left to do),
/// then, a tab at a time, what the AI apps did with it (its journal, 24 hours) and the guides.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "A XAML page is never disposed; the token source is cancelled on Unloaded.")]
public sealed partial class ProductPage : UserControl
{
    readonly UserFolders folders = UserFolders.FromEnvironment();
    readonly CancellationTokenSource lifetime = new();
    readonly InfoBar notice = new() { IsClosable = true, IsOpen = false };
    // "On this PC" opens with one answer, as a store would say it: everything is ready, or what is left to do.
    readonly FontIcon summaryIcon = new() { FontSize = 26, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock summaryTitle = new() { Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"], TextWrapping = TextWrapping.WrapWholeWords };
    bool refreshingStatus;
    DispatcherTimer? timer;
    FrameworkElement? here;

    readonly List<SelectorBar> bars = [];

    /// <summary>--capture: the page a second time, its cards on their second tab ("On this PC" is always in view).</summary>
    public bool ShowHere()
    {
        foreach (var tabs in bars.Where(b => b.Items.Count > 1)) tabs.SelectedItem = tabs.Items[1];
        return here is not null;
    }

    public ProductPage(Product product)
    {
        Unloaded += (_, _) => { timer?.Stop(); lifetime.Cancel(); };
        var ais = AiApps.Find(folders);

        // The banner, in the product's color: icon, name, publisher and group, one sentence; the one button and its state.
        var stateHost = new ContentControl { HorizontalAlignment = HorizontalAlignment.Right };
        var actionHost = new ContentControl { HorizontalAlignment = HorizontalAlignment.Right };
        var check = new HyperlinkButton { Content = Text.Get("CheckUpdate"), HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(0) };
        var drawn = "";
        void DrawState()
        {
            var now = Catalog.Read(product, ais, folders);
            check.Visibility = now.Installed ? Visibility.Visible : Visibility.Collapsed;
            if (Catalog.Signature(now) == drawn) return;
            drawn = Catalog.Signature(now);
            stateHost.Content = Catalog.State(now);
            actionHost.Content = Catalog.Action(now, ais, (text, severity) => { notice.Severity = severity; notice.Message = text; notice.IsOpen = text.Length > 0; DrawState(); }, large: true);
        }
        DrawState();
        var hero = new Grid { ColumnSpacing = 24 };
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var logo = Ui.Logo(product, 80);
        logo.VerticalAlignment = VerticalAlignment.Center;
        hero.Children.Add(logo);
        var about = Ui.Body(Catalog.About(product));
        about.FontSize = 15;
        var words = Ui.Column(4,
            new TextBlock { Text = product.Name, Style = (Style)Application.Current.Resources["TitleLargeTextBlockStyle"] },
            Ui.Body($"julienpiron.fr · {Catalog.Group(product.Group)}", secondary: true),
            about);
        words.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(words, 1);
        hero.Children.Add(words);
        // Every installed product's page can look for its update itself, as the Updates page does for all of them.
        check.Click += async (_, _) =>
        {
            check.IsEnabled = false;
            notice.Severity = InfoBarSeverity.Informational;
            notice.Message = Text.Get("Updates.Checking");
            notice.IsOpen = true;
            try
            {
                var (outcome, text, severity) = await Catalog.CheckUpdatesAsync(new[] { product }, ais, folders, progress =>
                {
                    notice.Message = progress;
                    DrawState();
                }, lifetime.Token);
                if (lifetime.IsCancellationRequested) return;
                DrawState();
                notice.Severity = severity;
                notice.Message = outcome == CheckOutcome.Waiting ? Text.Format("UpdateOne", product.Name) : text;
                notice.IsOpen = true;
            }
            catch (OperationCanceledException) { }
            finally { check.IsEnabled = true; }
        };
        var side = Ui.Column(10, actionHost, stateHost, check);
        side.VerticalAlignment = VerticalAlignment.Center;
        side.MinWidth = 220;
        Grid.SetColumn(side, 2);
        hero.Children.Add(side);
        var banner = new Border
        {
            Child = hero,
            Padding = new Thickness(24, 18, 24, 18),
            CornerRadius = new CornerRadius(12),
            Background = Ui.Tint(product.Accent),
            BorderBrush = Ui.Theme("CardStrokeColorDefaultBrush"),
            BorderThickness = new Thickness(1),
        };

        // Left: the product's page of the site (video, explanations); without one, its sentence and "coming soon".
        FrameworkElement left = product.PageFor(Text.French) is { } address ? Site(address)
            : Section(Text.Get("Section.About"), Ui.Column(12, Ui.Body(Catalog.About(product)), Ui.Body(Text.Get("Here.Soon"), secondary: true)));
        left.VerticalAlignment = left is Border ? VerticalAlignment.Top : VerticalAlignment.Stretch;
        // Beside the presentation, in the page's largest place: what the product may do on this PC, all of it in view.
        if (product.Rights is { } rights) left = WithRights(left, rights);

        // Right: "On this PC", then the guides, then the journal.
        // A grid, not a horizontal panel: the sentence wraps in the card's width instead of being cut.
        var summary = new Grid { ColumnSpacing = 12 };
        summary.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        summary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summary.Children.Add(summaryIcon);
        Grid.SetColumn(summaryTitle, 1);
        summary.Children.Add(summaryTitle);
        summaryTitle.VerticalAlignment = VerticalAlignment.Center;
        summaryTitle.Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"];
        summaryIcon.FontSize = 20;
        var status = Ui.Column(10);
        var thisPc = Ui.Column(14, summary, status);
        var help = Ui.Column(12);
        foreach (var (step, isHelp) in Steps.For(product, folders, ais)) (isHelp ? help : thisPc).Children.Add(step);
        // The whole column fits in the window: "On this PC" at its size, then one card for the rest, a tab at a time (what
        // the AI apps did with the product, the guides): three cards one under the other were each cut.
        var panel = new Grid { RowSpacing = 16 };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.Children.Add(here = Section(Text.Get("Tab.ThisPc"), thisPc, scrolls: true));
        var activity = Activity(product);
        // The tabs keep their place, less of it with nothing but "no activity" to say; "On this PC" scrolls inside the rest.
        var kept = help.Children.Count > 0 || activity is Panel ? 240 : activity is null ? 0 : 140;
        panel.SizeChanged += (_, _) => here.MaxHeight = Math.Max(160, panel.ActualHeight - kept);
        here.MaxHeight = 360;
        var tabs = new List<(string Title, UIElement Content)>();
        if (activity is not null) tabs.Add((Text.Get("Tab.Activity"), activity));
        if (help.Children.Count > 0) tabs.Add((Text.Get("Tab.Guides"), help));
        if (tabs.Count > 0)
        {
            var card = Tabs(tabs);
            Grid.SetRow(card, 1);
            panel.Children.Add(card);
        }

        var body = new Grid { ColumnSpacing = 20 };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(440) });
        body.Children.Add(left);
        Grid.SetColumn(panel, 1);
        body.Children.Add(panel);

        var layout = new Grid { Padding = new Thickness(24, 16, 24, 24), RowSpacing = 16 };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(banner);
        Grid.SetRow(notice, 1);
        layout.Children.Add(notice);
        Grid.SetRow(body, 2);
        layout.Children.Add(body);
        Content = layout;

        _ = RefreshStatusAsync(product, status);
        timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += async (_, _) =>
        {
            DrawState();
            await RefreshStatusAsync(product, status);
        };
        timer.Start();
    }

    /// <summary>A titled card of the page, like the sections of a store page.</summary>
    static Border Section(string title, UIElement content, bool scrolls = false)
    {
        if (!scrolls)
        {
            var plain = Ui.Card(Ui.Column(12, Ui.Subtitle(title), content), padding: 20);
            plain.VerticalAlignment = VerticalAlignment.Stretch;
            return plain;
        }
        // The title stays; the content scrolls inside the card when the card is given less height than it needs.
        var inner = new Grid { RowSpacing = 12 };
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        inner.Children.Add(Ui.Subtitle(title));
        var scroll = new ScrollViewer { Content = new Border { Child = content, Padding = new Thickness(0, 0, 12, 0) }, Margin = new Thickness(0, 0, -12, 0) };
        Grid.SetRow(scroll, 1);
        inner.Children.Add(scroll);
        var card = Ui.Card(inner, padding: 20);
        card.VerticalAlignment = VerticalAlignment.Stretch;
        return card;
    }

    /// <summary>One card with a tab per content, the first one shown; the content scrolls inside the card.</summary>
    Border Tabs(List<(string Title, UIElement Content)> tabs)
    {
        var bar = new SelectorBar { Margin = new Thickness(-12, -8, 0, 0) };
        bars.Add(bar);
        var scroll = Reachable(new ScrollViewer { Margin = new Thickness(0, 0, -12, 0) }, string.Join(", ", tabs.Select(tab => tab.Title)));
        var holder = new Border { Padding = new Thickness(0, 0, 12, 0) };
        scroll.Content = holder;
        foreach (var (title, _) in tabs) bar.Items.Add(new SelectorBarItem { Text = title });
        bar.SelectionChanged += (_, _) =>
        {
            var index = bar.Items.IndexOf(bar.SelectedItem);
            if (index < 0) return;
            holder.Child = tabs[index].Content;
            scroll.ChangeView(null, 0, null, disableAnimation: true);
        };
        bar.SelectedItem = bar.Items[0];
        var inner = new Grid { RowSpacing = 12 };
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        inner.Children.Add(bar);
        Grid.SetRow(scroll, 1);
        inner.Children.Add(scroll);
        var card = Ui.Card(inner, padding: 20);
        card.VerticalAlignment = VerticalAlignment.Stretch;
        return card;
    }

    /// <summary>A scrolling text the keyboard reaches (Tab) and scrolls (arrows, Page Down), named for screen readers.</summary>
    static ScrollViewer Reachable(ScrollViewer scroll, string name)
    {
        scroll.IsTabStop = true;
        scroll.UseSystemFocusVisuals = true;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(scroll, name);
        return scroll;
    }

    /// <summary>The presentation and the rights, one at a time; the presentation (a web page) is hidden, never rebuilt.</summary>
    Grid WithRights(FrameworkElement presentation, ProductRights rights)
    {
        var bar = new SelectorBar { Margin = new Thickness(-12, -8, 0, 0) };
        bar.Items.Add(new SelectorBarItem { Text = Text.Get("Tab.About") });
        bar.Items.Add(new SelectorBarItem { Text = Text.Get("Tab.Rights") });
        bars.Add(bar);
        // Only text inside: the list itself takes the keyboard focus, or its last lines could be reached by mouse alone.
        var scroll = Reachable(new ScrollViewer { Content = new Border { Child = Rights(rights), Padding = new Thickness(0, 0, 12, 0) }, Margin = new Thickness(0, 0, -12, 0) }, Text.Get("Tab.Rights"));
        var list = Ui.Card(scroll, padding: 20);
        list.VerticalAlignment = VerticalAlignment.Top;
        bar.SelectionChanged += (_, _) =>
        {
            if (bar.SelectedItem is null) return;  // Ctrl+click on the current tab clears the selection: the content stays
            var first = bar.SelectedItem == bar.Items[0];
            presentation.Visibility = first ? Visibility.Visible : Visibility.Collapsed;
            list.Visibility = first ? Visibility.Collapsed : Visibility.Visible;
        };
        bar.SelectedItem = bar.Items[0];
        var grid = new Grid { RowSpacing = 8 };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(bar);
        foreach (var content in new[] { presentation, list })
        {
            Grid.SetRow(content, 1);
            grid.Children.Add(content);
        }
        return grid;
    }

    /// <summary>What the product can do on this PC, what it asks for first, what it never does.</summary>
    static StackPanel Rights(ProductRights rights)
    {
        var column = Ui.Column(16);
        void Group(string title, string glyph, string brush, IReadOnlyList<ProductRight> lines)
        {
            if (lines.Count == 0) return;
            var group = Ui.Column(8, Ui.Strong(Text.Get(title)));
            foreach (var line in lines) group.Children.Add(Ui.Line(glyph, brush, Text.French ? line.Fr : line.En));
            column.Children.Add(group);
        }
        Group("Rights.Can", "\uE73E", "TextFillColorSecondaryBrush", rights.Can);
        Group("Rights.Asks", "\uE897", "SystemFillColorCautionBrush", rights.Asks);
        Group("Rights.Never", "\uE733", "SystemFillColorSuccessBrush", rights.Never);
        return column;
    }

    /// <summary>What the AI apps did with the product in the last 24 hours (its journal), newest first; none without one.</summary>
    FrameworkElement? Activity(Product product)
    {
        if (product.JournalFolder is null) return null;
        var entries = Journal.Read(product, folders, DateTimeOffset.UtcNow.AddHours(-24));
        if (entries.Count == 0) return Ui.Body(Text.Get("NoActivity"), secondary: true);
        var (count, verified, failed, _) = Journal.Summarize(entries);
        var column = Ui.Column(10, Ui.Body(Text.Format("ActivitySummary", count, verified)));
        if (failed > 0) column.Children.Add(Ui.Body(Text.Format("ActivityFailed", failed), secondary: true));
        var list = Ui.Column(6);
        foreach (var entry in entries.Take(25))
        {
            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Children.Add(new TextBlock { Text = entry.At.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.CurrentCulture), Foreground = Ui.Theme("TextFillColorSecondaryBrush"), FontSize = 12.5 });
            var app = AiApps.All.FirstOrDefault(a => AiApps.Key(a).StartsWith(entry.Agent, StringComparison.OrdinalIgnoreCase));
            UIElement who = app is { } known ? Ui.AiLogo(known, 16) : new TextBlock { Text = entry.Agent, FontSize = 12.5 };
            Grid.SetColumn((FrameworkElement)who, 1);
            row.Children.Add(who);
            // Failed (✗) in red; done but not read back (~) in grey; done in the text color.
            var what = new TextBlock
            {
                Text = $"{entry.Action} · {entry.App}{(entry.Error is null ? "" : " · " + entry.Error)}",
                FontSize = 12.5,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = Ui.Theme(entry.Outcome switch { "✗" => "SystemFillColorCriticalBrush", "~" => "TextFillColorSecondaryBrush", _ => "TextFillColorPrimaryBrush" }),
            };
            ToolTipService.SetToolTip(what, what.Text);
            Grid.SetColumn(what, 2);
            row.Children.Add(what);
            list.Children.Add(row);
        }
        column.Children.Add(list);
        return column;
    }

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>
    /// The product's page of julienpiron.fr inside the app, without the site's own header, footer and install section. Any other
    /// address (another page, GitHub, a store) opens in the default browser.
    /// </summary>
    Grid Site(string page)
    {
        var web = new WebView2 { DefaultBackgroundColor = Ui.Transparent };
        var failed = Ui.Card(Ui.Column(8, Ui.Body(Text.Get("PageOffline"), secondary: true),
            new HyperlinkButton { Content = page, NavigateUri = new Uri(page), Padding = new Thickness(0) }), padding: 16);
        failed.VerticalAlignment = VerticalAlignment.Top;
        failed.Visibility = Visibility.Collapsed;
        var holder = new Grid { CornerRadius = new CornerRadius(8), Children = { web, failed } };
        web.Loaded += async (_, _) =>
        {
            if (web.CoreWebView2 is not null) return;
            try
            {
                // The site picks its language from the browser's: the app's own, so the English app stays in English.
                var environment = await CoreWebView2Environment.CreateWithOptionsAsync("",
                    Path.Combine(folders.LocalAppData, "NexusSystem", "WebView2"),
                    new CoreWebView2EnvironmentOptions { Language = Text.French ? "fr-FR" : "en-US" });
                await web.EnsureCoreWebView2Async(environment);
                var core = web.CoreWebView2!;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                // Registered before the first page: the site's own install section never shows.
                // Hidden element by element: the site's content security policy refuses an added style sheet.
                await core.AddScriptToExecuteOnDocumentCreatedAsync(
                    "document.addEventListener('DOMContentLoaded',()=>document.querySelectorAll('" + HiddenOnSite + "')" +
                    ".forEach(e=>e.style.setProperty('display','none','important')));");
                core.NavigationStarting += (_, e) =>
                {
                    if (SamePage(e.Uri, page)) return;
                    e.Cancel = true;
                    Open(e.Uri);
                };
                core.NewWindowRequested += (_, e) =>
                {
                    e.Handled = true;
                    Open(e.Uri);
                };
                core.NavigationCompleted += (_, e) =>
                {
                    // A link opened in the browser instead (NavigationStarting): the page is still there.
                    if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
                    failed.Visibility = e.IsSuccess ? Visibility.Collapsed : Visibility.Visible;
                    web.Visibility = e.IsSuccess ? Visibility.Visible : Visibility.Collapsed;
                };
                core.Navigate(page);
            }
            catch (Exception error)
            {
                AppLog.Error("site page", error);
                failed.Visibility = Visibility.Visible;
                web.Visibility = Visibility.Collapsed;
            }
        };
        return holder;
    }

    // In the app, the site's own install section and the links to it would be a second way in, beside the app's own
    // button; the site's header, footer and family section are the app's menu already.
    const string HiddenOnSite = ".site-header,.site-footer,#installation,#ecosysteme,section[aria-labelledby=installation-title]," +
        "a[href$=\"#installation\"],a[href$=\"#ecosysteme\"]";

    // The page itself, in either language (the site may switch to the reader's language).
    static bool SamePage(string address, string page) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
        Twin(uri.GetLeftPart(UriPartial.Path)).Equals(Twin(page), StringComparison.OrdinalIgnoreCase);

    static string Twin(string address) => address.Replace("julienpiron.fr/en/", "julienpiron.fr/", StringComparison.OrdinalIgnoreCase);

    static void Open(string address)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http" or "mailto" or "ms-windows-store")
            _ = Windows.System.Launcher.LaunchUriAsync(uri);
    }

    async Task RefreshStatusAsync(Product product, StackPanel status)
    {
        if (refreshingStatus || lifetime.IsCancellationRequested) return;
        refreshingStatus = true;
        try
        {
            // WMI and the products' own checks may take time: never block the UI, overlap refreshes or update an unloaded page.
            var (running, windows, phone) = await Task.Run(() =>
            {
                // The pictures show the made-up profile alone: never this PC's own processes nor its phone.
                var processes = App.TakesPictures ? [] : Servers.Find().Where(s => s.Product == product).ToList();
                var installation = product == Products.Windows ? WindowsRuntime.ReadInstallation(folders) : null;
                var device = product != Products.Android ? null : App.TakesPictures ? new Phone(PhoneState.Connected, "Pixel 10") : SetupChecks.ReadPhone(folders);
                return (processes, installation, device);
            }, lifetime.Token);
            var bridge = product == Products.Browser
                ? App.TakesPictures ? BridgeState.Connected : await BrowserBridge.StateAsync(folders, Http, cancel: lifetime.Token) : (BridgeState?)null;
            if (lifetime.IsCancellationRequested) return;
            var ais = AiApps.Find(folders);
            var installed = ProductUpdates.IsInstalled(product, ais, folders);
            var todo = false;
            status.Children.Clear();
            if (product.Availability == Availability.NotPublic)
                status.Children.Add(Ui.Body(Text.Get("Here.Soon"), secondary: true));
            else if (product.StoreUrl is not null)
            {
                if (installed) status.Children.Add(Ui.Mark(true, Text.Get("Here.FromStore")));
            }
            else if (product.Device is not null)
            {
                if (!Products.LogiService(folders))
                {
                    status.Children.Add(Ui.Body(Text.Get("NeedsLogi"), secondary: true));
                    todo = true;
                }
                else
                {
                    var plugin = Declarations.DeviceInstalled(product, folders);
                    status.Children.Add(Ui.Mark(plugin, $"{product.Device} · {Text.Get(plugin ? "PluginInstalled" : "PluginMissing")}"));
                    if (plugin)
                    {
                        // Rebuilt at every refresh: gone a few seconds after the user approved it.
                        if (new MaintenanceServices(folders).InstalledKeypadLoad() is (PluginLoad.Refused or PluginLoad.Unconfirmed) and var load)
                        {
                            var refused = load == PluginLoad.Refused;
                            status.Children.Add(Ui.Mark(false, Text.Get(refused ? "State.ToApprove" : "State.NotLoaded")));
                            status.Children.Add(Ui.Body(Text.Get(refused ? "Keypad.ApproveSteps" : "Keypad.NotLoadedSteps")));
                            todo = true;
                        }
                        var keys = Declarations.KeypadKeysPlaced(folders);
                        status.Children.Add(Ui.Mark(keys, Text.Get(keys ? "Keypad.KeysPlaced" : "Keypad.KeysMissing")));
                        todo |= !keys;
                    }
                }
            }
            else if (Products.Why(product, ais, folders) is { } unfit)
            {
                status.Children.Add(Ui.Body(unfit == Unfit.NeedsApp ? Text.Get("NeedsClaudeCode") : unfit == Unfit.NeedsTwo ? Text.Get("NeedsTwo")
                    : Text.Format("OnlyFor", string.Join(", ", product.Targets.Select(AiApps.Name))), secondary: true));
                todo = true;
            }
            else
            {
                foreach (var app in ais.Where(product.Targets.Contains))
                {
                    var declared = Declarations.State(product, app, folders);
                    // A declared Windows connection without the shared engine installed cannot work: it needs repair.
                    if (product == Products.Windows && windows is null && declared == DeclarationState.Declared) declared = DeclarationState.Invalid;
                    todo |= declared is DeclarationState.Missing or DeclarationState.Invalid;
                    // "In use" only for a server this AI started: a shared daemon runs whether or not the AI is open.
                    var live = running.Any(s => s.StartedBy == app);
                    // One line per AI: ready or not, then only what the user can act on (in use, restart, repair).
                    var presence = product == Products.Windows
                        ? Text.Format("Windows.Connection." + WindowsRuntime.Connection(app, running, windows), AiApps.Name(app))
                        : Text.Get(live ? "Running" : "NotRunning");
                    var label = $"{AiApps.Name(app)} · {Text.Get("Declaration." + declared)}";
                    var row = new StackPanel
                    {
                        Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
                        // Turned off on purpose: neither a success nor a fault, so no mark.
                        Children = { Ui.AiLogo(app, 18), declared == DeclarationState.Disabled ? Ui.Body(label, secondary: true)
                            : Ui.Mark(declared == DeclarationState.Declared, label) },
                    };
                    if (declared == DeclarationState.Declared && presence.Length > 0) row.Children.Add(Ui.Body(presence, secondary: true));
                    status.Children.Add(row);
                }
            }
            // Chrome: connected, or closed (it reconnects by itself: nothing to do); open without the extension: the steps below.
            if (bridge is { } connection && connection != BridgeState.NotInstalled)
            {
                status.Children.Add(connection == BridgeState.BrowserClosed
                    ? Ui.Body(Text.Get("Pair.BrowserClosed"), secondary: true)
                    : Ui.Mark(connection == BridgeState.Connected, Text.Get("Pair." + connection)));
                todo |= connection is BridgeState.Waiting or BridgeState.Offline;
            }
            if (phone is { } device && installed)
            {
                status.Children.Add(device.State switch
                {
                    PhoneState.Connected => Ui.Mark(true, Text.Format("Phone.Connected", device.Model ?? "Android")),
                    PhoneState.Unauthorized => Ui.Mark(false, Text.Get("Phone.Unauthorized")),
                    _ => Ui.Mark(false, Text.Get("Phone.None")),
                });
                todo |= device.State != PhoneState.Connected;
            }
            if (product.Availability == Availability.NotPublic)
            {
                summaryIcon.Glyph = "";
                summaryIcon.Foreground = Ui.Theme("TextFillColorSecondaryBrush");
                summaryTitle.Text = Text.Get("NotPublic");
                return;
            }
            summaryIcon.Glyph = !installed ? "" : todo ? "" : "";
            summaryIcon.Foreground = Ui.Theme(!installed ? "TextFillColorSecondaryBrush" : todo ? "SystemFillColorCautionBrush" : "SystemFillColorSuccessBrush");
            summaryTitle.Text = Text.Get(!installed ? (product.StoreUrl is null ? "Here.Missing" : "Here.MissingStore") : todo ? "Here.Todo" : "Here.Ready");
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception error)
        {
            AppLog.Error("Refresh product state", error);
            if (!lifetime.IsCancellationRequested)
            {
                status.Children.Clear();
                status.Children.Add(Ui.Body(Text.Get("StatusUnavailable"), secondary: true));
            }
        }
        finally { refreshingStatus = false; }
    }

}
