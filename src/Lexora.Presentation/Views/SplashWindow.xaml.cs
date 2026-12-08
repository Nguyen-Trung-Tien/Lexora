using System.Runtime.InteropServices;
using System.Text.Json;
using Lexora.Presentation.Motion;
using Lexora.Presentation.Services;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;

namespace Lexora.Presentation.Views;

/// <summary>
/// Progressive borderless Mica boot window (480x300 DIPs) that renders immediately
/// with pre-read theme preferences (zero white flash) and cross-fades into MainWindow.
/// </summary>
public sealed partial class SplashWindow : Window
{
    private const int LogicalWidth = 500;
    private const int LogicalHeight = 310;
    private TaskCompletionSource<bool>? _retryTcs;

    public SplashWindow()
    {
        InitializeComponent();

        var (themeSetting, langSetting) = ReadPreBootSettings();
        bool isDark = ApplyPreBootTheme(themeSetting);
        ApplyInitialLocalizedText(langSetting);
        SplashVersionBadge.Text = ResolveVersionBadge();
        ConfigureBorderlessPresenterAndCenter(isDark);

        RootGrid.Loaded += OnRootGridLoaded;
        Closed += OnSplashClosed;
    }

    private void OnRootGridLoaded(object sender, RoutedEventArgs e)
    {
        RootGrid.Loaded -= OnRootGridLoaded;
        CompositionMotion.AnimateSplashStaggeredEntrance(
            LogoBadge,
            LogoPulseRing,
            BrandTitleRow,
            TaglineText,
            StatusFooter);
    }

    private void OnSplashClosed(object sender, WindowEventArgs args)
    {
        Closed -= OnSplashClosed;
        RootGrid.Loaded -= OnRootGridLoaded;
        CompositionMotion.StopSplashPulse(LogoPulseRing);
    }

    private static string ResolveVersionBadge()
    {
        var ver = (System.Reflection.Assembly.GetEntryAssembly() ?? typeof(SplashWindow).Assembly).GetName().Version;
        return ver != null && ver.Major > 0 ? $"{ver.Major}.{ver.Minor}" : "1.0";
    }

    public void ReportProgress(BootProgress progress)
    {
        void Apply()
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
            StatusPanel.Visibility = Visibility.Visible;
            StatusText.Text = progress.StatusMessage;
            int pct = (int)Math.Round(Math.Clamp(progress.Progress, 0.0, 1.0) * 100);
            BootProgressBar.Value = pct;
            PercentText.Text = $"{pct}%";
        }

