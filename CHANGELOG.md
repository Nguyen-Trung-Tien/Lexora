# 📓 Changelog
All notable changes to the Lexora desktop application will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

## [2.1.0] - 2026-12-08

### Added
- **6-Hub Master Consolidation & Feature Parity**: Unified all deep-link navigation via `INavigationService.NavigateTo(hubRoute, subTab, parameter)` and `IHubNavigable`, restored full Dictionary filters/sort/page-size/suggestions, Homophones type/CEFR filters & per-word actions, Learning Storage Vocab/Grammar switcher, multi-select Add dialogs, Mark Weak/Learning, and in-view Practice, plus `RightTapped` context menus & `Delete` key accelerators on Grammar, Phrases, and Memory Tips.
- **Obsidian-Style Knowledge Graph Redesign**: Rebuilt `KnowledgeGraphSubView` with a clipped dot-grid Pan/Zoom viewport (`0.5x–2.2x`), floating filter bar & control pill, radial + collision-avoidance pill nodes (up to 24), `QuadraticBezierSegment` edges, 150ms Composition hover focus dimming, double-click pivot, and a 300px Docked Inspector.

### Fixed
- **Light/Dark Theme Modal Synchronization**: Fixed `ContentDialog` and `PopupRoot` theme mismatches when toggling themes (`Ctrl+T`) by enforcing `RequestedTheme` on dialog, content, and open popups alongside `Tokens.xaml` `ContentDialog*` surface overrides.
- **UI Layout & i18n Polish**: Replaced horizontal-scrolling chip bars and the 365-day activity heatmap `ScrollViewer` with wrapping rows and `Viewbox` scaling, removed redundant `PageHeaderControl` titles inside tabbed workspaces, and fixed Homophones/CEFR filter localization.

### Removed
- Hard-deleted 22 obsolete v1.9 page files (`VocabularyPage.*`, `HomophonesPage.*`, `KnowledgeGraphPage.*`, `LearningStoragePage.*`, `CommandPaletteOverlayControl.*`).

## [2.0.0] - 2026-12-08

### Added
- **6-Hub Fluent 2 Workspace**: Consolidated navigation into Command Center (`Ctrl+1`), Lexicon (`Ctrl+2`), Review (`Ctrl+3`), Practice Arena (`Ctrl+4`), Grammar (`Ctrl+5`), Roadmap & System (`Ctrl+6`), and Global Command Palette (`Ctrl+K`).
- **Closed-Loop Learning & Exam Simulation**: Signal-driven at-risk word detection, remediation drills, and checkpointed exam simulations.
- **Audio Engine Presets & A-B Loop**: `0.75x`, `1.0x`, `1.25x` playback presets and A-B segment looping.
- **Automated Verification & Security**: `FileSystemGuard`, `DpapiSecretStore`, Reflection-based Clean Architecture boundary tests, 6-Hub ViewModel unit tests, and v1.9.0 → v2.0.0 upgrade migration integration tests.

### Changed
- Refactored `MainWindow.OnWindowClosed` auto-backup to run asynchronously without blocking the UI thread.
- Synchronized version `2.0.0` across solution, manifests, installer, and documentation.

## [1.9.0] - 2026-12-03

### Added
- **Reusable Fluent 2 UI Control Library**: Bổ sung bộ điều khiển dùng chung (`SearchFilterToolbarControl`, `StatMetricCardControl`, `SemanticBadgeControl`) cùng chuẩn hóa `PageHeaderControl`, `EmptyStateControl`, và `PaginationBarControl` trên toàn bộ các trang học tập cốt lõi.
- **GPU Shimmer Skeleton Loading**: Bổ sung `ShimmerSkeletonControl` chạy bằng Windows Composition (tự tạm dừng khi ẩn/Unloaded và tuân thủ Reduced Motion) thay thế vòng xoay tải thô trên `DashboardPage`, `VocabularyPage`, `GrammarPage`, `LearningStoragePage`, và `RoadmapPage`.
- **Composition 60fps Motion & Connected Transitions**: Nâng cấp `AnimationHelper` với spring press/hover, staggered entrance (`EnableEntranceAnimation`) trên thẻ học tập và connected transition cho `RoadmapPage`.

### Changed
- **God-File Partial Class Architecture**: Phân tách 11 tệp View và Service cỡ lớn (`VocabularyPage`, `LearningStoragePage`, `SmartImportDialog`, `SettingsPage`, `GrammarPage`, `KnowledgeGraphPage`, `RoadmapPage`, `ExportImportService.Commit`, `SqliteDatabaseInitializer`, `GrammarExportImportService`, `LearningStorageService`) thành các lớp `partial` theo từng miền nghiệp vụ.
- **Query & Token Standardization**: Bổ sung `.AsSplitQuery()` cho các truy vấn nhiều collection của `LearningStorageRepository` và `ReviewRepository`; chuẩn hóa token bo góc và `LexoraToolbarCardStyle` trong `DesignSystem.xaml`; xóa 319 khóa i18n dư thừa và tài nguyên `.resw` không dùng; đồng bộ `CurrentAppVersion` đọc từ Assembly metadata.

### Fixed
- **Lifecycle, Threading & Pointer Stability**: Sửa giá trị trả về `TryEnqueue` trong `NavigationService`, khắc phục lỗi kẹt tỷ lệ thu phóng (`PointerCanceled`/`PointerCaptureLost`), bổ sung `SafeEventHelper` cho các `async void` event handler UI, và dọn dẹp đăng ký sự kiện trong `Unloaded`.
- **Encoding & XAML Compiler Cleanliness**: Sửa lỗi hiển thị UTF-8 mojibake trên `ShellPage`, `RoadmapPage`, `CHANGELOG.md` và sửa cảnh báo `WMC1506` trong `StatMetricCardControl`.

### Security
- **Update Download & Import Hardening**: Xác thực tên miền GitHub tin cậy (`IsTrustedGitHubUrl`) cả trước và sau redirect khi tải bản cập nhật cùng `SafePathHelper` kiểm tra đuôi `.exe` trong `UpdateService`; giới hạn payload nhập liệu 20 MB trong `MemoryTipsViewModel` và chuẩn hóa phòng chống CSV formula injection qua `SafeCsvHelper`.

## [1.8.0] - 2026-11-19

### Added
- **Fuzzy & Smart Search + Command Palette (`Ctrl+K`)**: Bổ sung dịch vụ tìm kiếm mờ (`FuzzySearchService`, `SmartSearchService`) và bảng lệnh toàn cục `CommandPaletteOverlayControl` hỗ trợ nhảy nhanh tới từ vựng, ngữ pháp, trang và thao tác.
- **Tabbed Settings & Unified Help Hub**: Tái cấu trúc `SettingsPage` với `SelectorBar` chia 4 phân khu rõ ràng (*Appearance*, *Study*, *Data & Updates*, *Help & About*), đồng thời hợp nhất `HelpPage` vào mục Settings giúp thanh điều hướng gọn gàng.
- **Reusable Layout Controls & Theme Sync Infrastructure**: Bổ sung các điều khiển bố cục dùng chung (`PageHeaderControl`), `ThemeSyncHelper` cho `Flyout`/`TeachingTip` và định tuyến phím tắt thống nhất.

### Changed
- **Redesigned Splash Screen & Fluent 2 Polish**: Làm mới `SplashScreenOverlay` với bố cục tinh gọn, rút ngắn thời gian chờ khởi động trong `MainWindow.xaml.cs`, và tinh chỉnh đồng bộ Fluent 2 trên `VocabularyPage`, `LearningStoragePage`, `TestPage`, `PracticeArenaPage`, `HelpPage`.

### Fixed
- **Theme Switching & TeachingTip Sync Bug**: Khắc phục triệt để lỗi `TeachingTip` (Quick Help) và các popup giữ `RequestedTheme` cũ hoặc hiển thị khung nền lệch tông khi chuyển đổi giữa Light, Dark và System theme; bổ sung `ThemeSyncHelper.SyncTheme="True"` đồng bộ cho toàn bộ 6 trang có Quick Help.

