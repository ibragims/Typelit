using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Typelit;

static class Updates
{
    public const string Repo = "ibragims/Typelit";

#if STORE
	public static bool Enabled => false;
#else
    public static bool Enabled => Repo.Length > 0;
#endif

    public sealed record Release(string Version, string Url);

    public static async Task<Release?> LatestAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Typelit", Ui.Version));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var doc = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
        var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
        var url = doc.RootElement.GetProperty("html_url").GetString() ?? "";
        var version = tag.TrimStart('v', 'V');
        return Version.TryParse(version, out _) && url.StartsWith("https://github.com/") ? new Release(version, url) : null;
    }

    public static bool IsNewer(string version) =>
        Version.TryParse(version, out var v) && Version.TryParse(Ui.Version, out var mine) && v > mine;

    public static async Task CheckAsync(IWin32Window owner, bool manual)
    {
        Release? r;
        try { r = await LatestAsync(); }
        catch (Exception ex)
        {
            Log.Error("update check", ex);
            if (manual) MessageBox.Show(owner, L.F("Could not check for updates: {0}", ex.Message), "Typelit");
            return;
        }
        if (r == null || !IsNewer(r.Version))
        {
            if (manual) MessageBox.Show(owner, L.F("You have the latest version ({0}).", Ui.Version), "Typelit");
            return;
        }
        if (MessageBox.Show(owner, L.F("Typelit {0} is available. Open the download page?", r.Version), "Typelit", MessageBoxButtons.YesNo) == DialogResult.Yes)
            Open(r.Url);
    }

    public static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Log.Error("open " + url, ex); }
    }
}