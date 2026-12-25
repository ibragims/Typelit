using Windows.ApplicationModel;
using Windows.Storage;
using Windows.System.UserProfile;

namespace Typelit;

/// <summary>
/// Gives the Microsoft Store build access to the Windows features of its package.
/// </summary>
static class StoreApp
{
	const string StartupTaskId = "TypelitStartup";
	
	public static string DataDir => ApplicationData.Current.LocalFolder.Path;
	
	public static string? SystemLanguage => GlobalizationPreferences.Languages.FirstOrDefault()?.Split('-')[0];
	
	public static bool Autostart
	{
		get => Task.Run(ReadAutostartAsync).GetAwaiter().GetResult();
		set => Task.Run(() => WriteAutostartAsync(value)).GetAwaiter().GetResult();
	}
	
	/// <summary>
	/// Reads whether Windows starts the package at sign-in.
	/// </summary>
	/// <returns>True when the startup task is enabled by the user or by policy.</returns>
	static async Task<bool> ReadAutostartAsync(){
		var task = await StartupTask.GetAsync(StartupTaskId);
		return IsEnabled(task);
	}
	
	/// <summary>
	/// Asks Windows to turn the startup task on or off. Windows keeps a choice the user made in its own settings.
	/// </summary>
	/// <param name="enabled">Whether the package should start at sign-in.</param>
	/// <returns>A task that completes when Windows has handled the request.</returns>
	static async Task WriteAutostartAsync(bool enabled){
		var task = await StartupTask.GetAsync(StartupTaskId);
		if(IsEnabled(task) == enabled) return;
		if(enabled) await task.RequestEnableAsync();
		else task.Disable();
	}
	
	/// <summary>
	/// Tells whether a startup task is currently enabled.
	/// </summary>
	/// <param name="task">Startup task to check.</param>
	/// <returns>True when the task is enabled by the user or by policy.</returns>
	static bool IsEnabled(StartupTask task) => task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
}