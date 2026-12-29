using System.Globalization;
using SBTraySwitch.Models;

namespace SBTraySwitch.Localization;

public static class Strings
{
    private static bool _isGerman = DetectGerman();

    public static bool IsGerman => _isGerman;

    public static void SetLanguage(AppLanguage language)
    {
        _isGerman = language switch
        {
            AppLanguage.De => true,
            AppLanguage.En => false,
            _ => DetectGerman()
        };
    }

    private static bool DetectGerman()
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", System.StringComparison.OrdinalIgnoreCase);
    }

    public static string AppName => "SBTraySwitch";

    public static string Headphones => _isGerman ? "Kopfhörer" : "Headphones";
    public static string Speakers => _isGerman ? "Lautsprecher" : "Speakers";
    public static string Unknown => _isGerman ? "Unbekannt" : "Unknown";
    public static string Disconnected => _isGerman ? "Nicht verbunden" : "Disconnected";
    public static string DirectModeBadge => "Direct Mode";

    public static string MenuReconnect => _isGerman ? "Gerät neu verbinden" : "Reconnect Device";
    public static string MenuSettings => _isGerman ? "Einstellungen..." : "Settings...";
    public static string MenuExit => _isGerman ? "Beenden" : "Exit";
    public static string MenuNoDevice => _isGerman ? "Kein Gerät gefunden" : "No device found";

    public static string TooltipFormat(string deviceName, string mode)
        => $"SBTraySwitch – {deviceName}: {mode}";

    public static string TooltipError(string message)
        => $"SBTraySwitch – {Disconnected}: {message}";

    public static string NotificationTitle => "SBTraySwitch";
    public static string NotificationSwitched(string mode, bool directModeActive)
        => directModeActive ? $"{mode} ({DirectModeBadge})" : mode;

    // Settings dialog
    public static string SettingsTitle => _isGerman ? "SBTraySwitch – Einstellungen" : "SBTraySwitch – Settings";
    public static string GroupGeneral => _isGerman ? "Allgemein" : "General";
    public static string LabelLanguage => _isGerman ? "Sprache:" : "Language:";
    public static string LanguageAuto => _isGerman ? "Automatisch (System)" : "Auto (System)";
    public static string LanguageDe => "Deutsch";
    public static string LanguageEn => "English";
    public static string CheckAutostart => _isGerman ? "Mit Windows starten (im Tray)" : "Start with Windows (in tray)";
    public static string LabelNotification => _isGerman ? "Einblendung beim Umschalten:" : "Notification on switch:";
    public static string NotificationOff => _isGerman ? "Aus" : "Off";
    public static string NotificationOsd => _isGerman ? "OSD-Einblendung" : "OSD Overlay";
    public static string NotificationBalloon => _isGerman ? "Windows-Benachrichtigung" : "Windows Notification";
    public static string ButtonTest => _isGerman ? "Test" : "Test";

    public static string GroupDirectMode => _isGerman ? "Direct Mode" : "Direct Mode";
    public static string CheckManageDirectMode => _isGerman ? "Direct Mode automatisch steuern" : "Manage Direct Mode automatically";
    public static string CheckHeadphonesDirect => _isGerman ? "Kopfhörer: Direct Mode aktiv" : "Headphones: Direct Mode enabled";
    public static string CheckSpeakersDirect => _isGerman ? "Lautsprecher: Direct Mode aktiv" : "Speakers: Direct Mode enabled";

    public static string GroupHotKey => _isGerman ? "Globaler Hotkey" : "Global Hotkey";
    public static string CheckEnableHotKey => _isGerman ? "Globalen Hotkey aktivieren" : "Enable global hotkey";
    public static string LabelHotKey => _isGerman ? "Tastenkombination:" : "Shortcut:";
    public static string HotKeyPlaceholder => _isGerman ? "Drücke eine Tastenkombination (Entf/Esc löscht)" : "Press shortcut (Del/Esc to clear)";
    public static string HotKeyNone => _isGerman ? "Nicht festgelegt" : "Not set";
    public static string HotKeyRegisterFailed => _isGerman
        ? "Der globale Hotkey konnte nicht registriert werden. Möglicherweise wird er bereits von einem anderen Programm verwendet."
        : "The global hotkey could not be registered. It may already be in use by another application.";

    public static string GroupDevice => _isGerman ? "Gerät && Sound Blaster Command" : "Device && Sound Blaster Command";
    public static string LabelDevice => _isGerman ? "Gerät:" : "Device:";
    public static string ButtonRefresh => _isGerman ? "Aktualisieren" : "Refresh";
    public static string LabelSbPath => _isGerman ? "SB-Command-Ordner:" : "SB Command folder:";
    public static string ButtonBrowse => _isGerman ? "Durchsuchen..." : "Browse...";
    public static string BrowseDialogDescription => _isGerman
        ? "Wähle den Installationsordner von Creative Sound Blaster Command aus"
        : "Select the Creative Sound Blaster Command installation folder";
    public static string DllStatusOk => _isGerman
        ? "Creative-DLL gefunden und COM-Komponente registriert."
        : "Creative DLL found and COM component registered.";
    public static string DllStatusNotRegistered => _isGerman
        ? "Creative-DLL gefunden, aber SndCrUSB.dll ist nicht registriert."
        : "Creative DLL found, but SndCrUSB.dll is not registered.";
    public static string DllStatusMissing => _isGerman
        ? "Creative.Platform.Devices.dll wurde in diesem Ordner nicht gefunden."
        : "Creative.Platform.Devices.dll was not found in this folder.";
    public static string ButtonRegisterDll => _isGerman ? "DLL registrieren (Admin)" : "Register DLL (Admin)";
    public static string RegisterDllSuccess => _isGerman
        ? "SndCrUSB.dll wurde erfolgreich registriert."
        : "SndCrUSB.dll was registered successfully.";
    public static string RegisterDllFailed => _isGerman
        ? "Die Registrierung von SndCrUSB.dll ist fehlgeschlagen."
        : "Failed to register SndCrUSB.dll.";

    public static string ButtonSave => _isGerman ? "Speichern" : "Save";
    public static string ButtonCancel => _isGerman ? "Abbrechen" : "Cancel";

    public static string ErrorSwitchFailed => _isGerman
        ? "Ausgang konnte nicht umgeschaltet werden"
        : "Failed to switch output";
    public static string ErrorConnectFailed => _isGerman
        ? "Verbindung zum Sound Blaster Gerät fehlgeschlagen"
        : "Failed to connect to Sound Blaster device";
    public static string HintLeftClick => _isGerman
        ? "Linksklick: Umschalten | Rechtsklick: Menü"
        : "Left-click: Toggle | Right-click: Menu";

    public static string ModeDisplayName(OutputMode mode) => mode switch
    {
        OutputMode.Headphones => Headphones,
        OutputMode.Speakers => Speakers,
        _ => Unknown
    };
}
