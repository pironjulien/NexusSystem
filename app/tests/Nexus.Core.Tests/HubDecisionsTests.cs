using System.Text.Json;
using Xunit;

namespace Nexus.Core.Tests;

/// <summary>What the hub's buttons ask for and its messages say, on made-up states: no window, no network.</summary>
public sealed class HubDecisionsTests
{
    [Fact]
    public void InstallAllNeverAsksForAnOptInProductThatIsNotInstalled()
    {
        Assert.Equal(["windows", "browser"], HubDecisions.InstallAll([("windows", false, false), ("browser", true, true), ("relay", true, false), ("free", false, false)]));
        // Everything else up to date: NexusFree alone used to be left to install.
        Assert.Equal(["windows", "relay"], HubDecisions.InstallAll([("windows", true, false), ("relay", true, false), ("free", false, false)]));
        // Declared by an AI app without its engine (an installation cut short): not named either.
        Assert.Equal(["windows"], HubDecisions.InstallAll([("windows", true, false), ("free", true, false)]));
        // Installed by the user's own choice: updated like the others.
        Assert.Equal(["free"], HubDecisions.InstallAll([("windows", true, false), ("free", true, true)]));
    }

    [Fact]
    public void UpToDateIsSaidOnlyWhenEveryPublishedVersionWasRead()
    {
        static CheckOutcome Check(bool storeFailed, bool waiting, bool maintenance, bool started, bool unverified) =>
            HubDecisions.Check(storeFailed, waiting, maintenance, started, unverified);
        Assert.Equal(CheckOutcome.Unverified, Check(false, false, false, false, unverified: true));
        Assert.Equal(CheckOutcome.UpToDate, Check(false, false, false, false, false));
        Assert.Equal(CheckOutcome.UpToDate, Check(false, false, maintenance: true, false, false));
        Assert.Equal(CheckOutcome.Unverified, Check(false, false, true, started: true, unverified: true)); // the task starts without a network too
        Assert.Equal(CheckOutcome.Started, Check(false, false, false, started: true, false));
        Assert.Equal(CheckOutcome.Waiting, Check(false, waiting: true, false, started: true, false));
        Assert.Equal(CheckOutcome.StoreFailed, Check(true, waiting: true, maintenance: true, false, false));
    }

    // "Updates started" was said of a product the maintenance leaves alone (its engine built from a repository, off in every AI app).
    [Fact]
    public void AProductLeftToTheMaintenanceIsNeverSaidToBeUpdating() =>
        Assert.Equal(CheckOutcome.MaintenanceRuns, HubDecisions.Check(storeFailed: false, waiting: true, maintenance: true, started: true, unverified: false));

    // 1294 x 800 screen pixels at 150 % left some 120 units for a product's page beside its fixed column.
    [Theory]
    [InlineData(96u, 1920, 1032, 100, 100, 1294, 800)]
    [InlineData(192u, 3840, 2064, 100, 100, 2588, 1600)]
    [InlineData(144u, 1920, 1032, 0, 0, 1920, 1032)]     // larger than the screen: all of it
    [InlineData(144u, 2560, 1392, 100, 192, 1941, 1200)] // moved up to stay whole
    public void TheWindowStartsAsLargeAtAnyDisplayScale(uint dpi, int screenWidth, int screenHeight, int x, int y, int width, int height) =>
        Assert.Equal((x, y, width, height), HubDecisions.StartBounds((100, y == 192 ? 300 : 100), dpi, (0, 0, screenWidth, screenHeight)));

    // The button counted any request as "started", even with nothing late, and named a product whose update it had just asked for.
    [Fact]
    public void ALateProductWaitsOnlyWhenItsUpdateWasNotJustAskedFor()
    {
        static CheckOutcome Said(string[] late, string[] asked)
        {
            var (waiting, started) = HubDecisions.Late(late, asked.ToHashSet());
            return HubDecisions.Check(storeFailed: false, waiting.Count > 0, maintenance: false, started, unverified: false);
        }
        Assert.Equal(CheckOutcome.UpToDate, Said([], ["windows", "browser"]));
        Assert.Equal(CheckOutcome.Started, Said(["windows"], ["windows", "browser"]));
        Assert.Equal(CheckOutcome.Waiting, Said(["windows"], []));
        Assert.Equal(["android"], HubDecisions.Late(["windows", "android"], new HashSet<string> { "windows" }).Waiting);
    }

    [Theory]
    [InlineData(false, "1.1.14.0", "1.1.15.0", StoreUpdate.Failed)]
    [InlineData(true, "1.1.14.0", "1.1.15.0", StoreUpdate.Unconfirmed)]
    [InlineData(true, null, "1.1.15.0", StoreUpdate.Unconfirmed)]
    [InlineData(true, "1.1.15.0", "1.1.15.0", StoreUpdate.Updated)]
    [InlineData(true, "1.1.16.0", "1.1.15.0", StoreUpdate.Updated)]
    public void AStoreUpdateCountsOnceWindowsHasIt(bool succeeded, string? installed, string? published, StoreUpdate expected) =>
        Assert.Equal(expected, HubDecisions.Store(succeeded, installed, published));

    [Fact]
    public void TheVersionOnThisPcComesBeforeAnOldReport()
    {
        using var profile = new FakeProfile();
        void Report(string at) => profile.Write(@".nexus\status\nexussystem-update.json", JsonSerializer.Serialize(new
        {
            schema = 1, state = "success", checked_at = at, activationPending = false, retryable = false,
            products = new[] { new { key = "keypad", installedVersion = "1.12.6", state = "current", profiles = Array.Empty<object>() }, new { key = "relay", installedVersion = "1.24.3", state = "current", profiles = Array.Empty<object>() } },
        }));
        Report("2026-12-20T10:00:00Z");
        Assert.Equal("1.12.6", ProductUpdates.InstalledVersion(Products.Keypad, profile.Folders));
        profile.Write(@"AppData\Local\Logi\LogiPluginService\Plugins\NexusKeypad\metadata\LoupedeckPackage.yaml", "name: NexusKeypad\nversion: 1.12.7\n");
        Assert.Equal("1.12.7", ProductUpdates.InstalledVersion(Products.Keypad, profile.Folders));
        // Without files to read, the newest of the two notes.
        profile.Write(@".nexus\status\relay.json", """{"version":"1.24.4","state":"idle","checked_at":"2026-12-21T10:00:00Z"}""");
        Assert.Equal("1.24.4", ProductUpdates.InstalledVersion(Products.ByKey("relay"), profile.Folders));
        Report("2026-12-22T10:00:00Z");
        Assert.Equal("1.24.3", ProductUpdates.InstalledVersion(Products.ByKey("relay"), profile.Folders));
    }
}
