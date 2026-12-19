using System.IO;
using System.Windows;
using FlipClock.Core;

namespace FlipClock;

public partial class App : Application
{
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, ex) =>
        {
            LogError(ex.Exception);
            ex.Handled = true;
            Shutdown(1); // 屏保出错时绝不能卡在黑屏上
        };

        var (mode, hwnd) = ScreenSaverArgs.Parse(e.Args);
        var settings = Settings.Load();

        switch (mode)
        {
            case Mode.Show:
                _mutex = new Mutex(true, @"Local\FlipClock.ScreenSaver", out var created);
                if (!created) { Shutdown(); return; }
                ScreenSaverWindow.ShowOnAllScreens(settings, () => Shutdown());
                break;

            case Mode.Preview:
                if (!PreviewHost.Attach(hwnd, settings)) Shutdown();
                break;

            default:
                var w = new SettingsWindow(settings, hwnd);
                w.Closed += (_, _) => Shutdown();
                w.Show();
                break;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.Dispose();
        base.OnExit(e);
    }

    private static void LogError(Exception ex)
    {
        try
        {
            var dir = Path.GetDirectoryName(Settings.DefaultPath)!;
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "error.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n\r\n");
        }
        catch { /* 忽略日志失败 */ }
    }
}
