using Lexora.Application.DTOs.Search;
using Lexora.Application.Interfaces.Search;
using Lexora.Domain.Common;
using Lexora.Domain.Interfaces;

namespace Lexora.Application.Services.Search;

public sealed class CommandSearchService : ICommandSearchService
{
    private sealed record StaticCommandDescriptor(
        string Id,
        CommandSearchCategory Category,
        string DefaultTitle,
        string LocalizationKey,
        string RouteOrActionId,
        string[] Keywords);

    private static readonly IReadOnlyList<StaticCommandDescriptor> StaticCatalog =
    [
        new("nav-dashboard", CommandSearchCategory.Navigation, "Command Center", "Nav_Dashboard", "Hub_CommandCenter", ["dashboard", "home", "command", "tong quan"]),
        new("nav-knowledge", CommandSearchCategory.Navigation, "Lexicon Workspace", "Nav_Vocabulary", "Hub_KnowledgeStudio", ["vocab", "vocabulary", "dictionary", "tu vung", "tu dien"]),
        new("nav-topics", CommandSearchCategory.Navigation, "Vocabulary Topics", "Lexicon_TabTopics", "Hub_Lexicon_Topics", ["topic", "topics", "chu de", "nhom tu"]),
        new("nav-homophones", CommandSearchCategory.Navigation, "Homophones", "Lexicon_TabHomophones", "Hub_Lexicon_Homophones", ["homophone", "homophones", "dong am", "phat am"]),
        new("nav-storage", CommandSearchCategory.Navigation, "Learning Storage", "Lexicon_TabStorage", "Hub_Lexicon_Storage", ["storage", "notebook", "so tay", "luu tru"]),
        new("nav-graph", CommandSearchCategory.Navigation, "Knowledge Graph", "Lexicon_TabKnowledgeGraph", "Hub_Lexicon_KnowledgeGraph", ["graph", "network", "mang ngu nghia"]),
        new("nav-review", CommandSearchCategory.Navigation, "SRS & Smart Review", "Nav_Review", "Hub_SmartReview", ["review", "srs", "fsrs", "sm2", "on tap"]),
        new("nav-practice", CommandSearchCategory.Navigation, "Practice Arena", "Nav_Test", "Hub_PracticeArena", ["test", "quiz", "exam", "thi thu", "luyen tap"]),
        new("nav-grammar", CommandSearchCategory.Navigation, "Grammar Rules", "Nav_Grammar", "Hub_Grammar", ["grammar", "ngu phap", "cau truc"]),
        new("nav-phrases", CommandSearchCategory.Navigation, "Conversation Phrases", "Nav_Phrases", "Hub_Grammar_Phrases", ["phrase", "phrases", "giao tiep", "hoi thoai", "roleplay"]),
        new("nav-tips", CommandSearchCategory.Navigation, "Memory Tips", "Nav_MemoryTips", "Hub_Grammar_MemoryTips", ["tip", "tips", "mnemonic", "meo nho", "ghi nho"]),
        new("nav-roadmap", CommandSearchCategory.Navigation, "Roadmap & Analytics", "Nav_Roadmap", "Hub_RoadmapAnalytics", ["roadmap", "stats", "analytics", "lo trinh", "thong ke"]),
        new("nav-settings", CommandSearchCategory.Navigation, "Settings & Data", "Nav_Settings", "Hub_SettingsData", ["settings", "backup", "theme", "cai dat", "sao luu"]),
        new("nav-help", CommandSearchCategory.Navigation, "Help & Shortcuts", "Nav_Help", "Hub_Help", ["help", "faq", "shortcut", "tro giup", "phim tat"]),
        new("act-backup", CommandSearchCategory.Action, "Create Database Backup", "Settings_BackupNow", "Action_CreateBackup", ["backup", "db", "sao luu"]),
        new("act-update", CommandSearchCategory.Action, "Check for Updates", "Settings_CheckUpdates", "Action_CheckUpdates", ["update", "release", "cap nhat"]),
        new("act-import", CommandSearchCategory.Action, "Smart Import", "Vocab_SmartImport", "Action_SmartImport", ["import", "csv", "json", "anki", "nhap"]),
        new("act-theme", CommandSearchCategory.Action, "Toggle Theme", "Settings_Theme", "Action_ToggleTheme", ["theme", "dark", "light", "giao dien"])
    ];

