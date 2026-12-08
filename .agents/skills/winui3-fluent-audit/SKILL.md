---
name: winui3-fluent-audit
description: Audits WinUI 3 XAML and C# presentation files against Fluent 2 design invariants, zero hardcoded hex colors, responsive layout boundaries, ContentDialog chaining safety, and accessibility requirements.
version: 1.0.0
tags: [winui3, fluent2, xaml, design-system, accessibility]
---

# 🎨 Skill: WinUI 3 & Fluent 2 UI/UX Audit

## 1. Capabilities & Purpose
This skill inspects WinUI 3 views, user controls, data templates, and code-behind files in `src/Lexora.Presentation/` to ensure 100% adherence to Microsoft Fluent 2 design standards and Lexora's zero-hardcoded-color and anti-clutter rules.

### Key Invariants Enforced:
1. **Zero Hardcoded Colors**: UI controls must never specify literal hex colors (`#FFFFFF`, `#123456`). Always use `{ThemeResource ...}` brushes.
2. **Responsive 3-Breakpoint Layouts**: Synchronize `VisualStateManager` to `Compact (< 900px, from MinWidth 720px)`, `Medium (900–1279px)`, and `Expanded (>= 1280px)` using star-sizing (`38*`/`62*`, `7*`/`5*`) and `MinWidth`/`MaxWidth` instead of rigid fixed pixel widths. Debounce heavy `SizeChanged` handlers (`50–100ms`) via `DebouncedAction`.
3. **Modal & Multi-DPI Dialog Safety**: Route all `ContentDialog` calls through `DialogHelper.ShowDialogAsync` / `SafeDialogExtensions.ShowAsyncSafe` (`SemaphoreSlim(1, 1)` queue guard), enforcing concrete `RequestedTheme`, `ScrollViewer` wrapping, and `MaxHeight` relative to `XamlRoot.Size.Height`.
4. **Zero-Leak Lifecycle & Shutdown**: Unsubscribe named `SizeChanged`, `ActualThemeChanged`, `Pointer*`, `PropertyChanged`, and dispose `DispatcherQueueTimer` / `DebouncedAction` / `CancellationTokenSource` in `Unloaded` / `OnNavigatedFrom`. In `App`-level `Window.Closed` subscribers, check `if (!args.Handled)` before tearing down DI scopes.
5. **Theme Brush Reference**: Consult the [Fluent Brushes Cheatsheet](./references/fluent_brushes_cheatsheet.md) for approved resource keys.

---

## 2. Execution Workflow

```mermaid
flowchart TD
    Start[Trigger Fluent UI Audit] --> RunAudit[Run audit_fluent_ui.ps1]
    RunAudit --> CheckResult{Violations > 0?}
    CheckResult -- No --> Green[Report: Fluent 2 Compliance PASSED]
    CheckResult -- Yes --> Inspect[Examine Line & File References]
    Inspect --> FixHex[Replace Hardcoded Hex with ThemeResource]
    Inspect --> FixWidth[Replace Rigid Width with MaxWidth]
    Inspect --> FixDialog[Ensure XamlRoot and Task.Yield]
    FixHex --> ReAudit[Re-run Audit]
    FixWidth --> ReAudit
    FixDialog --> ReAudit
    ReAudit --> CheckResult
```

### Execution Commands:

#### Scan Entire Presentation Layer:
```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/winui3-fluent-audit/scripts/audit_fluent_ui.ps1
```

#### Scan Single File:
```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/winui3-fluent-audit/scripts/audit_fluent_ui.ps1 -TargetFile "src/Lexora.Presentation/Views/Vocabulary/VocabularyPage.xaml"
```

#### JSON Output (for CI / Quality Gates):
```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/winui3-fluent-audit/scripts/audit_fluent_ui.ps1 -JsonOutput
```

---

## 3. Remediation Examples

### 3.1 Hardcoded Color Replacement
```diff
- <Border Background="#FFFFFF" BorderBrush="#E5E5E5" BorderThickness="1">
-     <TextBlock Text="{x:Bind Word.Term}" Foreground="#000000" />
+ <Border Background="{ThemeResource CardBackgroundFillColorDefaultBrush}"
+         BorderBrush="{ThemeResource CardStrokeColorDefaultBrush}"
+         BorderThickness="1">
+     <TextBlock Text="{x:Bind Word.Term}" Foreground="{ThemeResource TextFillColorPrimaryBrush}" />
```

### 3.2 Responsive Width Adaptation
```diff
- <Grid Width="720" HorizontalAlignment="Center">
+ <Grid MaxWidth="720" HorizontalAlignment="Stretch">
```

### 3.3 Safe Dialog Instantiation
```diff
  var dialog = new WordEditDialog(viewModel)
  {
+     XamlRoot = this.XamlRoot
  };
+ await Task.Yield();
  await dialog.ShowAsync();
```

---

## 4. Verification & Exit Criteria
- Audit command returns exit code `0`.
- Output summary confirms `ZERO VIOLATIONS`.