        if (DispatcherQueue.HasThreadAccess) Apply();
        else DispatcherQueue.TryEnqueue(Apply);
    }

    public Task<bool> ShowErrorAndAwaitRetryAsync(string errorMessage)
    {
        _retryTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        void Apply()
        {
            StatusPanel.Visibility = Visibility.Collapsed;
            ErrorPanel.Visibility = Visibility.Visible;
            ErrorText.Text = errorMessage;
        }

        if (DispatcherQueue.HasThreadAccess) Apply();
        else DispatcherQueue.TryEnqueue(Apply);

        return _retryTcs.Task;
    }

    public async Task PlayExitTransitionAsync()
    {
        CompositionMotion.StopSplashPulse(LogoPulseRing);
        CompositionMotion.AnimateSplashExit(RootGrid);
        if (MotionTokens.IsAnimationsEnabled)
        {
            await Task.Delay(MotionTokens.NormalMs);
        }
    }

    private void RetryButton_Click(object sender, RoutedEventArgs e)
        => _retryTcs?.TrySetResult(true);

    private void ExitButton_Click(object sender, RoutedEventArgs e)
        => _retryTcs?.TrySetResult(false);

    private void ConfigureBorderlessPresenterAndCenter(bool isDark)
    {
        var appWindow = AppWindow;
        appWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMinimizable = false;
            presenter.IsMaximizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }

        var hwnd = WindowNative.GetWindowHandle(this);
        ApplyDwmWindowFrame(hwnd, isDark);

        uint dpi = GetDpiForWindow(hwnd);
        double scale = dpi > 0 ? dpi / 96.0 : 1.0;

        int widthPx = (int)Math.Round(LogicalWidth * scale);
        int heightPx = (int)Math.Round(LogicalHeight * scale);

        var workArea = DisplayArea.Primary.WorkArea;
        int x = workArea.X + (workArea.Width - widthPx) / 2;
        int y = workArea.Y + (workArea.Height - heightPx) / 2;

        appWindow.MoveAndResize(new RectInt32(x, y, widthPx, heightPx));
    }

    private static void ApplyDwmWindowFrame(IntPtr hwnd, bool isDark)
    {
        try
        {
            int useDark = isDark ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));

            int cornerPref = DwmwcpRound;
            _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref cornerPref, sizeof(int));

            // Match DWM border color to theme (COLORREF: 0x00BBGGRR) so there is no bright white hairline in dark mode
            uint borderColor = isDark ? 0x00332C26u : 0x00DFDCD8u;
            _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref borderColor, sizeof(uint));
        }
        catch
        {
            // Ignore on older Windows builds that do not support these DWM attributes
        }
    }

    private bool ApplyPreBootTheme(string themeSetting)
    {
        bool isDark = string.Equals(themeSetting, "Dark", StringComparison.OrdinalIgnoreCase);
        if (string.Equals(themeSetting, "System", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(themeSetting))
        {
            isDark = Microsoft.UI.Xaml.Application.Current.RequestedTheme == ApplicationTheme.Dark;
        }

        RootGrid.RequestedTheme = isDark ? ElementTheme.Dark : ElementTheme.Light;

        if (MicaController.IsSupported() && MotionTokens.IsTransparencyEnabled)
        {
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
            RootGrid.Background = new SolidColorBrush(Colors.Transparent);
        }
        else
        {
            RootGrid.Background = new SolidColorBrush(isDark
                ? Color.FromArgb(255, 28, 31, 38)
                : Color.FromArgb(255, 243, 245, 248));
        }

        return isDark;
    }

    private void ApplyInitialLocalizedText(string language)
    {
        bool isVi = !string.Equals(language, "en-US", StringComparison.OrdinalIgnoreCase);
        TaglineText.Text = isVi
            ? "HỌC TỪ VỰNG THÔNG MINH & LẶP LẠI NGẮT QUÃNG"
            : "INTELLIGENT VOCABULARY & SPACED REPETITION";
        StatusText.Text = isVi ? "Đang khởi tạo..." : "Initializing...";
        RetryButton.Content = isVi ? "Thử lại" : "Retry";
        ExitButton.Content = isVi ? "Đóng" : "Exit";
    }

    private static (string Theme, string Language) ReadPreBootSettings()
    {
        try
        {
            var settingsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Lexora",
                "settings.json");

            if (!File.Exists(settingsPath)) return ("System", "vi-VN");

            var json = File.ReadAllText(settingsPath);
            return ParsePreBootSettings(json);
        }
        catch
        {
            return ("System", "vi-VN");
        }
    }

    internal static (string Theme, string Language) ParsePreBootSettings(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return ("System", "vi-VN");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string theme = "System";
            if (root.TryGetProperty("ThemeIndex", out var themeIdxEl) && themeIdxEl.ValueKind == JsonValueKind.Number && themeIdxEl.TryGetInt32(out int themeIdx))
            {
                theme = themeIdx switch
                {
                    1 => "Light",
                    2 => "Dark",
                    _ => "System"
                };
            }
            else if (root.TryGetProperty("Theme", out var t) && t.ValueKind == JsonValueKind.String)
            {
                theme = t.GetString() ?? "System";
            }

            string lang = "vi-VN";
            if (root.TryGetProperty("LanguageCode", out var langCodeEl) && langCodeEl.ValueKind == JsonValueKind.String)
            {
                lang = langCodeEl.GetString() ?? "vi-VN";
            }
            else if (root.TryGetProperty("Language", out var l) && l.ValueKind == JsonValueKind.String)
            {
                lang = l.GetString() ?? "vi-VN";
            }

            return (theme, lang);
        }
        catch
        {
            return ("System", "vi-VN");
        }
    }

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwcpRound = 2;

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref uint pvAttribute, int cbAttribute);
}
