using System.Globalization;

namespace FlipClock.Core;

public readonly record struct ClockText(string Hour, string Minute, string Second, string AmPm);

public static class TimeFormat
{
    public static ClockText Format(DateTime t, bool use24Hour)
    {
        var inv = CultureInfo.InvariantCulture;
        var minute = t.Minute.ToString("00", inv);
        var second = t.Second.ToString("00", inv);
        if (use24Hour)
            return new ClockText(t.Hour.ToString("00", inv), minute, second, "");

        var h = t.Hour % 12;
        if (h == 0) h = 12;
        return new ClockText(h.ToString(inv), minute, second, t.Hour < 12 ? "AM" : "PM");
    }
}
