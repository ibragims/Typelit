using System.Diagnostics;
using System.Security;
using Microsoft.Win32;

namespace Typelit;

static class AdminTask
{
    const string MarkerKey = @"Software\IbraGims\Typelit";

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

    public static void Install(string user)
    {
        var file = Path.Combine(Path.GetTempPath(), $"typelit-task-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, Xml(user, Environment.ProcessPath!), System.Text.Encoding.Unicode);
            Run($"/Create /F /TN \"{AdminStart.TaskName}\" /XML \"{file}\"");
        }
        finally { File.Delete(file); }
        using var k = Registry.LocalMachine.CreateSubKey(MarkerKey);
        k.SetValue("AdminStart", 1, RegistryValueKind.DWord);
        Log.Write($"admin task installed for {user}");
    }

    public static void Remove()
    {
        Run($"/Delete /F /TN \"{AdminStart.TaskName}\"", ignoreErrors: true);
        using var k = Registry.LocalMachine.OpenSubKey(MarkerKey, true);
        k?.DeleteValue("AdminStart", false);
    }

    static void Run(string args, bool ignoreErrors = false)
    {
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
        if (p.ExitCode != 0 && !ignoreErrors) throw new InvalidOperationException($"schtasks {p.ExitCode}: {err.Trim()}");
    }
}
