using System.Diagnostics;
using System.Security;
using Microsoft.Win32;

namespace Typelit;

/// <summary>
/// Manages the scheduled task that starts Typelit with administrator rights at sign-in.
/// </summary>
static class AdminTask
{
	const string MarkerKey = @"Software\IbraGims\Typelit";
	
	/// <summary>
	/// Builds the Task Scheduler definition that starts Typelit at sign-in with the highest available rights.
	/// </summary>
	/// <param name="user">Account that the task runs for.</param>
	/// <param name="exe">Full path of the program to start.</param>
	/// <returns>The task definition as XML.</returns>
	public static string Xml(string user, string exe) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo><Author>IbraGims</Author><Description>Typelit</Description></RegistrationInfo>
          <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{SecurityElement.Escape(user)}</UserId></LogonTrigger></Triggers>
          <Principals><Principal id="Author"><UserId>{SecurityElement.Escape(user)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
          <Settings>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
            <Priority>5</Priority>
          </Settings>
          <Actions Context="Author"><Exec><Command>{SecurityElement.Escape(exe)}</Command></Exec></Actions>
        </Task>
        """;
	
	/// <summary>
	/// Tells whether a program is in Program Files, where only administrators can replace it.
	/// </summary>
	/// <param name="exe">Full path of the program.</param>
	/// <returns>True when the program is in a folder inside Program Files.</returns>
	public static bool InProgramFiles(string exe) =>
		Path.GetFullPath(exe).StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
	
	/// <summary>
	/// Creates or replaces the sign-in task for the running program and marks it as installed in the registry. Needs administrator rights. The task definition is written next to the program, where other programs of the user cannot change it before Task Scheduler reads it.
	/// </summary>
	/// <param name="user">Account that the task runs for.</param>
	/// <exception cref="InvalidOperationException">Typelit is not installed in Program Files, or Task Scheduler refused to create the task.</exception>
	public static void Install(string user){
		var exe = Environment.ProcessPath!;
		if(!InProgramFiles(exe)) throw new InvalidOperationException("Typelit must be in Program Files to start with administrator rights");
		var file = Path.Combine(Path.GetDirectoryName(exe)!, $"typelit-task-{Guid.NewGuid():N}.xml");
		try
		{
			File.WriteAllText(file, Xml(user, exe), System.Text.Encoding.Unicode);
			Run($"/Create /F /TN \"{AdminStart.TaskName}\" /XML \"{file}\"");
		}
		finally { File.Delete(file); }
		using var k = Registry.LocalMachine.CreateSubKey(MarkerKey);
		k.SetValue("AdminStart", 1, RegistryValueKind.DWord);
		Log.Write($"admin task installed for {user}");
	}
	
	/// <summary>
	/// Deletes the sign-in task and its registry mark. A task that does not exist is not an error.
	/// </summary>
	public static void Remove(){
		Run($"/Delete /F /TN \"{AdminStart.TaskName}\"", ignoreErrors: true);
		using var k = Registry.LocalMachine.OpenSubKey(MarkerKey, true);
		k?.DeleteValue("AdminStart", false);
	}
	
	/// <summary>
	/// Runs schtasks.exe without a window and waits for it to finish.
	/// </summary>
	/// <param name="args">Command line for schtasks.exe.</param>
	/// <param name="ignoreErrors">Whether a failing exit code is accepted.</param>
	/// <exception cref="InvalidOperationException">The command failed and errors are not ignored.</exception>
	static void Run(string args, bool ignoreErrors = false){
		var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), args)
		{
			CreateNoWindow = true,
			UseShellExecute = false,
			RedirectStandardError = true,
			RedirectStandardOutput = true,
		};
		using var p = Process.Start(psi)!;
		var err = p.StandardError.ReadToEnd();
		p.StandardOutput.ReadToEnd();
		p.WaitForExit();
		if(p.ExitCode != 0 && !ignoreErrors) throw new InvalidOperationException($"schtasks {p.ExitCode}: {err.Trim()}");
	}
}