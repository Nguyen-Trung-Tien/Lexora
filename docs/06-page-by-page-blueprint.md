# 06 — Page-by-Page Blueprint (6 Hubs & Global Command Palette)

> Defines the exact layout, **3 Window Breakpoints**, and **5 Mandatory UI States** for every Lexora v2.0 Hub.

---

## Global Responsive Breakpoints (PerMonitorV2 DIPs)

| Breakpoint | Window Width (DIP) | `NavigationView` Mode | Master-Detail / Multi-Column Behavior |
| :--- | :--- | :--- | :--- |
| **Compact** | `< 900` (Min `960` window or snapped) | `Minimal` (Overlay Hamburger) | Single-column stack; Master-Detail shows List OR Detail with Back button. |
| **Medium** | `900 – 1279` | `Compact` (Icon Rail `48px`) | 2-column condensed (`300px / *` or `1:1` split); secondary sidebars collapse to flyouts/drawers. |
| **Expanded** | `>= 1280` | `Expanded` (`240px` Left Pane) | Full asymmetric grid (`8:4` or `340px / *` Master-Detail + Inspector). |

---

## Global Shell & Command Palette (`Ctrl+K`)

- **Shell**: `ShellPage` hosts 6 `NavigationViewItem` Hubs + `Ctrl+K` Command Palette button in the custom TitleBar.
- **Command Palette (`CommandPaletteOverlayControl`)**:
  - **Loading**: Debounced (`150ms`) shimmer row while querying FTS/fuzzy search.
  - **Empty**: *"Không tìm thấy kết quả / No matches"* with quick-create Word action.
  - **Error**: Inline `InfoBar` with `LEX_SEARCH_FAILED` + retry.
  - **Partial**: Shows local exact matches if fuzzy index is still warming.
  - **Ready**: Virtualized `ListView` (`MaxHeight="360"`) grouped by `Commands`, `Hubs`, `Words`, `Grammar`.

---

## Hub 1: Command Center (`DashboardPage`)

- **Inherited ViewModel**: `DashboardViewModel` (+ `IClosedLoopService` At-Risk feed).
- **Layout across Breakpoints**:
  - **Expanded**: Asymmetric `8 cols` (Hero "Start Today's Review" CTA + **At-Risk Queue** card + Daily Goal Progress) / `4 cols` (Streak `tabular-nums` + Activity Heatmap + Exam Countdown).
  - **Medium**: `7 cols / 5 cols` tighter gutter (`12px`).
  - **Compact**: Vertical `StackPanel` inside `ScrollViewer` (Hero CTA $\rightarrow$ At-Risk $\rightarrow$ Streak/Heatmap).
- **5 UI States**:
  - `Loading`: `ShimmerSkeletonControl` matching Hero + 3 KPI cards + Heatmap grid.
  - `Empty`: First-run onboarding card (*"Chưa có dữ liệu học tập — Khám phá Lexicon hoặc tạo Roadmap"*).
  - `Error`: Top `InfoBar` displaying `AppError` (`LEX_DB_*`) + `Retry` button.
  - `Partial`: Shows cached KPIs with warning banner if FSRS background forecast was cancelled/timed out.
  - `Ready`: Live `tabular-nums` counters, virtualized At-Risk list (if $>50$), 1-click jump to **SRS & Smart Review**.

---

## Hub 2: Lexicon Workspace (`KnowledgeStudioPage` evolved)

- **Sub-Views (`SelectorBar`)**:
  1. `Vocabulary` (`VocabularyViewModel` — Master-Detail)
  2. `Knowledge Graph` (`KnowledgeGraphViewModel` — Interactive Canvas)
  3. `Learning Storage` (`LearningStorageViewModel` — Custom Notebooks)
  4. `Homophones` (`HomophonesViewModel` — Sound-Alike Clusters)
- **Layout across Breakpoints**:
  - **Expanded**: `340px` Virtualized Word `ListView` (with CEFR/Topic filter bar) + `*` Detail Inspector (Phonetics, Audio Play, Meanings, Examples, SRS/At-Risk badge).
  - **Medium**: `280px` List + `*` Detail (`TextWrapping="Wrap"`).
  - **Compact**: Full-width List; selecting an item navigates/slides to full-width Detail with Back button.
- **5 UI States**:
  - `Loading`: Shimmer list rows + detail skeleton.
  - `Empty`: `EmptyStateControl` with `Add Word` & `Smart Import` CTAs.
  - `Error`: Top `InfoBar` (`LEX_IO_*` / `LEX_DB_*`) + Retry.
  - `Partial`: Word list loaded, audio playback falls back to Windows TTS (`LEX_AUDIO_CACHE_MISS` subtle badge).
  - `Ready`: Virtualized `ListView` (`> 50` items), instant search, bulk selection bar.

---

## Hub 3: SRS & Smart Review (`ReviewPage` — Focus Mode)