    private readonly IVocabularyRepository _vocabularyRepository;
    private readonly IGrammarRepository _grammarRepository;
    private readonly IConversationPhraseRepository _phraseRepository;

    public CommandSearchService(
        IVocabularyRepository vocabularyRepository,
        IGrammarRepository grammarRepository,
        IConversationPhraseRepository phraseRepository)
    {
        _vocabularyRepository = vocabularyRepository ?? throw new ArgumentNullException(nameof(vocabularyRepository));
        _grammarRepository = grammarRepository ?? throw new ArgumentNullException(nameof(grammarRepository));
        _phraseRepository = phraseRepository ?? throw new ArgumentNullException(nameof(phraseRepository));
    }

    public async Task<Result<IReadOnlyList<CommandSearchItemDto>, AppError>> SearchAsync(
        string query,
        int maxResults = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            int boundedLimit = Math.Clamp(maxResults, 1, 50);
            var trimmed = query?.Trim() ?? string.Empty;
            var results = new List<CommandSearchItemDto>();

            // 1. Static Navigation Hubs & System Actions
            foreach (var item in StaticCatalog)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrEmpty(trimmed) ||
                    item.DefaultTitle.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                    item.Keywords.Any(k => k.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
                {
                    double score = string.IsNullOrEmpty(trimmed)
                        ? 0.5
                        : item.DefaultTitle.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.85;

                    results.Add(new CommandSearchItemDto(
                        item.Id,
                        item.Category,
                        item.DefaultTitle,
                        null,
                        item.LocalizationKey,
                        item.RouteOrActionId,
                        score));
                }
            }

            if (string.IsNullOrEmpty(trimmed))
            {
                return Result<IReadOnlyList<CommandSearchItemDto>, AppError>.Success(
                    results.Take(boundedLimit).ToList());
            }

            int perSourceTake = Math.Min(boundedLimit, 10);

            // 2. Vocabulary
            var words = await _vocabularyRepository.SearchAsync(
                searchTerm: trimmed,
                take: perSourceTake,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            foreach (var word in words)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var meaning = word.Meanings?.FirstOrDefault()?.DefinitionVi;
                double score = word.Term.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ? 1.0 :
                               word.Term.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase) ? 0.92 : 0.75;

                results.Add(new CommandSearchItemDto(
                    word.Id.ToString("N"),
                    CommandSearchCategory.Vocabulary,
                    word.Term,
                    meaning,
                    null,
                    $"vocab:{word.Id}",
                    score));
            }

            // 3. Grammar
            var grammarRules = await _grammarRepository.GetFilteredPagedAsync(
                skip: 0,
                take: perSourceTake,
                query: trimmed,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            foreach (var rule in grammarRules)
            {
                cancellationToken.ThrowIfCancellationRequested();
                double score = rule.Title.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase) ? 0.9 : 0.72;
                results.Add(new CommandSearchItemDto(
                    rule.Id.ToString("N"),
                    CommandSearchCategory.Grammar,
                    rule.Title,
                    rule.Structure,
                    null,
                    $"grammar:{rule.Id}",
                    score));
            }

            // 4. Conversation Phrases
            var phrases = await _phraseRepository.GetFilteredAsync(
                search: trimmed,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            foreach (var phrase in phrases.Take(perSourceTake))
            {
                cancellationToken.ThrowIfCancellationRequested();
                double score = phrase.PromptSentence.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase) ? 0.88 : 0.7;
                results.Add(new CommandSearchItemDto(
                    phrase.Id.ToString("N"),
                    CommandSearchCategory.Phrase,
                    phrase.PromptSentence,
                    phrase.PromptTranslation,
                    null,
                    $"phrase:{phrase.Id}",
                    score));
            }

            var ordered = results
                .OrderByDescending(r => r.MatchScore)
                .ThenBy(r => r.Title, StringComparer.OrdinalIgnoreCase)
                .Take(boundedLimit)
                .ToList();

            return Result<IReadOnlyList<CommandSearchItemDto>, AppError>.Success(ordered);
        }
        catch (OperationCanceledException)
        {
            return Result<IReadOnlyList<CommandSearchItemDto>, AppError>.Failure(
                AppError.Create(ErrorCodes.InternalTaskCancelled));
        }
    }
}
