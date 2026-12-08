# 05 — Design System & Fluent 2 UI Specification (Lexora v2.0)

> **Locked Theme Decision (Step 0.5):** **Phương án A — Deep Slate Mica + Academic Cobalt** (`1 Backbone + 1 Accent`).

---

## 1. The 6 Hard Technical Specifications

### 1.1. Color Palette (`1 Backbone + 1 Accent` — HEX Light / Dark / Window Inactive)

| Token Role | Light Mode (HEX) | Dark Mode (HEX) | Window Inactive | WinUI 3 `ThemeResource` |
| :--- | :--- | :--- | :--- | :--- |
| **Backbone: Mica Base** | `#F3F5F8` | `#1C1F26` | `#ECEFF4` (L) / `#1A1D24` (D) | `MicaBackdrop` / `LayerFillColorDefaultBrush` |
| **Backbone: Card Surface** | `#FFFFFF` | `#252A34` | Unchanged | `CardBackgroundFillColorDefaultBrush` |
| **Backbone: Subtle Surface** | `#EEF2F6` | `#2E3440` | Unchanged | `SubtleFillColorSecondaryBrush` |
| **Backbone: Card Stroke** | `#000000` @ 13% | `#FFFFFF` @ 9% | Unchanged | `CardStrokeColorDefaultBrush` |
| **Text: Primary** | `#111827` | `#F3F4F6` | TitleBar dims `#8C8C8C` / `#808080` | `TextFillColorPrimaryBrush` |
| **Text: Secondary** | `#475467` | `#C5C5C5` | Unchanged | `TextFillColorSecondaryBrush` |
| **Accent: Academic Cobalt** | `#005FB8` (Hover `#004C99`) | `#60CDFF` (Hover `#7FD8FF`) | Muted to `#475467` / `#808080` | `AccentFillColorDefaultBrush` / `AccentTextFillColorPrimaryBrush` |
| **Semantic: Success** | `#087443` (Bg `#DFF6DD`) | `#6CCB5F` (Bg `#123524`) | Unchanged | `SystemFillColorSuccessBrush` |
| **Semantic: Caution** | `#B54708` (Bg `#FFF4CE`) | `#FFD580` (Bg `#433519`) | Unchanged | `SystemFillColorCautionBrush` |
| **Semantic: Critical** | `#D92D20` (Bg `#FDE7E9`) | `#FF99A4` (Bg `#442726`) | Unchanged | `SystemFillColorCriticalBrush` |

> **Zero Hardcoded Colors Invariant**: XAML and code-behind **MUST** reference `{ThemeResource ...}` tokens defined in `Themes/DesignSystem.xaml` (Light / Default / HighContrast).

### 1.2. Typography (Vietnamese Diacritics + `tabular-nums`)
- **Primary UI Font**: `Segoe UI Variable Display` (Hero/Page Titles) & `Segoe UI Variable Text` (Body/Labels) — native full Latin Extended Additional support for `vi-VN` stacked diacritics (`ế`, `ộ`, `ử`, `ặ`).
- **Tabular Numerals**: Apply `Typography.NumeralAlignment="Tabular"` (`tabular-nums`) on all SRS counters, streaks, timers, CAT scores, and metric cards so numbers never jitter during countdowns or live updates.
- **Monospace / IPA**: `Cascadia Mono` (fallback `Consolas`) for IPA transcriptions and grammar structural formulas.

### 1.3. Asymmetric Grid & Layout Rhythm
- **Workspace Padding**: `24px`–`28px` outer margin, `16px` inter-card gutter, `8px` (`CornerRadius="8"`) for cards, `4px` for chips/badges.
- **Asymmetric Splits**:
  - `Command Center`: 12-column grid with `8 cols` (Today's Mission + At-Risk Focus) / `4 cols` (Streak Heatmap + Exam Countdown).
  - `Lexicon Workspace`: Master-Detail `340px / *` (Expanded) collapsing to stacked/drawer at Compact.

### 1.4. Transparency-Off & High-Contrast Fallback
- When Windows Transparency Effects are disabled (`UISettings.AdvancedEffectsEnabled == false`), `MicaBackdrop` automatically flattens to `#F3F5F8` (Light) or `#1C1F26` (Dark).
- Card separation remains crisp via `1px` `CardStrokeColorDefaultBrush` borders and surface elevation (`#FFFFFF` / `#252A34`).
- In `HighContrast` theme dictionary, all custom tokens map to `SystemColorWindowColor` and `SystemColorHighlightColor`.

### 1.5. GPU / RAM Trade-offs
- **Why `MicaBackdrop` over `DesktopAcrylicBackdrop`**: Mica samples the desktop wallpaper once and caches it in DWM, keeping GPU fill-rate minimal and RAM overhead low.
- **Virtualization & Caching**: Disabling `NavigationCacheMode` on heavy Hubs + virtualizing lists $> 50$ items keeps working set `< 180 MB` RAM.

### 1.6. Zero-Emoji & 5 Mandatory UI States
- **0 Emoji**: Zero Unicode emojis in XAML, C#, or `LocalizationService.*.cs`. 100% `FontIcon` (`Segoe Fluent Icons`) or `SymbolIcon`.
- **5 Mandatory States**: Every Hub implements `Loading` (`ShimmerSkeletonControl`), `Empty` (`EmptyStateControl`), `Error` (`InfoBar` with `AppError.Code` + localized message + Retry), `Partial/Degraded` (non-blocking `InfoBar`, e.g., offline TTS fallback), and `Ready`.
