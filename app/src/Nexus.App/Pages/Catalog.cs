using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nexus.Core;
using Windows.ApplicationModel.DataTransfer;

namespace Nexus.App.Pages;

/// <summary>What the app shows of a product on this PC: installed or not, its version, the newest published one.</summary>
sealed record ProductView(Product Product, bool Installed, string? Version, string? Latest, Unfit? Unfit, bool Pending = false,
    PluginLoad? Load = null, bool Requested = false, bool StoreFailed = false, bool Unread = false)
{
    public bool UpdateAvailable => Installed && Version is not null && Latest is not null && ProductState.CompareVersions(Latest, Version) > 0;
}

/// <summary>
/// The shared pieces of the home and product pages: each product's state, read on this PC and from GitHub (its latest
/// release), and its one way in: the user's AI app (a prompt to paste) or a store.
/// </summary>
static class Catalog
{
    static readonly Dictionary<string, string> Latest = [];
    // Products whose published version could not be read at the last look (under Latest's lock): "up to date" is not said of them.
    static readonly HashSet<string> Unread = [];
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>The products shown: the last online catalog read on this PC, or the one built into the app.</summary>
    public static ProductCatalogData Shown { get; private set; } = ProductCatalog.Load(UserFolders.FromEnvironment(),
        Path.Combine(AppContext.BaseDirectory, "products.json"));

    /// <summary>Reads the online catalog; true when what the app shows changed.</summary>
    public static async Task<bool> RefreshCatalogAsync(CancellationToken cancel = default)
    {
        if (await ProductCatalog.FetchAsync(Http, UserFolders.FromEnvironment(), cancel) is not { } catalog) return false;
        var changed = !catalog.Groups.SequenceEqual(Shown.Groups) || !catalog.Products.SequenceEqual(Shown.Products, ProductComparer);
        Shown = catalog;
        return changed;
    }

    // Records compare their lists by reference: two reads of the same catalog are equal when every shown fact is.
    static readonly IEqualityComparer<Product> ProductComparer = EqualityComparer<Product>.Create(
        (a, b) => a!.Key == b!.Key && a.Name == b.Name && a.Accent == b.Accent && a.Availability == b.Availability && a.Group == b.Group &&
            a.Page == b.Page && a.StoreUrl == b.StoreUrl && a.Icon == b.Icon && a.Banner == b.Banner && a.Video == b.Video && a.AboutFr == b.AboutFr && a.AboutEn == b.AboutEn &&
            Equals(a.Rights, b.Rights),
        p => p.Key.GetHashCode());

    public static string Group(string key) => Shown.Groups.FirstOrDefault(g => g.Key == key) is { } group ? (Text.French ? group.Fr : group.En) : key;

    public static string About(Product product) => (Text.French ? product.AboutFr : product.AboutEn)
        ?? Text.Get(char.ToUpperInvariant(product.Key[0]) + product.Key[1..] + ".About");

    public static ProductView Read(Product product, IReadOnlyList<AiApp> found, UserFolders folders)
    {
        var unfit = product.Availability == Availability.Ready ? Products.Why(product, found, folders) : null;
        var installed = product.Availability != Availability.NotPublic && ProductUpdates.IsInstalled(product, found, folders);
        var version = installed ? InstalledVersion(product, folders) : null;
        // NexusKeypad's files in place are not a running keypad: Logi Options+ may await the user's approval.
        var load = installed && product == Products.Keypad ? new MaintenanceServices(folders).InstalledKeypadLoad() : null;
        ProductView view;
        lock (Latest) view = new ProductView(product, installed, version, Latest.GetValueOrDefault(product.Key), unfit, Load: load, Unread: Unread.Contains(product.Key));
        lock (Updating)
        {
            if (Updating.Contains(product.Key)) return view with { Pending = true };
            if (view.UpdateAvailable && StoreFailed.GetValueOrDefault(product.Key) == view.Latest) return view with { StoreFailed = true };
        }
        lock (Handed)
        {
            // The request is ready in an AI app: said until the product is installed and up to date (or 15 minutes). Nothing says
            // that the user sent it, so it is not "installing", and the button stays to ask again.
            if (!Handed.TryGetValue(product.Key, out var since)) return view;
            if (view.Installed && !view.UpdateAvailable || DateTimeOffset.UtcNow - since > TimeSpan.FromMinutes(15))
            {
                Handed.Remove(product.Key);
                return view;
            }
        }
        return view with { Requested = true };
    }

