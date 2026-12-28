using System.Runtime.Serialization;
using System.Windows.Forms;

namespace SBTraySwitch.Models;

[DataContract]
public sealed class AppSettings
{
    public const string DefaultSoundBlasterDirectory = @"C:\Program Files (x86)\Creative\Sound Blaster Command\";

    // Win32 modifiers: MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004
    public const uint DefaultHotKeyModifiers = 0x0002U | 0x0004U;
    public const int DefaultHotKeyKey = (int)Keys.L;

    [DataMember]
    public string SoundBlasterDirectory { get; set; } = DefaultSoundBlasterDirectory;

    [DataMember]
    public string LastDeviceName { get; set; } = string.Empty;

    [DataMember]
    public AppLanguage Language { get; set; } = AppLanguage.Auto;

    [DataMember]
    public NotificationStyle NotificationStyle { get; set; } = NotificationStyle.Osd;

    [DataMember]
    public bool ManageDirectMode { get; set; }

    [DataMember]
    public bool HeadphonesDirectMode { get; set; }

    [DataMember]
    public bool SpeakersDirectMode { get; set; }

    [DataMember]
    public bool HotKeyEnabled { get; set; }

    [DataMember]
    public uint HotKeyModifiers { get; set; } = DefaultHotKeyModifiers;

    [DataMember]
    public int HotKeyKey { get; set; } = DefaultHotKeyKey;

    public AppSettings Clone()
    {
        return new AppSettings
        {
            SoundBlasterDirectory = SoundBlasterDirectory,
            LastDeviceName = LastDeviceName,
            Language = Language,
            NotificationStyle = NotificationStyle,
            ManageDirectMode = ManageDirectMode,
            HeadphonesDirectMode = HeadphonesDirectMode,
            SpeakersDirectMode = SpeakersDirectMode,
            HotKeyEnabled = HotKeyEnabled,
            HotKeyModifiers = HotKeyModifiers,
            HotKeyKey = HotKeyKey
        };
    }

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(SoundBlasterDirectory))
        {
            SoundBlasterDirectory = DefaultSoundBlasterDirectory;
        }

        if (LastDeviceName == null)
        {
            LastDeviceName = string.Empty;
        }
    }
}
