# 02 — Domain Model, Spaced Repetition & Closed-Loop Engine

> Inherits and extends [`spaced_repetition.md`](spaced_repetition.md).

---

## 1. Domain Partitioning (`Lexora.Domain`)

`Lexora.Domain` remains a pure `.NET 10` class library with **zero** EF Core or WinUI 3 dependencies:
- **Vocabulary & Knowledge Graph**: `Word`, `WordMeaning`, `ExampleSentence`, `Topic`, `WordTopic`, `ExamTag`, `WordExamTag`.
- **Review & Scheduling**: `ReviewCard`, `StudySession`, `StudyLog`, `UserStreak`.
- **Grammar, Homophones, Phrases & Tips**: `GrammarRule`, `GrammarExample`, `HomophoneGroup`, `HomophoneItem`, `ConversationPhrase`, `MemoryTip`.
- **Storage & Roadmap**: `LearningStorageItem`, `StudyRoadmap`, `RoadmapMilestone`, `RoadmapNode`.
- **Adaptive Calibration & Closed-Loop (v2.0)**: `ItemCalibration` + new v2.0 `LearningSignal` (error/at-risk event) & `Result<T, AppError>` primitives.

---

## 2. Spaced Repetition Specifications (SM-2 & FSRS v5)

### 2.1. SM-2 Invariants (Preserved)
- **Rating Scale ($q \in \{0..4\}$)**: `0–1` = Again (lapse), `2` = Hard, `3` = Good, `4` = Easy.
- **Ease Factor Floor**: $EF \ge 1.3$ at all times:
  $$EF' = \max\left(1.3,\; EF + \left(0.1 - (4 - q) \times (0.08 + (4 - q) \times 0.02)\right)\right)$$
- **Interval Progression**:
  - $q < 2 \implies I = 1\text{ day},\; \text{Repetitions} = 0$.
  - $q \ge 2 \implies I_1 = 1,\; I_2 = 6,\; I_n = \lceil I_{n-1} \times EF \rceil$.

### 2.2. FSRS v5 Engine (`FsrsSpacedRepetitionEngine`)
- Tracks **Stability ($S$)**, **Difficulty ($D \in [1, 10]$)**, **DesiredRetention** (default `0.90`), **LastElapsedDays**, **Lapses**, and **IsLeech**.
- Retrievability $R(t, S)$ governs when a card enters the **Due** or **At-Risk** threshold ($R < \text{DesiredRetention}$).

---

## 3. Closed-Loop Learning Engine (v2.0)

```mermaid
flowchart LR
    P1["Practice Studio<br/>(4-Mode Quiz / CAT / Exam)"] -->|Wrong Answer / Slow Recall| S["ClosedLoopSignalService"]
    P2["Listening Lab<br/>(Dictation Diff < 80%)"] -->|Misspelled / Missed Words| S
    P3["Grammar & Context<br/>(Rule Drill Error)"] -->|Weak Pattern| S
    S -->|Persist LearningSignal| DB[("SQLite WAL<br/>LearningSignals + ReviewCards")]
    S -->|Update Priority & At-Risk| FSRS["FSRS v5 / SM-2 Queue"]
    FSRS --> CC["Command Center<br/>(At-Risk Widget)"]
    FSRS --> SRS["SRS & Smart Review<br/>(Focus Queue)"]
```

### Closed-Loop Rules
1. **Signal Emission**: Every practice mistake records `(SourceModule, TargetEntityType, TargetEntityId, Severity, TimestampUtc)` via `IClosedLoopService`.
2. **At-Risk Promotion**: A `ReviewCard` is marked `IsAtRisk = true` when:
   - $\ge 2$ practice errors occur within 7 days, OR
   - A Dictation score drops below `70%` on a target word, OR
   - FSRS `IsLeech == true` / `Lapses >= 4`.
3. **Recovery**: Answering `Good` (`3`) or `Easy` (`4`) twice consecutively in **SRS & Smart Review** clears `IsAtRisk` and logs recovery.
4. **Atomic Commit**: Signal creation + `ReviewCard` flag update execute in a single `IUnitOfWork.SaveChangesAsync(ct)` transaction.
