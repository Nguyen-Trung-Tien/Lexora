using System.Reflection;
using System.Text.RegularExpressions;
using Lexora.Application.Interfaces;

namespace Lexora.Infrastructure.Services;

/// <summary>
/// Infrastructure service for loading, parsing, and caching offline release notes logs from markdown files.
/// </summary>
public sealed class ReleaseNotesService : IReleaseNotesService
{
    private readonly string _releaseNotesDir;
    private readonly string _currentVersion;
    private readonly Lazy<Task<IReadOnlyList<ReleaseNoteItem>>> _cachedNotes;

    public ReleaseNotesService(string? customNotesDirectory = null, string? customAppVersion = null)
    {
        _currentVersion = customAppVersion ?? ResolveCurrentAppVersion();
        _releaseNotesDir = customNotesDirectory ?? ResolveReleaseNotesDirectory();
        _cachedNotes = new Lazy<Task<IReadOnlyList<ReleaseNoteItem>>>(LoadNotesInternalAsync);
    }

    public async Task<IReadOnlyList<ReleaseNoteItem>> GetAllReleaseNotesAsync(CancellationToken cancellationToken = default)
    {
        return await _cachedNotes.Value;
    }

    public async Task<ReleaseNoteItem?> GetReleaseNoteAsync(string version, CancellationToken cancellationToken = default)
    {
        var all = await GetAllReleaseNotesAsync(cancellationToken);
        var norm = NormalizeVersion(version);
        return all.FirstOrDefault(n => NormalizeVersion(n.Version) == norm);
    }

    public async Task<ReleaseNoteItem?> GetCurrentVersionReleaseNoteAsync(CancellationToken cancellationToken = default)
    {
        var all = await GetAllReleaseNotesAsync(cancellationToken);
        return all.FirstOrDefault(n => n.IsCurrent) ?? all.FirstOrDefault();
    }