    static readonly Dictionary<string, DateTimeOffset> Handed = [];

    // The version on this PC is checked against the installed files: read again at most every 15 seconds, not at every redraw.
    static readonly Dictionary<string, (string? Version, long At)> Present = [];

    static string? InstalledVersion(Product product, UserFolders folders)
    {
        lock (Present)
        {
            if (Present.TryGetValue(product.Key, out var known) && Environment.TickCount64 - known.At < 15_000) return known.Version;
            var version = ProductUpdates.InstalledVersion(product, folders);
            Present[product.Key] = (version, Environment.TickCount64);
            return version;
        }
    }

    // Store products being updated by winget: shown "updating" until it ends. The version it did not
    // take (StoreFailed) is left to the Store's own page; a later one is tried again.
    static readonly HashSet<string> Updating = [];
    static readonly Dictionary<string, string?> StoreFailed = [];

    /// <summary>Takes the Store's current package of a Store product; what to tell the user. Never cancelled: winget would go on
    /// installing after the page that started it closed, with the product offered again meanwhile.</summary>
    public static async Task<(string Text, InfoBarSeverity Severity)> UpdateStoreAsync(Product product)
    {
        lock (Updating) if (!Updating.Add(product.Key)) return ("", InfoBarSeverity.Informational);
        try
        {
            var done = await StoreApps.UpdateAsync(product);
            string? published;
            lock (Latest) published = Latest.GetValueOrDefault(product.Key);
            lock (Present) Present.Remove(product.Key);
            var outcome = HubDecisions.Store(done, StoreApps.InstalledVersion(product), published);
            lock (Updating) { if (outcome == StoreUpdate.Updated) StoreFailed.Remove(product.Key); else StoreFailed[product.Key] = published; }
            return outcome switch
            {
                StoreUpdate.Updated => (Text.Format("StoreUpdated", product.Name), InfoBarSeverity.Success),
                StoreUpdate.Unconfirmed => (Text.Format("StoreUpdateUnconfirmed", product.Name), InfoBarSeverity.Warning),
                _ => (Text.Format("StoreUpdateFailed", product.Name), InfoBarSeverity.Warning),
            };
        }
        finally { lock (Updating) Updating.Remove(product.Key); }
    }

    /// <summary>What the pages compare to redraw a card only when its state changed.</summary>
    public static string Signature(ProductView view) =>
        $"{view.Product.Key}|{view.Installed}|{view.Version}|{view.Latest}|{view.Unfit}|{view.Pending}|{view.Load}|{view.Requested}|{view.StoreFailed}|{view.Unread}";

    /// <summary>
    /// The newest version of every product, in parallel: the Store's served package for a Store product (its GitHub
    /// release can lag behind the submission), else its latest release on GitHub (no API, no rate limit). Returns the products
    /// whose published version could not be read this time.
    /// </summary>
    public static async Task<IReadOnlySet<string>> RefreshLatestAsync(UserFolders folders, CancellationToken cancel = default)
    {
        var unread = new System.Collections.Concurrent.ConcurrentDictionary<string, bool>();
        await Task.WhenAll(Shown.Products.Select(async product =>
        {
            if (StoreApps.ProductId(product) is not null)
            {
                if (await StoreApps.PublishedAsync(product, Http, cancel) is not { } published) { unread[product.Key] = true; return; }
                lock (Latest) Latest[product.Key] = published;
                return;
            }
            if (ReleaseFeed.Repository(product) is not { } repository) return;
            if (await ReleaseFeed.NewestAsync(repository, cancel) is not { } tag) { unread[product.Key] = true; return; }
            lock (Latest) Latest[product.Key] = ReleaseFeed.Version(tag);
        }));
        lock (Latest) { Unread.Clear(); Unread.UnionWith(unread.Keys); }
        return unread.Keys.ToHashSet();
    }

