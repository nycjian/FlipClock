using System.Globalization;

namespace FlipClock.Core;

/// <summary>屏保运行模式。</summary>
public enum Mode
{
    /// <summary>设置窗口（/c 或无参数）。</summary>
    Settings,
    /// <summary>全屏运行（/s）。</summary>
    Show,
    /// <summary>嵌入屏保设置对话框的小预览（/p HWND）。</summary>
    Preview,
}

/// <summary>解析 Windows 传给 .scr 的命令行参数。</summary>
public static class ScreenSaverArgs
{
    public static (Mode Mode, IntPtr Hwnd) Parse(string[]? args)
    {
        if (args is null || args.Length == 0)
            return (Mode.Settings, IntPtr.Zero);

        var first = args[0].Trim();
        if (first.Length < 2 || (first[0] != '/' && first[0] != '-'))
            return (Mode.Settings, IntPtr.Zero);

        var flag = char.ToLowerInvariant(first[1]);
        string? rest = first.Length > 2 ? first[2..].TrimStart(':', ' ') : null;
        if (string.IsNullOrEmpty(rest) && args.Length > 1)
            rest = args[1].Trim();

        var hwnd = long.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0
            ? new IntPtr(v)
            : IntPtr.Zero;

        return flag switch
        {
            's' => (Mode.Show, IntPtr.Zero),
            'p' when hwnd != IntPtr.Zero => (Mode.Preview, hwnd),
            'c' => (Mode.Settings, hwnd),
            _ => (Mode.Settings, IntPtr.Zero),
        };
    }
}
