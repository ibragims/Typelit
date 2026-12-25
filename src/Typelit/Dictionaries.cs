using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Typelit;

/// <summary>
/// A spelling dictionary that can be downloaded.
/// </summary>
/// <param name="Id">Identifier, which also names the file on this computer.</param>
/// <param name="Layout">File name of the language that the dictionary belongs to.</param>
/// <param name="Code">Short code of the language.</param>
/// <param name="Name">Name of the language in that language.</param>
/// <param name="Version">Version of the dictionary.</param>
/// <param name="File">Name of the file to download.</param>
/// <param name="Size">Size of the file in bytes.</param>
/// <param name="Sha256">SHA-256 of the file.</param>
/// <param name="Author">Owner of the copyright.</param>
/// <param name="License">Name of the licence.</param>
/// <param name="Source">Address of the page that the dictionary comes from.</param>
/// <param name="Partial">Whether many correct words are missing, so that an unknown word is reported only when a similar one is known.</param>
sealed record DictionaryInfo(string Id, string Layout, string Code, string Name, string Version, string File, long Size, string Sha256, string Author, string License, string Source, bool Partial = false);

/// <summary>
/// Downloads, updates and deletes the spelling dictionaries.
/// </summary>
static class Dictionaries
{
	const string Address = "https://raw.githubusercontent.com/ibragims/Typelit/main/Dictionaries/";
	const string CatalogName = "catalog.json";
	const int LargestFile = 50_000_000;
	
	static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
	
	public static IReadOnlyList<DictionaryInfo> Known { get; } = ReadBundled();
	
	/// <summary>
	/// Reports the identifier of a dictionary whose file was replaced or deleted.
	/// </summary>
	public static event Action<string>? Changed;
	
	/// <summary>
	/// Reads the list of dictionaries that is built into the program.
	/// </summary>
	/// <returns>The dictionaries.</returns>
	static List<DictionaryInfo> ReadBundled(){
		using var stream = typeof(Dictionaries).Assembly.GetManifestResourceStream(CatalogName)!;
		return JsonSerializer.Deserialize<List<DictionaryInfo>>(stream, Json)!;
	}
	
	/// <summary>
	/// Returns the place of a dictionary on this computer.
	/// </summary>
	/// <param name="id">Identifier of the dictionary.</param>
	/// <returns>Path of the file, whether it exists or not.</returns>
	public static string PathOf(string id) => Path.Combine(AppSettings.DataDir, "Dictionaries", id + ".zip");
	
	/// <summary>
	/// Reads which version of a dictionary is on this computer.
	/// </summary>
	/// <param name="id">Identifier of the dictionary.</param>
	/// <returns>The version, or null when the dictionary is not downloaded or its file is damaged.</returns>
	public static string? InstalledVersion(string id){
		var path = PathOf(id);
		if(!File.Exists(path)) return null;
		try
		{
			using var zip = ZipFile.OpenRead(path);
			using var reader = new StreamReader(zip.GetEntry("version.txt")!.Open());
			return reader.ReadToEnd().Trim();
		}
		catch(Exception ex){ Log.Error("dictionary " + id, ex); return null; }
	}
	
	/// <summary>
	/// Downloads the published version of a dictionary, unless it is on this computer already.
	/// </summary>
	/// <param name="id">Identifier of the dictionary.</param>
	/// <returns>True when a version was downloaded, false when the published one was there already.</returns>
	/// <exception cref="HttpRequestException">GitHub could not be reached or does not have the file.</exception>
	/// <exception cref="TaskCanceledException">GitHub did not answer in time.</exception>
	/// <exception cref="InvalidDataException">The dictionary is not in the published list, or the file arrived damaged.</exception>
	/// <exception cref="IOException">The file could not be stored.</exception>
	public static async Task<bool> UpdateAsync(string id){
		var latest = JsonSerializer.Deserialize<List<DictionaryInfo>>(await ReadAsync(CatalogName), Json)?.FirstOrDefault(d => d.Id == id) ?? throw new InvalidDataException(id);
		if(InstalledVersion(id) == latest.Version) return false;
		if(latest.File != Path.GetFileName(latest.File)) throw new InvalidDataException(latest.File);
		var data = await ReadAsync(latest.File);
		if(!Convert.ToHexString(SHA256.HashData(data)).Equals(latest.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("SHA-256");
		var path = PathOf(id);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		await File.WriteAllBytesAsync(path + ".tmp", data);
		File.Move(path + ".tmp", path, true);
		Changed?.Invoke(id);
		return true;
	}
	
	/// <summary>
	/// Reads a published file from GitHub, or from the folder in the TYPELIT_DICTIONARIES variable when it is set.
	/// </summary>
	/// <param name="name">Name of the file.</param>
	/// <returns>The contents of the file.</returns>
	static async Task<byte[]> ReadAsync(string name){
		if(Environment.GetEnvironmentVariable("TYPELIT_DICTIONARIES") is { Length: > 0 } folder) return await File.ReadAllBytesAsync(Path.Combine(folder, name));
		using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2), MaxResponseContentBufferSize = LargestFile };
		return await http.GetByteArrayAsync(Address + name);
	}
	
	/// <summary>
	/// Deletes a dictionary from this computer.
	/// </summary>
	/// <param name="id">Identifier of the dictionary.</param>
	/// <exception cref="IOException">Another program is using the file.</exception>
	public static void Delete(string id){
		File.Delete(PathOf(id));
		Changed?.Invoke(id);
	}
}