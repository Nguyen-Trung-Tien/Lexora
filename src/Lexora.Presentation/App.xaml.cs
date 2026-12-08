using Lexora.Application;
using Lexora.Application.Interfaces;
using Lexora.Infrastructure;
using Lexora.Infrastructure.Data;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.ViewModels.MemoryTips;
using Lexora.Presentation.Views.Common;
using Lexora.Presentation.Views.Dashboard;
using Lexora.Presentation.Views.Grammar;
using Lexora.Presentation.Views.Help;
using Lexora.Presentation.Views.MemoryTips;
using Lexora.Presentation.Views.Phrases;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Roadmap;
using Lexora.Presentation.Views.Settings;
using Lexora.Presentation.Views.Test;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;

namespace Lexora.Presentation;

public partial class App : Microsoft.UI.Xaml.Application
{
    private Window? _window;
    public Window? MainWindow => _window;
    public Microsoft.UI.Dispatching.DispatcherQueue UIDispatcherQueue { get; }
    private IHost? _host;
    private volatile bool _isShuttingDown;
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, IServiceScope> _viewModelScopeTable = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<IServiceScope, byte> _activeScopes = new();

    public static new App Current => (App)Microsoft.UI.Xaml.Application.Current;
    public IServiceProvider Services => _host?.Services
        ?? throw new InvalidOperationException("DI Services are not initialized yet.");

