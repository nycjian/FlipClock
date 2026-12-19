using FlipClock.Core;
using Xunit;

namespace FlipClock.Tests;

public class ScreenSaverArgsTests
{
    [Theory]
    [InlineData(new string[0], Mode.Settings, 0)]
    [InlineData(new[] { "/s" }, Mode.Show, 0)]
    [InlineData(new[] { "/S" }, Mode.Show, 0)]
    [InlineData(new[] { "-s" }, Mode.Show, 0)]
    [InlineData(new[] { "/p", "123" }, Mode.Preview, 123)]
    [InlineData(new[] { "/p:123" }, Mode.Preview, 123)]
    [InlineData(new[] { "/P123" }, Mode.Preview, 123)]
    [InlineData(new[] { "/p" }, Mode.Settings, 0)]
    [InlineData(new[] { "/p", "abc" }, Mode.Settings, 0)]
    [InlineData(new[] { "/c" }, Mode.Settings, 0)]
    [InlineData(new[] { "/c:456" }, Mode.Settings, 456)]
    [InlineData(new[] { "/C", "456" }, Mode.Settings, 456)]
    [InlineData(new[] { "foo" }, Mode.Settings, 0)]
    [InlineData(new[] { "/x" }, Mode.Settings, 0)]
    public void Parse(string[] args, Mode mode, long hwnd)
    {
        var (m, h) = ScreenSaverArgs.Parse(args);
        Assert.Equal(mode, m);
        Assert.Equal(hwnd, h.ToInt64());
    }

    [Fact]
    public void ParseNull() => Assert.Equal(Mode.Settings, ScreenSaverArgs.Parse(null).Mode);
}

public class TimeFormatTests
{
    [Theory]
    [InlineData(0, 5, true, "00", "05", "")]
    [InlineData(9, 30, true, "09", "30", "")]
    [InlineData(23, 59, true, "23", "59", "")]
    [InlineData(0, 0, false, "12", "00", "AM")]
    [InlineData(9, 7, false, "9", "07", "AM")]
    [InlineData(12, 0, false, "12", "00", "PM")]
    [InlineData(13, 45, false, "1", "45", "PM")]
    [InlineData(23, 59, false, "11", "59", "PM")]
    public void Format(int h, int m, bool use24, string hour, string minute, string ampm)
    {
        var t = TimeFormat.Format(new DateTime(2026, 12, 18, h, m, 7), use24);
        Assert.Equal(hour, t.Hour);
        Assert.Equal(minute, t.Minute);
        Assert.Equal("07", t.Second);
        Assert.Equal(ampm, t.AmPm);
    }
}

public class SettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "FlipClockTests_" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "sub", "settings.json");

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void MissingFileGivesDefaults()
    {
        var s = Settings.Load(FilePath);
        Assert.True(s.Use24Hour);
        Assert.False(s.ShowSeconds);
        Assert.Equal(Settings.DefaultFontFamily, s.FontFamily);
        Assert.Equal(1.0, s.Scale);
        Assert.Equal(1.0, s.Brightness);
        Assert.False(s.BurnInShift);
    }

    [Fact]
    public void RoundTrip()
    {
        new Settings { Use24Hour = false, ShowSeconds = true, FontFamily = "Consolas", Scale = 0.75, Brightness = 0.4, BurnInShift = true }.Save(FilePath);
        var s = Settings.Load(FilePath);
        Assert.False(s.Use24Hour);
        Assert.True(s.ShowSeconds);
        Assert.Equal("Consolas", s.FontFamily);
        Assert.Equal(0.75, s.Scale);
        Assert.Equal(0.4, s.Brightness);
        Assert.True(s.BurnInShift);
    }

    [Theory]
    [InlineData("", Settings.DefaultFontFamily)]
    [InlineData("   ", Settings.DefaultFontFamily)]
    [InlineData("  Consolas  ", "Consolas")]
    public void FontFamilyNormalize(string input, string expected)
    {
        var s = new Settings { FontFamily = input }.Normalize();
        Assert.Equal(expected, s.FontFamily);
    }

    [Fact]
    public void CorruptFileFallsBack()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        Assert.True(Settings.Load(FilePath).Use24Hour);
    }

    [Theory]
    [InlineData(5.0, 0.0, 1.0, 0.2)]
    [InlineData(0.1, 3.0, 0.5, 1.0)]
    [InlineData(double.NaN, double.PositiveInfinity, 1.0, 1.0)]
    public void Clamp(double scale, double bri, double expScale, double expBri)
    {
        var s = new Settings { Scale = scale, Brightness = bri }.Normalize();
        Assert.Equal(expScale, s.Scale);
        Assert.Equal(expBri, s.Brightness);
    }
}
