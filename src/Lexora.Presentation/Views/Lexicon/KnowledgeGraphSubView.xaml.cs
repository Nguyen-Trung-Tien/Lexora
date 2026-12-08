using System.IO;
using Lexora.Application.DTOs;
using Lexora.Application.DTOs.Common;
using Lexora.Application.Interfaces.Security;
using Lexora.Domain.Common;
using Lexora.Domain.Enums;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Motion;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.KnowledgeGraph;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class KnowledgeGraphSubView : UserControl
{
    private const double MinZoom = 0.5;
    private const double MaxZoom = 2.2;
    private const double ZoomStep = 0.15;
    private const int MaxVisibleSatellites = 24;

    public KnowledgeGraphViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }

    private DispatcherTimer? _searchDebounceTimer;
    private DebouncedAction? _dotGridDebounce;
    private CancellationTokenSource? _viewCts;
    private bool _isInitializingFilters;

    // Pan & Zoom state
    private bool _isPanning;
    private Point _panStartPoint;
    private double _panOriginX;
    private double _panOriginY;

    // Graph visual tracking for Hover Focus Dimming & Cleanup
    private readonly Dictionary<Guid, Border> _nodeElements = new();
    private readonly List<(Guid SourceId, Guid TargetId, Microsoft.UI.Xaml.Shapes.Path EdgePath)> _edgeElements = new();
    private readonly List<Border> _wiredNodePills = new();
    private GraphNodeDto? _inspectedNode;

    public KnowledgeGraphSubView(KnowledgeGraphViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        _dotGridDebounce = new DebouncedAction(
            DispatcherQueue,
            TimeSpan.FromMilliseconds(75),
            () =>
            {
                RenderDotGrid();
                if (ViewModel.HasActiveGraph && _nodeElements.Count == 0)
                {
                    RenderGraph();
                }
            });

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isInitializingFilters = true;
        try
        {
            PopulateCefrFilterCombo();
        }
        finally
        {
            _isInitializingFilters = false;
        }

        _viewCts?.Cancel();
        _viewCts?.Dispose();
        _viewCts = new CancellationTokenSource();
        await ViewModel.InitializeAsync(null, _viewCts.Token);
        SyncCollectionState();
        RenderDotGrid();
        RenderGraph();
        UpdateInspector(ViewModel.SelectedNode ?? (ViewModel.HasActiveGraph ? ViewModel.ActiveGraph.CenterNode : null));
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Cleanup();
    }

    public void Cleanup()
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        Loaded -= OnLoaded;
        Unloaded -= OnUnloaded;
        DetachNodeHandlers();

        if (_searchDebounceTimer != null)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Tick -= SearchDebounceTimer_Tick;
            _searchDebounceTimer = null;
        }

        _dotGridDebounce?.Cancel();
        _dotGridDebounce?.Dispose();
        _dotGridDebounce = null;

        _viewCts?.Cancel();
        _viewCts?.Dispose();
        _viewCts = null;
    }

    private sealed record CefrFilterOption(CefrLevel Value, string Label);

    private void PopulateCefrFilterCombo()
    {
        var items = new List<CefrFilterOption> { new(CefrLevel.None, Loc.GetString("Filter_All")) };
        foreach (var lvl in Enum.GetValues<CefrLevel>().Where(l => l != CefrLevel.None))
        {
            items.Add(new(lvl, lvl.ToString()));
        }
        CefrFilterCombo.ItemsSource = items;
        CefrFilterCombo.DisplayMemberPath = nameof(CefrFilterOption.Label);
        CefrFilterCombo.SelectedItem = items.FirstOrDefault(x => x.Value == (ViewModel.SelectedLevelFilter ?? CefrLevel.None)) ?? items[0];
    }

    public void OnLanguageChanged()
    {
        _isInitializingFilters = true;
        try { PopulateCefrFilterCombo(); } finally { _isInitializingFilters = false; }
        ViewModel.UpdateLocalizedTexts();
        Bindings.Update();
        UpdateInspector(_inspectedNode);
    }

    public void OnThemeChanged()
    {
        RenderDotGrid();
        RenderGraph();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(KnowledgeGraphViewModel.IsCatalogLoading) or nameof(KnowledgeGraphViewModel.PagedConcepts))
        {
            SyncCollectionState();
        }
        else if (e.PropertyName is nameof(KnowledgeGraphViewModel.ActiveGraph) or nameof(KnowledgeGraphViewModel.SelectedCategoryFilter))
        {
            RenderGraph();
            if (e.PropertyName == nameof(KnowledgeGraphViewModel.ActiveGraph))
            {
                UpdateInspector(ViewModel.HasActiveGraph ? ViewModel.ActiveGraph.CenterNode : null);
            }
        }
        else if (e.PropertyName == nameof(KnowledgeGraphViewModel.SelectedNode))
        {
            UpdateInspector(ViewModel.SelectedNode ?? (ViewModel.HasActiveGraph ? ViewModel.ActiveGraph.CenterNode : null));
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsCatalogLoading)
            ConceptsCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.PagedConcepts.Count > 0)
            ConceptsCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery) || ViewModel.SelectedLevelFilter.HasValue)
            ConceptsCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            ConceptsCollectionView.State = CollectionViewState.Empty;
    }

    #region Dot-Grid & Viewport Clipping

    private void GraphViewport_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        GraphViewportClip.Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height);
        _dotGridDebounce?.Trigger();
    }

    private void RenderDotGrid()
    {
        if (DotGridCanvas == null || GraphViewport == null) return;
        double width = GraphViewport.ActualWidth;
        double height = GraphViewport.ActualHeight;
        if (width <= 0 || height <= 0) return;

        DotGridCanvas.Children.Clear();
        var dotBrush = ThemeResourceHelper.GetThemeBrush(this, "LexoraHairlineBorderBrush");
        const double spacing = 28.0;

        var group = new GeometryGroup();
        for (double x = spacing / 2; x < width; x += spacing)
        {
            for (double y = spacing / 2; y < height; y += spacing)
            {
                group.Children.Add(new EllipseGeometry { Center = new Point(x, y), RadiusX = 1.0, RadiusY = 1.0 });
            }
        }

        var path = new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = group,
            Fill = dotBrush,
            Opacity = 0.65
        };
        DotGridCanvas.Children.Add(path);
    }

    #endregion

    #region Obsidian Radial Layout, Collision Avoidance & Curved Edges

    private void DetachNodeHandlers()
    {
        foreach (var pill in _wiredNodePills)
        {
            pill.PointerEntered -= NodePill_PointerEntered;
            pill.PointerExited -= NodePill_PointerExited;
            pill.PointerPressed -= NodePill_PointerPressed;
            pill.DoubleTapped -= NodePill_DoubleTapped;
        }
        _wiredNodePills.Clear();
    }

    private void RenderGraph()
    {
        if (NodeCanvas == null || EdgeCanvas == null) return;

        DetachNodeHandlers();
        NodeCanvas.Children.Clear();
        EdgeCanvas.Children.Clear();
        _nodeElements.Clear();
        _edgeElements.Clear();

        if (!ViewModel.HasActiveGraph)
        {
            NoConnectionsEmptyState.Visibility = Visibility.Collapsed;
            return;
        }

        var centerNode = ViewModel.ActiveGraph.CenterNode;
        var satellites = ViewModel.FilteredConnectedNodes
            .OrderByDescending(n => n.ConnectionWeight)
            .Take(MaxVisibleSatellites)
            .ToList();

        NoConnectionsEmptyState.Visibility = satellites.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // Place center at origin (0, 0) in world space
        var positions = new Dictionary<Guid, Point> { [centerNode.Id] = new Point(0, 0) };
        var sizes = new Dictionary<Guid, Size>
        {
            [centerNode.Id] = EstimatePillSize(centerNode.Term, centerNode.Level.ToString(), isCenter: true)
        };

        int count = satellites.Count;
        for (int i = 0; i < count; i++)
        {
            var node = satellites[i];
            double ringRadius = count <= 10 ? 200.0 : (i < 10 ? 185.0 : 320.0);
            int ringCount = count <= 10 ? count : (i < 10 ? 10 : count - 10);
            int ringIdx = count <= 10 ? i : (i < 10 ? i : i - 10);
            double angle = (2.0 * Math.PI * ringIdx / Math.Max(1, ringCount)) - Math.PI / 2.0;

            positions[node.Id] = new Point(Math.Cos(angle) * ringRadius, Math.Sin(angle) * ringRadius);
            sizes[node.Id] = EstimatePillSize(node.Term, node.Level.ToString(), isCenter: false);
        }

        // Collision avoidance repulsion iterations so zero pills overlap
        var allIds = positions.Keys.ToList();
        const double pad = 16.0;
        for (int iter = 0; iter < 45; iter++)
        {
            for (int a = 0; a < allIds.Count; a++)
            {
                for (int b = a + 1; b < allIds.Count; b++)
                {
                    var idA = allIds[a];
                    var idB = allIds[b];
                    var pA = positions[idA];
                    var pB = positions[idB];
                    var sA = sizes[idA];
                    var sB = sizes[idB];

                    double minDx = (sA.Width + sB.Width) / 2.0 + pad;
                    double minDy = (sA.Height + sB.Height) / 2.0 + pad;

                    double dx = pB.X - pA.X;
                    double dy = pB.Y - pA.Y;
                    double overlapX = minDx - Math.Abs(dx);
                    double overlapY = minDy - Math.Abs(dy);

                    if (overlapX > 0 && overlapY > 0)
                    {
                        double nx = dx == 0 && dy == 0 ? 1.0 : dx;
                        double ny = dy;
                        double len = Math.Sqrt(nx * nx + ny * ny);
                        if (len < 0.001) len = 1.0;
                        nx /= len;
                        ny /= len;

                        double push = Math.Min(overlapX, overlapY) * 0.55;
                        if (idA == centerNode.Id)
                        {
                            positions[idB] = new Point(pB.X + nx * push * 1.6, pB.Y + ny * push * 1.6);
                        }
                        else if (idB == centerNode.Id)
                        {
                            positions[idA] = new Point(pA.X - nx * push * 1.6, pA.Y - ny * push * 1.6);
                        }
                        else
                        {
                            positions[idA] = new Point(pA.X - nx * push, pA.Y - ny * push);
                            positions[idB] = new Point(pB.X + nx * push, pB.Y + ny * push);
                        }
                    }
                }
            }
        }

        // Draw curved edges in EdgeCanvas (below NodeCanvas)
        var edgeStroke = ThemeResourceHelper.GetThemeBrush(this, "LexoraTextTertiaryBrush");
        foreach (var sat in satellites)
        {
            if (!positions.TryGetValue(sat.Id, out var targetPos)) continue;
            var p0 = positions[centerNode.Id];
            var p2 = targetPos;

            // Slight perpendicular curve offset for clean organic Obsidian look
            double mx = (p0.X + p2.X) / 2.0;
            double my = (p0.Y + p2.Y) / 2.0;
            double dx = p2.X - p0.X;
            double dy = p2.Y - p0.Y;
            var control = new Point(mx - dy * 0.10, my + dx * 0.10);

            var figure = new PathFigure { StartPoint = p0, IsClosed = false };
            figure.Segments.Add(new QuadraticBezierSegment { Point1 = control, Point2 = p2 });
            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            var edgePath = new Microsoft.UI.Xaml.Shapes.Path
            {
                Data = geometry,
                Stroke = edgeStroke,
                StrokeThickness = 1.5,
                Opacity = 0.35
            };
            EdgeCanvas.Children.Add(edgePath);
            _edgeElements.Add((centerNode.Id, sat.Id, edgePath));
        }

        // Draw pill nodes in NodeCanvas
        CreateAndPlacePill(centerNode, positions[centerNode.Id], sizes[centerNode.Id], isCenter: true);
        foreach (var sat in satellites)
        {
            CreateAndPlacePill(sat, positions[sat.Id], sizes[sat.Id], isCenter: false);
        }

        FitToView();
    }

    private static Size EstimatePillSize(string term, string level, bool isCenter)
    {
        double charWidth = isCenter ? 9.5 : 8.2;
        double w = Math.Max(isCenter ? 130 : 108, term.Length * charWidth + level.Length * 7.5 + 48);
        double h = isCenter ? 42 : 34;
        return new Size(w, h);
    }

    private void CreateAndPlacePill(GraphNodeDto node, Point centerPos, Size size, bool isCenter)
    {
        var bgBrush = ThemeResourceHelper.GetThemeBrush(this, isCenter ? "LexoraAccentSubtleBgBrush" : "CardBackgroundFillColorDefaultBrush");
        var borderBrush = ThemeResourceHelper.GetThemeBrush(this, isCenter ? "AccentTextFillColorPrimaryBrush" : "CardStrokeColorDefaultBrush");
        var textBrush = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorPrimaryBrush");
        var badgeBg = ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush");
        var badgeFg = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");

        var termBlock = new TextBlock
        {
            Text = node.Term,
            FontSize = isCenter ? 14.5 : 13,
            FontWeight = isCenter ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = textBrush,
            VerticalAlignment = VerticalAlignment.Center
        };

        var levelBadge = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6, 1, 6, 1),
            Background = badgeBg,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = node.Level.ToString(),
                FontSize = 10,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = badgeFg
            }
        };

        var contentStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        contentStack.Children.Add(termBlock);
        contentStack.Children.Add(levelBadge);

        var pill = new Border
        {
            Width = size.Width,
            Height = size.Height,
            CornerRadius = new CornerRadius(size.Height / 2.0),
            Background = bgBrush,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(isCenter ? 2 : 1),
            Padding = new Thickness(12, 4, 12, 4),
            Tag = node,
            Child = contentStack
        };

        pill.PointerEntered += NodePill_PointerEntered;
        pill.PointerExited += NodePill_PointerExited;
        pill.PointerPressed += NodePill_PointerPressed;
        pill.DoubleTapped += NodePill_DoubleTapped;

        Canvas.SetLeft(pill, centerPos.X - size.Width / 2.0);
        Canvas.SetTop(pill, centerPos.Y - size.Height / 2.0);

        NodeCanvas.Children.Add(pill);
        _nodeElements[node.Id] = pill;
        _wiredNodePills.Add(pill);
    }

    #endregion

    #region Hover Focus Dimming, Pan & Zoom

    private void NodePill_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border { Tag: GraphNodeDto hovered }) return;

        var connectedIds = new HashSet<Guid> { hovered.Id };
        foreach (var edge in _edgeElements)
        {
            if (edge.SourceId == hovered.Id) connectedIds.Add(edge.TargetId);
            if (edge.TargetId == hovered.Id) connectedIds.Add(edge.SourceId);
        }

        foreach (var (id, pill) in _nodeElements)
        {
            float target = connectedIds.Contains(id) ? 1.0f : 0.2f;
            CompositionMotion.AnimateOpacity(pill, target, 150);
        }

        var accentStroke = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var normalStroke = ThemeResourceHelper.GetThemeBrush(this, "LexoraTextTertiaryBrush");
        foreach (var (src, dst, path) in _edgeElements)
        {
            bool isDirect = src == hovered.Id || dst == hovered.Id;
            path.Stroke = isDirect ? accentStroke : normalStroke;
            CompositionMotion.AnimateOpacity(path, isDirect ? 0.9f : 0.12f, 150);
        }
    }

    private void NodePill_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        foreach (var pill in _nodeElements.Values)
        {
            CompositionMotion.AnimateOpacity(pill, 1.0f, 150);
        }

        var normalStroke = ThemeResourceHelper.GetThemeBrush(this, "LexoraTextTertiaryBrush");
        foreach (var (_, _, path) in _edgeElements)
        {
            path.Stroke = normalStroke;
            CompositionMotion.AnimateOpacity(path, 0.35f, 150);
        }
    }

    private void NodePill_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border { Tag: GraphNodeDto node })
        {
            e.Handled = true;
            ViewModel.SelectNode(node);
            UpdateInspector(node);
        }
    }

    private async void NodePill_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (sender is Border { Tag: GraphNodeDto node } && !node.IsCenter)
        {
            e.Handled = true;
            await ViewModel.PivotToNodeAsync(node.Id, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private void GraphViewport_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var props = e.GetCurrentPoint(GraphViewport).Properties;
        if (!props.IsLeftButtonPressed) return;

        _isPanning = true;
        _panStartPoint = e.GetCurrentPoint(GraphViewport).Position;
        _panOriginX = GraphTransform.TranslateX;
        _panOriginY = GraphTransform.TranslateY;
        GraphViewport.CapturePointer(e.Pointer);
    }

    private void GraphViewport_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isPanning) return;
        var pos = e.GetCurrentPoint(GraphViewport).Position;
        GraphTransform.TranslateX = _panOriginX + (pos.X - _panStartPoint.X);
        GraphTransform.TranslateY = _panOriginY + (pos.Y - _panStartPoint.Y);
    }

    private void GraphViewport_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isPanning) return;
        _isPanning = false;
        GraphViewport.ReleasePointerCapture(e.Pointer);
    }

    private void GraphViewport_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _isPanning = false;
    }

    private void GraphViewport_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (!ViewModel.HasActiveGraph) return;
        var point = e.GetCurrentPoint(GraphViewport);
        int delta = point.Properties.MouseWheelDelta;
        double factor = delta > 0 ? 1.12 : 1.0 / 1.12;
        ApplyZoomAtPoint(GraphTransform.ScaleX * factor, point.Position);
        e.Handled = true;
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        var center = new Point(GraphViewport.ActualWidth / 2.0, GraphViewport.ActualHeight / 2.0);
        ApplyZoomAtPoint(GraphTransform.ScaleX + ZoomStep, center);
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        var center = new Point(GraphViewport.ActualWidth / 2.0, GraphViewport.ActualHeight / 2.0);
        ApplyZoomAtPoint(GraphTransform.ScaleX - ZoomStep, center);
    }

    private void FitToView_Click(object sender, RoutedEventArgs e) => FitToView();

    private void FitToView()
    {
        double vw = GraphViewport.ActualWidth;
        double vh = GraphViewport.ActualHeight;
        if (vw <= 0 || vh <= 0) return;

        GraphTransform.ScaleX = 1.0;
        GraphTransform.ScaleY = 1.0;
        GraphTransform.TranslateX = vw / 2.0;
        GraphTransform.TranslateY = vh / 2.0;
        ZoomPercentText.Text = "100%";
    }

    private void ApplyZoomAtPoint(double targetScale, Point viewportPoint)
    {
        double newScale = Math.Clamp(targetScale, MinZoom, MaxZoom);
        double oldScale = GraphTransform.ScaleX;
        if (Math.Abs(newScale - oldScale) < 0.001) return;

        double worldX = (viewportPoint.X - GraphTransform.TranslateX) / oldScale;
        double worldY = (viewportPoint.Y - GraphTransform.TranslateY) / oldScale;

        GraphTransform.ScaleX = newScale;
        GraphTransform.ScaleY = newScale;
        GraphTransform.TranslateX = viewportPoint.X - worldX * newScale;
        GraphTransform.TranslateY = viewportPoint.Y - worldY * newScale;

        ZoomPercentText.Text = $"{Math.Round(newScale * 100)}%";
    }

    #endregion

    #region Docked Inspector

    private void UpdateInspector(GraphNodeDto? node)
    {
        _inspectedNode = node;
        if (node == null || node.Id == Guid.Empty) return;

        InspectorTermText.Text = node.Term;
        InspectorIpaText.Text = string.IsNullOrWhiteSpace(node.Ipa) ? string.Empty : node.Ipa;
        InspectorIpaText.Visibility = string.IsNullOrWhiteSpace(node.Ipa) ? Visibility.Collapsed : Visibility.Visible;
        InspectorPosText.Text = node.PartOfSpeech.ToString();
        InspectorCefrText.Text = node.Level.ToString();
        InspectorMeaningViText.Text = node.MeaningVi;
        InspectorMeaningEnText.Text = node.MeaningEn;
        InspectorMeaningEnText.Visibility = string.IsNullOrWhiteSpace(node.MeaningEn) ? Visibility.Collapsed : Visibility.Visible;

        bool hasExample = !string.IsNullOrWhiteSpace(node.ExampleSentenceEn);
        InspectorExampleCard.Visibility = hasExample ? Visibility.Visible : Visibility.Collapsed;
        if (hasExample)
        {
            InspectorExampleEnText.Text = node.ExampleSentenceEn;
            InspectorExampleViText.Text = node.ExampleSentenceVi;
            InspectorExampleViText.Visibility = string.IsNullOrWhiteSpace(node.ExampleSentenceVi) ? Visibility.Collapsed : Visibility.Visible;
        }

        PivotCenterButton.IsEnabled = !node.IsCenter;
    }

    private async void PlayInspectedUk_Click(object sender, RoutedEventArgs e)
    {
        var term = _inspectedNode?.Term ?? ViewModel.ActiveGraph.CenterNode.Term;
        if (!string.IsNullOrWhiteSpace(term))
        {
            await ViewModel.PlayTermPronunciationAsync(term, "uk");
        }
    }

    private async void PlayInspectedUs_Click(object sender, RoutedEventArgs e)
    {
        var term = _inspectedNode?.Term ?? ViewModel.ActiveGraph.CenterNode.Term;
        if (!string.IsNullOrWhiteSpace(term))
        {
            await ViewModel.PlayTermPronunciationAsync(term, "us");
        }
    }

    private async void PivotInspected_Click(object sender, RoutedEventArgs e)
    {
        if (_inspectedNode != null && !_inspectedNode.IsCenter)
        {
            await ViewModel.PivotToNodeAsync(_inspectedNode.Id, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private void OpenInDictionary_Click(object sender, RoutedEventArgs e)
    {
        var targetId = _inspectedNode?.Id ?? ViewModel.ActiveGraph.CenterNode.Id;
        ViewModel.NavigateToVocabulary(targetId);
    }

    #endregion

    #region Catalog Search, Filters, Smart Import & Export

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        await ViewModel.PerformSearchAsync(SearchBox.Text ?? string.Empty, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void CefrFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        var level = CefrFilterCombo.SelectedItem is CefrFilterOption opt && opt.Value != CefrLevel.None ? opt.Value : (CefrLevel?)null;
        await ViewModel.FilterByLevelAsync(level, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadCatalogPageAsync(1, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadCatalogPageAsync(1, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        _isInitializingFilters = true;
        try { PopulateCefrFilterCombo(); } finally { _isInitializingFilters = false; }
        await ViewModel.PerformSearchAsync(string.Empty, _viewCts?.Token ?? CancellationToken.None);
        await ViewModel.FilterByLevelAsync(null, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is KnowledgeGraphConceptSummaryDto concept)
        {
            await ViewModel.LoadGraphAsync(concept.Id, false, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.PreviousPageAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.NextPageAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void BackHistory_Click(object sender, RoutedEventArgs e) =>
        await ViewModel.NavigateBackAsync(_viewCts?.Token ?? CancellationToken.None);

    private void CategoryFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string category })
        {
            ViewModel.SelectedCategoryFilter = category;
            RenderGraph();
        }
    }

    private async void SmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            var dialog = new KnowledgeGraphImportDialog();
            await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
            if (dialog.WasCommitted)
            {
                await ViewModel.LoadCatalogPageAsync(ViewModel.CurrentPage);
                if (ViewModel.CurrentCenterWordId.HasValue)
                {
                    await ViewModel.LoadGraphAsync(ViewModel.CurrentCenterWordId.Value, addToHistory: false);
                }
                SyncCollectionState();
            }
        }
        catch (Exception ex)
        {
            App.Current.Services.GetService<IToastNotificationService>()?.ShowError(ex.Message);
        }
    }

    private async void ExportJson_Click(object sender, RoutedEventArgs e) => await ExportGraphAsync("json", ".json");
    private async void ExportCsv_Click(object sender, RoutedEventArgs e) => await ExportGraphAsync("csv", ".csv");
    private async void ExportMarkdown_Click(object sender, RoutedEventArgs e) => await ExportGraphAsync("md", ".md");

    private async Task ExportGraphAsync(string format, string extension)
    {
        var toast = App.Current.Services.GetService<IToastNotificationService>();
        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"Lexora_SemanticGraph_{DateTime.Now:yyyyMMdd}"
            };
            picker.FileTypeChoices.Add($"Knowledge Graph Export ({extension})", [extension]);

            if (App.Current.MainWindow != null)
            {
                InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.Current.MainWindow));
            }

            var file = await picker.PickSaveFileAsync();
            if (file == null) return;

            var guard = App.Current.Services.GetService<IFileSystemGuard>();
            var dir = System.IO.Path.GetDirectoryName(file.Path);
            if (guard != null && !string.IsNullOrWhiteSpace(dir))
            {
                var dirCheck = guard.ValidateDirectoryWriteAccess(dir);
                if (dirCheck.IsFailure)
                {
                    var errLocalizer = App.Current.Services.GetService<IErrorMessageLocalizer>();
                    toast?.ShowError(errLocalizer?.GetLocalizedMessage(dirCheck.Error) ?? dirCheck.Error.Detail ?? dirCheck.Error.Code);
                    return;
                }
            }

            var coordinator = App.Current.Services.GetService<IBackgroundTaskCoordinator>();
            async Task<Result<string, AppError>> RunExportAsync(IProgress<BackgroundTaskProgress>? taskProgress, CancellationToken ct)
            {
                taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, 30));
                var content = await ViewModel.ExportAsync(format);
                await File.WriteAllTextAsync(file.Path, content, ct);
                taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, 100));
                return Result<string, AppError>.Success(file.Path);
            }

            if (coordinator != null)
            {
                var result = await coordinator.RunTrackedAsync(Loc.GetString("Vocab_Export"), RunExportAsync);
                if (result.IsSuccess)
                {
                    toast?.ShowSuccess(Loc.GetString("Msg_ExportSuccess"));
                }
                else if (result.Error.Code != ErrorCodes.InternalTaskCancelled)
                {
                    var errLocalizer = App.Current.Services.GetService<IErrorMessageLocalizer>();
                    toast?.ShowError(errLocalizer?.GetLocalizedMessage(result.Error) ?? result.Error.Detail ?? result.Error.Code);
                }
            }
            else
            {
                await RunExportAsync(null, CancellationToken.None);
                toast?.ShowSuccess(Loc.GetString("Msg_ExportSuccess"));
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled
        }
        catch (Exception ex)
        {
            toast?.ShowError(ex.Message);
        }
    }

    #endregion
}