    /// <summary>
    /// "Get updates" for these products (all of them on the Updates page, one on its own page): reads the published
    /// versions again, asks the products that update themselves to do it now (one maintenance run covers every product
    /// it manages) and takes the Store's current package of a Store product. Never closes an AI session. Returns what to
    /// tell the user.
    /// </summary>
    public static async Task<(CheckOutcome Outcome, string Text, InfoBarSeverity Severity)> CheckUpdatesAsync(IEnumerable<Product> products,
        IReadOnlyList<AiApp> found, UserFolders folders, Action<string> progress, CancellationToken cancel = default)
    {
        var chosen = products.ToList();
        try
        {
            var unread = await RefreshLatestAsync(folders, cancel);
            lock (Present) Present.Clear();
            var asked = new HashSet<string>();
            var (maintenanceAsked, maintenanceRuns) = (false, false);
            foreach (var product in chosen.Where(product => ProductUpdates.IsInstalled(product, found, folders) && ProductUpdates.CanRequest(product, folders)))
            {
                var managed = MaintenanceUpdates.Supports(product) && MaintenanceUpdates.IsInstalled(folders);
                if (managed && maintenanceAsked) continue;
                maintenanceAsked |= managed;
                if (await ProductUpdates.RequestManagedAsync(product, folders, Http, cancel) != UpdateRequest.Started) continue;
                if (managed) maintenanceRuns = true; else asked.Add(product.Key);
            }
            // Store products: winget takes the Store's current package (the Store's own updates can lag for days).
            var (store, storeFailed) = ("", false);
            foreach (var view in chosen.Select(product => Read(product, found, folders)).Where(view => view.UpdateAvailable && view.Product.StoreUrl is not null).ToList())
            {
                cancel.ThrowIfCancellationRequested();
                var updating = UpdateStoreAsync(view.Product);
                progress(Text.Format("State.StoreUpdatingOne", view.Product.Name));
                var (said, severity) = await updating;
                (store, storeFailed) = storeFailed ? (store, true) : (said, severity == InfoBarSeverity.Warning);
            }
            var views = chosen.Select(product => Read(product, found, folders)).ToList();
            asked.UnionWith(views.Where(view => view.Pending).Select(view => view.Product.Key));
            var (waiting, started) = HubDecisions.Late(views.Where(view => view.UpdateAvailable).Select(view => view.Product.Key).ToList(), asked);
            var unverified = views.Where(view => view.Installed && (unread.Contains(view.Product.Key) || view.Version is null && view.Latest is not null)).Select(view => view.Product.Name).ToList();
            var outcome = HubDecisions.Check(storeFailed, waiting.Count > 0, maintenanceRuns, started, unverified.Count > 0);
            return outcome switch
            {
                CheckOutcome.StoreFailed => (outcome, store, InfoBarSeverity.Warning),
                CheckOutcome.Waiting => (outcome, Text.Format("Updates.Some", Names(waiting)), InfoBarSeverity.Warning),
                CheckOutcome.MaintenanceRuns => (outcome, Text.Format("Updates.Maintenance", Names(waiting)), InfoBarSeverity.Informational),
                CheckOutcome.Started => (outcome, Text.Get("Updates.Started"), InfoBarSeverity.Success),
                CheckOutcome.Unverified => (outcome, Text.Format("Updates.Unverified", string.Join(", ", unverified)), InfoBarSeverity.Warning),
                _ => (outcome, store.Length > 0 ? store : Text.Get("Updates.UpToDate"), InfoBarSeverity.Success),
            };
            string Names(IReadOnlyList<string> keys) => string.Join(", ", views.Where(view => keys.Contains(view.Product.Key)).Select(view => view.Product.Name));
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            AppLog.Error("updates", error);
            return (CheckOutcome.Unverified, Text.Get("Updates.Failed"), InfoBarSeverity.Error);
        }
    }

