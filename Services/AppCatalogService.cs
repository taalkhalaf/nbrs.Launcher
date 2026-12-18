using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Win32;

namespace nbrs.Launcher.Services;

public class GitHubReleaseInfo
{
    public string LatestVersion { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string AssetName { get; set; } = "";
    public string ReleaseNotes { get; set; } = "";
    public long SizeBytes { get; set; }
}

public static class AppCatalogService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    static AppCatalogService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("nbrs.Launcher/1.0");
    }

    public static async Task<GitHubReleaseInfo?> FetchLatestReleaseAsync(string owner, string repo)
    {
        try
        {
            string url = $"https://api.github.com/repos/{owner}/{repo}/releases/latest";
            using var resp = await Http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var root = doc.RootElement;

            string tag = root.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? "") : "";
            string body = root.TryGetProperty("body", out var b) ? (b.GetString() ?? "") : "";

            string bestUrl = "";
            string bestName = "";
            long bestSize = 0;

            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                // Prefer portable .zip first, then .exe installer
                foreach (var asset in assets.EnumerateArray())
                {
                    string name = asset.GetProperty("name").GetString() ?? "";
                    string dl = asset.GetProperty("browser_download_url").GetString() ?? "";
                    long size = asset.TryGetProperty("size", out var s) ? s.GetInt64() : 0;

                    if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        bestUrl = dl;
                        bestName = name;
                        bestSize = size;
                        break;
                    }
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(bestUrl))
                    {
                        bestUrl = dl;
                        bestName = name;
                        bestSize = size;
                    }
                }
            }

            return new GitHubReleaseInfo
            {
                LatestVersion = NormalizeVersion(tag),
                DownloadUrl = bestUrl,
                AssetName = bestName,
                ReleaseNotes = body,
                SizeBytes = bestSize
            };
        }
        catch
        {
            return null;
        }
    }

    public static string NormalizeVersion(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string cleaned = raw.Trim().TrimStart('v', 'V');
        int plus = cleaned.IndexOf('+');
        if (plus >= 0) cleaned = cleaned[..plus];
        return cleaned;
    }

    public static bool IsNewerVersion(string latest, string installed)
    {
        if (string.IsNullOrWhiteSpace(latest)) return false;
        if (string.IsNullOrWhiteSpace(installed)) return true;

        if (Version.TryParse(NormalizeVersion(latest), out var vLatest) &&
            Version.TryParse(NormalizeVersion(installed), out var vInstalled))
        {
            return vLatest > vInstalled;
        }
        return !string.Equals(NormalizeVersion(latest), NormalizeVersion(installed), StringComparison.OrdinalIgnoreCase);
    }

    public static (string? exePath, string registryVersion) FindInstalledExecutable(
        string installRoot,
        string appName,
        string[] candidateFolders,
        string[] candidateExeNames,
        string? savedPath)
    {
        if (!string.IsNullOrWhiteSpace(savedPath) && File.Exists(savedPath))
            return (savedPath, "");

        // 1. Check standard and unified folders
        var searchDirs = new List<string>();
        foreach (var folder in candidateFolders)
        {
            searchDirs.Add(Path.Combine(installRoot, folder));
            searchDirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", folder));
            searchDirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), folder));
            searchDirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), folder));
            searchDirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), folder));
        }

        foreach (var dir in searchDirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var exe in candidateExeNames)
            {
                string full = Path.Combine(dir, exe);
                if (File.Exists(full)) return (full, "");
            }
        }

        // 2. Check Windows Registry Uninstall entries (handles custom paths & Inno/NSIS installs)
        var regRoots = new (RegistryHive hive, RegistryView view)[]
        {
            (RegistryHive.CurrentUser, RegistryView.Default),
            (RegistryHive.LocalMachine, RegistryView.Registry64),
            (RegistryHive.LocalMachine, RegistryView.Registry32)
        };

        foreach (var (hive, view) in regRoots)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstall == null) continue;

                foreach (var subName in uninstall.GetSubKeyNames())
                {
                    using var sub = uninstall.OpenSubKey(subName);
                    if (sub == null) continue;

                    string displayName = sub.GetValue("DisplayName")?.ToString() ?? "";
                    string installLoc = sub.GetValue("InstallLocation")?.ToString() ?? "";
                    string uninstallStr = sub.GetValue("UninstallString")?.ToString() ?? "";
                    string displayVer = sub.GetValue("DisplayVersion")?.ToString() ?? "";

                    bool matches = displayName.Contains(appName, StringComparison.OrdinalIgnoreCase) ||
                                   candidateFolders.Any(f =>
                                       displayName.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                                       installLoc.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                                       uninstallStr.Contains(f, StringComparison.OrdinalIgnoreCase));
                    if (!matches) continue;

                    var dirsToTry = new List<string>();
                    if (!string.IsNullOrWhiteSpace(installLoc))
                        dirsToTry.Add(installLoc.Trim('"').TrimEnd('\\'));

                    if (!string.IsNullOrWhiteSpace(uninstallStr))
                    {
                        string cleaned = uninstallStr.Trim();
                        if (cleaned.StartsWith('"'))
                        {
                            int endQuote = cleaned.IndexOf('"', 1);
                            if (endQuote > 1) cleaned = cleaned[1..endQuote];
                        }
                        else
                        {
                            int space = cleaned.IndexOf(' ');
                            if (space > 0) cleaned = cleaned[..space];
                        }
                        string? dirFromUninstall = Path.GetDirectoryName(cleaned);
                        if (!string.IsNullOrEmpty(dirFromUninstall)) dirsToTry.Add(dirFromUninstall);
                    }

                    foreach (var dir in dirsToTry)
                    {
                        if (!Directory.Exists(dir)) continue;
                        foreach (var exe in candidateExeNames)
                        {
                            string full = Path.Combine(dir, exe);
                            if (File.Exists(full)) return (full, NormalizeVersion(displayVer));
                        }
                    }
                }
            }
            catch { }
        }

        return (null, "");
    }

    public static string ReadExeVersion(string exePath)
    {
        try
        {
            var info = FileVersionInfo.GetVersionInfo(exePath);
            string ver = !string.IsNullOrWhiteSpace(info.ProductVersion) ? info.ProductVersion : (info.FileVersion ?? "");
            return NormalizeVersion(ver);
        }
        catch
        {
            return "";
        }
    }

    public static async Task<bool> DownloadAndInstallAsync(
        string downloadUrl,
        string assetName,
        string targetAppDir,
        bool silentInstall,
        Action<int, string> onProgress)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "nbrs.Launcher");
        Directory.CreateDirectory(tempDir);
        string tempFile = Path.Combine(tempDir, assetName);

        using (var resp = await Http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
        {
            resp.EnsureSuccessStatusCode();
            long? total = resp.Content.Headers.ContentLength;

            await using var stream = await resp.Content.ReadAsStreamAsync();
            await using var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer)) > 0)
            {
                await fs.WriteAsync(buffer.AsMemory(0, read));
                readTotal += read;
                if (total.HasValue && total.Value > 0)
                {
                    int pct = (int)Math.Clamp(readTotal * 85 / total.Value, 5, 85);
                    onProgress(pct, $"جارٍ التحميل... {pct}%");
                }
            }
        }

        if (assetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            onProgress(90, "جارٍ فك الضغط في مجلد nbrs...");
            Directory.CreateDirectory(targetAppDir);
            ZipFile.ExtractToDirectory(tempFile, targetAppDir, overwriteFiles: true);
            onProgress(100, "تم التثبيت بنجاح!");
            return true;
        }

        if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            onProgress(92, silentInstall ? "جارٍ التثبيت الصامت..." : "جارٍ تشغيل المثبّت...");
            var psi = new ProcessStartInfo(tempFile)
            {
                UseShellExecute = true,
                Arguments = silentInstall ? $"/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=\"{targetAppDir}\"" : ""
            };
            var proc = Process.Start(psi);
            if (proc != null)
                await proc.WaitForExitAsync();
            onProgress(100, "اكتمل التثبيت!");
            return true;
        }

        return false;
    }
}
