using System.Text.Json;
using System.Text.Json.Serialization;

namespace Welcome.Core;

/// <summary>Reads and writes the settings and the small state file (date of the last greeting).</summary>
public static class JsonFiles
{
    public const long MaxBytes = 64 * 1024;

    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Loads settings. A missing file gives the defaults. A file that is too large or can't be read is
    /// renamed to settings.json.bad (so the next save doesn't silently replace something the user may want back)
    /// and the defaults are used.</summary>
    public static Settings LoadSettings(string path)
    {
        if (!File.Exists(path)) return new Settings();
        try
        {
            if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("settings file too large");
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Options);
            if (s == null) throw new InvalidDataException("empty settings");
            return s.Normalized();
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or NotSupportedException)
        {
            try { File.Move(path, path + ".bad", overwrite: true); } catch (IOException) { }
            return new Settings();
        }
    }

    public static void SaveSettings(string path, Settings s) => WriteAtomic(path, JsonSerializer.Serialize(s.Normalized(), Options));

    public static DateOnly? LoadLastShown(string path)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > 1024) return null;
            var text = File.ReadAllText(path).Trim();
            return DateOnly.TryParseExact(text, "yyyy-MM-dd", out var d) ? d : null;
        }
        catch (IOException) { return null; }
    }

    public static void SaveLastShown(string path, DateOnly day) => WriteAtomic(path, day.ToString("yyyy-MM-dd"));

    private static void WriteAtomic(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, text);
        File.Move(tmp, path, overwrite: true);
    }
}
