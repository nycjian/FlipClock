using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using FlipClock.Controls;
using FlipClock.Core;

namespace FlipClock;

/// <summary>一个显示器上的全屏屏保窗口。</summary>
public sealed class ScreenSaverWindow : Window
{
    private const double MoveThreshold = 10;
    private readonly NativeMethods.RECT _bounds;
    private readonly Action _requestExit;
    private Point? _mouseStart;

    private ScreenSaverWindow(NativeMethods.RECT bounds, Settings settings, Action requestExit)
    {
        _bounds = bounds;
        _requestExit = requestExit;

        Title = "翻翻时钟";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.None;
        WindowStartupLocation = WindowStartupLocation.Manual;
        // 先给一个大致位置，SourceInitialized 后按物理像素精确放置
        Left = bounds.Left; Top = bounds.Top; Width = bounds.Width; Height = bounds.Height;
        Content = new ClockView(settings);

        SourceInitialized += (_, _) => Place();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Place);
    }

    /// <summary>在每个显示器上打开一个屏保窗口；任一窗口收到输入即全部关闭并调用 onExit。</summary>
    public static IReadOnlyList<Window> ShowOnAllScreens(Settings settings, Action onExit)
    {
        var windows = new List<Window>();
        var done = false;
        void ExitAll()
        {
            if (done) return;
            done = true;
            foreach (var w in windows) w.Close();
            onExit();
        }

        foreach (var rect in NativeMethods.GetMonitorRects())
        {
            var w = new ScreenSaverWindow(rect, settings, ExitAll);
            windows.Add(w);
            w.Show();
        }
        if (windows.Count == 0) { onExit(); return windows; }
        windows[0].Activate();
        return windows;
    }

    private void Place()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, _bounds.Left, _bounds.Top, _bounds.Width, _bounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    protected override void OnKeyDown(KeyEventArgs e) { e.Handled = true; _requestExit(); }
    protected override void OnMouseDown(MouseButtonEventArgs e) { e.Handled = true; _requestExit(); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; _requestExit(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (_mouseStart is not { } start) { _mouseStart = p; return; }
        if (Math.Abs(p.X - start.X) > MoveThreshold || Math.Abs(p.Y - start.Y) > MoveThreshold)
            _requestExit();
    }
}