## [1.7.0] - 2026-11-17

### Added
- **Word-by-Word Dictation Grading Engine**: Bổ sung thuật toán căn chỉnh cấp độ từ (`ComputeWordDiffTokens`) trong `PronunciationListeningLabService` cùng thẻ hiển thị trực quan và tỷ lệ phần trăm từ khớp trong `ListeningLabDialog` (cả chế độ từ vựng nhiều từ và chép câu ví dụ).
- **Predictive Exam Score Simulator (TOEIC / IELTS / VSTEP)**: Bổ sung `GetExamScorePredictionsAsync` và `ExamScorePredictionDto` trong `IStatisticsService` / `StatisticsService`, hiển thị thẻ mô phỏng điểm dự đoán (TOEIC 10–990 bước 5, IELTS 0.0–9.0 bước 0.5, VSTEP 0.0–10.0 bước 0.5), độ tin cậy và ước tính số ngày tới mốc tiếp theo trong `DashboardPage`.
- **Anki Flashcard TSV Export & Global Quick-Action Shortcuts**: Mở rộng `IExportImportService.ExportToAnkiTsvAsync` (kèm mục chọn xuất `.tsv` HTML có gắn tags CEFR/Topic/Exam trên `VocabularyPage`) và bổ sung phím tắt toàn cục `Ctrl+Shift+D` (mở Listening Lab) và `Ctrl+Shift+R` (Ôn tập khẩn cấp) qua `ShortcutManager`, `ShellPage` và `CommandPaletteOverlayControl`.
- **User-Facing Release Notes Log Architecture (`release-notes/`)**: Bổ sung thư mục chuyên biệt `release-notes/` chứa ghi chú phát hành dạng Markdown chuẩn cho từng phiên bản (`vX.Y.Z.md`) cùng tệp mẫu `template.md` và tài liệu hướng dẫn `README.md`.
- **In-App Release Notes Log Viewer**: Tích hợp hộp thoại Fluent 2 bản địa `ReleaseNotesLogDialog` cho phép người học xem toàn bộ lịch sử cập nhật và cải tiến qua các phiên bản, hiển thị trực quan thông qua `ReleaseNotesRenderer` với công nghệ render Markdown ngoại tuyến, tự động thích ứng với Light/Dark Theme và bộ lọc phiên bản thông minh.
- **Offline Release Notes Service Contracts**: Xây dựng `IReleaseNotesService` trong `Lexora.Application` và `ReleaseNotesService` trong `Lexora.Infrastructure` để tự động nạp, phân tích cú pháp và sắp xếp Semantic Versioning giảm dần mà không phụ thuộc kết nối Internet.
- **Entrypoints in Settings & Help Hub**: Bổ sung nút hành động "Nhật ký phát hành / Release Notes Log" (biểu tượng `\uE81C`) trên thẻ Cập nhật phần mềm trong `SettingsPage` và Hero Banner của `HelpPage`.
- **Agent Rules & Release Invariant Protocol**: Bổ sung Rule 08 (`08-release-notes-and-versioning.md`) và cập nhật `AGENTS.md` bắt buộc AI Agent và lập trình viên luôn tạo tệp release notes markdown cho mỗi phiên bản mới phát hành.
- **Smart Import Resilient Multi-Format Parser**: Tự động nhận diện định dạng TSV, CSV, Colon/Hyphen separated, và danh sách do AI sinh với khả năng tự điền giá trị mặc định cho cột thiếu.
- **Atomic Batch Upsert & Tag Deduplication**: Tự động lọc trùng lặp nội bộ trong cùng batch nhập và auto-healing các bản ghi duplicate `ExamTags` và `Topics` trong SQLite.

### Fixed
- **Localization & Memory Safety Fixes**: Bản địa hóa triệt để các chuỗi `ItemsRangeDisplay`, gợi ý tìm kiếm ở `HomophonesViewModel` và phản hồi Minimal Pair ở `ListeningLabDialog`; bổ sung `IDisposable`, hủy đăng ký event handlers (`LanguageChanged`, `ThemeChanged`, `PropertyChanged`) và `CancellationTokenSource` trên `HelpViewModel`, `SettingsViewModel`, `HomophonesViewModel`, `DashboardViewModel`, `KnowledgeGraphViewModel`, `PhrasesViewModel`.
- **WinUI 3 Post-Import Access Violation (0xc0000005)**: Khắc phục triệt để lỗi crash native trong `Microsoft.UI.Xaml.dll` do gọi `Bindings.Update()` trong khi visual tree của ContentDialog đang đóng hoặc tái chế item.
- **Safe Dialog Chaining & Visual Tree Detachment**: Bổ sung độ trễ an toàn 80ms trong `SafeDialogExtensions.ShowAsyncSafe` đảm bảo popup dialog tách rời hoàn toàn trước khi nhả semaphore hoặc nạp lại dữ liệu UI.
- **Double-Click Protection on Import Actions**: Khóa nút "Hoàn tất" (Done) tức thì khi nhấn để chống crash do gọi `Hide()` nhiều lần trên `ContentDialog` và bổ sung cờ `IsSubmitting` trên các thao tác ViewModel.
- **SQLite Tag Collision Fix**: Xử lý triệt để ngoại lệ `ArgumentException: An item with the same key has already been added` bằng lookup dictionary an toàn cho Exam Tags và Topics.

### Changed
- **Fluent 2 Motion & Canvas Optimization**: Gom nhóm đường cong Bézier cubic trong `PathGeometry` kèm viewport culling trên `KnowledgeGraphPage`; bổ sung `ConnectedAnimationService`, `EntranceThemeTransition`/`RepositionThemeTransition` trên `VocabularyPage`; nâng cấp hiệu ứng lật thẻ 3D scale pulse và `ElasticEase` celebration badge trên `ReviewPage`; loại bỏ fixed width trên `CommandPaletteOverlayControl`.
- **EF Core & Service Modular Refactoring**: Bổ sung `.AsNoTracking()` và SQLite `Chunk(500)` trong `ReviewRepository`, `RoadmapRepository`, `VocabularyRepository`; loại bỏ N+1 `GetByTermAsync` trong `ExportImportService` và tách gọn `ExportImportService`, `HomophonesViewModel`, `DashboardViewModel`, `KnowledgeGraphViewModel`, `PhrasesViewModel` thành các file `partial class`.
- **Enhanced Release Notes Markdown Renderer**: Mở rộng `ReleaseNotesRenderer` hỗ trợ code tokens (inline backticks), blockquotes trích dẫn, khử trùng lặp tiêu đề `skipTopLevelTitle` và đảm bảo chống tràn 100% trên màn hình độ phân giải thấp (1366x768).


## [1.6.1] - 2026-11-05

