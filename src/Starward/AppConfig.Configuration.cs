using Microsoft.Win32;
using Starward.Features.Database;
using Starward.GameInstall;
using Starward.Helpers;
using Starward.Setup.Core;
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Vanara.PInvoke;

namespace Starward;

public static partial class AppConfig
{

    public static string? StarwardPortableLauncherExecutePath { get; private set; }

    public static string AppVersion { get; private set; }

    public const string AppName = "Starward-N";

    public const string UpdateRepositoryOwner = "CaiBai-Fish";

    public const string UpdateRepositoryName = "Starward";

    public static InstallType InstallType { get; set; }

    public static bool IsPortable => InstallType is InstallType.Portable;

    public static bool IsAppInRemovableStorage { get; private set; }

    public static string CacheFolder { get; private set; }

    public static string ConfigPath { get; private set; }

    public static string? Language { get; set; }

    public static string? UserDataFolder { get; set; }

    public static bool IsAdmin { get; private set; }

    public static bool IsWidgetProviderProcess { get; set; }

    public static string LogFile { get; private set; }




    /// <summary>
    /// 从旧版 Starward 路径迁移数据：Documents、本地缓存与注册表。
    /// 仅在目标路径不存在且旧路径存在时执行，失败不阻塞启动。
    /// </summary>
    private static void MigrateLegacyData()
    {
        try
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string oldUserData = Path.Combine(documents, "Starward");
            string newUserData = Path.Combine(documents, "Starward-N");
            if (Directory.Exists(oldUserData) && !Directory.Exists(newUserData))
            {
                CopyDirectory(oldUserData, newUserData);
            }

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string oldCache = Path.Combine(localAppData, "Starward");
            string newCache = Path.Combine(localAppData, "Starward-N");
            if (Directory.Exists(oldCache) && !Directory.Exists(newCache))
            {
                CopyDirectory(oldCache, newCache);
            }

            using RegistryKey? oldKey = Registry.CurrentUser.OpenSubKey(@"Software\Starward");
            using RegistryKey? oldDebugKey = Registry.CurrentUser.OpenSubKey(@"Software\Starward.Debug");
            using RegistryKey newKey = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N");
            using RegistryKey newDebugKey = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N.Debug");
            CopyRegistryValues(oldKey, newKey, oldUserData, newUserData);
            CopyRegistryValues(oldDebugKey, newDebugKey, oldUserData, newUserData);
        }
        catch { }
    }


    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (string dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, dir)));
        }
        foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string dest = Path.Combine(target, Path.GetRelativePath(source, file));
            if (!File.Exists(dest))
            {
                File.Copy(file, dest, false);
            }
        }
    }


    private static void CopyRegistryValues(RegistryKey? source, RegistryKey target, string oldUserData, string newUserData)
    {
        if (source is null)
        {
            return;
        }
        foreach (string name in source.GetValueNames())
        {
            if (target.GetValue(name) is not null)
            {
                continue;
            }
            object? value = source.GetValue(name);
            if (value is string text && text.StartsWith(oldUserData, StringComparison.OrdinalIgnoreCase))
            {
                value = newUserData + text[oldUserData.Length..];
            }
            if (value is not null)
            {
                target.SetValue(name, value, source.GetValueKind(name));
            }
        }
    }


    public static void CheckEnviroment()
    {
        MigrateLegacyData();
        try
        {
            AppVersion = typeof(AppConfig).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            IsAppInRemovableStorage = DriveHelper.IsDeviceRemovableOrOnUSB(AppContext.BaseDirectory);

            string? parentFolder = new DirectoryInfo(AppContext.BaseDirectory).Parent?.FullName;
            string portableExe = Path.Join(parentFolder, "Starward-N.exe");
            string portableVersion = Path.Join(parentFolder, "version.ini");

            if (Directory.Exists(parentFolder) && (File.Exists(portableExe) || File.Exists(portableVersion)))
            {
                InstallType = InstallType.Portable;
                StarwardPortableLauncherExecutePath = portableExe;
                if (!HaveWritePermission(parentFolder))
                {
                    ShowNoPermissionMessageBox(parentFolder);
                    Environment.Exit(0);
                }
            }

            if (IsAppInRemovableStorage && IsPortable)
            {
                CacheFolder = Path.Combine(parentFolder!, ".cache");
                ConfigPath = Path.Combine(parentFolder!, "config.ini");
            }
            else if (IsAppInRemovableStorage)
            {
                CacheFolder = Path.Combine(Path.GetPathRoot(AppContext.BaseDirectory)!, ".StarwardCache");
                ConfigPath = Path.Combine(CacheFolder, "config.ini");
            }
            else if (IsPortable)
            {
                CacheFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N");
                ConfigPath = Path.Combine(parentFolder!, "config.ini");
            }
            else
            {
                CacheFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Starward-N");
            }
            GameInstallEnv.CacheFolder = CacheFolder;

            string? userDataFolder = null;
            if (string.IsNullOrWhiteSpace(ConfigPath))
            {
#if DEBUG
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N.Debug");
#else
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N");
#endif
                userDataFolder = (key.GetValue("UserDataFolder") as string)?.Trim();
            }
            else if (File.Exists(ConfigPath))
            {
                string text = File.ReadAllText(ConfigPath);
                userDataFolder = Regex.Match(text, @"UserDataFolder=(.+)").Groups[1].Value.Trim();
                if (!string.IsNullOrWhiteSpace(userDataFolder) && !Path.IsPathFullyQualified(userDataFolder))
                {
                    userDataFolder = Path.GetFullPath(userDataFolder, Path.GetDirectoryName(ConfigPath)!);
                }
            }

            if (Directory.Exists(userDataFolder))
            {
                if (HaveWritePermission(userDataFolder))
                {
                    UserDataFolder = userDataFolder;
                    DatabaseService.SetDatabase(userDataFolder);
                    GameFileDatabase.SetDatabase(userDataFolder);
                    LoadConfiguration();
                }
                else
                {
                    ShowNoPermissionMessageBox(userDataFolder);
                    Environment.Exit(0);
                }
            }
        }
        catch (Exception ex)
        {
            User32.MessageBox(HWND.NULL, $"{Lang.AppConfig_AnUnknownIssueOccurredDuringInitialization}\n{ex.Message}", AppName, User32.MB_FLAGS.MB_OK);
            ClipboardHelper.SetText(ex.ToString());
            Environment.Exit(0);
        }
    }


    private static bool HaveWritePermission(string folder)
    {
        try
        {
            string random = Path.Combine(folder, Guid.CreateVersion7().ToString());
            File.WriteAllBytes(random, "Write permission test."u8);
            File.Delete(random);
            return true;
        }
        catch
        {
            return false;
        }
    }


    private static void ShowNoPermissionMessageBox(string folder)
    {
        if (IsWidgetProviderProcess)
        {
            Serilog.Log.Error("No permission to folder: {Folder}", folder);
            return;
        }
        User32.MessageBox(HWND.NULL, $"{Lang.NoPermissionWindow_NoPermissionToFolderRestartOrClose}\n{folder}", AppName, User32.MB_FLAGS.MB_OK);
    }



    public static string? GetConfiguredLanguage()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ConfigPath))
            {
#if DEBUG
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Starward-N.Debug");
#else
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Starward-N");
#endif
                string? lang = (key?.GetValue("Language") as string)?.Trim();
                return string.IsNullOrWhiteSpace(lang) ? null : lang;
            }
            if (File.Exists(ConfigPath))
            {
                string text = File.ReadAllText(ConfigPath);
                string lang = Regex.Match(text, @"Language=(.+)").Groups[1].Value.Trim();
                return string.IsNullOrWhiteSpace(lang) ? null : lang;
            }
        }
        catch { }
        return null;
    }


    public static void SetLanguage(string? lang)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(lang))
            {
                var info = new CultureInfo(lang);
                CultureInfo.CurrentUICulture = info;
                CultureInfo.DefaultThreadCurrentUICulture = info;
                Language = lang;
            }
            else
            {
                CultureInfo.CurrentUICulture = CultureInfo.InstalledUICulture;
                CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InstalledUICulture;
                Language = null;
            }
        }
        catch { }
    }


    public static void LoadConfiguration()
    {
        try
        {
            Directory.CreateDirectory(CacheFolder);
            FileCache.Initialize(Path.Combine(CacheFolder, "cache"));
            var webviewFolder = Path.Combine(CacheFolder, "webview");
            Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", webviewFolder, EnvironmentVariableTarget.Process);

            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            IsAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);

            if (string.IsNullOrWhiteSpace(ConfigPath))
            {
                LoadConfigurationFromRegistry();
            }
            else
            {
                LoadConfigurationFromConfigFile(ConfigPath);
            }
        }
        catch { }
    }


    private static void LoadConfigurationFromConfigFile(string path)
    {
        if (File.Exists(path))
        {
            string text = File.ReadAllText(path);
            string lang = Regex.Match(text, @"Language=(.+)").Groups[1].Value.Trim();
            SetLanguage(lang);
        }
    }


    private static void LoadConfigurationFromRegistry()
    {
#if DEBUG
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N.Debug");
#else
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N");
#endif
        string? lang = (key.GetValue("Language") as string)?.Trim();
        SetLanguage(lang);
    }


    public static void SaveConfiguration()
    {
        if (string.IsNullOrWhiteSpace(ConfigPath))
        {
            SaveConfigurationToRegistry();
        }
        else
        {
            SaveConfigurationToConfigFile();
        }
    }


    private static void SaveConfigurationToRegistry()
    {
        try
        {
#if DEBUG
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N.Debug");
#else
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Starward-N");
#endif
            if (!string.IsNullOrWhiteSpace(Language))
            {
                key.SetValue("Language", Language);
            }
            else
            {
                key.DeleteValue("Language", false);
            }
            if (!string.IsNullOrWhiteSpace(UserDataFolder))
            {
                string dataFolder = UserDataFolder;
                string? parentFolder = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrWhiteSpace(parentFolder) && UserDataFolder.StartsWith(parentFolder))
                {
                    dataFolder = Path.GetRelativePath(parentFolder, UserDataFolder);
                }
                key.SetValue("UserDataFolder", dataFolder);
            }
            else
            {
                key.DeleteValue("UserDataFolder", false);
            }
        }
        catch { }
    }


    private static void SaveConfigurationToConfigFile()
    {
        try
        {
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(UserDataFolder))
            {
                string dataFolder = UserDataFolder;
                string? parentFolder = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrWhiteSpace(parentFolder) && UserDataFolder.StartsWith(parentFolder))
                {
                    dataFolder = Path.GetRelativePath(parentFolder, UserDataFolder);
                }
                sb.AppendLine($"Language={Language}");
                sb.AppendLine($"UserDataFolder={dataFolder}");
            }
            else
            {
                sb.AppendLine($"Language={Language}");
                sb.AppendLine($"UserDataFolder=");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath, sb.ToString());
        }
        catch { }
    }



}