    public static bool HasLatest { get { lock (Latest) return Latest.Count > 0; } }

    /// <summary>The state line of a card or a page: a colored dot and a few words.</summary>
    public static Grid State(ProductView view) => view switch
    {
        { Product.Availability: Availability.NotPublic } => Ui.State(Text.Get("NotPublic"), "TextFillColorDisabledBrush"),
        { Pending: true } => Ui.State(Text.Get("State.StoreUpdating"), "AccentFillColorDefaultBrush", busy: true),
        { Requested: true } => Ui.State(Text.Get("State.Requested"), "AccentFillColorDefaultBrush"),
        { Installed: false, Unfit: { } unfit } => Ui.State(Unfitting(view.Product, unfit), "TextFillColorDisabledBrush"),
        { Installed: false } => Ui.State(Text.Get("State.NotInstalled"), "TextFillColorDisabledBrush"),
        { Product.StoreUrl: not null, Version: null } => Ui.State(Text.Get("State.Store"), "SystemFillColorSuccessBrush"),
        { UpdateAvailable: true } => Ui.State(Text.Format("State.Update", view.Latest!), "SystemFillColorCautionBrush"),
        { Load: PluginLoad.Refused } => Ui.State(Text.Get("State.ToApprove"), "SystemFillColorCautionBrush"),
        { Load: PluginLoad.Unconfirmed } => Ui.State(Text.Get("State.NotLoaded"), "SystemFillColorCautionBrush"),
        { Version: { } version, Latest: not null, Unread: false } => Ui.State(Text.Format("State.UpToDate", version), "SystemFillColorSuccessBrush"),
        { Version: { } version } => Ui.State(Text.Format("State.InstalledVersion", version), "SystemFillColorSuccessBrush"),
        _ => Ui.State(Text.Get("State.Installed"), "SystemFillColorSuccessBrush"),
    };

    static string Unfitting(Product product, Unfit unfit) => unfit switch
    {
        Unfit.NeedsDevice => Text.Get("NeedsLogi"),
        Unfit.NeedsApp => Text.Get("NeedsClaudeCode"),
        Unfit.NeedsTwo => Text.Get("NeedsTwo"),
        _ => Text.Format("OnlyFor", string.Join(", ", product.Targets.Select(AiApps.Name))),
    };

    /// <summary>
    /// The product's one way in: its store, or the user's AI app (the prompt is copied, to paste in Claude Code, Codex
    /// or Antigravity). None when it is not public, does not fit this PC, or is installed and up to date.
    /// </summary>
    public static Button? Action(ProductView view, IReadOnlyList<AiApp> found, Action<string, InfoBarSeverity> said, bool large = false)
    {
        var button = ActionButton(view, found, said);
        // The product page's one button, as large as a store's "Get" button.
        if (button is not null && large)
        {
            button.MinWidth = 220;
            button.Padding = new Thickness(24, 10, 24, 10);
            button.FontSize = 15;
        }
        return button;
    }

    static Button? ActionButton(ProductView view, IReadOnlyList<AiApp> found, Action<string, InfoBarSeverity> said)
    {
        var product = view.Product;
        if (product.StoreUrl is { } store)
        {
            if (view.Pending) return null;
            if (view.UpdateAvailable && !view.StoreFailed)
            {
                var update = new Button { Content = Text.Get("UpdateStore"), Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
                update.Click += async (_, _) =>
                {
                    var (text, severity) = await UpdateStoreAsync(product);
                    said(text, severity);
                };
                return update;
            }
            var open = new Button { Content = Text.Get(view.Installed ? "OpenStore" : "GetStore") };
            if (!view.Installed) open.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
            open.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri(store));
            return open;
        }
        if (product.Availability != Availability.Ready || view.Unfit is not null || view.Pending || view.Installed && !view.UpdateAvailable) return null;
        var install = new Button
        {
            Content = Text.Get(view.Installed ? "UpdateAi" : "InstallAi"),
            Style = (Style)Application.Current.Resources["AccentButtonStyle"],
        };
        HandOff(install, () => new[] { product.Key }, found, said);
        return install;
    }

