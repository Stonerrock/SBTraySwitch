using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using SBTraySwitch.UI;

namespace SBTraySwitch.Services;

public static class WindowsNotificationIdentity
{
    public const string AppUserModelId = "Stonerrock.SBTraySwitch";

    [DllImport("shell32.dll", SetLastError = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string appId);

    public static void Register()
    {
        try
        {
            Directory.CreateDirectory(SettingsStore.SettingsDirectory);
            string iconPath = Path.Combine(SettingsStore.SettingsDirectory, "app-icon.png");

            using (Bitmap logo = TrayIconRenderer.RenderAppLogoBitmap(128))
            {
                logo.Save(iconPath, ImageFormat.Png);
            }

            using RegistryKey? key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppUserModelId}");
            if (key != null)
            {
                key.SetValue("DisplayName", "SBTraySwitch", RegistryValueKind.String);
                key.SetValue("IconUri", iconPath, RegistryValueKind.String);
                key.SetValue("IconBackgroundColor", "0", RegistryValueKind.String);
            }

            _ = SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
        }
        catch
        {
            // Never block application startup if registry/icon registration fails.
        }
    }
}
