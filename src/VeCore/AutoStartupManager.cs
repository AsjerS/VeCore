using Microsoft.Win32;
using Microsoft.Win32.TaskScheduler;

namespace VeCore;

public static class AutoStartupManager<TAppInfo>
    where TAppInfo : IAppInfo
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsEnabled()
    {
        if (TAppInfo.RequiresElevation)
        {
            using var ts = new TaskService();
            return ts.GetTask(TAppInfo.Name) is not null;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(TAppInfo.Name) is not null;
    }

    public static void SetEnabled(bool enable)
    {
        if (TAppInfo.RequiresElevation)
        {
            using var ts = new TaskService();

            if (enable)
            {
                var td = ts.NewTask();

                td.Principal.RunLevel = TaskRunLevel.Highest;
                td.Settings.DisallowStartIfOnBatteries = false;
                td.Settings.StopIfGoingOnBatteries = false;
                td.Settings.ExecutionTimeLimit = TimeSpan.Zero;
                td.Triggers.Add(new LogonTrigger());
                td.Actions.Add(new ExecAction($"\"{Environment.ProcessPath}\""));

                ts.RootFolder.RegisterTaskDefinition(TAppInfo.Name, td);
            }
            else
            {
                ts.RootFolder.DeleteTask(TAppInfo.Name, exceptionOnNotExists: false);
            }

            return;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);

        if (enable)
            key?.SetValue(TAppInfo.Name, $"\"{Environment.ProcessPath}\"");
        else
            key?.DeleteValue(TAppInfo.Name, throwOnMissingValue: false);
    }
}
