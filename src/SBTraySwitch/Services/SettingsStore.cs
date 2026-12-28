using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using SBTraySwitch.Models;

namespace SBTraySwitch.Services;

public static class SettingsStore
{
    public static string SettingsDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SBTraySwitch");

    public static string SettingsFilePath { get; } = Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return new AppSettings();
            }

            using var stream = File.OpenRead(SettingsFilePath);
            var serializer = new DataContractJsonSerializer(typeof(AppSettings));
            if (serializer.ReadObject(stream) is AppSettings loaded)
            {
                loaded.Normalize();
                return loaded;
            }
        }
        catch
        {
            // Fall back to defaults on missing or corrupted config.
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        settings.Normalize();
        Directory.CreateDirectory(SettingsDirectory);

        string tempPath = SettingsFilePath + ".tmp";
        var serializer = new DataContractJsonSerializer(typeof(AppSettings));

        using (var ms = new MemoryStream())
        {
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, ownsStream: false, indent: true, indentChars: "  "))
            {
                serializer.WriteObject(writer, settings);
                writer.Flush();
            }

            File.WriteAllBytes(tempPath, ms.ToArray());
        }

        if (File.Exists(SettingsFilePath))
        {
            File.Replace(tempPath, SettingsFilePath, destinationBackupFileName: null);
        }
        else
        {
            File.Move(tempPath, SettingsFilePath);
        }
    }
}
