using System.IO;
using System.Text.Json;
using SoloVoice.Dsp;

namespace SoloVoice.Services;

public sealed class SavedAppData
{
    public FilterSettings Settings { get; set; } = new();
    public NeuralVoiceEnrollment Enrollment { get; set; } = new();
}

public static class AppStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false // Compact fast save for neural enrollment arrays
    };

    private static string GetStoragePath()
    {
        try
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                string dir = Path.Combine(localAppData, "SoloVoice");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "solovoice_tse_v2.json");
            }
        }
        catch { }

        return Path.Combine(AppContext.BaseDirectory, "solovoice_tse_v2.json");
    }

    public static SavedAppData Load()
    {
        try
        {
            string path = GetStoragePath();
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<SavedAppData>(json, JsonOptions);
                if (loaded != null)
                    return loaded;
            }
        }
        catch { }

        return new SavedAppData();
    }

    public static void Save(FilterSettings settings, NeuralVoiceEnrollment enrollment)
    {
        try
        {
            string path = GetStoragePath();
            var data = new SavedAppData
            {
                Settings = settings.Clone(),
                Enrollment = enrollment.Clone()
            };
            string json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch { }
    }

    public static void DeleteSavedFiles()
    {
        try
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                string dir = Path.Combine(localAppData, "SoloVoice");
                if (Directory.Exists(dir))
                {
                    foreach (string file in Directory.GetFiles(dir, "*.json"))
                        File.Delete(file);
                }
            }
        }
        catch { }

        try
        {
            string fallback = Path.Combine(AppContext.BaseDirectory, "solovoice_tse_v2.json");
            if (File.Exists(fallback))
                File.Delete(fallback);
        }
        catch { }
    }
}
