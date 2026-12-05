using System;
using System.IO;
using System.Text.Json;

namespace OsuChokeTracker;

public static class SettingsStore
{
    private static string GetPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string folder = Path.Combine(appData, "OsuChokeTracker");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "settings.json");
    }

    public static AppSettings Load()
    {
        string path = GetPath();
        if (!File.Exists(path))
        {
            return new AppSettings();
        }
        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        string json = JsonSerializer.Serialize(settings);
        File.WriteAllText(GetPath(), json);
    }
}