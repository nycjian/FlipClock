using System.IO;
using System.Text.Json;

namespace FlipClock.Core;

/// <summary>用户设置，保存在 %APPDATA%\FlipClock\settings.json。</summary>
public sealed class Settings
{
    public const double MinScale = 0.5, MaxScale = 1.0;
    public const double MinBrightness = 0.2, MaxBrightness = 1.0;
    public const string DefaultFontFamily = "Segoe UI";

    public bool Use24Hour { get; set; } = true;
    public bool ShowSeconds { get; set; }
    public string FontFamily { get; set; } = DefaultFontFamily;
    public double Scale { get; set; } = 1.0;
    public double Brightness { get; set; } = 1.0;
    public bool BurnInShift { get; set; }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FlipClock", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static Settings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (File.Exists(path))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonOptions);
                if (s is not null) return s.Normalize();
            }
        }
        catch
        {
            // 文件损坏或无法读取时回退默认值
        }
        return new Settings();
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Normalize(), JsonOptions));
        File.Move(tmp, path, overwrite: true);
    }

    public Settings Normalize()
    {
        FontFamily = string.IsNullOrWhiteSpace(FontFamily) ? DefaultFontFamily : FontFamily.Trim();
        Scale = Clamp(Scale, MinScale, MaxScale, 1.0);
        Brightness = Clamp(Brightness, MinBrightness, MaxBrightness, 1.0);
        return this;
    }

    public Settings Clone() => (Settings)MemberwiseClone();

    private static double Clamp(double v, double min, double max, double fallback)
        => double.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;
}
