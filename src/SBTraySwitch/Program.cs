using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SBTraySwitch.Models;
using SBTraySwitch.Services;
using SBTraySwitch.UI;

namespace SBTraySwitch;

internal static class Program
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    [STAThread]
    private static int Main(string[] args)
    {
        AppSettings settings = SettingsStore.Load();

        if (args.Any(a => string.Equals(a, "--status", StringComparison.OrdinalIgnoreCase)))
        {
            return RunStatusQuery(settings);
        }

        string? requestedCommand = ParseCommand(args);
        string ipcCommand = requestedCommand ?? "toggle";

        using var ipc = new SingleInstanceIpc();
        if (!ipc.TryAcquirePrimaryInstance())
        {
            SingleInstanceIpc.TrySendCommand(ipcCommand);
            return 0;
        }

        WindowsNotificationIdentity.Register();

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var context = new TrayApplicationContext(settings, ipc, requestedCommand);
        Application.Run(context);
        return 0;
    }

    private static string? ParseCommand(string[] args)
    {
        foreach (string arg in args)
        {
            string normalized = arg.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "--toggle":
                    return "toggle";
                case "--headphones":
                    return "headphones";
                case "--speakers":
                    return "speakers";
                case "--settings":
                    return "settings";
                case "--exit":
                    return "exit";
            }
        }

        return null;
    }

    private static int RunStatusQuery(AppSettings settings)
    {
        bool attached = false;
        if (!Console.IsOutputRedirected)
        {
            attached = AttachConsole(AttachParentProcess);
        }

        try
        {
            TextWriter output = Console.Out;
            output.WriteLine($"SBTraySwitch Status");
            output.WriteLine($"SB Command Path : {settings.SoundBlasterDirectory}");

            bool dirOk = SoundBlasterService.VerifyDirectory(settings.SoundBlasterDirectory);
            bool comOk = SoundBlasterService.IsComDllRegistered(settings.SoundBlasterDirectory);
            output.WriteLine($"Devices DLL     : {(dirOk ? "Found" : "Missing")}");
            output.WriteLine($"COM Registered  : {(comOk ? "Yes" : "No")}");

            if (!dirOk)
            {
                output.WriteLine("Error           : Creative.Platform.Devices.dll not found.");
                return 1;
            }

            using var sb = new SoundBlasterService();
            sb.Initialize(settings.SoundBlasterDirectory, settings.LastDeviceName);

            output.WriteLine($"Devices Found   : {sb.Devices.Count}");
            foreach (SoundBlasterDevice dev in sb.Devices)
            {
                output.WriteLine($"  - {dev.DeviceName}");
            }

            if (sb.ActiveDevice == null)
            {
                output.WriteLine("Active Device   : None");
                return 2;
            }

            OutputMode mode = sb.GetCurrentOutputMode();
            bool? direct = sb.GetDirectMode();

            output.WriteLine($"Active Device   : {sb.ActiveDevice.DeviceName}");
            output.WriteLine($"Output Mode     : {mode}");
            output.WriteLine($"Direct Mode     : {(direct.HasValue ? (direct.Value ? "On" : "Off") : "N/A")}");
            output.Flush();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error           : {ex.Message}");
            return 1;
        }
        finally
        {
            _ = attached;
        }
    }
}
