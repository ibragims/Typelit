using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Typelit;

/// <summary>
/// Looks for new versions on GitHub.
/// </summary>
static class Updates
{
	public const string Repo = "ibragims/Typelit";

#if STORE
	public static bool Enabled => false;
#else
	public static bool Enabled => Repo.Length > 0;
#endif

	/// <summary>
	/// A published version of Typelit.
	/// </summary>
	/// <param name="Version">Version number.</param>
	/// <param name="Url">Address of its download page.</param>
	public sealed record Release(string Version, string Url);

	/// <summary>
	/// Asks GitHub for the latest published version.
	/// </summary>
	/// <returns>The version, or null when its number or address is not as expected.</returns>
	/// <exception cref="HttpRequestException">GitHub could not be reached or refused the request.</exception>
	public static async Task<Release?> LatestAsync(){
		using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
		http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Typelit", Ui.Version));
		http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
		using var doc = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
		var tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
		var url = doc.RootElement.GetProperty("html_url").GetString() ?? "";
		var version = tag.TrimStart('v', 'V');
		return(Version.TryParse(version, out _) && url.StartsWith("https://github.com/")) ? new Release(version, url) : null;
	}

	/// <summary>
	/// Tells whether a version is newer than the running one.
	/// </summary>
	/// <param name="version">Version number to compare.</param>
	/// <returns>True when both numbers are valid and the given one is higher.</returns>
	public static bool IsNewer(string version) =>
		Version.TryParse(version, out var v) && Version.TryParse(Ui.Version, out var mine) && v > mine;

	/// <summary>
	/// Looks for a new version and offers to open its download page.
	/// </summary>
	/// <param name="owner">Window that the messages belong to.</param>
	/// <param name="manual">Whether the user asked for the check and also wants to hear about failures and that there is nothing new.</param>
	/// <returns>A task that completes when the check is done and its messages are closed.</returns>
	public static async Task CheckAsync(IWin32Window owner, bool manual){
		Release? r;
		try { r = await LatestAsync(); }
		catch(Exception ex){
			Log.Error("update check", ex);
			if(manual) MessageBox.Show(owner, L.F("Could not check for updates: {0}", ex.Message), "Typelit");
			return;
		}
		if(r == null || !IsNewer(r.Version)){
			if(manual) MessageBox.Show(owner, L.F("You have the latest version ({0}).", Ui.Version), "Typelit");
			return;
		}
		if(MessageBox.Show(owner, L.F("Typelit {0} is available. Open the download page?", r.Version), "Typelit", MessageBoxButtons.YesNo) == DialogResult.Yes)
			Open(r.Url);
	}

	/// <summary>
	/// Opens an address in the default browser. Failures are only logged.
	/// </summary>
	/// <param name="url">Address to open.</param>
	public static void Open(string url){
		try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
		catch(Exception ex){ Log.Error("open " + url, ex); }
	}
}