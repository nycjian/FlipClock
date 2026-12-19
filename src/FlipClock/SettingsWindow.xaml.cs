using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using FlipClock.Core;
using Microsoft.Win32;

namespace FlipClock;

public partial class SettingsWindow : Window
{
    private sealed record FontOption(string DisplayName, string SourceName, FontFamily Family)
    {
        public override string ToString() => DisplayName;
    }

    private readonly bool _dark;
    private readonly List<FontOption> _fonts;
    private readonly ICollectionView _fontView;
    private FontOption _selectedFont;
    private bool _syncingFontText;

    public SettingsWindow(Settings settings, IntPtr owner)
    {
        InitializeComponent();
        _dark = IsSystemDark();
        if (_dark) ApplyDarkTheme();

        var s = settings.Clone().Normalize();
        _fonts = LoadSystemFonts();
        _fontView = CollectionViewSource.GetDefaultView(_fonts);
        _selectedFont = FindFont(s.FontFamily) ?? new FontOption(s.FontFamily, s.FontFamily, new FontFamily(s.FontFamily));
        if (!_fonts.Contains(_selectedFont)) _fonts.Insert(0, _selectedFont);

        CFont.ItemsSource = _fontView;
        CFont.SelectedItem = _selectedFont;
        CFont.SelectionChanged += OnFontSelectionChanged;
        CFont.DropDownOpened += (_, _) => ResetFontFilter();
        CFont.DropDownClosed += (_, _) => RestoreFontText();
        CFont.LostKeyboardFocus += (_, _) => RestoreFontText();
        CFont.Loaded += OnFontComboLoaded;

        R24.IsChecked = s.Use24Hour;
        R12.IsChecked = !s.Use24Hour;
        CSec.IsChecked = s.ShowSeconds;
        CShift.IsChecked = s.BurnInShift;
        SScale.Value = Math.Round(s.Scale * 100);
        SBri.Value = Math.Round(s.Brightness * 100);
        SScale.ValueChanged += (_, _) => UpdateLabels();
        SBri.ValueChanged += (_, _) => UpdateLabels();
        UpdateLabels();

        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver is not null) TVer.Text = $"v{ver.Major}.{ver.Minor}.{ver.Build} · by jian";

        if (owner != IntPtr.Zero && NativeMethods.IsWindow(owner))
        {
            new WindowInteropHelper(this).Owner = owner;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        SourceInitialized += (_, _) =>
        {
            int on = _dark ? 1 : 0;
            NativeMethods.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,
                NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int));
        };
    }

    private void UpdateLabels()
    {
        TScale.Text = $"{SScale.Value:0}%";
        TBri.Text = $"{SBri.Value:0}%";
    }

    private Settings Collect() => new Settings
    {
        Use24Hour = R24.IsChecked == true,
        ShowSeconds = CSec.IsChecked == true,
        FontFamily = _selectedFont.SourceName,
        BurnInShift = CShift.IsChecked == true,
        Scale = SScale.Value / 100,
        Brightness = SBri.Value / 100,
    }.Normalize();

    private void OnFontComboLoaded(object sender, RoutedEventArgs e)
    {
        if (CFont.Template.FindName("PART_EditableTextBox", CFont) is not TextBox tb) return;
        tb.TextChanged += (_, _) =>
        {
            if (_syncingFontText || !tb.IsKeyboardFocused) return;
            var q = tb.Text.Trim();
            _fontView.Filter = string.IsNullOrEmpty(q)
                ? null
                : obj => obj is FontOption o &&
                    (o.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                     o.SourceName.Contains(q, StringComparison.OrdinalIgnoreCase));
            if (!CFont.IsDropDownOpen) CFont.IsDropDownOpen = true;
            var exact = FindFont(q);
            if (exact is not null) _selectedFont = exact;
        };
    }

    private void OnFontSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CFont.SelectedItem is not FontOption opt) return;
        _selectedFont = opt;
        _syncingFontText = true;
        CFont.Text = opt.DisplayName;
        _syncingFontText = false;
    }

    private void ResetFontFilter()
    {
        _fontView.Filter = null;
    }

    private void RestoreFontText()
    {
        var typed = FindFont(CFont.Text.Trim());
        if (typed is not null) _selectedFont = typed;
        _syncingFontText = true;
        _fontView.Filter = null;
        CFont.SelectedItem = _selectedFont;
        CFont.Text = _selectedFont.DisplayName;
        _syncingFontText = false;
    }

    private FontOption? FindFont(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        return _fonts.FirstOrDefault(f =>
            f.SourceName.Equals(name, StringComparison.OrdinalIgnoreCase) ||
            f.DisplayName.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static List<FontOption> LoadSystemFonts()
    {
        var uiLang = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.IetfLanguageTag);
        var enLang = XmlLanguage.GetLanguage("en-US");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<FontOption>();

        foreach (var ff in Fonts.SystemFontFamilies)
        {
            var src = ff.Source;
            if (string.IsNullOrWhiteSpace(src) || !seen.Add(src)) continue;
            string display = ff.FamilyNames.TryGetValue(uiLang, out var local) && !string.IsNullOrWhiteSpace(local)
                ? local
                : ff.FamilyNames.TryGetValue(enLang, out var en) && !string.IsNullOrWhiteSpace(en)
                    ? en
                    : src;
            list.Add(new FontOption(display, src, ff));
        }

        list.Sort((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.DisplayName, b.DisplayName));
        return list;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        try
        {
            Collect().Save();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"设置保存失败：{ex.Message}", "翻翻时钟", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnPreview(object sender, RoutedEventArgs e)
    {
        // 用当前（尚未保存的）设置在本进程内全屏预览，退出后回到设置窗口
        var windows = ScreenSaverWindow.ShowOnAllScreens(Collect(), () => Activate());
        _ = windows;
    }

    private static bool IsSystemDark()
    {
        // 可用环境变量 FLIPCLOCK_THEME=dark|light 强制主题（便于截图核对）
        var forced = Environment.GetEnvironmentVariable("FLIPCLOCK_THEME");
        if (string.Equals(forced, "dark", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(forced, "light", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    private void ApplyDarkTheme()
    {
        void Set(string key, string hex) => Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        Set("Bg", "#202020");
        Set("Fg", "#FFFFFF");
        Set("Row", "#2B2B2B");
        Set("RowBorder", "#1D1D1D");
        Set("Muted", "#C5C5C5");
        Set("Ctl", "#2D2D2D");
        Set("CtlHover", "#353535");
        Set("CtlBorder", "#3F3F3F");
        Set("Accent", "#60CDFF");
        Set("AccentHover", "#4CC2FF");
        Set("OnAccent", "#000000");
    }
}
