using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;

namespace Qlock.Services;

public sealed record UpdateInfo(Version Version, string TagName, string DownloadUrl, long Size);

/// <summary>
/// Checks GitHub Releases for a newer version, downloads the setup and
/// relaunches it silently after the app closes.
/// </summary>
public class UpdateService
{
    // ────────────────────────────────────────────────────────────────
    //  Set these two values to your GitHub repository (owner + repo).
    //  Leave Owner as "YOUR_GITHUB_USERNAME" to disable update checks.
    // ────────────────────────────────────────────────────────────────
    private const string Owner = "Quotient52";
    private const string Repo = "Qlock";

    private static readonly HttpClient Http = CreateHttpClient();

    public Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0, 0);

    public string CurrentVersionText => CurrentVersion.ToString(3);

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Qlock-Updater/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        if (Owner.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
        {
            return null; // repository not configured yet
        }

        string url = $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest";
        using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            return null;
        }

        string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("tag_name", out var tagEl))
        {
            return null;
        }

        string tag = tagEl.GetString() ?? string.Empty;
        var latest = ParseVersion(tag);
        if (latest == null || latest <= CurrentVersion)
        {
            return null;
        }

        if (!root.TryGetProperty("assets", out var assets))
        {
            return null;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            string name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
            if (name.StartsWith("Qlock-Setup", StringComparison.OrdinalIgnoreCase) &&
                name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                string? downloadUrl = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                long size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var sz) ? sz : 0;
                if (!string.IsNullOrEmpty(downloadUrl))
                {
                    return new UpdateInfo(latest, tag, downloadUrl!, size);
                }
            }
        }

        return null;
    }

    public async Task<string> DownloadAsync(UpdateInfo info, IProgress<double>? progress, CancellationToken ct = default)
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Qlock", "updates");
        Directory.CreateDirectory(dir);

        string file = Path.Combine(dir, $"Qlock-Setup-{info.Version.ToString()}.exe");

        using var resp = await Http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        long total = resp.Content.Headers.ContentLength ?? info.Size;

        await using var source = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var target = File.Create(file);

        var buffer = new byte[81920];
        long done = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
            done += read;
            if (total > 0)
            {
                progress?.Report((double)done / total);
            }
        }

        return file;
    }

    /// <summary>
    /// Launches the downloaded installer silently once this process has exited,
    /// then shuts the application down so the setup can replace the files.
    /// The Inno Setup script relaunches Qlock when run silently.
    /// </summary>
    public void ApplyUpdateAndRestart(string setupPath)
    {
        int pid = Environment.ProcessId;
        string safePath = setupPath.Replace("'", "''");
        const string args = "/SILENT /SUPPRESSMSGBOXES /NORESTART";

        string ps =
            "Start-Sleep -Milliseconds 900; " +
            $"Wait-Process -Id {pid} -ErrorAction SilentlyContinue; " +
            $"Start-Process -FilePath '{safePath}' -ArgumentList '{args}'";

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -Command \"{ps}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo(setupPath, args) { UseShellExecute = true });
            }
            catch
            {
                // Could not launch the installer; give up quietly.
            }
        }

        Application.Current.Shutdown();
    }

    private static Version? ParseVersion(string tag)
    {
        var cleaned = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(cleaned, out var version) ? version : null;
    }
}
