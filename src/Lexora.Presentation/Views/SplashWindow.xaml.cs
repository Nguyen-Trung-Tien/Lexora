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
    private const int LogicalWidth = 480;
    private const int LogicalHeight = 300;
    private TaskCompletionSource<bool>? _retryTcs;

    public SplashWindow()
    {
        InitializeComponent();

        var (themeSetting, langSetting) = ReadPreBootSettings();
        ApplyPreBootTheme(themeSetting);
        ApplyInitialLocalizedText(langSetting);
        ConfigureBorderlessPresenterAndCenter();

        RootGrid.Loaded += OnRootGridLoaded;
    }

    private void OnRootGridLoaded(object sender, RoutedEventArgs e)
    {
        RootGrid.Loaded -= OnRootGridLoaded;
        CompositionMotion.AnimateSplashLogoEntrance(LogoContainer);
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
        _retryTcs = new TaskCompletionSource<bool>();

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

    private void ConfigureBorderlessPresenterAndCenter()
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
        uint dpi = GetDpiForWindow(hwnd);
        double scale = dpi > 0 ? dpi / 96.0 : 1.0;

        int widthPx = (int)Math.Round(LogicalWidth * scale);
        int heightPx = (int)Math.Round(LogicalHeight * scale);

        var workArea = DisplayArea.Primary.WorkArea;
        int x = workArea.X + (workArea.Width - widthPx) / 2;
        int y = workArea.Y + (workArea.Height - heightPx) / 2;

        appWindow.MoveAndResize(new RectInt32(x, y, widthPx, heightPx));
    }

    private void ApplyPreBootTheme(string themeSetting)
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

            using var stream = File.OpenRead(settingsPath);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            string theme = root.TryGetProperty("Theme", out var t) ? t.GetString() ?? "System" : "System";
            string lang = root.TryGetProperty("Language", out var l) ? l.GetString() ?? "vi-VN" : "vi-VN";
            return (theme, lang);
        }
        catch
        {
            return ("System", "vi-VN");
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