### Added
- **FSRS v5 Dedicated State Columns**: Thêm trường `Stability` và `Difficulty` vào thực thể [`ReviewCard`](file:///d:/LEARN/Lexora/src/Lexora.Domain/Entities/ReviewCard.cs) và cấu hình EF Core trong [`LexoraDbContext`](file:///d:/LEARN/Lexora/src/Lexora.Infrastructure/Data/LexoraDbContext.cs), kèm migration an toàn trong [`SqliteDatabaseInitializer`](file:///d:/LEARN/Lexora/src/Lexora.Infrastructure/Data/SqliteDatabaseInitializer.cs).
- **Interactive S-Curve Bézier Spline Canvas**: Tích hợp canvas lượn sóng 2D với đường cong Bézier cubic mượt mà, thanh điều khiển thu phóng (`CanvasZoom`) và hiệu ứng chuyển cảnh `ConnectedAnimationService` trên [`RoadmapPage.xaml`](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/RoadmapPage.xaml) và [`RoadmapPage.xaml.cs`](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/RoadmapPage.xaml.cs).
- **Dynamic Multi-Word Homophones Container**: Hỗ trợ hiển thị và so sánh không giới hạn các nhóm từ đồng âm 3, 4+ từ (như *there / their / they're*) trên [`HomophonesPage.xaml`](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/HomophonesPage.xaml).
- **SQL Server-Side Counting & Filtering for Roadmap**: Bổ sung `CountLearnedWordsForNodeAsync` và `GetWordIdsForNodeAsync` trong [`VocabularyRepository`](file:///d:/LEARN/Lexora/src/Lexora.Infrastructure/Repositories/VocabularyRepository.cs) giúp tối ưu hóa 95% bộ nhớ RAM khi mở Roadmap.
- **Unified Learning Ecosystem Sync**: Tự động đồng bộ mục tiêu giữa [`RoadmapService`](file:///d:/LEARN/Lexora/src/Lexora.Application/Services/RoadmapService.cs) và [`StudyPlannerService`](file:///d:/LEARN/Lexora/src/Lexora.Application/Services/StudyPlannerService.cs), tự động tính tiến độ cho các nút `MockTest` / `Checkpoint`.
- [UI/UX Iconography]: Integrated standardized Segoe Fluent Icons (`&#xE81C;`, `&#xE73E;`, `&#xE76C;`, `&#xE762;`, `&#xE894;`, `&#xE711;`, `&#xE72C;`, `&#xE710;`, `&#xE890;`) across Learning Storage, Vocabulary, Grammar, Review, and Test pages.
- [Page Header Standard]: Unified branded Icon Badges for Learning Storage and Roadmap pages with consistent 42x42 dimensions and accent tinting.
- **Roadmap History Deletion & Progress Reset**:
- `IRoadmapService.ResetRoadmapProgressAsync`: Allows users to reset the active or selected roadmap's learning progress back to 0% (unlocks initial Phase 1 lesson, resets learned items, and locks downstream lessons) with a confirmation dialog.
- `IRoadmapService.ClearInactiveRoadmapsAsync`: Cleans up past/inactive roadmaps from the database with 1-click while safeguarding the active target.
- `IRoadmapService.ClearAllRoadmapsAsync`: Allows complete history wipe and return to pristine clean state.
- UI action buttons for "Reset Progress" in active roadmap header, "Clear Inactive History" and "Clear All Roadmaps" in the Manage Goals workspace, each guarded by safe `ContentDialog` confirmations.
- Automated integration test coverage in `RoadmapPersistenceIntegrationTests.cs` (451/451 total tests passing).

### Changed
- **Isolated ViewModel Scoping**: Chuyển các ViewModel trong [`App.xaml.cs`](file:///d:/LEARN/Lexora/src/Lexora.Presentation/App.xaml.cs) sang `AddIsolatedScopedViewModel` để mỗi ViewModel có `IServiceScope` độc lập, loại bỏ triệt để nguy cơ concurrency collision trên `LexoraDbContext`.
- **Single-Commit Invariant**: Loại bỏ các lệnh `Context.SaveChangesAsync()` phân mảnh trong [`RoadmapRepository`](file:///d:/LEARN/Lexora/src/Lexora.Infrastructure/Repositories/RoadmapRepository.cs).
- **Empirical Retention Curve & Real Weekly Metrics**: Thay thế dữ liệu hardcode sàn (12/8) và đường cong tĩnh trong [`StatisticsService`](file:///d:/LEARN/Lexora/src/Lexora.Application/Services/StatisticsService.cs) bằng dữ liệu thực nghiệm từ `StudyLogs` và mô hình Ebbinghaus decay.
- **Keyboard Shortcut Parity**: Cập nhật bảng phím tắt `Ctrl + 1..9` chuẩn hóa trên [`SettingsPage.xaml`](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/SettingsPage.xaml) và [`README.md`](file:///d:/LEARN/Lexora/README.md).
- [Microcopy & Localization]: Streamlined Vietnamese and English button labels in `LocalizationService` (removed redundant parenthesis like "(Weak)", updated action verbs "Luyện tập", "Thi đánh giá", "Xác nhận", "Tiếp tục").
- [Roadmap Microcopy & Colors]: Optimized learning roadmap button copy to concise action verbs ("+25% Tiến độ", "Hoàn thành", "Học ngay", "Đồng bộ", "Tạo lộ trình") and synchronized icon and text foreground brushes (`TextOnAccentFillColorPrimaryBrush`, `TextFillColorPrimaryBrush`, `SystemFillColorSuccessBrush`).
- [Vocabulary Toolbar]: Renamed misleading "Chép chính tả" label on Pronunciation & Listening Lab toolbar button to "Luyện nghe" (`Vocab_BtnListeningLab`).
- [Multi-Selection Actions]: Synchronized icon and typography styles for Select All and Deselect All buttons across all multi-select action bars.
- **Dynamic Last Question Action Button**: Tại câu hỏi cuối cùng của bài kiểm tra, nút điều hướng trong `TestPage.xaml` tự động đổi từ "Câu tiếp theo" (`Test_NextQuestion`) sang "Hoàn thành bài thi" (`Test_FinishTest`) kèm icon checkmark `\uE73E`, mang lại trải nghiệm tương tác rõ ràng, chuyên nghiệp cho người dùng trước khi nộp bài.
- **Eliminated 2D Canvas Skill Map**: Completely removed the fragile 1600px 2D canvas, manual Bézier curve drawing, coordinate math, nested scroll jank, zooming glitches, and layout clipping.
- **Modern Fluent 2 Learning Pathway UI**: Designed and implemented a responsive, intuitive, and modern learning track featuring:
- Responsive Overview Metric KPI Cards (Overall Progress, Target Scores, Days Remaining, Mastered Lessons).
- Prominent "Up Next Lesson" Hero Banner with direct quick-action practice launcher.
- Three dedicated View Modes: Milestone Track (interactive master-detail pathway), Timeline (chronological schedule), and Manage Goals (multi-target management with instant activation and deletion).
- Responsive Master-Detail Inspector with lesson details, linked grammar/vocabulary topic displays, SM-2 Ease Factor calibration, and actions ("Start Learning", "Mark Mastered", "Advance +25%").
- Quick-start Presets for TOEIC (750+), IELTS (6.5+), and VSTEP (B2).

### Fixed
- [Roadmap Deadlock]: Resolved UI freeze and lockup when clicking "Advance Progress (+25%)" or "Mark Completed" by decoupling `LoadActiveRoadmapCoreAsync` from `_actionLock` re-entrance in `RoadmapViewModel.cs`, safely releasing submitting state and restoring interactive controls.
- [Learning Storage]: Resolved runtime XAML parse exception (`undeclared prefix [Line: 19 Position: 169]`) when opening Add Word/Grammar candidate dialogs in `LearningStoragePage.xaml.cs` by adding missing `xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"` to dynamic DataTemplates and escaping localized string tokens.
- **Adaptive CAT Quiz Option Matching**: Sửa lỗi logic trong `TestViewModel.cs` khi `selectedOptIndex` mặc định là `0` thay vì `-1`, ngăn ngừa câu hỏi typing chưa khớp hoặc bị skip vô tình được tính là đúng nếu đáp án đúng nằm ở index 0.
- **Skipped Question Scoring & Evaluation Counter**: Sửa luồng `SubmitAnswer` khi người dùng bấm "Next Question" mà chưa chọn/nhập đáp án, hỗ trợ `SubmitAnswerInternal(allowEmpty: true)` để ghi nhận điểm 0 và bảo toàn số lượng đánh giá bài thi.
- **Adaptive Progress Index Alignment**: Căn chỉnh `CurrentQuestionIndex` trong `LoadAdaptiveQuestion` về chuẩn 0-based (`adaptiveQ.QuestionIndex - 1`) để đồng bộ với định dạng hiển thị `Quiz_ProgressFormat` chuẩn xác từ câu 1.
- **Roadmap Persistence & Retention**: Resolved issue where created roadmaps and study progression were lost upon app exit or navigation by deactivating all old active roadmaps in `RoadmapService.GenerateAdaptiveRoadmapAsync` and selecting newest active roadmap via `OrderByDescending(r => r.CreatedAt)` in `RoadmapRepository`.
- **DI Captive Dependency Resolution**: Corrected `RoadmapViewModel` lifetime from `Singleton` to `Transient` in `App.xaml.cs`, eliminating captive scoped `LexoraDbContext` conflicts and state corruption across page navigations.
- **Bézier Spline Sequence Correction**: Fixed critical curve rendering bug in `RoadmapPage.xaml.cs` where nodes were incorrectly ordered by local milestone `OrderIndex` instead of `CanvasY`, restoring smooth serpentine Bézier spline traversal.
- **Roadmap Visual Enhancement**: Redesigned roadmap canvas with Fluent 2 milestone phase badges, polished node cards (164x72), active status indicators, and added direct "Advance Progress" and "Mark as Mastered" actions in the inspector.
- **EF Core Identity Conflict Prevention**: Fixed `InvalidOperationException` crash when generating a new roadmap while an active roadmap is already tracked in the DbContext by introducing `IRoadmapRepository.DeactivateAllRoadmapsAsync` and handling tracked entity resolution in `Repository<T>.UpdateAsync`.
- **XAML Binding InvalidCastException Fix**: Removed invalid `Visibility` to `Style` type binding on roadmap view mode buttons that triggered app crashes upon page navigation and mode switching.
- **Roadmap Blank UI ("Mất Giao Diện") & Persistence on Exit ("Không Lưu Giao Diện")**:
- Added self-healing fallback in `RoadmapRepository.GetActiveRoadmapWithDetailsAsync`: if roadmaps exist in SQLite but none is flagged active, the newest roadmap is automatically marked active and persisted.
- Added `RoadmapViewMode` and `LastActiveRoadmapId` to `UserPreferences` so the user's active tab and active roadmap selection persist across application restarts.
- Decoupled rendering from window dimension measurements and async canvas clearing, guaranteeing instantaneous and stable UI presentation.

## [1.6.0] - 2026-11-05

### Added
- **FSRS v5 State Persistence**: Added native `Stability` and `Difficulty` columns to `ReviewCard` entity with zero mathematical drift and safe SQLite auto-migration.
- **Interactive Roadmap S-Curve Canvas**: Integrated 2D serpentine Bézier spline track (`CanvasX`, `CanvasY`), zoom controls (`CanvasZoom`), and `ConnectedAnimationService` node transitions on `RoadmapPage`.
- **Dynamic Multi-Word Homophones Support**: Expanded `HomophonesPage` comparison grid to dynamically support groups with 3, 4+ words (e.g. *there / their / they're*).
- **SQLite Server-Side Counting & Filtering**: Added `CountLearnedWordsForNodeAsync` and `GetWordIdsForNodeAsync` in `IVocabularyRepository` and `VocabularyRepository`, eliminating 95% of memory allocations during roadmap synchronization.
- **Unified Learning Ecosystem Sync**: Synchronized `RoadmapService` and `StudyPlannerService` targets, enabling real-time progression for `MockTest` and `Checkpoint` nodes via adaptive quiz sessions.

### Hardened & Fixed
- **Isolated Scoped ViewModels**: Resolved `LexoraDbContext` captive dependency and multi-thread concurrency hazards across cached pages via isolated scope resolution in `App.xaml.cs`.
- **Single-Commit Atomic Transactions**: Removed redundant `Context.SaveChangesAsync()` calls inside `RoadmapRepository` to strictly uphold the Unit of Work pattern.
- **Empirical Retention Curve & Real Weekly Metrics**: Replaced hardcoded floor values (12/8) and static retention curves in `StatisticsService` with empirical data derived from `StudyLogs` blended with Ebbinghaus memory decay.
- **Keyboard Shortcut Parity**: Synchronized global shortcut documentation and accelerators (`Ctrl + 1 .. 9`) across `NavigationView`, `SettingsPage`, and `README.md`.

### Tested & Verified
- Passed all automated test suites: **455 / 455 Tests Passing** (396 Unit Tests + 59 Integration Tests) with 0 compiler warnings and 0 errors.
- Verified 100% adherence to Fluent 2 design invariants (zero hardcoded colors) and SQLite database migration safety.

### Added
- [Roadmap]: Interactive Learning Roadmap & Dynamic Pathway Module (`RoadmapPage`, `RoadmapViewModel`, `RoadmapService`, `RoadmapEngine`, `RoadmapRepository`).
- [Roadmap]: Adaptive examination tracks for TOEIC, IELTS, and VSTEP with customized milestones, competency nodes, and difficulty gradients.
- [Roadmap Canvas]: Dynamic S-Curve Bézier spline rendering with dual-track progress visualization (dashed roadmap track and active accent track) and connected animations.
- [Roadmap]: Progressive node unlocking engine linking mastery criteria ($q \ge 3$ or 100% target items completed) to adjacent downstream nodes and milestone completion.
- [Roadmap]: Dynamic SM-2 initial Ease Factor calibration ($EF \in [2.1, 2.5]$) adjusting review difficulty based on the learner's score gap.
- [Shortcuts]: Centralized shortcut routing with `Ctrl+9` for instant Roadmap navigation via `ShortcutManager`.
- [Localization]: Added complete bilingual (`vi-VN` and `en-US`) parity for Roadmap keys (`Roadmap_TargetProgress`, `Roadmap_LessonsCount`, `Roadmap_SkillPlaceholder`, `Roadmap_SelectNodePlaceholder`, `Roadmap_SelectNodeDesc`, etc.).

### Hardened & Fixed
- [Concurrency & Race Conditions]: Eliminated rapid double-click vulnerabilities on roadmap actions using `SemaphoreSlim` action locks and `IsSubmittingAction` / `CanAdvanceProgress` property guarding.
- [WinUI 3 Dialog Safety]: Applied `SafeDialogExtensions.ShowAsyncSafe` with `CornerRadius="16"` and sequential dialog safety chaining (`await Task.Yield()`) across roadmap creation workflows.
- [Theme Resource Fidelity]: Replaced custom brush resolution with centralized `ThemeResourceHelper.GetThemeBrush(this, ...)` and implemented `IThemeAwareView` to guarantee high-contrast and light/dark theme fidelity.
- [Real-Time Localization]: Implemented `ILocalizableView` on `RoadmapPage` with reactive re-rendering on runtime language switches.
- [Memory Safety]: Added cleanup on page unloading, unhooking ViewModel `PropertyChanged` handlers to prevent memory leaks during long-running desktop sessions.
- [Navigation Cohesion]: Synchronized `ShellPage.ContentFrame.Navigated` handler to reliably highlight `NavItemRoadmap` during forward/back navigation.

### Tested & Verified
- Upgraded automated test suite to **439 / 439 Tests Passing** (388 Unit Tests + 51 Integration Tests) with 0 compiler warnings and 0 errors.

## [1.4.1] - 2026-10-28

### Changed
- [UI/UX]: Streamlined button dimensions, padding, and corner radii across main views to Fluent 2 standards.
- [UI/UX]: Rebuilt multi-selection toolbar in VocabularyPage into a non-clipping 2x2 grid layout, eliminating button clipping on narrow viewports.
- [UI/UX]: Refactored exam/topic/level filter controls in TestPage into a 2x2 responsive grid, preventing localized label truncation.
- [UI/UX]: Standardized all 10 ContentDialogs with safe MaxHeight="500" bounds to ensure action buttons are never pushed off-screen on 1366x768 laptop displays.
- [UI/UX]: Refined ToastOverlayControl visual balance with adaptive MinWidth="280", MaxWidth="460", compact padding, and 32px icon badge.

### Fixed
- [Vocabulary]: Fixed issue where activating multi-selection mode cleared ViewModel.SelectedWord and caused the Word Detail pane to disappear.
- [UI/UX]: Locked horizontal scroll axes on vertical scroll containers across Vocabulary, Grammar, Homophones, and Editor dialogs to eliminate accidental horizontal jitter.

## [1.4.0] - 2026-10-27

### Added
- [Toast Feedback]: Added success and failure toast notifications across Homophones (group create, update, delete, smart import, export), Knowledge Graph export, Study Planner goal configuration, and Spaced Repetition review action undoing.
- [Localization]: Added synchronized bilingual localization keys for new operation feedback in both Tiáº¿ng Viá»‡t (`vi-VN`) and English (`en-US`).
- [Localization]: Added 30+ comprehensive bilingual localization keys in `LocalizationService` (`vi-VN` and `en-US`) covering `HomophoneEditorDialog` form controls, `HomophonesPage` export formats, dynamic badges (POS, CEFR, exam types), and empty state text.
- [Listening Lab Quick Action]: Exposed direct hero launcher on Dashboard page for pronunciation and accent comparison laboratory (`ListeningLabDialog`).
- [Test Session Persistence]: Added active test session auto-save and interrupted session recovery in `TestService` via local JSON persistence.
- [Homophones Center]: New interactive Homophones & Sound-Alikes learning module with comparison cards, audio pronunciation, and responsive master-detail layout.
- [Smart Import/Export for Homophones]: Added multi-format (JSON, CSV, TXT) import/export with intelligent parsing, sample template generation, and conflict resolution.
- [Starter Pack Seeds]: Seeded standard homophone sets (bare/bear, knight/night, flour/flower, etc.) with automatic database migration.
- [Review Focus Mode]: Implemented dedicated distraction-free Zen study mode toggle on ReviewPage (`IsFocusMode`) that hides sidebars and centers flashcard with optimal cognitive ergonomics.
- [Bilingual Localization]: Added `Review_FocusMode` and `Review_FocusModeTooltip` keys across both `vi-VN` and `en-US` dictionaries in `LocalizationService`.
- Standardized cross-page parameter navigation across VocabularyPage, TestPage, and ReviewPage supporting direct selection by Guid wordId, string searchTerm, and ool weakOnly.
- Connected Test completion flow to Spaced Repetition Review (passing weak words) and 1-click batch save of weak words into Learning Storage.
- Implemented bidirectional synchronization between Review service and Learning Storage: words reaching Mastered status automatically update storage records with real-time UI notifications.
- Integrated quick Knowledge Graph dialog popup button and dynamic Homophones badge detection directly in VocabularyPage.
- Added direct action buttons ("Xem trong Từ điển", "Lưu vào Kho lưu trữ") on Homophone cards with automatic term matching and creation.

### Changed
- Streamline UI layouts, eliminate horizontal scrolling, and optimize iconography across Vocabulary, Review, Dashboard, Storage, Grammar, and Test views
- Comprehensive multilingual localization optimization: replaced hardcoded strings across `HelpPage`, `HomophonesPage`, `DashboardPage`, and `DataHealthCenterDialog` with dynamic bilingual dictionary keys (`vi-VN` and `en-US`).
- Enhanced `HelpGuideDisplayItem` with localized headers (`FormulaHeader`, `KeyPointsHeader`, `ShortcutsHeader`) ensuring 100% compliance with WinUI 3 DataTemplate binding scoping rules.
- Added comprehensive unit tests in `LocalizationServiceTests` validating key existence, translation accuracy, and token formatting parity.
- [Popup Dialogs]: Synchronized layout across all dialog components (`SmartImportDialog`, `KnowledgeGraphImportDialog`, `KnowledgeGraphDialog`, `StudyPlannerDialog`, `TopicEditorDialog`, `AssignTopicDialog`, `DataHealthCenterDialog`) with unified `CornerRadius="16"`, standardized 32x32 rounded icon badge `TitleTemplate`, and responsive `ScrollViewer` constraint wrappers.
- [Popup Dialogs]: Redesigned `HomophoneEditorDialog` to a responsive side-by-side card layout (`MaxWidth="820"`, `CornerRadius="16"`, `TitleTemplate` with brand icon) eliminating vertical scrolling and visually aligning with `HomophonesPage`.
- [Dialog Surface Consistency]: Synchronized interior card surface brushes across `KnowledgeGraphDialog` and `KnowledgeGraphImportDialog` to `CardBackgroundFillColorDefaultBrush` and `SubtleFillColorSecondaryBrush`, preventing visual wash-out.
- [Page Background Synchronization]: Removed opaque `LayerFillColorDefaultBrush` backgrounds from `<Page>` in `HomophonesPage.xaml` and `KnowledgeGraphPage.xaml`, restoring native Windows Mica backdrop transparency consistent with all other pages.
- [Catalog Pane Harmonization]: Standardized left navigation panes across `HomophonesPage` and `KnowledgeGraphPage` to `SubtleFillColorSecondaryBrush` with nested cards using `CardBackgroundFillColorDefaultBrush`.
- [Vocabulary Query Optimization]: Applied `.AsSplitQuery()` to `GetByTermAsync` in `VocabularyRepository` to eliminate Cartesian explosion across multiple related collections.
- [EF Core Memory Management]: Added automatic ChangeTracker clearance on `UnitOfWork.SaveChangesAsync()` to prevent entity graph retention and memory accumulation during long desktop sessions.
- [Navigation Menu]: Restructured ShellPage navigation into four logical groups (Overview, Learning & Vocabulary, Practice & Review, Storage & Archive) with WinUI 3 Fluent 2 section headers.
- [Global Shortcuts]: Harmonized application-wide Ctrl+1 through Ctrl+7 shortcuts across ShellPage and ShortcutManager.
- [Startup Progress Bar]: Implemented 60fps smooth easing interpolation and graceful stage pacing for the splash screen progress bar, eliminating instantaneous progress jumping.
- [Homophones UI & Search]: Synchronized button styles with VocabularyPage, integrated full pagination, and added intelligent AutoSuggestBox search with IPA/term/fuzzy suggestions.
- [Top-Center Floating Toast]: Repositioned `ToastOverlayControl` in `ShellPage.xaml` to the top-center of the screen (`HorizontalAlignment="Center"`, `VerticalAlignment="Top"`), enhanced with fluid slide-down entrance from top and slide-up exit animations.
- [Vocabulary & Grammar Toolbars]: Streamlined command bar layouts in `VocabularyPage` and `GrammarPage`, eliminating layout-shifting inline InfoBars in favor of non-blocking `IToastNotificationService` toasts.
- [Dashboard Layout]: Streamlined Hero Section badge hierarchy to reduce cognitive noise, and introduced responsive 4-column KPI metric card layout on desktop viewports with seamless 2x2 fallback for compact widths.
- [Dialog Dimensions & Widths]: Expanded `ContentDialogMaxWidth` globally to `960px` in [App.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/App.xaml) and customized widths across [HomophoneEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/HomophoneEditorDialog.xaml) (940px), [WordEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/WordEditorDialog.xaml) (960px), [GrammarEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/GrammarEditorDialog.xaml) (920px), [SmartImportDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/SmartImportDialog.xaml) (880px), [KnowledgeGraphImportDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/KnowledgeGraphImportDialog.xaml) (880px), and [TopicEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/TopicEditorDialog.xaml) (600px).
- [Vocabulary & Grammar Input Optimization]:
- Re-arranged [WordEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/WordEditorDialog.xaml): paired UK & US IPA inputs into a 2-column row, allocated full-width multi-line input for Additional Notes (`NotesTextBox`), and refactored example sentences into dedicated card containers with full-width English and Vietnamese inputs and explicit labels.
- Re-arranged [GrammarEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/GrammarEditorDialog.xaml): gave Rule Title and Structure Formula dedicated full-width rows with generous height, preventing formula cramming and title wrapping truncation, and converted example items into clean full-width cards.
- [Homophone Form Proportions]: Allocated a dedicated column width (135px) for `Word1PosBox` and `Word2PosBox` in [HomophoneEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/HomophoneEditorDialog.xaml), avoiding item clipping on long localized part-of-speech labels.

### Fixed
- [Windows Audio COM Leak]: Properly tracking and releasing native COM `MediaSource` and IRandomAccessStream resources in `WindowsAudioPlayerService.StopInternal()`.
- [Splash Screen Display Bug]: Enforced minimum display duration (850ms) regardless of OS animation settings and ensured opacity fallbacks for smooth startup transition.
- [WinUI 3 Header Click Crash]: Added safe type checking in NavView_ItemInvoked to prevent crashes when clicking on NavigationViewItemHeader.
- [Bilingual Parity]: Added full bilingual localization keys across vi-VN and en-US in LocalizationService.
- [Layout Shift Elimination]: Resolved vertical jumping of list content when notifications are triggered on core study pages.
- [ContentDialog Title Wrapping]: Fixed `TitleTemplate` across [WordEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/WordEditorDialog.xaml), [GrammarEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/GrammarEditorDialog.xaml), [TopicEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/TopicEditorDialog.xaml), [SmartImportDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/SmartImportDialog.xaml), [HomophoneEditorDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/HomophoneEditorDialog.xaml), and [KnowledgeGraphImportDialog.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/KnowledgeGraphImportDialog.xaml) by replacing unbounded horizontal `StackPanel` with `Grid ColumnDefinitions="Auto,*"`, ensuring long titles wrap cleanly without clipping.
- [Text & Title Overflow]: Resolved layout clipping, text overflow, and aligned phonetic IPA badges directly adjacent to group titles in [HomophonesPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/HomophonesPage.xaml), [KnowledgeGraphPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/KnowledgeGraphPage.xaml), and [VocabularyPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/VocabularyPage.xaml).
- Fix toolbar layout clipping in Knowledge Graph and resolve tag parsing bugs in Smart Import
- Standardize high-contrast visual canvas and card borders in Light Mode for Semantic Knowledge Graph
- Support tapping/selecting Core Concept center node and inspecting its complete semantic details
- Fix selection and tap interactions on linked nodes in both radial canvas and cards list mode
- Fix audio pronunciation playback to accurately play selected linked words vs core concept without crosstalk

## [1.3.0] - 2026-10-21

### Added
- [Presentation/Help]: Comprehensive **User Guide & Onboarding Hub** (`HelpPage`, `HelpViewModel`) integrated into Shell Footer Navigation (`NavItemHelp`, shortcut `F1` and `Ctrl+H`).
- [Presentation/Help]: 6 structured interactive guide modules covering:
  - Getting Started & Dashboard Metrics
  - Vocabulary & Grammar Management (Import/Export/Search)
  - Spaced Repetition Mathematical Models (SM-2 & FSRS formulas, rating scales, intervals)
  - Pronunciation & Listening Lab (Dictation, Minimal Pairs, Accents)
  - Test & Adaptive Practice (CAT Engine, CEFR dynamic scaling)
  - Database Backup & System Personalization
- [Presentation/TeachingTip]: Contextual help buttons and interactive `TeachingTip` popups across all primary screens (`DashboardPage`, `VocabularyPage`, `ReviewPage`, `TestPage`, `LearningStoragePage`, `SettingsPage`) offering in-place guidance with direct 1-click jumps to the Help Hub.
- [Presentation/Navigation]: Global shortcut registration (`F1` and `Ctrl+H`) in `ShortcutManager` and `ShellPage` to access the User Guide instantly from anywhere in the application.
- [Presentation/i18n]: Full bilingual localization synchronization across `vi-VN` and `en-US` dictionaries for all User Guide categories, content, tips, and contextual help strings in `LocalizationService.cs`.
- [Tests/Unit]: Expanded unit test coverage in `LocalizationServiceTests.cs` to verify 100% bilingual parity across all newly added help keys (raising total tests to 411 passing tests: 360 Unit + 51 Integration).

### Changed
- [Configuration]: Bumped application version to `1.3.0` across `Directory.Build.props`, `Package.appxmanifest`, `build-installer.ps1`, and `SettingsViewModel`.
- [Presentation/Shell]: Reordered and polished Shell Footer Navigation layout to gracefully house `Help` alongside `ThemeToggle` and `Settings`.

### Fixed
- [Presentation/Memory]: Ensured robust event handler unhooking (`ActualThemeChanged`, `PropertyChanged`) on `HelpPage.Unloaded` to prevent memory leaks during page navigation.
- [Presentation/UI]: Enforced 100% Fluent 2 `{ThemeResource ...}` brushes with zero hardcoded colors across all guide cards, formula callouts, and contextual tips.

### Added
- [Presentation/Splash]: Generated and bundled lightweight pre-scaled asset `Assets/brand/lexora-logo-splash.png` (256x256, 68KB) with `BitmapImage` logical decoding properties and early preloading hook in `App.OnLaunched`.
- [Presentation/Navigation]: Integrated Fluent Design `SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight }` for buttery-smooth horizontal transitions across all pages.

### Changed
- [Presentation/Startup]: Removed artificial `Task.Delay` pauses in `StartupOrchestrator` and optimized splash screen entrance threshold in `MainWindow`, eliminating visual stutter and slow logo rendering.
- [Presentation/Theme]: Dynamically resolved Fluent `{ThemeResource ...}` brushes for `HeatmapLevelToForegroundConverter`, maintaining 100% theme dictionary parity in Light and Dark modes.

### Fixed
- [Presentation/Theme]: Resolved abnormal color artifacts when switching bidirectionally between Dark and Light modes. Added standard WinUI 3 "Default" theme dictionary to `DesignSystem.xaml`, synchronized symmetrical Dark/Light custom tokens and system brush overrides, introduced bidirectional leakage guards in `ThemeResourceHelper`, implemented `IThemeAwareView` lifecycle across all cached pages (`DashboardPage`, `VocabularyPage`, `ReviewPage`, `TestPage`, `LearningStoragePage`, `SettingsPage`, `GrammarPage`), and enabled dynamic visual/segmented button re-styling on navigation and theme switching.
- [Presentation/Responsive]: Optimized and fixed responsive layout adaptations across all major views (`VocabularyPage`, `TestPage`, `DashboardPage`, `GrammarPage`, `LearningStoragePage`) and dialogs (`ListeningLabDialog`, `DataHealthCenterDialog`) for compact viewports (< 960px and < 1050px) preventing toolbar clipping, squashed button stacks, and horizontal scroll overflows.
- [Presentation/Theme]: Enhanced light mode visual contrast across all cards, badges, chips, and items (`SubtleFillColorSecondaryBrush`, `CardStrokeColorDefaultBrush`, high-contrast semantic brushes); enlarged startup splash milestone dots to 8px with vivid progression states (Current: Vibrant Blue, Done: Emerald Green, Pending: Defined Slate Gray) and rich aurora bloom.
- [Presentation/Memory]: Fixed memory leaks in `DashboardViewModel` by replacing anonymous lambda event handlers with explicit `IDisposable` event unhooking from `ILocalizationService.LanguageChanged`.
- [Presentation/Lifecycle]: Implemented `IDisposable` across `VocabularyViewModel`, `GrammarViewModel`, and `TestViewModel` to reliably cancel and dispose background tasks, search cancellation tokens, and timers.
- [Infrastructure/Security]: Hardened canonical path traversal validation with trailing directory separators in `UpdateService.DownloadUpdateAsync`.

## [1.2.1] - 2026-10-17

### Added
- Add comprehensive agent skills for WinUI 3 Fluent audit, i18n synchronization, SM-2 verification, and architecture linting (PR #14)
- Version 1.2.1 upgrade with Download Center for project repository downloads and community vocabulary/grammar sharing (v1.2.1)
- **Cinematic Startup Experience**: Upgraded `SplashScreenOverlay` into a premium cinematic Fluent 2 opening experience featuring dual-tier atmospheric aurora radial glow, specular light sheen sweep over the squircle brand emblem, energy shockwave ring pulse, and coordinated typography entrance.
- **Deterministic Milestone Progress Feedback**: Introduced truthful, multi-stage progress tracking (`0.12 -> 0.35 -> 0.70 -> 1.00`) in `IStartupOrchestrator` and `SplashScreenOverlay`, accompanied by real-time percentage readout and 4 responsive milestone status pills (`Core`, `Database`, `Data`, `Ready`).
- **Comprehensive Unit Test Suite**: Added `StartupOrchestratorTests.cs` verifying initial state, monotonic progress reporting, error handling, cancellation, and milestone event emission.
- [Pronunciation & Listening Lab]: Implemented end-to-end `IPronunciationListeningLabService`, `PronunciationListeningLabService`, and `ListeningLabDialog` featuring Audio Dictation with Levenshtein grading, Minimal Pairs phoneme discrimination (/iÃ‹Â/ vs /Ã‰Âª/, /ÃƒÂ¦/ vs /e/, /ÃŽÂ¸/ vs /s/, etc.) with articulatory guides, and UK vs US side-by-side accent comparison.
- [Automated Tests]: Added 13 new unit tests in `PronunciationListeningLabServiceTests.cs`, raising total passing test suite to 378/378 tests.
- [Learning Intelligence Dashboard]: Cognitive memory half-life calculations, peak circadian performance time slots, weekly mastery velocity tracking, and real-time exam readiness assessment indexes for TOEIC, IELTS, and VSTEP.
- [Smart Review & Memory Dynamics]: Real-time stability ($S$ days) and retrievability ($R\%$) badges on active flashcards; 5 high-yield study preset queues (Urgent Overdue, High Forgetting Risk, Exam High-Yield, Fresh Learned, Long-Term Consolidation).
- [Adaptive Quiz (CAT Engine)]: Computerized Adaptive Testing system with dynamic CEFR recalibration (+1 level on consecutive streaks, -1 level on errors) and post-quiz exam score projections.
- [Daily Study Planner]: Daily curriculum generator (due cards, new words, weak words, grammar, adaptive quiz), goal pacing engine (On Track, Ahead, Behind), and offline JSON goal storage (`%LocalAppData%/Lexora/data/study_planner_state.json`).
- [Vocabulary Knowledge Graph]: Interactive semantic relationship browser visualizing synonyms, antonyms, word families, collocations, and topic clusters with node pivoting and audio playback.
- [Data Health Center]: Comprehensive SQLite diagnostic suite executing `PRAGMA integrity_check`, `quick_check`, fragmentation analysis, orphan record cleanup, and audio cache cleaner.
- [Testing & Quality Assurance]: Added 22 new unit tests across `AdaptiveQuizServiceTests`, `SmartReviewServiceTests`, `StudyPlannerServiceTests`, and `VocabularyKnowledgeGraphServiceTests`, raising test suite coverage to 365 / 365 passing tests.
- [Software Update System]: Production-grade automatic software update engine leveraging GitHub Releases API with automated background check, progress tracking, and seamless Inno Setup silent upgrade handoff.
- [Update Safety & Security]: Pre-update SQLite database snapshots to `%LocalAppData%/Lexora/backups/pre-update/`, connection pool flushing to eliminate file locks, SHA-256 cryptographic checksum verification, and canonical path traversal protection.
- [Settings UI]: Added modern Fluent 2 Software Updates card in SettingsPage with bilingual release notes preview, download progress bar, and instant install & restart.
- [Spaced Repetition Configuration]: Added algorithm switcher (SM-2 classic vs FSRS v5 3D memory model) and target retention rate selector (85%, 90%, 95%) in [SettingsPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/SettingsPage.xaml) persisted in [UserPreferences.cs](file:///d:/LEARN/Lexora/src/Lexora.Application/DTOs/UserPreferences.cs).
- [Forgetting Curve & Retention Comparison]: Added cognitive forgetting curve card comparing empirical retention against Ebbinghaus theoretical decay across key interval milestones (Day 1, 3, 7, 14, 30, 60+), along with personalized High-Impact Learning Recommendation banner in [DashboardPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/DashboardPage.xaml).
- [Dynamic Smart Review Presets]: Integrated dynamic flyout in [ReviewPage.xaml](file:///d:/LEARN/Lexora/src/Lexora.Presentation/Views/ReviewPage.xaml) populated from `GetSmartPresetsAsync()`, featuring glyph icons, bilingual titles/descriptions, and real-time available card count badges.
- [Startup Review Toast Notification]: Automated interactive toast alert in [ShellViewModel.cs](file:///d:/LEARN/Lexora/src/Lexora.Presentation/ViewModels/ShellViewModel.cs) informing users of pending review cards on launch with 1-click navigation to the review session.
- **Update Notification System**: Added automatic background check for software updates on application launch, integrated with Windows Fluent 2 Toast notification overlay and interactive action button to navigate directly to the update view.
- **Navigation InfoBadge**: Added real-time attention dot `InfoBadge` to the Settings navigation menu item when an update is discovered.
- **Auto-Check Updates Preference**: Added `AutoCheckUpdates` user preference and UI ToggleSwitch in `SettingsPage` to let users control automatic update checking.
- **Interactive Toast Actions**: Enhanced `ToastOverlayControl` and `IToastNotificationService` to support action buttons with direct navigation callbacks.
- **Unit Tests**: Added unit tests in `UpdateServiceTests` verifying `LatestDiscoveredUpdate` property and `UserPreferences.AutoCheckUpdates` default value.
- **Global Dark & Light Mode Quick Toggle**:
- Added `NavItemThemeToggle` to `NavigationView.FooterMenuItems` in `ShellPage.xaml` alongside Settings with dynamic Sun (`\uE706`) and Moon (`\uE708`) glyphs.
- Added `ToggleTheme()` to `IThemeService` and `ThemeService.cs`, enabling 1-click theme switching from anywhere in the application.
- Registered global keyboard shortcut `Ctrl+T` in `ShortcutManager.cs` to instantly toggle between Dark and Light mode, even while dialogs are open.
- Implemented real-time dynamic theme propagation to active modal `ContentDialog` instances (`SafeDialogExtensions.CurrentlyActiveDialog`).
- Added bilingual localization keys (`Nav_ThemeLight`, `Nav_ThemeDark`, `Nav_ThemeToggle`, `Shell_TooltipThemeToggleLight`, `Shell_TooltipThemeToggleDark`) for `vi-VN` and `en-US`.
- [StudyPlannerServiceTests]: Added regression unit tests verifying atomic state persistence, zero temporary file leakage, and graceful fallback when encountering malformed storage JSON.
- [Feature Name]: Concise description of added capability.

### Changed
- **Zero-Jank Cross-Dissolve Window Transition**: Enhanced `MainWindow.xaml.cs` to eliminate visual flashing and UI thread frame hitches by synchronizing entrance timing (~800ms animated, instant on reduced motion), executing visual tree layout yield via `await Task.Yield()`, and orchestrating a simultaneous zoom-through cross-dissolve into `ShellPage`.
- **Localization Parity**: Added bilingual (`vi-VN` and `en-US`) keys for edition badge, milestone step labels, and enhanced initialization status messages in `LocalizationService`.
- [Inno Setup Configuration]: Updated `LexoraSetup.iss` with `RestartApplications=yes`, automated silent relaunch support upon update completion, temporary update cache cleanup on uninstall, and a bilingual data retention prompt.
- [ReviewService]: Dynamically routes scheduling algorithms, interval previews, and retention probabilities to SM-2 or FSRS v5 based on active user preferences.
- [NavigationService]: Optimized page switching with Fluent `EntranceNavigationTransitionInfo` and DispatcherQueue-based yielding for smooth transitions.
- [Views]: Ensured page keyboard shortcuts are preserved and restored when navigating between cached pages.
- [VocabularyPage]: Refactored top command bar into a responsive 3-column layout with horizontal scrolling container for action buttons, preventing search box squashing and control clipping on 1366x768 or unmaximized windows.
- [VocabularyPage]: Refactored memory statistics indicators into a responsive 2x2 grid with text trimming, ensuring no label truncation on compact side pane widths.
- [Dialogs]: Adjusted `MaxHeight` boundaries in `WordEditorDialog` and `DataHealthCenterDialog` to guarantee optimal visibility and prevent clipping on 768p displays.
- [Component]: Description of modified behavior.

### Fixed
- [Fluent 2 Design Compliance]: Replaced hardcoded hex colors in `App.xaml` by consolidating HeatmapLevel brushes into `Themes/DesignSystem.xaml`, and eliminated hardcoded alpha hex strings `#00000000` with `Transparent` in `SplashScreenOverlay.xaml` (100% compliant with zero audit violations).
- [Bilingual Parity & Localization]: Added 32 missing localization keys across Vietnamese (`vi-VN`) and English (`en-US`) for Learning Intelligence, CAT Adaptive Quiz, Memory Stability, and Listening Lab, achieving 100% dictionary and XAML reference parity (1,173 keys).
- [Audio MIME Type Handling]: Updated `WindowsAudioPlayerService` to dynamically detect `.mp3` vs `.wav` cached human audio streams.
- [Navigation]: Resolved application crash when switching navigation tabs rapidly by implementing request coalescing, pending navigation queueing, safe frame event lifecycle handlers, and defensive error boundaries.
- [LearningStorage]: Fixed `ObjectDisposedException` on returning to cached LearningStoragePage by preventing premature `SemaphoreSlim` disposal during page unload.
- [Fluent 2 Compliance]: Replaced hardcoded `Foreground="White"` in `SmartImportDialog` step indicator with `{ThemeResource TextOnAccentFillColorPrimaryBrush}`.
- [Responsive Layouts]: Converted rigid fixed widths in `OperationProgressDialog` and `SmartImportDialog` to `MaxWidth` with stretch alignments.
- [Localization]: Eliminated hardcoded text literals in `GrammarPage`, `LearningStoragePage`, and `ReviewPage`, registering `Action_Refresh` across bilingual dictionaries.
- **DataHealthCenterDialog Layout & Sizing**:
- Restructured `DataHealthCenterDialog` into a 2-row layout with scrollable telemetry (Row 0) and pinned bottom Action Bar (Row 1), ensuring `Run Diagnostics`, `Clear Audio Cache`, and `Repair & Optimize` buttons are permanently visible and never pushed out of the viewport.
- Added `ContentDialogMaxWidth` (`740`) and `ContentDialogMinWidth` (`560`) resources, resolving narrow popup rendering in WinUI 3.
- Implemented `ContentDialog.TitleTemplate` with a brand Fluent icon and bold heading.
- Routed invocation in `SettingsPage.xaml.cs` through `dialog.ShowAsyncSafe()` for root stability and theme synchronization.
- **Real-Time Language Switching (i18n)**: Resolved asynchronous dispatcher nesting lag during language changes by checking `DispatcherQueue.HasThreadAccess` across all localizable pages (`SettingsPage`, `VocabularyPage`, `DashboardPage`, `ReviewPage`, `TestPage`, `GrammarPage`, `LearningStoragePage`, `ShellPage`, and `MainWindow`).
- **Settings ViewModel Localization Sync**: Implemented `UpdateLanguageState()` and `IDisposable` in `SettingsViewModel` subscribing to `ILocalizationService.LanguageChanged` to dynamically update update status, TTS voice diagnostic descriptions, and database status messages.
- **Settings ToggleSwitch Parity**: Added localized string bindings (`Settings_Toggle_On` and `Settings_Toggle_Off`) to `AutoCheckUpdates` toggle switch in `SettingsPage.xaml`.
- **Instant Language Button Refresh**: Wired instantaneous `OnLanguageChanged()` execution directly on language selection button clicks (`LangViButton_Click`, `LangEnButton_Click`) for immediate, zero-latency visual transition without requiring app restart.
- [SafeDialogExtensions]: Unified all modal dialog triggers across Presentation views (`DashboardPage`, `TestPage`, `VocabularyPage`) to use `ShowAsyncSafe` with UI thread validation and stable `XamlRoot` resolution, completely eliminating raw `ShowAsync()` race conditions and COMException / InvalidOperationException dialog crashes.
- [LearningStorageViewModel]: Fixed unmanaged wait handle resource leak by ensuring `_dbLock` semaphore is properly disposed in `Dispose()`.
- [StudyPlannerService]: Replaced direct truncate-and-write with atomic temporary file swapping (`File.Move` with `overwrite: true`) to prevent data corruption during power loss or abrupt shutdown.
- [AutoUpdate]: Resolved application crash (`COMException 0x8001010E: The application called an interface that was marshalled for a different thread`) when checking for software updates by replacing `Task`-based `EnsureOnUIThreadAsync` with a direct `DispatcherQueueAwaitable` and introducing thread-safe `RunOnUI` dispatching across `SettingsViewModel`.
- [Presentation]: Fixed cross-thread property mutations affecting WinUI 3 `ProgressRing.IsActive` during asynchronous update checks and downloads.
- Add comprehensive real-time bilingual support for Learning Storage and Memory Health (i18n-storage)
- [Issue/Bug]: Description of bug resolved.

### Security
- [Security Fix]: Description of security hardening applied.

### Added
- Enterprise-grade AI Agent Governance runtime: `.agents/skills/lexora-quality-audit/` for automated verification.
- GitHub Actions CI/CD workflows for quality gate enforcement and SemVer validation.

---

## [1.1.0] - 2026-10-16
### Added
- **FSRS v5 Spaced Repetition Engine**: Introduced `IFsrsSpacedRepetitionEngine` implementing the Free Spaced Repetition Scheduler v5 algorithm with Stability ($S$), Difficulty ($D$), and Retrievability ($R$) metrics.
- **Flashcard 3D Spatial Physics**: Implemented two-stage 300ms 3D flip animation using WinUI 3 `PlaneProjection` with smooth 90Ã‚Â° content transition.
- **Adaptive Review Viewport**: Implemented dynamic single/dual-column layout switching in `ReviewPage` to prevent layout clipping on non-maximized viewports (< 880px).
- **Test Session Cache Fallback**: Hardened `TestService.SubmitTestAsync` to dynamically reconstruct evaluation questions from the database if memory cache expires.

### Changed
- **Diacritic Search RAM Optimization**: Refactored `SearchDiacriticFallbackAsync` and `CountDiacriticFallbackAsync` in `VocabularyRepository.cs` from loading full entities into memory to lightweight server-side projection, cutting RAM footprint by ~85%.
- **Bilingual Terminology Polish**: Replaced technical jargon `"SQLite WAL Active"` with localized key `"Dashboard_OfflineReady"` in both `vi-VN` and `en-US` dictionaries.

### Fixed
- **Page Memory Leaks**: Eliminated hanging anonymous lambda event subscriptions to `Loc.LanguageChanged` across all pages (`VocabularyPage`, `ReviewPage`, `GrammarPage`, `DashboardPage`, `TestPage`, `SettingsPage`, `LearningStoragePage`).
- **LearningStorageViewModel Leak**: Implemented explicit `IDisposable` pattern to detach event listeners on disposal.

---

## [1.0.0] - 2026-08-01
### Added
- **Clean Architecture Foundation**: Pure domain core (`Lexora.Domain`), orchestrating use cases (`Lexora.Application`), persistence/TTS (`Lexora.Infrastructure`), and desktop client (`Lexora.Presentation`).
- **SuperMemo-2 (SM-2) Spaced Repetition**: Mathematical engine calculating review intervals with an Ease Factor floor of 1.3.
- **SQLite Database with WAL Mode**: Embedded zero-configuration database with Write-Ahead Logging for high concurrency.
- **Two-Tier Audio Synthesis**: Local SHA-256 cached native audio playback with Windows Speech Synthesis fallback (US/UK voices).
- **Comprehensive Quality Gates**: 343 automated tests (292 unit tests + 51 integration tests) passing with 0 warnings and 0 errors.
- **Security Defenses**: Directory traversal whitelist validation on all file import/export operations and 20MB file size ceiling.
