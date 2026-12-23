// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
using System.IO;
using System.Net.Http;
using BrimDeck.Core;
using Microsoft.Win32;

namespace BrimDeck.Updates;

internal static class GitHubUpdates
{
    public const string RepositoryUrl = "https://github.com/hamedsh82/Orbit";
    // Must match AppId in installer/BrimDeck.iss. Inno Setup registers the uninstall entry as "<AppId>_is1".
    public const string InstallerAppId = "{F03AD67C-5AFB-47F9-A320-A12E581D752D}";
    public static string BuildVersion => ApplicationVersion.Current;
    private static readonly HttpClient Http = CreateClient();

    // Stable releases only. Use GitHub directly for both the manifest and the versioned installer.
    public static InstallerUpdateBackend Create(string dataDirectory) => Create(new Uri(RepositoryUrl + "/releases/latest/download/" + UpdateManifest.FileName),
        (manifest, package) => new Uri($"{RepositoryUrl}/releases/download/v{manifest.Version}/{package.File}"), Http, InstallerAppId, dataDirectory,
        betaManifest: null, routes: null);

    internal static InstallerUpdateBackend Create(Uri manifest, Func<UpdateManifest, UpdatePackage, Uri> package, HttpClient http, string appId, string dataDirectory,
        Uri? betaManifest = null, DownloadRoutes? routes = null) =>
        new(http, manifest, package, BuildVersion, Path.Combine(dataDirectory, "updates"), Mode(appId, AppContext.BaseDirectory), betaManifest: betaManifest,
            routes: routes);

    // A copy the installer registered updates through the installer; a portable copy replaces its own files.
    internal static UpdateMode Mode(string appId, string directory) =>
        IsInstalled(appId, directory) ? UpdateMode.Installer : PortableUpdate.IsPortable(directory) ? UpdateMode.Portable : UpdateMode.None;

    // In-app updates are offered only to the copy the installer registered; a build output or copied folder is left alone.
    internal static bool IsInstalled(string appId, string directory)
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + appId + "_is1");
                if (key?.GetValue("InstallLocation") is string location && location.Length > 0 &&
                    string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(location)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { }
        }
        return false;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Orbit/" + BuildVersion);
        return client;
    }
}
