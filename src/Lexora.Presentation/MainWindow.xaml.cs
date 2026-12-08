using System.IO;
using System.Runtime.InteropServices;
using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace Lexora.Presentation;

public sealed partial class MainWindow : Window
{
    private readonly IStartupOrchestrator _startupOrchestrator;
    private readonly ILocalizationService _localizationService;
    private readonly IUserPreferencesService _userPreferencesService;
    private CancellationTokenSource? _startupCts;

    // Min window dimensions (prevents layout clipping on small screens)
    private const int MinWindowWidth = 960;
    private const int MinWindowHeight = 600;

    public MainWindow()
    {
        InitializeComponent();

        // 1. Extend content into TitleBar & set custom title bar
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.ExtendsContentIntoTitleBar = true;
            UpdateTitleBarButtons();
        }

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        Activated += OnWindowActivated;
        AppTitleBar.SizeChanged += (_, _) => UpdateTitleBarPassthroughRegions();
        TitleBarCommandPaletteButton.SizeChanged += (_, _) => UpdateTitleBarPassthroughRegions();

        if (Content is FrameworkElement root)
        {
            root.Loaded += (s, e) =>
            {
                ThemeResourceHelper.RefreshLiveBrushes();
                UpdateTitleBarButtons();
            };
            root.ActualThemeChanged += (s, e) =>
            {
                ThemeResourceHelper.RefreshLiveBrushes();
                UpdateTitleBarButtons();
            };

            // Centralized keyboard shortcut router (PreviewKeyDown tunneling ensures Buttons/ListViews don't swallow Space/1-4/A-D)
            root.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((s, e) =>
            {
                var shortcutManager = App.Current.Services.GetService<IShortcutManager>();
                shortcutManager?.ProcessKeyDown(e, root.XamlRoot);
            }), handledEventsToo: true);
        }

        // 2. Set Taskbar and Window Icon
        SetWindowAndTaskbarIcon();

        _startupOrchestrator = App.Current.Services.GetRequiredService<IStartupOrchestrator>();
        _localizationService = App.Current.Services.GetRequiredService<ILocalizationService>();
        _userPreferencesService = App.Current.Services.GetRequiredService<IUserPreferencesService>();

        // 3. Apply saved window size & position (or center on first run)
        ApplyWindowPlacement();
        UpdateAppTitle();

        _localizationService.LanguageChanged += (s, e) =>
        {
            void Update()
            {
                UpdateAppTitle();
                SplashOverlay.UpdateLocalizedText();
            }

            if (DispatcherQueue.HasThreadAccess)
            {
                Update();
            }
            else
            {
                DispatcherQueue.TryEnqueue(Update);
            }
        };

        // Wire up cancellation on window close
        Closed += OnWindowClosed;

        // Wire up Splash screen actions
        SplashOverlay.RetryRequested += async (s, e) => await StartStartupSequenceAsync();
        SplashOverlay.ExitRequested += (s, e) => Close();

        _startupOrchestrator.StatusMessageChanged += (s, msg) =>
        {
            DispatcherQueue.TryEnqueue(() => SplashOverlay.UpdateStatus(msg));
        };

        _startupOrchestrator.ProgressChanged += (s, progress) =>
        {
            DispatcherQueue.TryEnqueue(() => SplashOverlay.UpdateProgress(progress));
        };

        _startupOrchestrator.StateChanged += (s, state) =>
        {
            if (state == StartupState.LoadingError)
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    var errorMsg = _startupOrchestrator.LastError?.Message
                        ?? _localizationService.GetString("Splash_InitFailedDesc");
                    SplashOverlay.ShowError(errorMsg);
                });
            }
        };
    }

    private void OnMainEntranceStoryboardCompleted(object? sender, object e)
    {
        MainEntranceStoryboard.Completed -= OnMainEntranceStoryboardCompleted;
        // Detach ScaleTransform after entrance animation so the entire app renders at 1:1 native pixel alignment without aliasing
        MainContentGrid.RenderTransform = null;
    }

    public void UpdateTitleBarButtons()
    {
        if (!AppWindowTitleBar.IsCustomizationSupported()) return;

        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

        bool isDark = false;
        if (Content is FrameworkElement root)
        {
            isDark = root.ActualTheme == ElementTheme.Dark;
        }
        else
        {
            isDark = App.Current.RequestedTheme == ApplicationTheme.Dark;
        }

        if (isDark)
        {
            titleBar.ButtonForegroundColor = Colors.White;
            titleBar.ButtonHoverForegroundColor = Colors.White;
            titleBar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(30, 255, 255, 255);
            titleBar.ButtonPressedForegroundColor = Colors.White;
            titleBar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(50, 255, 255, 255);
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 128, 128, 128);
        }
        else
        {
            titleBar.ButtonForegroundColor = Windows.UI.Color.FromArgb(255, 24, 24, 24);
            titleBar.ButtonHoverForegroundColor = Colors.Black;
            titleBar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(25, 0, 0, 0);
            titleBar.ButtonPressedForegroundColor = Colors.Black;
            titleBar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(45, 0, 0, 0);
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 140, 140, 140);
        }
    }

    public void SetRootTheme(ElementTheme theme)
    {
        if (RootFrame != null)
        {
            RootFrame.RequestedTheme = theme;
        }
    }

    private void SetWindowAndTaskbarIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (File.Exists(iconPath))
            {
                // Set Windows App SDK window icon
                AppWindow.SetIcon(iconPath);

                // Set Win32 window & taskbar icon via SendMessage WM_SETICON and SetClassLongPtr
                var hwnd = WindowNative.GetWindowHandle(this);
                if (hwnd != IntPtr.Zero)
                {
                    var cxSmall = Math.Max(GetSystemMetrics(49 /*SM_CXSMICON*/), 16);
                    var cySmall = Math.Max(GetSystemMetrics(50 /*SM_CYSMICON*/), 16);
                    var cxBig = Math.Max(GetSystemMetrics(11 /*SM_CXICON*/), 48);
                    var cyBig = Math.Max(GetSystemMetrics(12 /*SM_CYICON*/), 48);

                    _hIconSmall = LoadImage(IntPtr.Zero, iconPath, 1 /*IMAGE_ICON*/, cxSmall, cySmall, 0x00000010 /*LR_LOADFROMFILE*/);
                    _hIconBig = LoadImage(IntPtr.Zero, iconPath, 1 /*IMAGE_ICON*/, cxBig, cyBig, 0x00000010 /*LR_LOADFROMFILE*/);

                    if (_hIconSmall != IntPtr.Zero)
                    {
                        SendMessage(hwnd, 0x0080 /*WM_SETICON*/, (IntPtr)0 /*ICON_SMALL*/, _hIconSmall);
                        SetClassLongPtr(hwnd, -34 /*GCLP_HICONSM*/, _hIconSmall);
                    }
                    if (_hIconBig != IntPtr.Zero)
                    {
                        SendMessage(hwnd, 0x0080 /*WM_SETICON*/, (IntPtr)1 /*ICON_BIG*/, _hIconBig);
                        SetClassLongPtr(hwnd, -14 /*GCLP_HICON*/, _hIconBig);
                    }
                }
            }
        }
        catch
        {
            // Fallback gracefully
        }
    }

    private IntPtr _hIconSmall = IntPtr.Zero;
    private IntPtr _hIconBig = IntPtr.Zero;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr hinst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetClassLongPtr")]
    private static extern IntPtr SetClassLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetClassLong")]
    private static extern IntPtr SetClassLong32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private static IntPtr SetClassLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        return IntPtr.Size == 8 ? SetClassLongPtr64(hWnd, nIndex, dwNewLong) : SetClassLong32(hWnd, nIndex, dwNewLong);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    public void BringToForeground()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            var hwnd = WindowNative.GetWindowHandle(this);
            if (hwnd != IntPtr.Zero)
            {
                var presenter = AppWindow.Presenter as OverlappedPresenter;
                if (presenter?.State == OverlappedPresenterState.Minimized)
                {
                    presenter.Restore();
                }

                ShowWindow(hwnd, 9 /* SW_RESTORE */);
                SetForegroundWindow(hwnd);
                BringWindowToTop(hwnd);
            }
            Activate();
        });
    }

    public async Task StartStartupSequenceAsync()
    {
        _startupCts?.Cancel();
        _startupCts?.Dispose();
        _startupCts = new CancellationTokenSource();
        var ct = _startupCts.Token;

        try
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            SplashOverlay.ShowLoadingState();

            // Run entrance animation and backend initialization concurrently
            var entranceTask = SplashOverlay.PlayEntranceAsync();
            var minDisplayTask = SplashOverlay.IsAnimationEnabled
                ? Task.Delay(380, ct)
                : Task.Delay(150, ct);
            var initTask = _startupOrchestrator.InitializeAppAsync(ct);

            // Wait for backend initialization
            await initTask;

            // Ensure continuation returns to the UI thread before manipulating visual tree
            await DispatcherQueue.EnsureOnUIThreadAsync();

            if (_startupOrchestrator.CurrentState == StartupState.Ready)
            {
                // Ensure entrance animation, minimal display timing, and progress animation finish smoothly
                await Task.WhenAll(entranceTask, minDisplayTask);
                await SplashOverlay.WaitForProgressCompletionAsync(ct);
                await DispatcherQueue.EnsureOnUIThreadAsync();

                // Pre-navigate to ShellPage while splash is still covering
                RootFrame.Navigate(typeof(ShellPage));

                // Yield to allow WinUI 3 visual tree rendering of ShellPage to settle without jank
                await Task.Yield();

                // Seamless concurrent cross-fade: reveal main shell while fading out splash
                if (SplashOverlay.IsAnimationEnabled)
                {
                    MainEntranceStoryboard.Completed += OnMainEntranceStoryboardCompleted;
                    MainEntranceStoryboard.Begin();
                }
                else
                {
                    MainContentGrid.Opacity = 1.0;
                    MainContentGrid.RenderTransform = null;
                }

                // Disable hit-testing on splash immediately before exit begins
                SplashOverlay.IsHitTestVisible = false;

                try
                {
                    var exitTask = SplashOverlay.PlayExitAsync();
                    var timeoutTask = Task.Delay(450, ct);
                    await Task.WhenAny(exitTask, timeoutTask);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainWindow] Splash exit error: {ex.Message}");
                }
                finally
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    SplashOverlay.Visibility = Visibility.Collapsed;
                    SplashOverlay.IsHitTestVisible = false;
                }

                if (Program.PendingActivation)
                {
                    Program.PendingActivation = false;
                    BringToForeground();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // App was closed or cancelled
        }
        catch (Exception ex)
        {
            App.LogCrash("MainWindow.StartStartupSequenceAsync", ex);
            DispatcherQueue.TryEnqueue(() => SplashOverlay.ShowError(ex.Message));
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        _startupCts?.Cancel();
        _startupCts?.Dispose();
        _startupCts = null;

        // Auto-Backup on Exit: Ensure SQLite database is backed up with integrity check and rotated (5 backups)
        try
        {
            var backupService = App.Current.Services.GetService<IDatabaseBackupService>();
            if (backupService != null)
            {
                Task.Run(async () =>
                {
                    await backupService.EnsureAutoBackupAsync(
                        maxRetainedBackups: 5,
                        force: true,
                        cancellationToken: CancellationToken.None);
                }).GetAwaiter().GetResult();
            }
        }
        catch (Exception ex)
        {
            App.LogCrash("MainWindow.OnWindowClosed.AutoBackup", ex);
        }

        // Persist window placement for next launch
        SaveWindowPlacement();

        if (_hIconSmall != IntPtr.Zero)
        {
            DestroyIcon(_hIconSmall);
            _hIconSmall = IntPtr.Zero;
        }

        if (_hIconBig != IntPtr.Zero)
        {
            DestroyIcon(_hIconBig);
            _hIconBig = IntPtr.Zero;
        }
    }

    private void ApplyWindowPlacement()
    {
        var prefs = _userPreferencesService.GetPreferences();
        var appWindow = AppWindow;

        // Enforce minimum size and window presenter capabilities
        appWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
        var presenter = appWindow.Presenter as OverlappedPresenter;
        if (presenter != null)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
            presenter.IsMinimizable = true;
        }

        // Multi-Monitor Safety: Verify saved coordinates fall within an active DisplayArea
        DisplayArea? targetDisplay = null;
        if (prefs.WindowX >= 0 && prefs.WindowY >= 0)
        {
            var allDisplays = DisplayArea.FindAll();
            for (int i = 0; i < allDisplays.Count; i++)
            {
                var candidate = allDisplays[i];
                var wa = candidate.WorkArea;
                bool intersectsX = prefs.WindowX < wa.X + wa.Width && (prefs.WindowX + prefs.WindowWidth) > wa.X;
                bool intersectsY = prefs.WindowY < wa.Y + wa.Height && (prefs.WindowY + prefs.WindowHeight) > wa.Y;
                if (intersectsX && intersectsY)
                {
                    targetDisplay = candidate;
                    break;
                }
            }
        }

        targetDisplay ??= DisplayArea.Primary ?? DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary);
        var workArea = targetDisplay.WorkArea;

        // Clamp desired size to work area, respecting minimum dimensions
        int desiredW = Math.Max(MinWindowWidth, Math.Min(prefs.WindowWidth, workArea.Width));
        int desiredH = Math.Max(MinWindowHeight, Math.Min(prefs.WindowHeight, workArea.Height));

        int posX, posY;
        if (prefs.WindowX < 0 || prefs.WindowY < 0 || targetDisplay == DisplayArea.Primary && !IsWithinWorkArea(prefs.WindowX, prefs.WindowY, workArea))
        {
            posX = workArea.X + Math.Max(0, (workArea.Width - desiredW) / 2);
            posY = workArea.Y + Math.Max(0, (workArea.Height - desiredH) / 2);
        }
        else
        {
            posX = Math.Max(workArea.X, Math.Min(prefs.WindowX, workArea.X + workArea.Width - desiredW));
            posY = Math.Max(workArea.Y, Math.Min(prefs.WindowY, workArea.Y + workArea.Height - desiredH));
        }

        appWindow.MoveAndResize(new RectInt32(posX, posY, desiredW, desiredH));

        if (prefs.IsMaximized && presenter != null)
        {
            presenter.Maximize();
        }
    }

    private static bool IsWithinWorkArea(int x, int y, RectInt32 workArea)
        => x >= workArea.X && x < workArea.X + workArea.Width && y >= workArea.Y && y < workArea.Y + workArea.Height;

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        bool isInactive = args.WindowActivationState == WindowActivationState.Deactivated;
        var titleFgKey = isInactive ? "LexoraTitleBarInactiveForegroundBrush" : "LexoraTitleBarActiveForegroundBrush";
        var borderKey = isInactive ? "LexoraWindowInactiveBorderBrush" : "LexoraWindowActiveBorderBrush";

        if (Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue(titleFgKey, out var fgObj) && fgObj is Brush fgBrush)
        {
            AppTitleTextBlock.Foreground = fgBrush;
        }
        if (Microsoft.UI.Xaml.Application.Current.Resources.TryGetValue(borderKey, out var borderObj) && borderObj is Brush borderBrush)
        {
            AppTitleBar.BorderBrush = borderBrush;
        }
        TitleBarCommandPaletteButton.Opacity = isInactive ? 0.65 : 1.0;
    }

    private void UpdateTitleBarPassthroughRegions()
    {
        try
        {
            if (AppTitleBar.XamlRoot == null || TitleBarCommandPaletteButton.ActualWidth <= 0)
            {
                return;
            }

            var scale = AppTitleBar.XamlRoot.RasterizationScale;
            var transform = TitleBarCommandPaletteButton.TransformToVisual(null);
            var bounds = transform.TransformBounds(new Windows.Foundation.Rect(
                0,
                0,
                TitleBarCommandPaletteButton.ActualWidth,
                TitleBarCommandPaletteButton.ActualHeight));

            var rect = new RectInt32(
                (int)Math.Round(bounds.X * scale),
                (int)Math.Round(bounds.Y * scale),
                (int)Math.Round(bounds.Width * scale),
                (int)Math.Round(bounds.Height * scale));

            var nonClientInputSrc = InputNonClientPointerSource.GetForWindowId(AppWindow.Id);
            nonClientInputSrc.SetRegionRects(NonClientRegionKind.Passthrough, [rect]);
        }
        catch
        {
            // Ignore during early initialization before XamlRoot is ready
        }
    }

    private void TitleBarCommandPaletteButton_Click(object sender, RoutedEventArgs e)
    {
        if (RootFrame.Content is ShellPage shell)
        {
            shell.ToggleCommandPalette();
        }
    }

    private void SaveWindowPlacement()
    {
        try
        {
            var appWindow = AppWindow;
            var presenter = appWindow.Presenter as OverlappedPresenter;
            bool isMaximized = presenter?.State == OverlappedPresenterState.Maximized;

            // Only save the restored (non-maximized) bounds
            var bounds = appWindow.Position;
            var size = appWindow.Size;

            var prefs = _userPreferencesService.GetPreferences() with
            {
                WindowWidth = Math.Max(MinWindowWidth, size.Width),
                WindowHeight = Math.Max(MinWindowHeight, size.Height),
                WindowX = bounds.X,
                WindowY = bounds.Y,
                IsMaximized = isMaximized
            };

            // Fire-and-forget (window is closing, best effort)
            _ = _userPreferencesService.SavePreferencesAsync(prefs);
        }
        catch
        {
            // Graceful fallback on close
        }
    }

    private void UpdateAppTitle()
    {
        var title = _localizationService.GetString("AppTitle");
        Title = title;
        AppTitleTextBlock.Text = title;
        TitleBarCommandPaletteHint.Text = _localizationService.GetString("TitleBar_CommandPaletteHint");
    }
}
