using System.Runtime.InteropServices;
using Lexora.Presentation.Views.PracticeArena;
using Microsoft.Extensions.DependencyInjection;
using Lexora.Presentation.Views.Lexicon;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Services;

/// <summary>
/// Production-grade centralized Shortcut Manager for Lexora.
/// Enforces predictable routing, strict priority hierarchy, native input protection,
/// dialog isolation, and anti-reentrancy debounce.
/// </summary>
public sealed class ShortcutManager : IShortcutManager
{
    private readonly ShortcutResolver _resolver = new();
    private readonly INavigationService _navigationService;
    private long _lastExecutionTick;
    private volatile bool _isExecuting;

    public Type? CurrentPageType { get; private set; }
    public bool IsRunning => _isExecuting;
    public bool IsOverlayOpen { get; set; }

    public event EventHandler? ShortcutsChanged;
    public event EventHandler? GlobalSearchRequested;
    public event EventHandler? ListeningLabRequested;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);
    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12; // Alt
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;

    public ShortcutManager(INavigationService navigationService)
    {
        _navigationService = navigationService;
        _navigationService.Navigated += (s, pageType) => SetCurrentPage(pageType);

        RegisterDefaultGlobalShortcuts();
    }

    public void SetCurrentPage(Type? pageType)
    {
        CurrentPageType = pageType;
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RegisterDefaultGlobalShortcuts()
    {
        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateDashboard",
            Gesture = new ShortcutGesture(ShortcutKey.Number1, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Shell_TooltipDashboard",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.Navigate(typeof(DashboardPage));
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateLexicon",
            Gesture = new ShortcutGesture(ShortcutKey.Number2, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Hub_Lexicon_Tooltip",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.Navigate(typeof(LexiconWorkspacePage));
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateReview",
            Gesture = new ShortcutGesture(ShortcutKey.Number3, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Hub_Review_Tooltip",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.Navigate(typeof(ReviewPage));
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigatePractice",
            Gesture = new ShortcutGesture(ShortcutKey.Number4, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Hub_Practice_Tooltip",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.Navigate(typeof(PracticeArenaPage));
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateGrammar",
            Gesture = new ShortcutGesture(ShortcutKey.Number5, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Hub_Grammar_Tooltip",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.NavigateTo(HubRoutes.Grammar, GrammarSubTabs.Grammar);
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateRoadmapSystem",
            Gesture = new ShortcutGesture(ShortcutKey.Number6, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Hub_RoadmapSystem_Tooltip",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.Navigate(typeof(RoadmapPage));
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.SearchFocus",
            Gesture = new ShortcutGesture(ShortcutKey.K, ShortcutModifiers.Control),
            SecondaryGesture = new ShortcutGesture(ShortcutKey.F, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Shell_GlobalSearchPlaceholder",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true, // Allow invoking search from text inputs
            ExecuteAsync = () =>
            {
                GlobalSearchRequested?.Invoke(this, EventArgs.Empty);
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.ToggleTheme",
            Gesture = new ShortcutGesture(ShortcutKey.T, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Nav_ThemeToggle",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = true, // Enable theme toggle even while dialog is open
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                var themeService = App.Current?.Services?.GetService<IThemeService>();
                themeService?.ToggleTheme();
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateHelp",
            Gesture = new ShortcutGesture(ShortcutKey.F1, ShortcutModifiers.None),
            SecondaryGesture = new ShortcutGesture(ShortcutKey.H, ShortcutModifiers.Control),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Nav_Help",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                _navigationService.NavigateTo(HubRoutes.Help);
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.ListeningLab",
            Gesture = new ShortcutGesture(ShortcutKey.D, ShortcutModifiers.Control | ShortcutModifiers.Shift),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Palette_DictationLab",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                ListeningLabRequested?.Invoke(this, EventArgs.Empty);
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.UrgentReview",
            Gesture = new ShortcutGesture(ShortcutKey.R, ShortcutModifiers.Control | ShortcutModifiers.Shift),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Dashboard_StartReview",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                NavigateToPracticeArenaTab("Review");
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigateMemoryTips",
            Gesture = new ShortcutGesture(ShortcutKey.M, ShortcutModifiers.Control | ShortcutModifiers.Shift),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Shell_TooltipMemoryTips",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                NavigateToKnowledgeStudioTab("MemoryTips");
                return Task.CompletedTask;
            }
        });

        RegisterShortcut(new ShortcutDefinition
        {
            Id = "Global.NavigatePhrases",
            Gesture = new ShortcutGesture(ShortcutKey.P, ShortcutModifiers.Control | ShortcutModifiers.Shift),
            Scope = ShortcutScope.Global,
            DescriptionKey = "Nav_Phrases",
            Priority = ShortcutPriority.Global,
            AllowWhenDialogActive = false,
            AllowWhenTextInputFocused = true,
            ExecuteAsync = () =>
            {
                NavigateToKnowledgeStudioTab("Phrases");
                return Task.CompletedTask;
            }
        });
    }

    private void NavigateToKnowledgeStudioTab(string tabTag)
    {
        var mappedTab = string.Equals(tabTag, "Vocabulary", StringComparison.OrdinalIgnoreCase)
            ? "Dictionary"
            : tabTag;

        if (_navigationService.CurrentPageType == typeof(LexiconWorkspacePage))
        {
            _navigationService.Navigate(typeof(LexiconWorkspacePage), mappedTab, force: true);
        }
        else
        {
            _navigationService.Navigate(typeof(LexiconWorkspacePage), mappedTab);
        }
    }

    private void NavigateToPracticeArenaTab(string tabTag)
    {
        if (_navigationService.CurrentPageType == typeof(PracticeArenaPage))
        {
            _navigationService.Navigate(typeof(PracticeArenaPage), tabTag, force: true);
        }
        else
        {
            _navigationService.Navigate(typeof(PracticeArenaPage), tabTag);
        }
    }

    public void RegisterShortcut(ShortcutDefinition shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        _resolver.Register(shortcut);
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UnregisterShortcut(string shortcutId)
    {
        ArgumentNullException.ThrowIfNull(shortcutId);
        _resolver.Unregister(shortcutId);
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RegisterPageShortcuts(Type pageType, IEnumerable<ShortcutDefinition> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        ArgumentNullException.ThrowIfNull(shortcuts);

        _resolver.RegisterPage(pageType, shortcuts);
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UnregisterPageShortcuts(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        _resolver.UnregisterPage(pageType);
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<ShortcutDefinition> GetAllShortcuts()
    {
        return _resolver.GetAll();
    }

    public IReadOnlyList<ShortcutDefinition> GetActiveShortcuts()
    {
        bool isDialog = SafeDialogExtensions.IsDialogOpen;
        return _resolver.GetActive(isDialog, CurrentPageType);
    }

    /// <summary>
    /// Extracts the current physical modifier keys synchronously via user32 GetKeyState.
    /// </summary>
    public static ShortcutModifiers GetCurrentModifiers()
    {
        ShortcutModifiers mods = ShortcutModifiers.None;
        if ((GetKeyState(VK_CONTROL) & 0x8000) != 0) mods |= ShortcutModifiers.Control;
        if ((GetKeyState(VK_SHIFT) & 0x8000) != 0) mods |= ShortcutModifiers.Shift;
        if ((GetKeyState(VK_MENU) & 0x8000) != 0) mods |= ShortcutModifiers.Alt;
        if ((GetKeyState(VK_LWIN) & 0x8000) != 0 || (GetKeyState(VK_RWIN) & 0x8000) != 0) mods |= ShortcutModifiers.Windows;
        return mods;
    }

    /// <summary>
    /// Determines whether the focused UI element represents an active text input control
    /// or is nested within one (e.g. internal TextBox inside AutoSuggestBox).
    /// </summary>
    public static bool IsTextInputActive(object? focusedElement)
    {
        if (focusedElement == null) return false;
        if (focusedElement is TextBox or PasswordBox or RichEditBox or AutoSuggestBox) return true;

        if (focusedElement is DependencyObject dobj)
        {
            var parent = VisualTreeHelper.GetParent(dobj);
            while (parent != null)
            {
                if (parent is TextBox or PasswordBox or RichEditBox or AutoSuggestBox) return true;
                parent = VisualTreeHelper.GetParent(parent);
            }
        }

        return false;
    }

    /// <summary>
    /// Checks if a key or chord represents native text editing behavior that MUST NOT be hijacked.
    /// </summary>
    public static bool IsNativeTextEditingKey(ShortcutKey key, ShortcutModifiers modifiers)
    {
        return ShortcutResolver.IsNativeTextEditingKey(key, modifiers);
    }

    /// <summary>
    /// WinUI 3 entry point. Resolves modifiers and focus state, then delegates to ProcessKeyDownCore.
    /// </summary>
    public bool ProcessKeyDown(KeyRoutedEventArgs e, XamlRoot? xamlRoot)
    {
        ArgumentNullException.ThrowIfNull(e);

        // Ignore auto-repeat keydown events when holding a key to prevent accidental multi-triggers
        if (e.KeyStatus.WasKeyDown)
        {
            return false;
        }

        var key = (ShortcutKey)(int)e.Key;
        var modifiers = GetCurrentModifiers();

        // While CommandPalette (or similar modal overlay) is open, isolate all keys except Ctrl+K toggle
        if (IsOverlayOpen && !(key == ShortcutKey.K && modifiers == ShortcutModifiers.Control))
        {
            return false;
        }

        object? focusedElement = xamlRoot != null ? FocusManager.GetFocusedElement(xamlRoot) : null;
        bool isTextInput = IsTextInputActive(focusedElement);
        bool isDialogOpen = SafeDialogExtensions.IsDialogOpen;

        bool handled = ProcessKeyDownCore(key, modifiers, isTextInput, isDialogOpen);
        if (handled)
        {
            e.Handled = true;
        }
        return handled;
    }

    /// <summary>
    /// Core resolution logic with 5-tier priority hierarchy and anti-reentrancy debounce.
    /// </summary>
    public bool ProcessKeyDownCore(ShortcutKey key, ShortcutModifiers modifiers, bool isTextInputFocused, bool isDialogOpen)
    {
        // 1. Reentrancy and rapid debounce guard (120ms threshold)
        long now = Environment.TickCount64;
        if (now - _lastExecutionTick < 120)
        {
            return false;
        }

        // 2. Resolve via ShortcutResolver
        var winner = _resolver.Resolve(key, modifiers, isTextInputFocused, isDialogOpen, CurrentPageType);
        if (winner == null) return false;

        // 3. Execute safely without holding _isExecuting across long-lived modal dialogs
        _lastExecutionTick = now;
        _ = ExecuteActionSafelyAsync(winner);
        return true;
    }

    private async Task ExecuteActionSafelyAsync(ShortcutDefinition shortcut)
    {
        _isExecuting = true;
        try
        {
            await shortcut.ExecuteAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ShortcutManager] Execution error in {shortcut.Id}: {ex.Message}");
        }
        finally
        {
            _isExecuting = false;
        }
    }
}
