using Microsoft.Win32;

namespace Starward.Setup.Services;

public static class RegistryHelper
{

    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Starward-N";

    private const string LegacyUninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Starward";


    public static void WriteUninstallInfo(string folder, string version, long size)
    {
        string exe = Path.Combine(folder, "Starward-N.exe");
        string setupExe = Path.Combine(folder, "Starward.Setup.exe");
        Registry.LocalMachine.DeleteSubKeyTree(LegacyUninstallKey, false);
        using var subkey = Registry.LocalMachine.CreateSubKey(UninstallKey);
        subkey.SetValue("Publisher", "CaiBaiFish", RegistryValueKind.String);
        subkey.SetValue("DisplayName", "Starward-N", RegistryValueKind.String);
        subkey.SetValue("DisplayIcon", exe, RegistryValueKind.String);
        subkey.SetValue("DisplayVersion", version, RegistryValueKind.String);
        subkey.SetValue("InstallLocation", folder, RegistryValueKind.String);
        subkey.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
        subkey.SetValue("InstallDate", $"{DateTime.Now:yyyyMMdd}", RegistryValueKind.String);
        subkey.SetValue("UninstallString", $"\"{setupExe}\" uninstall", RegistryValueKind.String);
        subkey.SetValue("QuietUninstallString", $"\"{setupExe}\" uninstall /S", RegistryValueKind.String);
    }


    public static void DeleteUninstallInfo()
    {
        Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false);
        Registry.LocalMachine.DeleteSubKeyTree(LegacyUninstallKey, false);
    }


    public static void WriteUrlProtocol(string folder)
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Starward", false);
        Registry.SetValue(@"HKEY_LOCAL_MACHINE\Software\Classes\Starward", "", "URL:Starward-N Protocol");
        Registry.SetValue(@"HKEY_LOCAL_MACHINE\Software\Classes\Starward", "URL Protocol", "");
        Registry.SetValue(@"HKEY_LOCAL_MACHINE\Software\Classes\Starward\DefaultIcon", "", "Starward-N.exe,1");
        Registry.SetValue(@"HKEY_LOCAL_MACHINE\Software\Classes\Starward\Shell\Open\Command", "", $"""
            "{Path.Combine(folder, "Starward-N.exe")}" "%1"
            """);
    }


    public static void DeleteUrlProtocol()
    {
        Registry.LocalMachine.DeleteSubKeyTree(@"Software\Classes\Starward", false);
    }


    public static string? GetInstallLocation()
    {
        using var subkey = Registry.LocalMachine.OpenSubKey(UninstallKey);
        if (subkey?.GetValue("InstallLocation") as string is string folder)
        {
            return folder;
        }
        using var legacy = Registry.LocalMachine.OpenSubKey(LegacyUninstallKey);
        return legacy?.GetValue("InstallLocation") as string;
    }


    public static void DeleteRegistrySetting()
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Starward-N", false);
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Starward", false);
    }

}