    private async Task<IReadOnlyList<ReleaseNoteItem>> LoadNotesInternalAsync()
    {
        var items = new List<ReleaseNoteItem>();

        if (Directory.Exists(_releaseNotesDir))
        {
            var files = Directory.GetFiles(_releaseNotesDir, "v*.md");
            foreach (var filePath in files)
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath); // e.g., "v1.6.1"
                var rawVersion = fileName.TrimStart('v', 'V');

                try
                {
                    var content = await File.ReadAllTextAsync(filePath);
                    var item = ParseMarkdownFile(rawVersion, content, _currentVersion);
                    items.Add(item);
                }
                catch
                {
                    // Ignore transient file read issues
                }
            }
        }

        if (items.Count == 0)
        {
            // Built-in fallback in case markdown directory was not bundled in the execution root
            items.AddRange(GetFallbackReleaseNotes(_currentVersion));
        }

        // Order descending by Semantic Version
        return items
            .OrderByDescending(i => ParseSemVer(i.Version))
            .ToList()
            .AsReadOnly();
    }

    private static ReleaseNoteItem ParseMarkdownFile(string version, string markdown, string currentVersion)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        string title = $"Lexora v{version}";
        string releaseDate = DateTime.Now.ToString("yyyy-MM-dd");
        string summary = string.Empty;

        // Parse title from '# Title'
        var titleLine = lines.FirstOrDefault(l => l.StartsWith('#'));
        if (!string.IsNullOrWhiteSpace(titleLine))
        {
            title = titleLine.TrimStart('#').Trim();
        }

        // Parse date from '> Ngày phát hành: YYYY-MM-DD'
        var dateMatch = Regex.Match(markdown, @"(\d{4}-\d{2}-\d{2})");
        if (dateMatch.Success)
        {
            releaseDate = dateMatch.Groups[1].Value;
        }

        // Parse summary from highlights section
        int highlightIdx = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Contains("Điểm nổi bật") || lines[i].Contains("Highlights"))
            {
                highlightIdx = i;
                break;
            }
        }

        if (highlightIdx >= 0 && highlightIdx + 1 < lines.Length)
        {
            for (int i = highlightIdx + 1; i < lines.Length && i < highlightIdx + 5; i++)
            {
                var line = lines[i].Trim();
                if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith('#') && !line.StartsWith("---"))
                {
                    summary = line;
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            summary = $"Lexora v{version} release featuring new capabilities and learning improvements.";
        }

        bool isCurrent = NormalizeVersion(version) == NormalizeVersion(currentVersion);

        return new ReleaseNoteItem(
            Version: version,
            Title: title,
            ReleaseDate: releaseDate,
            Summary: summary,
            MarkdownContent: markdown,
            IsCurrent: isCurrent);
    }

    private static string ResolveCurrentAppVersion()
    {
        try
        {
            var entry = Assembly.GetEntryAssembly();
            var name = entry?.GetName().Name;
            if (entry != null &&
                !string.IsNullOrEmpty(name) &&
                !name.StartsWith("testhost", StringComparison.OrdinalIgnoreCase) &&
                !name.StartsWith("vstest", StringComparison.OrdinalIgnoreCase) &&
                !name.StartsWith("xunit", StringComparison.OrdinalIgnoreCase))
            {
                var ver = entry.GetName().Version;
                if (ver != null && ver.Major > 0)
                {
                    return $"{ver.Major}.{ver.Minor}.{ver.Build}";
                }
            }
            var ownVer = typeof(ReleaseNotesService).Assembly.GetName().Version;
            if (ownVer != null && ownVer.Major > 0)
            {
                return $"{ownVer.Major}.{ownVer.Minor}.{ownVer.Build}";
            }
        }
        catch
        {
            // Fallback
        }

        return "0.0.0";
    }

    private static string ResolveReleaseNotesDirectory()
    {
        // 1. App output / installation folder
        var localDir = Path.Combine(AppContext.BaseDirectory, "release-notes");
        if (Directory.Exists(localDir))
        {
            return localDir;
        }

        // 2. Walk up to locate workspace root (for tests and development debugging)
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 6 && current != null; i++)
        {
            var candidate = Path.Combine(current.FullName, "release-notes");
            if (Directory.Exists(candidate) && Directory.GetFiles(candidate, "v*.md").Length > 0)
            {
                return candidate;
            }
            current = current.Parent;
        }

        return localDir;
    }

    private static Version ParseSemVer(string version)
    {
        var cleaned = NormalizeVersion(version);
        if (Version.TryParse(cleaned, out var parsed))
        {
            return parsed;
        }

        return new Version(0, 0, 0);
    }

    private static string NormalizeVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return "0.0.0";
        var cleaned = version.Trim().TrimStart('v', 'V');
        var dashIdx = cleaned.IndexOf('-');
        if (dashIdx >= 0) cleaned = cleaned[..dashIdx];
        var plusIdx = cleaned.IndexOf('+');
        if (plusIdx >= 0) cleaned = cleaned[..plusIdx];

        var parts = cleaned.Split('.');
        if (parts.Length == 1) return $"{parts[0]}.0.0";
        if (parts.Length == 2) return $"{parts[0]}.{parts[1]}.0";
        if (parts.Length >= 3) return $"{parts[0]}.{parts[1]}.{parts[2]}";
        return cleaned;
    }

    private static IReadOnlyList<ReleaseNoteItem> GetFallbackReleaseNotes(string currentVersion)
    {
        return new List<ReleaseNoteItem>
        {
            new(
                Version: "2.1.0",
                Title: "Lexora v2.1.0 — Master Consolidation, Obsidian Knowledge Graph & Theme Sync",
                ReleaseDate: "2026-12-08",
                Summary: "Lexora v2.1.0 completes the 6-Hub consolidation with 100% feature parity, an Obsidian-style Knowledge Graph, and synchronized Light/Dark modals.",
                MarkdownContent: "# Lexora v2.1.0 — Master Consolidation, Obsidian Knowledge Graph & Theme Sync\n> Release Date: 2026-12-08 | Version: 2.1.0\n\n## 🌟 Highlights\nLexora v2.1.0 completes the 6-Hub consolidation with 100% feature parity, an Obsidian-style interactive Knowledge Graph, and synchronized Light/Dark modals.",
                IsCurrent: NormalizeVersion("2.1.0") == NormalizeVersion(currentVersion)),

            new(
                Version: "2.0.0",
                Title: "Lexora v2.0.0 — 6-Hub Workspace, Closed-Loop Learning & Hardened Release",
                ReleaseDate: "2026-12-08",
                Summary: "Lexora v2.0.0 unifies the entire English learning workflow into a streamlined 6-Hub Fluent 2 workspace, introduces the Closed-Loop Learning Engine, and hardens offline reliability, security, and audio playback.",
                MarkdownContent: "# Lexora v2.0.0 — 6-Hub Workspace, Closed-Loop Learning & Hardened Release\n> Release Date: 2026-12-08 | Version: 2.0.0\n\n## 🌟 Highlights\nLexora v2.0.0 unifies the entire English learning workflow into a streamlined **6-Hub Fluent 2 workspace**, introduces the **Closed-Loop Learning Engine**, and hardens offline reliability, security, and audio playback.",
                IsCurrent: NormalizeVersion("2.0.0") == NormalizeVersion(currentVersion)),

            new(
                Version: "1.9.0",
                Title: "Lexora v1.9.0 — Fluent 2 UI Unification, 60fps Motion, Security Hardening & Clean Architecture",
                ReleaseDate: "2026-12-03",
                Summary: "Lexora v1.9.0 unifies the UI with reusable Fluent 2 components, introduces GPU-composited 60fps animations with Windows Reduced Motion support and shimmer loading skeletons, and hardens update security, lifecycle safety, and modular code cleanliness.",
                MarkdownContent: "# Lexora v1.9.0 — Fluent 2 UI Unification, 60fps Motion, Security Hardening & Clean Architecture\n> Release Date: 2026-12-03 | Version: 1.9.0\n\n## 🌟 Highlights\nLexora v1.9.0 elevates everyday study comfort with unified Fluent 2 interfaces, silky-smooth 60fps animations that automatically respect Windows Reduced Motion, GPU shimmer loading skeletons, and stronger data & update protections.\n\n## 🚀 New Features\n- **Unified Fluent 2 Components**: Added reusable `SearchFilterToolbarControl`, `StatMetricCardControl`, and `SemanticBadgeControl` alongside standardized `PageHeaderControl`, `EmptyStateControl`, and `PaginationBarControl` across workspace pages.\n- **Shimmer Skeleton Loading**: Added `ShimmerSkeletonControl` across Dashboard, Vocabulary, Grammar, Learning Storage, and Roadmap for fluid loading states.\n- **60fps Composition Motion & Accessibility**: Upgraded press/hover spring physics, staggered card entrances, connected animations, and full `UISettings.AnimationsEnabled` Reduced Motion support.\n\n## ⚡ Improvements & UX\n- **Consistent Corner Radii & Contrast**: Standardized border radius tokens and eliminated remaining style mismatches across Light, Dark, and High-Contrast themes.\n- **Smoother Navigation & Queries**: Split oversized Views and Services into clean domain partial classes and added `.AsSplitQuery()` optimizations for faster database loads.\n\n## 🛠️ Bug Fixes & Stability\n- **Security & Lifecycle Hardening**: Added trusted GitHub release URL + post-redirect validation in auto-updates, 20 MB import payload limits, path traversal guards, safe `async void` handling, and deterministic `Unloaded` cleanup.\n- **Mojibake & Thread-Safety Fixes**: Resolved UTF-8 display glitches, `TryEnqueue` thread dispatching, and stuck hover-scale pointer cancellation edge cases.",
                IsCurrent: NormalizeVersion("1.9.0") == NormalizeVersion(currentVersion)),

            new(
                Version: "1.8.0",
                Title: "Lexora v1.8.0 — Smart Search, Command Palette, Redesigned Settings & Theme Sync",
                ReleaseDate: "2026-11-19",
                Summary: "Lexora v1.8.0 introduces Fuzzy & Smart Search with a global Command Palette (Ctrl+K), a tabbed SelectorBar Settings hub, a streamlined Fluent 2 splash screen, and full Light/Dark theme synchronization for TeachingTips and popups.",
                MarkdownContent: "# Lexora v1.8.0 — Smart Search, Command Palette, Redesigned Settings & Theme Sync\n> Release Date: 2026-11-19 | Version: 1.8.0\n\n## 🌟 Highlights\nLexora v1.8.0 delivers faster navigation and a cleaner Fluent 2 workspace with **Fuzzy & Smart Search**, a global **Command Palette (`Ctrl+K`)**, a redesigned tabbed **Settings & Help Hub**, a sleeker **Splash Screen**, and reliable **Light/Dark Theme Synchronization**.\n\n## 🚀 New Features\n- **Fuzzy & Smart Search + Command Palette (`Ctrl+K`)**: Jump instantly to vocabulary, grammar rules, pages, or quick actions with typo-tolerant search.\n- **Tabbed Settings & Unified Help Hub**: Settings are organized cleanly into Appearance, Study, Data & Updates, and Help & About tabs via Fluent 2 `SelectorBar`.\n- **Reusable Layout Controls & Shortcut Routing**: Standardized page headers and consistent keyboard shortcut routing across workspaces.\n\n## ⚡ Improvements & UX\n- **Faster, Cleaner Splash Screen**: Streamlined startup animation and crisp Fluent 2 branding.\n- **Consistent Navigation Sidebar**: Consolidated Help into Settings for a distraction-free sidebar.\n\n## 🛠️ Bug Fixes & Stability\n- **Fixed Theme Switching Glitches**: Resolved Light/Dark theme mismatch on `TeachingTip` Quick Help popups and open overlays when toggling themes.",
                IsCurrent: NormalizeVersion("1.8.0") == NormalizeVersion(currentVersion)),

            new(
                Version: "1.7.0",
                Title: "Lexora v1.7.0 — Exam Intelligence, Dictation Grading, Anki Export & Fluent 2 Motion",
                ReleaseDate: "2026-11-17",
                Summary: "Lexora v1.7.0 introduces Word-by-Word Dictation Grading, Predictive Exam Score Simulator (TOEIC/IELTS/VSTEP), Anki HTML TSV Export, Offline Release Notes Log Viewer, Fluent 2 motion upgrades, and Smart Import resilience.",
                MarkdownContent: "# Lexora v1.7.0 — Exam Intelligence, Dictation Grading, Anki Export & Fluent 2 Motion\n> Release Date: 2026-11-17 | Version: 1.7.0\n\n## 🌟 Highlights\nLexora v1.7.0 delivers a major feature and UX upgrade featuring **Word-by-Word Dictation Grading**, a **Predictive Exam Score Simulator** (TOEIC/IELTS/VSTEP), **Anki HTML TSV Export** with global shortcuts (`Ctrl+Shift+D`, `Ctrl+Shift+R`), an **Offline Release Notes Log Viewer**, Fluent 2 motion physics, EF Core read optimizations, and Smart Import stability fixes.\n\n## 🚀 New Features\n- **Word-by-Word Dictation Grading**: Listening Lab grades dictation at the word level (correct, substituted, missing, extra) with match percentage.\n- **Predictive Exam Score Simulator**: Dashboard AI Intelligence predicts TOEIC (10–990), IELTS (0.0–9.0), and VSTEP (0.0–10.0) scores from SM-2/FSRS retention and target coverage.\n- **Anki HTML TSV Export & Global Shortcuts**: Export vocabulary with IPA, bilingual meanings, examples, and CEFR/Topic/Exam tags to `.tsv`, plus `Ctrl+Shift+D` and `Ctrl+Shift+R`.\n- **Offline Release Notes Log Viewer**: Browse version history in-app via `ReleaseNotesLogDialog`.\n- **Resilient Multi-Format Smart Parser & Tag Auto-Healing**: Supports TSV, CSV, Colon/Hyphen lists with automatic SQLite tag deduplication.\n\n## ⚡ Improvements & UX\n- **Fluent 2 Motion & 3D Flashcard Physics**: `ConnectedAnimationService`, 3D scale pulse flip, elastic celebration badge, and batched Bézier Knowledge Graph splines.\n- **EF Core & Responsive Optimizations**: `.AsNoTracking()` read queries, N+1 removal, and 1366x768 responsive layouts.\n\n## 🛠️ Bug Fixes & Stability\n- **Resolved Post-Import Native Crash (0xc0000005)**: Hardened `SafeDialogExtensions` popup detachment and double-click locking.\n- **Fixed Exam Tag Dictionary Key Collision**: Eliminated duplicate tag key collisions during batch imports.",
                IsCurrent: NormalizeVersion("1.7.0") == NormalizeVersion(currentVersion)),

            new(
                Version: "1.6.1",
                Title: "Lexora v1.6.1 — Interactive Fluent 2 Roadmap & System Polish",
                ReleaseDate: "2026-11-05",
                Summary: "Lexora v1.6.1 introduces a redesigned Fluent 2 Interactive Learning Pathway, next-generation FSRS v5 spaced repetition, and multi-word homophone comparison.",
                MarkdownContent: "# Lexora v1.6.1 — Interactive Fluent 2 Roadmap & System Polish\n> Release Date: 2026-11-05 | Version: 1.6.1\n\n## 🌟 Highlights\nLexora v1.6.1 introduces a redesigned **Fluent 2 Interactive Learning Pathway**, next-generation **FSRS v5 spaced repetition**, dynamic multi-word homophone comparison, and a 95% reduction in memory footprint.\n\n## 🚀 New Features\n- **Interactive Fluent 2 Learning Pathway**: Visual milestone tracks for TOEIC, IELTS, and VSTEP preparation with progressive lesson unlocking.\n- **FSRS v5 Spaced Repetition**: Memory stability and difficulty metrics for personalized vocabulary retention schedules.\n- **Multi-Word Homophone Sets**: Compare 3+ identically sounding words simultaneously (e.g., there / their / they're).\n- **Smart Adaptive Quiz Navigation**: Seamless transition to 'Finish Test' on the final quiz question.",
                IsCurrent: NormalizeVersion("1.6.1") == NormalizeVersion(currentVersion)),

            new(
                Version: "1.6.0",
                Title: "Lexora v1.6.0 — Adaptive Roadmap & Target Ecosystem",
                ReleaseDate: "2026-11-05",
                Summary: "Version 1.6.0 unveils the Adaptive Learning Roadmap module and introduces comprehensive system-wide keyboard shortcuts.",
                MarkdownContent: "# Lexora v1.6.0 — Adaptive Roadmap & Target Ecosystem\n> Release Date: 2026-11-05 | Version: 1.6.0\n\n## 🌟 Highlights\nVersion 1.6.0 unveils the **Adaptive Learning Roadmap** module and introduces comprehensive system-wide keyboard shortcuts for effortless navigation.\n\n## 🚀 New Features\n- **Adaptive Roadmap Engine**: Tailored study pathways matching user proficiency gaps.\n- **Global Keyboard Shortcuts (Ctrl + 1 to Ctrl + 9)**: Instant keyboard switching across study modules.",
                IsCurrent: NormalizeVersion("1.6.0") == NormalizeVersion(currentVersion))
        };
    }
}

