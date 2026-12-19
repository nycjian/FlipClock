using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using FlipClock.Controls;
using FlipClock.Core;

namespace FlipClock;

/// <summary>把时钟嵌入「屏幕保护程序设置」对话框里的小预览窗口（/p HWND）。</summary>
internal static class PreviewHost
{
    private static HwndSource? _source;
    private static DispatcherTimer? _watch;

    public static bool Attach(IntPtr parent, Settings settings)
    {
        if (!NativeMethods.IsWindow(parent)) return false;
        NativeMethods.GetClientRect(parent, out var rc);

        var p = new HwndSourceParameters("FlipClockPreview", Math.Max(1, rc.Width), Math.Max(1, rc.Height))
        {
            ParentWindow = parent,
            WindowStyle = NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE | NativeMethods.WS_CLIPCHILDREN,
            PositionX = 0,
            PositionY = 0,
        };
        _source = new HwndSource(p) { RootVisual = new ClockView(settings) };
        _source.AddHook((IntPtr _, int msg, IntPtr _, IntPtr _, ref bool _) =>
        {
            if (msg == NativeMethods.WM_DESTROY) Exit();
            return IntPtr.Zero;
        });

        // 父窗口被关闭/切换屏保时退出
        _watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _watch.Tick += (_, _) => { if (!NativeMethods.IsWindow(parent)) Exit(); };
        _watch.Start();
        return true;
    }

    private static void Exit()
    {
        _watch?.Stop();
        Application.Current?.Dispatcher.BeginInvoke(() => Application.Current.Shutdown());
    }
}
