using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Lexora.Presentation.Services;

public static class HubRoutes
{
    public const string CommandCenter = "CommandCenter";
    public const string Lexicon = "Lexicon";
    public const string Review = "Review";
    public const string Practice = "Practice";
    public const string Grammar = "Grammar";
    public const string RoadmapSystem = "RoadmapSystem";
    public const string Settings = "Settings";
    public const string Help = "Help";
}

public static class LexiconSubTabs
{
    public const string Dictionary = "Dictionary";
    public const string Topics = "Topics";
    public const string Homophones = "Homophones";
    public const string LearningStorage = "LearningStorage";
    public const string KnowledgeGraph = "KnowledgeGraph";
}

public static class PracticeSubTabs
{
    public const string Review = "Review";
    public const string Test = "Test";
}

public static class GrammarSubTabs
{
    public const string Grammar = "Grammar";
    public const string Phrases = "Phrases";
    public const string MemoryTips = "MemoryTips";
}

public sealed record HubNavigationParameter(string? SubTab = null, object? Payload = null);

public interface IHubNavigable
{
    void ApplyHubNavigation(HubNavigationParameter parameter);
}

public interface INavigationService
{
    void Initialize(Frame frame);
    bool Navigate(Type pageType, object? parameter = null, NavigationTransitionInfo? transitionInfo = null, bool force = false);
    bool NavigateTo(string hubRoute, string? subTab = null, object? parameter = null, NavigationTransitionInfo? transitionInfo = null, bool force = false);
    void Reload(NavigationTransitionInfo? transitionInfo = null);
    bool CanGoBack { get; }
    void GoBack();
    event EventHandler<Type>? Navigated;
    Type? CurrentPageType { get; }
    bool HasPendingNavigation { get; }
    bool IsNavigating { get; }
}
