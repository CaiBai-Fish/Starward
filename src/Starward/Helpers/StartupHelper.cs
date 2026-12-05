using Microsoft.Win32;

namespace Starward.Helpers;

/// <summary>
/// 开机自启与静默启动的注册表管理（HKCU Run）。
/// </summary>
public static class StartupHelper
{

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private const string ValueName = "Starward-N";


    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is string;
        }
        catch
        {
            return false;
        }
    }


    public static void SetEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
        if (enabled)
        {
            key.SetValue(ValueName, BuildCommand());
        }
        else
        {
            key.DeleteValue(ValueName, false);
        }
    }


    /// <summary>
    /// 静默启动设置变化时刷新启动命令。
    /// </summary>
    public static void Refresh()
    {
        if (IsEnabled())
        {
            SetEnabled(true);
        }
    }


    private static string BuildCommand()
    {
        string command = $"\"{AppConfig.StarwardExecutePath}\"";
        if (AppConfig.SilentStart)
        {
            command += " --hide";
        }
        return command;
    }

}
