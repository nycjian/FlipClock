using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using FlipClock.Core;
using Microsoft.Win32;

namespace FlipClock.Controls;

/// <summary>完整时钟画面：黑底 + 时/分（/秒）卡片 + 亮度遮罩 + 防烧屏微移。</summary>
public sealed class ClockView : Grid
{
    private readonly Settings _s;
    private readonly FlipCard _hour = new(), _minute = new(), _second = new();
    private readonly StackPanel _row;
    private readonly TranslateTransform _shift = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer _shiftTimer = new() { Interval = TimeSpan.FromSeconds(60) };
    private readonly Random _rnd = new();

    public ClockView(Settings settings)
    {
        _s = settings.Clone().Normalize();
        Background = Brushes.Black;
        ClipToBounds = true;
        SnapsToDevicePixels = true;

        _row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransform = _shift,
        };
        _hour.ClockFontFamily = _s.FontFamily;
        _minute.ClockFontFamily = _s.FontFamily;
        _second.ClockFontFamily = _s.FontFamily;
        _row.Children.Add(_hour);
        _row.Children.Add(_minute);
        if (_s.ShowSeconds)
        {
            _second.VerticalAlignment = VerticalAlignment.Center;
            _row.Children.Add(_second);
        }
        Children.Add(_row);

        if (_s.Brightness < 1)
            Children.Add(new Rectangle { Fill = Brushes.Black, Opacity = 1 - _s.Brightness, IsHitTestVisible = false });

        _timer.Tick += (_, _) => Tick(false);
        _shiftTimer.Tick += (_, _) => Shift();
        SizeChanged += (_, _) => LayoutCards();
        Loaded += (_, _) =>
        {
            LayoutCards();
            Tick(true);
            _timer.Start();
            if (_s.BurnInShift) _shiftTimer.Start();
            SystemEvents.TimeChanged += OnTimeChanged;
        };
        Unloaded += (_, _) =>
        {
            _timer.Stop();
            _shiftTimer.Stop();
            SystemEvents.TimeChanged -= OnTimeChanged;
        };
    }

    private void OnTimeChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => Tick(true));

    private void LayoutCards()
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        // 两卡总宽 = 2.06c，三卡 = 2 + 0.68 + 2×0.06 = 2.8c；左右各留 5% 边距
        double c = _s.ShowSeconds ? Math.Min(h * 0.6, w * 0.9 / 2.8) : Math.Min(h * 0.6, w * 0.9 / 2.06);
        c = Math.Floor(c * _s.Scale);
        double gap = Math.Round(c * 0.06);

        _hour.Width = _hour.Height = c;
        _minute.Width = _minute.Height = c;
        _minute.Margin = new Thickness(gap, 0, 0, 0);
        _second.Width = _second.Height = Math.Floor(c * 0.68);
        _second.Margin = new Thickness(gap, 0, 0, 0);
    }

    private void Tick(bool instant)
    {
        var t = TimeFormat.Format(DateTime.Now, _s.Use24Hour);
        _hour.Label = t.AmPm;
        _hour.Show(t.Hour, instant);
        _minute.Show(t.Minute, instant);
        if (_s.ShowSeconds) _second.Show(t.Second, instant);
    }

    private void Shift()
    {
        double dx = (_rnd.NextDouble() * 2 - 1) * ActualWidth * 0.02;
        double dy = (_rnd.NextDouble() * 2 - 1) * ActualHeight * 0.02;
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        _shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, TimeSpan.FromSeconds(2)) { EasingFunction = ease });
        _shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, TimeSpan.FromSeconds(2)) { EasingFunction = ease });
    }
}
