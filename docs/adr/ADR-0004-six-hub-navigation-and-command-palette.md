# ADR-0004: Six-Hub Navigation Consolidation & Global Command Palette

- **Status**: Accepted
- **Date**: 2026-12-08
- **Authors**: Lexora Architecture Team
- **Deciders**: Project Owner & Architecture Board

## Context & Problem Statement
Lexora v1.9.0 accumulated 15+ scattered pages and modal dialogs (`Vocabulary`, `Homophones`, `KnowledgeGraph`, `LearningStorage`, `Grammar`, `Phrases`, `MemoryTips`, `Review`, `Test`, `Roadmap`, `ListeningLabDialog`, `DataHealthCenterDialog`, etc.), causing navigation overload and inconsistent scope lifecycles.

## Decision Drivers
- Reduce top-level cognitive load to 6 coherent Hubs.
- Preserve existing ViewModels and 647 automated tests without a risky rewrite.
- Provide instant keyboard-first navigation (`Ctrl+K`).

## Considered Options
1. **Six Hubs with `SelectorBar` Sub-Views/UserControls inheriting existing ViewModels**
2. Merge all code-behind into 6 monolithic Page classes and delete existing ViewModels/Pages
3. Keep 15+ flat `NavigationViewItem` entries

## Decision Outcome
Chosen option: **"Six Hubs with `SelectorBar` Sub-Views/UserControls inheriting existing ViewModels"**, because it delivers a clean 6-Hub Fluent 2 shell (`Command Center`, `Lexicon Workspace`, `SRS & Smart Review`, `Practice Studio`, `Grammar & Context`, `Roadmap & System`) paired with `Ctrl+K` Command Palette while keeping existing ViewModel logic and unit tests intact.

### Positive Consequences
- Clear domain grouping and distraction-free Focus Mode for `SRS & Smart Review`.
- Eliminates modal-only bottlenecks (`ListeningLabDialog`, `DataHealthCenterDialog`) by embedding them as first-class Hub sub-views.

### Negative Consequences / Trade-offs
- Requires explicit `IScopedPage` + `Unloaded` cleanup on embedded sub-views to prevent event handler leaks.

## Compliance & Verification
- Verified against [`../06-page-by-page-blueprint.md`](../06-page-by-page-blueprint.md) and `winui3-fluent-audit`.
