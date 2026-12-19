using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FlipClock.Controls;

/// <summary>
/// 单张翻页卡片：静态上半（新值）+ 静态下半（旧值）+ 翻动上半（旧值，向下倒）+ 翻动下半（新值，落下）。
/// 全部在 OnRender 中绘制，动画由 Progress 依赖属性驱动（GPU 合成）。
/// </summary>
public sealed class FlipCard : FrameworkElement
{
    private static readonly Brush CardBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x16, 0x16, 0x16)));
    private static readonly Brush TextBrush = Brushes.White;
    private static readonly TimeSpan FlipDuration = TimeSpan.FromMilliseconds(600);

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(FlipCard),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private string _current = "", _previous = "", _label = "", _fontName = Core.Settings.DefaultFontFamily;
    private Typeface _digitFace = MakeTypeface(Core.Settings.DefaultFontFamily);
    private readonly Dictionary<string, Geometry> _cache = new();
    private Size _cacheSize;

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>时钟数字与 AM/PM 使用的字体名称，始终以粗体渲染。</summary>
    public string ClockFontFamily
    {
        get => _fontName;
        set
        {
            var name = string.IsNullOrWhiteSpace(value) ? Core.Settings.DefaultFontFamily : value.Trim();
            if (_fontName == name) return;
            _fontName = name;
            _digitFace = MakeTypeface(name);
            _cache.Clear();
            InvalidateVisual();
        }
    }

    private static Typeface MakeTypeface(string name) =>
        new(new FontFamily(name), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    /// <summary>左上角小字（AM/PM）。</summary>
    public string Label
    {
        get => _label;
        set { if (_label != value) { _label = value; InvalidateVisual(); } }
    }

    public string Value => _current;

    public void Show(string value, bool instant)
    {
        if (value == _current) return;
        _previous = _current.Length == 0 ? value : _current;
        _current = value;

        if (instant || _previous == value)
        {
            BeginAnimation(ProgressProperty, null);
            Progress = 1;
            InvalidateVisual();
            return;
        }
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, FlipDuration));
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 2 || h < 2) return;

        var full = new Rect(0, 0, w, h);
        double mid = h / 2, r = w * 0.06;
        var topHalf = new Rect(0, 0, w, mid);
        var bottomHalf = new Rect(0, mid, w, h - mid);
        double p = Progress;

        // 静态层
        DrawHalf(dc, _current, topHalf, full, r, 0);
        DrawHalf(dc, p < 1 ? _previous : _current, bottomHalf, full, r, 0);

        if (p < 1)
        {
            if (p < 0.5)
            {
                // 上半片向下倒：角度 0→90°，ease-in
                double t = p / 0.5, e = t * t;
                double s = Math.Max(0.001, Math.Cos(e * Math.PI / 2));
                // 下方静态旧值被即将落下的翻片投下阴影
                DrawShade(dc, bottomHalf, full, r, 0.25 * e);
                dc.PushTransform(new ScaleTransform(1, s, 0, mid));
                DrawHalf(dc, _previous, topHalf, full, r, 0.55 * e);
                dc.Pop();
            }
            else
            {
                // 下半片落下：角度 90°→0，ease-out
                double t = (p - 0.5) / 0.5, e = 1 - (1 - t) * (1 - t);
                double s = Math.Max(0.001, Math.Sin(e * Math.PI / 2));
                dc.PushTransform(new ScaleTransform(1, s, 0, mid));
                DrawHalf(dc, _current, bottomHalf, full, r, 0.45 * (1 - e));
                dc.Pop();
            }
        }

        // 中缝
        double lw = Math.Max(1.5, h * 0.008);
        dc.DrawRectangle(Brushes.Black, null, new Rect(0, mid - lw / 2, w, lw));

        if (_label.Length > 0)
        {
            var ft = MakeText(_label, _digitFace, Math.Max(6, h * 0.075));
            dc.DrawText(ft, new Point(w * 0.07, h * 0.06));
        }
    }

    private void DrawHalf(DrawingContext dc, string text, Rect clip, Rect full, double r, double shade)
    {
        dc.PushClip(new RectangleGeometry(clip));
        dc.DrawRoundedRectangle(CardBrush, null, full, r, r);
        var g = GetGeometry(text, full.Size);
        if (g is not null) dc.DrawGeometry(TextBrush, null, g);
        if (shade > 0.001)
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(shade * 255), 0, 0, 0)), null, full, r, r);
        dc.Pop();
    }

    private static void DrawShade(DrawingContext dc, Rect clip, Rect full, double r, double shade)
    {
        if (shade <= 0.001) return;
        dc.PushClip(new RectangleGeometry(clip));
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(shade * 255), 0, 0, 0)), null, full, r, r);
        dc.Pop();
    }

    /// <summary>数字字形几何：按 "0" 的墨迹高度垂直居中，按自身墨迹宽度水平居中，过宽时等比缩小。</summary>
    private Geometry? GetGeometry(string text, Size size)
    {
        if (text.Length == 0) return null;
        if (size != _cacheSize) { _cache.Clear(); _cacheSize = size; }
        if (_cache.TryGetValue(text, out var cached)) return cached;

        double em = size.Height * 0.74;
        var geo = MakeText(text, _digitFace, em).BuildGeometry(new Point(0, 0));
        var refBounds = MakeText("0", _digitFace, em).BuildGeometry(new Point(0, 0)).Bounds;
        var b = geo.Bounds;
        if (b.IsEmpty) return null;

        double fitW = b.Width > size.Width * 0.86 ? size.Width * 0.86 / b.Width : 1;
        double fitH = b.Height > size.Height * 0.82 ? size.Height * 0.82 / b.Height : 1;
        double fit = Math.Min(fitW, fitH);
        double centerY = refBounds.IsEmpty ? b.Top + b.Height / 2 : refBounds.Top + refBounds.Height / 2;
        var tg = new TransformGroup();
        tg.Children.Add(new TranslateTransform(-(b.Left + b.Width / 2), -centerY));
        tg.Children.Add(new ScaleTransform(fit, fit));
        tg.Children.Add(new TranslateTransform(size.Width / 2, size.Height / 2));

        var group = new GeometryGroup { Transform = tg };
        group.Children.Add(geo);
        group.Freeze();
        _cache[text] = group;
        return group;
    }

    private FormattedText MakeText(string text, Typeface face, double em) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, em, TextBrush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static Brush Frozen(Brush b) { b.Freeze(); return b; }
}