    /// <summary>
    /// The button hands the install to an AI app: Claude Code and Codex open on a new conversation with the request
    /// already written (their own links, claude://code/new and codex://threads/new: the user only presses Enter);
    /// Antigravity has no such link nor any official way to fill its chat box (its agentapi only sends): it is opened
    /// and the request copied to paste, never typed through a debugging port. With several AI apps
    /// on the PC, the button opens a menu to pick one.
    /// </summary>
    public static void HandOff(Button button, Func<IReadOnlyList<string>> keys, IReadOnlyList<AiApp> found, Action<string, InfoBarSeverity> said)
    {
        async Task Hand(AiApp app)
        {
            var (text, severity) = await HandAsync(keys(), app);
            said(text, severity);
        }
        if (found.Count == 1)
        {
            button.Click += async (_, _) => await Hand(found[0]);
            return;
        }
        var menu = new MenuFlyout { Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedRight };
        foreach (var app in found)
        {
            var item = new MenuFlyoutItem { Text = Text.Format("HandTo", AiApps.Name(app)), Icon = new ImageIcon { Source = Ui.AiLogoSource(app) } };
            item.Click += async (_, _) => await Hand(app);
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.Items.Add(new MenuFlyoutSeparator());
        var copy = new MenuFlyoutItem { Text = Text.Get("CopyPromptOnly"), Icon = new FontIcon { Glyph = "" } };
        copy.Click += (_, _) =>
        {
            if (Copy(keys()) is null) said(Text.Get("PromptFailed"), InfoBarSeverity.Warning);
            else said(Text.Get("PromptCopied"), InfoBarSeverity.Success);
        };
        menu.Items.Add(copy);
        button.Flyout = menu;
    }

    static async Task<(string Text, InfoBarSeverity Severity)> HandAsync(IReadOnlyList<string> keys, AiApp app)
    {
        if (Copy(keys) is not { } prompt) return (Text.Get("PromptFailed"), InfoBarSeverity.Warning);
        lock (Handed) foreach (var key in keys) Handed[key] = DateTimeOffset.UtcNow;
        var link = app switch
        {
            AiApp.ClaudeCode => "claude://code/new?q=" + Uri.EscapeDataString(prompt),
            AiApp.Codex => "codex://threads/new?prompt=" + Uri.EscapeDataString(prompt),
            _ => null,
        };
        try
        {
            if (link is not null && await Windows.System.Launcher.LaunchUriAsync(new Uri(link))) return (Text.Format("HandOpened", AiApps.Name(app)), InfoBarSeverity.Success);
            var antigravity = Path.Combine(UserFolders.FromEnvironment().LocalAppData, "Programs", "Antigravity", "Antigravity.exe");
            if (app == AiApp.Antigravity && File.Exists(antigravity))
            {
                // Already open: Antigravity comes forward in its own window instead of starting again. The request is
                // already on the clipboard, for the user to paste in its agent.
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(antigravity) { UseShellExecute = true })?.Dispose();
                return (Text.Format("HandPaste", AiApps.Name(app)), InfoBarSeverity.Success);
            }
        }
        catch (Exception error) { AppLog.Error("handoff", error); }
        return (Text.Format("HandCopied", AiApps.Name(app)), InfoBarSeverity.Success);
    }

    /// <summary>Copies the install request of these products (also the fallback of every hand-off); null when it fails.</summary>
    static string? Copy(IReadOnlyList<string> keys)
    {
        var prompt = Products.AiPrompt(keys, Text.French, Shown.Products);
        if (prompt.Length == 0) return null;
        try
        {
            var package = new DataPackage();
            package.SetText(prompt);
            Clipboard.SetContent(package);
            return prompt;
        }
        catch (Exception error)
        {
            AppLog.Error("prompt", error);
            return null;
        }
    }
}
