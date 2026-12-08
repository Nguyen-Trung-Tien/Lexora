using Lexora.Application.Interfaces;
using Lexora.Application.Interfaces.Common;
using Lexora.Application.Interfaces.Security;
using Lexora.Domain.Interfaces;
using Lexora.Infrastructure.Data;
using Lexora.Infrastructure.Repositories;
using Lexora.Infrastructure.Services;
using Lexora.Infrastructure.Services.Common;
using Lexora.Infrastructure.Services.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lexora.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? databasePath = null)
    {
        var dbPath = databasePath;
        if (string.IsNullOrEmpty(dbPath))
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var lexoraDir = Path.Combine(appData, "Lexora", "data");
            Directory.CreateDirectory(lexoraDir);
            dbPath = Path.Combine(lexoraDir, "lexora.db");
        }

        var connectionString = $"Data Source={dbPath};Default Timeout=15;Foreign Keys=True;";

        services.AddSingleton<SqlitePragmaConnectionInterceptor>();

        services.AddDbContext<LexoraDbContext>((sp, options) =>
        {
            options.UseSqlite(connectionString)
                   .AddInterceptors(sp.GetRequiredService<SqlitePragmaConnectionInterceptor>());
        }, contextLifetime: ServiceLifetime.Scoped, optionsLifetime: ServiceLifetime.Singleton);

        services.AddDbContextFactory<LexoraDbContext>((sp, options) =>
        {
            options.UseSqlite(connectionString)
                   .AddInterceptors(sp.GetRequiredService<SqlitePragmaConnectionInterceptor>());
        }, ServiceLifetime.Singleton);

        // Repositories & Unit of Work
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IVocabularyRepository, VocabularyRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IGrammarRepository, GrammarRepository>();
        services.AddScoped<ILearningStorageRepository, LearningStorageRepository>();
        services.AddScoped<IHomophoneRepository, HomophoneRepository>();
        services.AddScoped<IRoadmapRepository, RoadmapRepository>();
        services.AddScoped<IConversationPhraseRepository, ConversationPhraseRepository>();
        services.AddScoped<IMemoryTipRepository, MemoryTipRepository>();
        services.AddScoped<IItemCalibrationRepository, ItemCalibrationRepository>();
        services.AddScoped<ILearningSignalRepository, LearningSignalRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Initializer
        services.AddScoped<SqliteDatabaseInitializer>();

        // File & Backup services
        services.AddSingleton<IAudioStorageService, LocalAudioStorageService>();
        services.AddSingleton<IDatabaseBackupService>(sp =>
            new DatabaseBackupService(dbPath, sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DatabaseBackupService>>()));
        services.AddScoped<IDataHealthService, DataHealthService>();

        // Review reminder & notifications
        services.AddScoped<IReviewReminderService, ReviewReminderService>();

        // User preferences persistence
        services.AddSingleton<IUserPreferencesService, UserPreferencesService>();

        // Production Software Update Service
        services.AddSingleton<IUpdateService, UpdateService>();

        // Release Notes Log Service
        services.AddSingleton<IReleaseNotesService, ReleaseNotesService>();

        // Phase 2 OS Security & Async Background Engine
        services.AddSingleton<IFileSystemGuard, FileSystemGuard>();
        services.AddSingleton<ISecretStore, DpapiSecretStore>();
        services.AddSingleton<IBackgroundTaskRunner>(_ => new BackgroundTaskRunner(maxConcurrency: 3));

        return services;
    }
}
