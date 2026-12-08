using Lexora.Application.Interfaces;
using Lexora.Application.SpacedRepetition;
using Lexora.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lexora.Presentation.Services;

public class StartupOrchestrator : IStartupOrchestrator
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<StartupOrchestrator> _logger;

    private StartupState _currentState = StartupState.Starting;
    private string _statusMessage = string.Empty;
    private double _currentProgress = 0.0;
    private Exception? _lastError;

    public StartupState CurrentState => _currentState;
    public string StatusMessage => _statusMessage;
    public double CurrentProgress => _currentProgress;
    public Exception? LastError => _lastError;

    public event EventHandler<StartupState>? StateChanged;
    public event EventHandler<string>? StatusMessageChanged;
    public event EventHandler<double>? ProgressChanged;

    public StartupOrchestrator(
        IServiceProvider serviceProvider,
        ILogger<StartupOrchestrator> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        var loc = _serviceProvider.GetService<ILocalizationService>();
        _statusMessage = loc?.GetString("Splash_StepVersionCheck") ?? "Checking version...";
        _currentProgress = 0.12;
    }

    public Task InitializeAppAsync(CancellationToken cancellationToken)
        => InitializeAppAsync(cancellationToken, progress: null);

    public async Task InitializeAppAsync(CancellationToken cancellationToken, IProgress<BootProgress>? progress)
    {
        var loc = _serviceProvider.GetService<ILocalizationService>();
        _lastError = null;
        SetState(StartupState.Starting);
        Report(progress, 0.15, loc?.GetString("Splash_StepVersionCheck") ?? "Checking version...", "Splash_StepVersionCheck");

        try
        {
            // Step 1: Validate preferences & version metadata
            cancellationToken.ThrowIfCancellationRequested();
            SetState(StartupState.Loading);
            using (var prefScope = _serviceProvider.CreateScope())
            {
                var prefs = prefScope.ServiceProvider.GetService<IUserPreferencesService>();
                prefs?.GetPreferences();
            }

            // Step 2: Initialize SQLite WAL & run non-destructive VersionedSqliteMigrator
            cancellationToken.ThrowIfCancellationRequested();
            Report(progress, 0.40, loc?.GetString("Splash_StepSqliteWal") ?? "Initializing SQLite WAL...", "Splash_StepSqliteWal");

            using (var scope = _serviceProvider.CreateScope())
            {
                var dbInitializer = scope.ServiceProvider.GetRequiredService<SqliteDatabaseInitializer>();
                await dbInitializer.InitializeAsync(cancellationToken);
            }

            // Background 24h Backup Rotation Check (non-blocking)
            _ = Task.Run(async () =>
            {
                try
                {
                    using var backupScope = _serviceProvider.CreateScope();
                    var backupService = backupScope.ServiceProvider.GetService<IDatabaseBackupService>();
                    if (backupService != null)
                    {
                        await backupService.EnsureAutoBackupAsync(
                            maxRetainedBackups: 5,
                            minInterval: TimeSpan.FromHours(24),
                            force: false,
                            cancellationToken: CancellationToken.None);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Background 24h auto-backup check encountered non-critical issue: {Message}", ex.Message);
                }
            }, CancellationToken.None);

            // Step 3: Warm FSRS Engine & Command Center summary
            cancellationToken.ThrowIfCancellationRequested();
            Report(progress, 0.72, loc?.GetString("Splash_StepFsrsEngine") ?? "Loading FSRS Engine...", "Splash_StepFsrsEngine");

            using (var warmupScope = _serviceProvider.CreateScope())
            {
                _ = warmupScope.ServiceProvider.GetService<ISpacedRepetitionEngine>();
                var statsService = warmupScope.ServiceProvider.GetService<IStatisticsService>();
                if (statsService != null)
                {
                    await statsService.GetDashboardSummaryAsync(cancellationToken);
                }
            }

            // Step 4: Ready
            cancellationToken.ThrowIfCancellationRequested();
            Report(progress, 1.00, loc?.GetString("Splash_StepReady") ?? "Ready", "Splash_StepReady");
            SetState(StartupState.Ready);
            _logger.LogInformation("Lexora application initialization completed successfully.");
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Lexora startup sequence was cancelled.");
            SetState(StartupState.Cancelled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lexora startup sequence failed.");
            _lastError = ex;
            var errFormat = loc?.GetString("Splash_StatusErrorFormat") ?? "Initialization error: {0}";
            SetStatus(string.Format(errFormat, ex.Message));
            SetState(StartupState.LoadingError);
        }
    }

    public async Task RetryAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrying Lexora application initialization...");
        await InitializeAppAsync(cancellationToken, progress: null);
    }

    private void Report(IProgress<BootProgress>? progress, double value, string message, string stepKey)
    {
        SetProgress(value);
        SetStatus(message);
        progress?.Report(new BootProgress(value, message, stepKey));
    }

    private void SetState(StartupState state)
    {
        _currentState = state;
        StateChanged?.Invoke(this, state);
    }

    private void SetStatus(string message)
    {
        _statusMessage = message;
        StatusMessageChanged?.Invoke(this, message);
    }

    private void SetProgress(double progress)
    {
        _currentProgress = Math.Clamp(progress, 0.0, 1.0);
        ProgressChanged?.Invoke(this, _currentProgress);
    }
}
