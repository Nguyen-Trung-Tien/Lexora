# 🧪 Rule 06: Testing & Quality Gate Protocols

---

## 1. Zero Error & Zero Warning Policy

All code in `Lexora.slnx` must build cleanly with:
- **0 Compilation Errors**
- **0 Compiler Warnings** (with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` enabled where configured).
- **100% Test Pass Rate** across all unit and integration test suites.

---

## 2. Test Suites Structure & Responsibilities

```text
tests/
├── Lexora.Tests.Unit/          # 570 Unit Tests
│   ├── AdaptiveQuizServiceTests.cs
│   ├── ConversationPhraseServiceTests.cs
│   ├── ExportImportServiceTests.cs
│   ├── FsrsSpacedRepetitionEngineTests.cs
│   ├── GrammarServiceTests.cs
│   ├── HomophoneServiceAndExportImportTests.cs
│   ├── LearningStorageServiceTests.cs
│   ├── LocalizationServiceTests.cs
│   ├── MemoryTipServiceTests.cs
│   ├── PronunciationListeningLabServiceTests.cs
│   ├── ReleaseNotesServiceTests.cs
│   ├── ReviewSessionTests.cs
│   ├── RoadmapEngineTests.cs
│   ├── SecurityAndResilienceTests.cs
│   ├── Sm2SpacedRepetitionEngineTests.cs
│   ├── StatisticsServiceTests.cs
│   ├── TestServiceTests.cs
│   ├── UserPreferencesServiceTests.cs
│   └── VocabularyKnowledgeGraphServiceTests.cs (and additional unit suites)
└── Lexora.Tests.Integration/   # 77 Integration Tests
    ├── ConversationPhraseIntegrationTests.cs
    ├── ConversationPhraseUpgradeIntegrationTests.cs
    ├── DatabaseBackupServiceTests.cs
    ├── DatabaseIntegrityAndPerformanceTests.cs
    ├── GrammarIntegrationTests.cs
    ├── LearningStorageIntegrationTests.cs
    ├── MemoryTipRepositoryTests.cs
    ├── RoadmapPersistenceIntegrationTests.cs
    ├── SqliteDatabaseTests.cs
    ├── StatisticsIntegrationTests.cs
    ├── TestPracticeIntegrationTests.cs
    └── VocabularyCrudIntegrationTests.cs
```

### 2.1. Unit Test Rules (`Lexora.Tests.Unit`)
- Must run completely in-memory without accessing the local disk, network, or live SQLite files.
- Verify purely mathematical models (SM-2 & FSRS calculations, Ease Factor bounds, rating impacts), DTO transformations, boundary security filters, and business rules.
- Fast execution target: All 570 unit tests must execute in **< 10 seconds**.

### 2.2. Integration Test Rules (`Lexora.Tests.Integration`)
- Test repositories, EF Core entity mappings, foreign key cascades, and database transactions.
- Use SQLite in-memory mode (`Data Source=:memory:`) with `SqliteConnection` kept open for the test duration, or unique temporary test databases that are strictly deleted during `DisposeAsync()`.
- Never mutate the developer's live `%LocalAppData%\Lexora\data\lexora.db` database.

---

## 3. Test Naming Conventions

All test methods must follow the `MethodName_Condition_ExpectedResult` standard:
```csharp
[Fact]
public void CalculateNextReview_WhenRatingIsAgain_ResetsRepetitionsAndSchedulesForTomorrow()
{
    // Arrange ...
    // Act ...
    // Assert ...
}

[Theory]
[InlineData("test..txt")]
[InlineData("../secret.db")]
public void SanitizeFileName_WhenPathTraversalAttempted_ThrowsSecurityException(string input)
{
    ...
}
```

---

## 4. Verification Protocol Before Submitting Changes

Every developer and AI agent must run:

```powershell
# 1. Build entire solution
dotnet build Lexora.slnx

# 2. Run all tests
dotnet test Lexora.slnx
```

Both commands must complete with **Exit Code 0** (647 / 647 tests passing) before any code is marked done or committed.
For Docs-First phases (e.g., Phase 0), verify zero unrequested changes under `src/` and `tests/`, intact relative links in `docs/`, and an untouched 647/647 test baseline.
