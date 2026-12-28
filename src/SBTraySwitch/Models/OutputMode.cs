namespace SBTraySwitch.Models;

public enum OutputMode : uint
{
    Unknown = 0U,
    Speakers = 2U,
    Headphones = 4U
}

public enum NotificationStyle
{
    Off = 0,
    Osd = 1,
    WindowsBalloon = 2
}

public enum AppLanguage
{
    Auto = 0,
    De = 1,
    En = 2
}