- **Inherited ViewModel**: `ReviewViewModel` (SM-2 + FSRS v5 + At-Risk Recovery).
- **Layout across Breakpoints**:
  - **Expanded / Medium**: Centered `MaxWidth="760"` Focus Card (`HorizontalAlignment="Stretch"`), distraction-free header (Progress bar + `tabular-nums` remaining count + At-Risk indicator), bottom 4-button Rating Bar (`Again [1]`, `Hard [2]`, `Good [3]`, `Easy [4]`) with `IsSubmitting` lock.
  - **Compact**: Full-width card (`Padding="16"`), 2x2 Rating Button grid for comfortable click/touch targets.
- **5 UI States**:
  - `Loading`: Card shimmer skeleton.
  - `Empty`: *"Hoàn thành mục tiêu hôm nay!"* summary + option to study **At-Risk** or **Ahead**.
  - `Error`: Top `InfoBar` (`LEX_SRS_*` / `LEX_DB_LOCKED`) + Retry without losing current card state.
  - `Partial`: Card ready, TTS offline notice if no voice installed (`LEX_AUDIO_TTS_UNAVAILABLE`).
  - `Ready`: Smooth flip animation, `Space` to reveal, `1–4` to rate.

---

## Hub 4: Practice Studio (`PracticeArenaPage` evolved)

- **Sub-Views (`SelectorBar`)**:
  1. `4-Mode Quiz` (`TestViewModel`)
  2. `CAT Adaptive Test` (`TestViewModel` / `AdaptiveQuizService`)
  3. `Listening Lab` (`ListeningLabViewModel` — **Upgraded**: `0.75x–1.25x` speed, **A-B Loop** markers, visual **Dictation Diff Scoring**)
  4. `Exam Simulation` (`TestViewModel` — TOEIC / IELTS / VSTEP)
- **Layout across Breakpoints**:
  - **Expanded**: `8 cols` Question / Dictation Waveform & Diff Canvas + `4 cols` Timer (`tabular-nums`), Question Navigator Grid, and A-B Loop Controls.
  - **Medium**: `7 cols / 5 cols` or top compact timer bar + full-width question.
  - **Compact**: Top sticky `tabular-nums` timer bar + stacked question/dictation input.
- **5 UI States**:
  - `Loading`: Shimmer question/audio bar.
  - `Empty`: Minimum word threshold prompt (*"Cần ít nhất X từ để bắt đầu CAT / Listening Lab"*).
  - `Error`: Top `InfoBar` (`LEX_TEST_*` / `LEX_AUDIO_*`) + Retry.
  - `Partial`: Listening Lab runs with Windows TTS fallback if native cached audio is missing.
  - `Ready`: Live scoring; mistakes automatically emit `LearningSignal` to Closed-Loop Engine.

---

## Hub 5: Grammar & Context

- **Sub-Views (`SelectorBar`)**:
  1. `Grammar Explorer` (`GrammarViewModel`)
  2. `Conversation Phrases` (`PhrasesViewModel` — integrated with `0.75x–1.25x` audio & A-B Loop)
  3. `Memory Tips` (`MemoryTipsViewModel`)
- **Layout across Breakpoints**:
  - **Expanded**: `320px` Virtualized Rule/Phrase List + `*` Formula Card (`Cascadia Mono`) & Examples/Audio Pane.
  - **Medium**: `260px` List + `*` Detail.
  - **Compact**: Single-pane toggle between List and Detail.
- **5 UI States**:
  - `Loading`: Shimmer list + formula skeleton.
  - `Empty`: `EmptyStateControl` with CEFR filter reset CTA.
  - `Error`: Top `InfoBar` (`LEX_DB_*`) + Retry.
  - `Partial`: Phrases ready, audio speed control disabled if TTS unavailable.
  - `Ready`: Virtualized lists (`> 50` items), quick-drill emits `LearningSignal` on errors.

---

## Hub 6: Roadmap & System

- **Sub-Views (`SelectorBar`)**:
  1. `Exam Roadmap` (`RoadmapViewModel` — Serpentine Bézier Canvas inside scroll-isolated `ScrollViewer`)
  2. `Data Health Center` (Embedded view replacing modal-only flow: SQLite integrity, WAL status, At-Risk diagnostics)
  3. `Backup / Import / Export` (`DatabaseBackupService` + `SmartImport` 20MB ceiling)
  4. `Settings & Help` (`SettingsViewModel` + `HelpViewModel` — Theme, Language `vi-VN` $\leftrightarrow$ `en-US`, Release Notes)
- **Layout across Breakpoints**:
  - **Expanded**: Full-width Roadmap Canvas / 2-column Settings cards (`MaxWidth="1100"`).
  - **Medium**: Condensed Roadmap nodes + single-column Settings cards.
  - **Compact**: Vertical Milestone list fallback for Roadmap + single-column System cards.
- **5 UI States**:
  - `Loading`: Shimmer cards / canvas placeholder.
  - `Empty`: Roadmap setup wizard (*"Chọn mục tiêu TOEIC / IELTS / VSTEP"*).
  - `Error`: Top `InfoBar` (`LEX_DB_*` / `LEX_IO_*`, e.g., invalid SQLite magic header on restore) + Retry.
  - `Partial`: Update check offline (`LEX_NET_OFFLINE`) shows local version & release notes without blocking Settings.
  - `Ready`: Interactive Bézier nodes with `ConnectedAnimationService`, 1-click WAL-safe backup.