    public App()
    {
        try
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                LogCrash("AppDomain.UnhandledException", e.ExceptionObject as Exception, e.ExceptionObject?.ToString(), flushSynchronously: true);
            };
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                LogCrash("TaskScheduler.UnobservedTaskException", e.Exception);
                e.SetObserved();
            };
            UnhandledException += (s, e) =>
            {
                LogCrash("Xaml.UnhandledException", e.Exception, e.Message);
                e.Handled = true;
                if (!_isShuttingDown && e.Exception != null)
                {
                    try
                    {
                        var errorService = _host?.Services?.GetService<IErrorHandlingService>();
                        if (errorService != null)
                        {
                            _ = errorService.HandleExceptionAsync(e.Exception, "Application.UnhandledException", showDialog: true);
                        }
                    }
                    catch (ObjectDisposedException)
                    {
                        // Host is already tearing down during shutdown
                    }
                }
            };

            InitializeComponent();

            // Capture the UI-thread DispatcherQueue NOW — App() always runs on the UI thread.
            // The factory lambda below closes over this value so WindowsAudioPlayerService
            // always receives the correct UI DispatcherQueue regardless of which thread
            // resolves the singleton for the first time.
            var uiDispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()
                ?? throw new InvalidOperationException("App() must be called on the UI thread.");
            UIDispatcherQueue = uiDispatcherQueue;
        }
        catch (Exception ex)
        {
            LogCrash("App.ctor", ex, flushSynchronously: true);
            throw;
        }
    }

    private static IHost BuildServiceHost(Microsoft.UI.Dispatching.DispatcherQueue uiDispatcherQueue)
    {
        return Host.CreateDefaultBuilder()
            .UseDefaultServiceProvider(options =>
            {
#if DEBUG
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
#else
                options.ValidateScopes = false;
                options.ValidateOnBuild = false;
#endif
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddDebug();
                logging.AddProvider(new Lexora.Infrastructure.Logging.RollingFileLoggerProvider());
                logging.SetMinimumLevel(LogLevel.Information);
            })
            .ConfigureServices((context, services) =>
            {
                // Application and Infrastructure layers
                services.AddApplication();
                services.AddInfrastructure();

                // Presentation Services
                services.AddSingleton<IDispatcherService>(_ => new WinUIDispatcherService(uiDispatcherQueue));
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IThemeService, ThemeService>();
                services.AddSingleton<ILocalizationService, LocalizationService>();
                services.AddSingleton<IErrorMessageLocalizer, ErrorMessageLocalizer>();
                services.AddSingleton<Lexora.Presentation.Controls.Shared.IConfirmDialogService, Lexora.Presentation.Controls.Shared.ConfirmDialogService>();
                services.AddSingleton<IBackgroundTaskCoordinator, BackgroundTaskCoordinator>();
                services.AddSingleton<IVoiceProvider, WindowsVoiceProvider>();
                services.AddSingleton<IAudioPlayerService>(sp =>
                    new WindowsAudioPlayerService(
                        sp.GetRequiredService<IAudioStorageService>(),
                        sp.GetRequiredService<IUserPreferencesService>(),
                        sp.GetRequiredService<IPronunciationVoiceResolver>(),
                        uiDispatcherQueue,
                        sp.GetService<ILogger<WindowsAudioPlayerService>>()));
                services.AddSingleton<ISoundFeedbackService, SoundFeedbackService>();
                services.AddSingleton<IToastNotificationService, ToastNotificationService>();
                services.AddSingleton<IErrorHandlingService, ErrorHandlingService>();
                services.AddSingleton<IShellLauncherService, ShellLauncherService>();
                services.AddSingleton<IStartupOrchestrator, StartupOrchestrator>();
                services.AddSingleton<IShortcutManager, ShortcutManager>();

                // ViewModels (Isolated IServiceScope per ViewModel to prevent DbContext concurrency collisions across cached pages)
                AddIsolatedScopedViewModel<ShellViewModel>(services);
                AddIsolatedScopedViewModel<DashboardViewModel>(services);
                AddIsolatedScopedViewModel<RoadmapViewModel>(services);
                AddIsolatedScopedViewModel<VocabularyViewModel>(services);
                AddIsolatedScopedViewModel<ReviewViewModel>(services);
                AddIsolatedScopedViewModel<TestViewModel>(services);
                AddIsolatedScopedViewModel<GrammarViewModel>(services);
                AddIsolatedScopedViewModel<HomophonesViewModel>(services);
                AddIsolatedScopedViewModel<PhrasesViewModel>(services);
                AddIsolatedScopedViewModel<MemoryTipsViewModel>(services);
                AddIsolatedScopedViewModel<KnowledgeGraphViewModel>(services);
                AddIsolatedScopedViewModel<LearningStorageViewModel>(services);
                AddIsolatedScopedViewModel<SettingsViewModel>(services);
                AddIsolatedScopedViewModel<HelpViewModel>(services);
            })
            .Build();
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        var splashWindow = new Views.SplashWindow();
        splashWindow.Activate();
        _ = LaunchWithSplashAsync(splashWindow);
    }

    private async Task LaunchWithSplashAsync(Views.SplashWindow splashWindow)
    {
        while (true)
        {
            MainWindow? createdMainWindow = null;
            try
            {
                _isShuttingDown = false;
                var progress = new Progress<BootProgress>(p => splashWindow.ReportProgress(p));

                // 1. Build DI container off the UI thread so SplashWindow renders smoothly at 60fps
                _host ??= await Task.Run(() => BuildServiceHost(UIDispatcherQueue));

                var orchestrator = Services.GetRequiredService<IStartupOrchestrator>();

                // 2. Run real initialization (SQLite WAL, migrations, FSRS warmup) off the UI thread with retry support
                while (true)
                {
                    await Task.Run(() => orchestrator.InitializeAppAsync(CancellationToken.None, progress));
                    if (orchestrator.CurrentState == StartupState.Ready)
                    {
                        break;
                    }

                    var errorMsg = orchestrator.LastError?.Message ?? orchestrator.StatusMessage;
                    bool retryInit = await splashWindow.ShowErrorAndAwaitRetryAsync(errorMsg);
                    if (!retryInit)
                    {
                        await RunOnUIThreadAsync(() =>
                        {
                            splashWindow.Close();
                            Exit();
                        });
                        return;
                    }
                }

                // 3. Create MainWindow (Opacity=0), initialize Theme, pre-navigate ShellPage on the UI thread
                await RunOnUIThreadAsync(() =>
                {
                    if (SynchronizationContext.Current == null)
                    {
                        SynchronizationContext.SetSynchronizationContext(
                            new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(UIDispatcherQueue));
                    }

                    var mainWindow = new MainWindow();
                    createdMainWindow = mainWindow;
                    _window = mainWindow;

                    var themeService = Services.GetRequiredService<IThemeService>();
                    themeService.Initialize(mainWindow);

                    mainWindow.NavigateToShellAndPrepareReveal();
                    mainWindow.Activate();
                });

                // Allow ShellPage visual tree to settle before cross-fading
                await Task.Yield();

                // 4. Concurrent 180ms cross-fade: MainWindow 0->1 while SplashWindow fades out & scales 1.0->1.03
                await RunOnUIThreadAsync(() => Task.WhenAll(
                    createdMainWindow!.RevealMainWindowAsync(),
                    splashWindow.PlayExitTransitionAsync()));

                await RunOnUIThreadAsync(() =>
                {
                    createdMainWindow!.Closed += (_, args) =>
                    {
                        if (!args.Handled)
                        {
                            DisposeTrackedScopes();
                        }
                    };
                    splashWindow.Close();
                });
                return;
            }
            catch (Exception ex)
            {
                LogCrash("App.LaunchWithSplashAsync", ex, flushSynchronously: true);

                if (createdMainWindow != null)
                {
                    var windowToClose = createdMainWindow;
                    try
                    {
                        await RunOnUIThreadAsync(() =>
                        {
                            if (ReferenceEquals(_window, windowToClose))
                            {
                                _window = null;
                            }
                            windowToClose.Close();
                        });
                    }
                    catch { }
                }

                bool retry = await splashWindow.ShowErrorAndAwaitRetryAsync(ex.Message);
                if (!retry)
                {
                    await RunOnUIThreadAsync(() =>
                    {
                        splashWindow.Close();
                        Exit();
                    });
                    return;
                }
            }
        }
    }

    private Task RunOnUIThreadAsync(Action action)
    {
        if (UIDispatcherQueue.HasThreadAccess)
        {
            action();
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!UIDispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                action();
                tcs.SetResult();
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        }))
        {
            tcs.SetException(new InvalidOperationException("Failed to enqueue work onto the UI thread."));
        }
        return tcs.Task;
    }

    private Task RunOnUIThreadAsync(Func<Task> asyncAction)
    {
        if (UIDispatcherQueue.HasThreadAccess)
        {
            return asyncAction();
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!UIDispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                await asyncAction();
                tcs.SetResult();
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        }))
        {
            tcs.SetException(new InvalidOperationException("Failed to enqueue work onto the UI thread."));
        }
        return tcs.Task;
    }

    private static void AddIsolatedScopedViewModel<TViewModel>(IServiceCollection services)
        where TViewModel : class
    {
        services.AddTransient<TViewModel>(sp =>
        {
            var scope = sp.CreateScope();
            var instance = ActivatorUtilities.CreateInstance<TViewModel>(scope.ServiceProvider);
            _activeScopes.TryAdd(scope, 0);
            _viewModelScopeTable.AddOrUpdate(instance, scope);
            return instance;
        });
    }

    /// <summary>
    /// Returns the isolated IServiceProvider scope associated with a ViewModel, falling back to the root provider.
    /// </summary>
    public static IServiceProvider GetScopeProviderFor(object? viewModel)
    {
        if (viewModel != null && _viewModelScopeTable.TryGetValue(viewModel, out var scope))
        {
            return scope.ServiceProvider;
        }
        return Current.Services;
    }

    /// <summary>
    /// Releases the isolated DI scope (and DbContext) associated with a non-cached Page's ViewModel.
    /// </summary>
    public static void ReleaseScopeForPage(Microsoft.UI.Xaml.Controls.Page? page)
    {
        if (page == null) return;

        var viewModel = page is IScopedPage scopedPage
            ? scopedPage.ScopedViewModel
            : page.GetType().GetProperty("ViewModel")?.GetValue(page);
        if (viewModel == null) return;

        if (viewModel is IDisposable disposable)
        {
            try { disposable.Dispose(); } catch { }
        }

        if (_viewModelScopeTable.TryGetValue(viewModel, out var scope))
        {
            _viewModelScopeTable.Remove(viewModel);
            _activeScopes.TryRemove(scope, out _);
            try { scope.Dispose(); } catch { }
        }
    }

    private void DisposeTrackedScopes()
    {
        _isShuttingDown = true;

        // Flush SQLite WAL cleanly before tearing down DI host and scopes
        try
        {
            var hostRef = _host;
            var dbPath = hostRef?.Services.GetService<IDatabaseBackupService>()?.DatabasePath;
            if (!string.IsNullOrWhiteSpace(dbPath) && System.IO.File.Exists(dbPath))
            {
                using var conn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath};Pooling=False");
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
        finally
        {
            try { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); } catch { }
        }

        foreach (var scope in _activeScopes.Keys.ToList())
        {
            if (_activeScopes.TryRemove(scope, out _))
            {
                try { scope.Dispose(); } catch { }
            }
        }
        var host = Interlocked.Exchange(ref _host, null);
        try { host?.Dispose(); } catch { }
    }

    private static readonly System.Threading.Channels.Channel<string> CrashLogChannel =
        System.Threading.Channels.Channel.CreateBounded<string>(new System.Threading.Channels.BoundedChannelOptions(64)
        {
            FullMode = System.Threading.Channels.BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
    private static readonly object CrashFileLock = new();
    private static readonly Task CrashWriterTask = Task.Run(ProcessCrashLogQueueAsync);

    public static void LogCrash(string source, Exception? ex, string? extra = null, bool flushSynchronously = false)
    {
        try
        {
            var correlationId = Lexora.Infrastructure.Logging.CorrelationContext.Current ?? "system";
            var redactedExtra = Lexora.Infrastructure.Logging.SensitiveDataRedactor.Redact(extra);
            var redactedEx = ex == null ? string.Empty : Lexora.Infrastructure.Logging.SensitiveDataRedactor.Redact(ex.ToString());
            var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [cid:{correlationId}] [{source}] {redactedExtra}\n{ex?.GetType().FullName}: {Lexora.Infrastructure.Logging.SensitiveDataRedactor.Redact(ex?.Message)}\n{redactedEx}\n\n";

            if (flushSynchronously)
            {
                WriteCrashEntryToFile(text);
                return;
            }

            if (!CrashLogChannel.Writer.TryWrite(text))
            {
                WriteCrashEntryToFile(text);
            }
        }
        catch { }
    }

    private static async Task ProcessCrashLogQueueAsync()
    {
        await foreach (var entry in CrashLogChannel.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            WriteCrashEntryToFile(entry);
        }
    }

    private static void WriteCrashEntryToFile(string text)
    {
        try
        {
            var logDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Lexora",
                "logs");
            System.IO.Directory.CreateDirectory(logDir);
            var logPath = System.IO.Path.Combine(logDir, "crash.log");

            lock (CrashFileLock)
            {
                var fileInfo = new System.IO.FileInfo(logPath);
                if (fileInfo.Exists && fileInfo.Length > 2 * 1024 * 1024)
                {
                    var backupPath = System.IO.Path.Combine(logDir, "crash.old.log");
                    if (System.IO.File.Exists(backupPath)) System.IO.File.Delete(backupPath);
                    System.IO.File.Move(logPath, backupPath);
                }

                System.IO.File.AppendAllText(logPath, text);
            }
        }
        catch { }
    }
}
