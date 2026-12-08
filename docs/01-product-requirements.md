# 01 — Product Requirements Specification (Lexora v2.0)

## 1. Functional Requirements

### FR-01: 6-Hub Navigation Architecture
- Replace scattered 15+ page navigation with **6 Top-Level Hubs** in `NavigationView`:
  1. **Command Center**: Today's review queue, At-Risk items alert, streak heatmap, exam countdown, quick-launch actions.
  2. **Lexicon Workspace**: `SelectorBar` switching between `Vocabulary (Master-Detail)`, `Knowledge Graph`, `Learning Storage`, and `Homophones`.
  3. **SRS & Smart Review**: Distraction-free **Focus Mode** supporting SM-2 and FSRS v5, keyboard shortcuts (`Space`, `1–4`), and double-click submission guards.
  4. **Practice Studio**: `SelectorBar` switching between `4-Mode Quiz`, `CAT Adaptive Test`, `Listening Lab`, and `Exam Simulation` (TOEIC / IELTS / VSTEP).
  5. **Grammar & Context**: `SelectorBar` switching between `Grammar Explorer`, `Conversation Phrases`, and `Memory Tips`.
  6. **Roadmap & System**: `SelectorBar` switching between `Exam Roadmap`, `Data Health Center`, `Backup / Import / Export`, and `Settings & Help`.

### FR-02: Closed-Loop Learning Engine
- Any incorrect answer in **Practice Studio** (4-Mode Quiz, CAT, Listening Lab Dictation) or **Grammar & Context** automatically emits a `LearningSignal` (`WeaknessSignal`).
- The engine maps signals to linked `Word` / `ReviewCard` / `GrammarRule` records, flags them as **At-Risk**, adjusts FSRS v5 `Difficulty` / `Stability` (or SM-2 priority), and surfaces them in **Command Center** and **SRS & Smart Review**.

### FR-03: Global Command Palette (`Ctrl+K`)
- Pressing `Ctrl+K` (or clicking the header search trigger) opens `CommandPaletteOverlayControl` anywhere in the app.
- Supports 3 unified modes:
  - **Vocabulary & Content Search**: Instant fuzzy lookup across Words, Grammar, and Phrases.
  - **Hub & Sub-View Jump**: Direct navigation (`> review`, `> listening`, `> roadmap`).
  - **System Commands**: Theme toggle, language switch (`vi-VN` $\leftrightarrow$ `en-US`), quick backup, or Listening Lab launch.

### FR-04: Listening Lab & Phrases Upgrade
- Variable playback speed: `0.75x`, `1.0x`, `1.25x` (plus `1.5x` where supported by `WindowsAudioPlayerService`).
- **A-B Loop**: User marks Point A and Point B timestamps (or sentence/phrase segments) to loop audio continuously for shadowing/dictation.
- **Visual Dictation Scoring**: Character/word-level diff highlighting missing, extra, and misspelled words with accuracy percentage and automatic Closed-Loop error logging.

### FR-05: Localization (`vi-VN` $\leftrightarrow$ `en-US`)
- Default language: `vi-VN`.
- Real-time hot switching without restart; all `AppError` codes (`ERROR_CODES`) must map to localized `vi-VN` and `en-US` messages in `LocalizationService`.

---

## 2. Non-Functional Requirements

| Category | Requirement | Verification Target |
| :--- | :--- | :--- |
| **UI States** | Every Hub & async view implements all **5 mandatory states**: `Loading` (Shimmer), `Empty`, `Error` (`ERROR_CODES` + Retry), `Partial/Degraded`, `Ready`. | Blueprint audit & UI checklist |
| **Virtualization** | All lists/collections $> 50$ items MUST use UI Virtualization (`ListView` or virtualized `ItemsRepeater`). | XAML inspection & scroll perf |
| **Iconography** | **0 Emoji** in XAML, C#, and Localization strings. 100% `Segoe Fluent Icons` / `FontIcon`. | Automated regex lint |
| **Multi-DPI** | Crisp rendering from `100%` to `200%` DPI (`PerMonitorV2`) across `Compact`, `Medium`, `Expanded` breakpoints. | Visual inspection at 100%/150%/200% |
| **Single-Instance** | `AppInstance.FindOrRegisterForKey` redirects secondary launches to the active window (`Program.cs`). | Manual + `Program.cs` audit |
| **Cancellation** | Every async I/O, DB, Audio, Import/Export, and Update task accepts and honors `CancellationToken`. | Code review & unit tests |
| **Data Safety** | Zero data loss on `lexora.db` upgrade from v1.9.0 to v2.0; pre-migration online backup mandatory. | Integration migration tests |
