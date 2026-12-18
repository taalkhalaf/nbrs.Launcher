using System;
using System.IO;
using System.Windows;

namespace nbrs.Launcher;

public partial class App : Application
{
    private static string CrashLogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "nbrs", "nbrs.Launcher", "logs", "crash.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            WriteCrashLog(ex.ExceptionObject.ToString() ?? "Unknown error");

        DispatcherUnhandledException += (_, ex) =>
        {
            WriteCrashLog(ex.Exception.ToString());
            ex.Handled = true;
            Shutdown();
        };

        base.OnStartup(e);
    }

    private static void WriteCrashLog(string message)
    {
        try
        {
            var dir = Path.GetDirectoryName(CrashLogPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(CrashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{message}\n\n");
        }
        catch { }
    }
}
