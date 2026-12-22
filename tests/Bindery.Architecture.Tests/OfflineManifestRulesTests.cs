using System.Xml.Linq;

namespace Bindery.Architecture.Tests;

/// <summary>
/// Guards the offline guarantee: ML Kit's dependencies declare network permissions and a log upload scheduler,
/// which the app manifest and the release-only overlay must keep removing (docs/decisions/0001-ocr-engine.md).
/// </summary>
public sealed class OfflineManifestRulesTests
{
    private static readonly XNamespace _android = "http://schemas.android.com/apk/res/android";

    private static readonly XNamespace _tools = "http://schemas.android.com/tools";

    private static string AndroidDirectory =>
        Path.Combine(RepositoryLayout.SourceDirectory, RepositoryLayout.AppProjectName, "Platforms", "Android");

    [Fact]
    public void AppManifest_RemovesNetworkStatePermission()
    {
        var removed = RemovedNames(Path.Combine(AndroidDirectory, "AndroidManifest.xml"), "uses-permission");

        Assert.Contains("android.permission.ACCESS_NETWORK_STATE", removed);
    }

    [Fact]
    public void AppManifest_RemovesLogUploadScheduler()
    {
        var path = Path.Combine(AndroidDirectory, "AndroidManifest.xml");

        Assert.Contains(
            "com.google.android.datatransport.runtime.scheduling.jobscheduling.JobInfoSchedulerService",
            RemovedNames(path, "service"));
        Assert.Contains(
            "com.google.android.datatransport.runtime.scheduling.jobscheduling.AlarmManagerSchedulerBroadcastReceiver",
            RemovedNames(path, "receiver"));
    }

    [Fact]
    public void ReleaseOverlay_RemovesInternetPermission()
    {
        var removed = RemovedNames(Path.Combine(AndroidDirectory, "ReleaseManifestOverlay.xml"), "uses-permission");

        Assert.Contains("android.permission.INTERNET", removed);
    }

    [Fact]
    public void AppProject_AppliesReleaseOverlayInReleaseBuilds()
    {
        var project = XDocument.Load(
            Path.Combine(RepositoryLayout.SourceDirectory, RepositoryLayout.AppProjectName, "Bindery.App.csproj"));

        var overlay = project
            .Descendants("AndroidManifestOverlay")
            .SingleOrDefault(item => item.Attribute("Include")?.Value.EndsWith("ReleaseManifestOverlay.xml", StringComparison.Ordinal) == true);

        Assert.NotNull(overlay);
        Assert.Contains("'Release'", overlay.Parent?.Attribute("Condition")?.Value, StringComparison.Ordinal);
    }

    private static List<string> RemovedNames(string manifestPath, string elementName)
    {
        return XDocument
            .Load(manifestPath)
            .Descendants(elementName)
            .Where(element => element.Attribute(_tools + "node")?.Value == "remove")
            .Select(element => element.Attribute(_android + "name")?.Value ?? string.Empty)
            .ToList();
    }
}
