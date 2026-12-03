using System.ComponentModel;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.KnowledgeGraph;

public sealed partial class KnowledgeGraphPage : Page, ILocalizableView, IThemeAwareView
{
    public KnowledgeGraphViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IToastNotificationService? _toastService;
    private CancellationTokenSource? _headerSearchCts;
    private string? _pendingConnectedAnimationKey;

    public KnowledgeGraphPage()
        : this(
            App.Current.Services.GetRequiredService<KnowledgeGraphViewModel>(),
            App.Current.Services.GetRequiredService<ILocalizationService>(),
            App.Current.Services.GetService<IToastNotificationService>())
    {
    }

    public KnowledgeGraphPage(
        KnowledgeGraphViewModel viewModel,
        ILocalizationService loc,
        IToastNotificationService? toastService = null)
    {
        ViewModel = viewModel;
        Loc = loc;
        _toastService = toastService;

        this.InitializeComponent();

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;

        ActualThemeChanged += Page_ActualThemeChanged;
        Loaded += Page_Loaded;
        Unloaded += Page_Unloaded;
    }

    private void Page_ActualThemeChanged(FrameworkElement sender, object args)
    {
        RenderGraphCanvas();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!ViewModel.HasActiveGraph)
            {
                await ViewModel.InitializeAsync();
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] Page_Loaded error: {ex.Message}");
        }
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= Page_ActualThemeChanged;
        Loaded -= Page_Loaded;
        Unloaded -= Page_Unloaded;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        _headerSearchCts?.Cancel();
        _headerSearchCts?.Dispose();
        (ViewModel as IDisposable)?.Dispose();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        try
        {
            var animService = ConnectedAnimationService.GetForCurrentView();
            if (animService.GetAnimation("vocabToGraphTransition") != null)
            {
                _pendingConnectedAnimationKey = "vocabToGraphTransition";
            }
            else if (animService.GetAnimation("graphNodeTransition") != null)
            {
                _pendingConnectedAnimationKey = "graphNodeTransition";
            }

            if (e.Parameter is Guid wordId && wordId != Guid.Empty)
            {
                await ViewModel.InitializeAsync(wordId);
                RenderGraphCanvas();
            }
            else if (e.Parameter is string term && !string.IsNullOrWhiteSpace(term))
            {
                await ViewModel.LoadGraphForTermAsync(term);
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var isCompact = e.NewSize.Width < 1360;
        var btnTextVisibility = isCompact ? Visibility.Collapsed : Visibility.Visible;

        if (BtnRecommendationsText != null) BtnRecommendationsText.Visibility = btnTextVisibility;
        if (BtnSmartImportText != null) BtnSmartImportText.Visibility = btnTextVisibility;
        if (BtnExportText != null) BtnExportText.Visibility = btnTextVisibility;
        if (BtnViewModeText != null) BtnViewModeText.Visibility = btnTextVisibility;
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.ActiveGraph) ||
            e.PropertyName == nameof(ViewModel.FilteredConnectedNodes) ||
            e.PropertyName == nameof(ViewModel.SelectedCategoryFilter) ||
            e.PropertyName == nameof(ViewModel.SelectedNode) ||
            e.PropertyName == nameof(ViewModel.HasSelectedNode) ||
            e.PropertyName == nameof(ViewModel.IsVisualMapMode))
        {
            void UpdateGraph()
            {
                Bindings.Update();
                RenderGraphCanvas();
            }

            if (DispatcherQueue == null || DispatcherQueue.HasThreadAccess)
            {
                UpdateGraph();
            }
            else
            {
                DispatcherQueue.TryEnqueue(UpdateGraph);
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            ViewModel.UpdateLocalizedTexts();
            Bindings.Update();
            RenderGraphCanvas();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateUI);
        }
    }

    public void OnThemeChanged()
    {
        void UpdateUI()
        {
            Bindings.Update();
            RenderGraphCanvas();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateUI);
        }
    }

    private void GraphCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RenderGraphCanvas();
    }

    private void RenderGraphCanvas()
    {
        if (!ViewModel.IsVisualMapMode || GraphCanvas == null) return;

        GraphCanvas.Children.Clear();

        double width = GraphCanvas.ActualWidth;
        double height = GraphCanvas.ActualHeight;

        if (width <= 0 || height <= 0 || !ViewModel.HasActiveGraph) return;

        double cx = width / 2.0;
        double cy = height / 2.0;

        var nodes = ViewModel.FilteredConnectedNodes.Count > 0
            ? ViewModel.FilteredConnectedNodes
            : ViewModel.ActiveGraph.ConnectedNodes;

        int count = nodes.Count;
        if (count == 0) return;

        // Elliptical radii adapting to widescreen canvas and card dimensions
        double baseRadiusX = Math.Clamp((width / 2.0) - 95.0, 190.0, 520.0);
        double baseRadiusY = Math.Clamp((height / 2.0) - 55.0, 150.0, 240.0);
        double radiusX = baseRadiusX * ViewModel.CanvasScale;
        double radiusY = baseRadiusY * ViewModel.CanvasScale;

        // Step 1: Pre-create and measure all node borders
        var nodeItems = new (Border Border, GraphNodeDto Node, double Width, double Height, double X, double Y)[count];

        for (int i = 0; i < count; i++)
        {
            var node = nodes[i];
            bool isSelected = ViewModel.SelectedNode != null &&
                              (ReferenceEquals(ViewModel.SelectedNode, node) || ViewModel.SelectedNode.Id == node.Id);

            var nodeBorder = new Border
            {
                Background = ThemeResourceHelper.GetThemeBrush(this, "CardBackgroundFillColorDefaultBrush"),
                BorderBrush = isSelected
                    ? ThemeResourceHelper.GetThemeBrush(this, "AccentFillColorDefaultBrush")
                    : ThemeResourceHelper.GetThemeBrush(this, "CardStrokeColorDefaultBrush"),
                BorderThickness = new Thickness(isSelected ? 2.5 : 1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 7, 12, 7),
                Tag = node
            };

            ToolTipService.SetToolTip(nodeBorder, string.IsNullOrWhiteSpace(node.MeaningVi)
                ? node.Term
                : $"{node.Term} ({node.PartOfSpeech}) — {node.MeaningVi}");

            var nodePanel = new StackPanel { Spacing = 3, HorizontalAlignment = HorizontalAlignment.Center };
            var topPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

            var relBadge = new Border
            {
                Background = GetRelationBadgeBackground(node.NodeType),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2)
            };
            var relText = new TextBlock
            {
                Text = GetShortRelLabel(node.NodeType),
                FontSize = 9.5,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = GetRelationTextForeground(node.NodeType)
            };
            relBadge.Child = relText;
            topPanel.Children.Add(relBadge);

            if (node.Level != CefrLevel.None)
            {
                var lvlBadge = new Border
                {
                    Background = ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush"),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 2, 5, 2)
                };
                var lvlText = new TextBlock
                {
                    Text = node.Level.ToString(),
                    FontSize = 9,
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush")
                };
                lvlBadge.Child = lvlText;
                topPanel.Children.Add(lvlBadge);
            }

            var termText = new TextBlock
            {
                Text = node.Term,
                FontSize = 13,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorPrimaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap
            };

            var meaningText = new TextBlock
            {
                Text = !string.IsNullOrWhiteSpace(node.MeaningVi) ? node.MeaningVi : node.MeaningEn,
                FontSize = 10,
                Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
                MaxWidth = 130
            };

            nodePanel.Children.Add(topPanel);
            nodePanel.Children.Add(termText);
            if (!string.IsNullOrWhiteSpace(meaningText.Text))
            {
                nodePanel.Children.Add(meaningText);
            }
            nodeBorder.Child = nodePanel;

            // Interactive handlers
            nodeBorder.Tapped += (s, ev) =>
            {
                if (s is Border b && b.Tag is GraphNodeDto clickedNode)
                {
                    ViewModel.SelectNode(clickedNode);
                    RenderGraphCanvas();
                }
            };

            nodeBorder.DoubleTapped += async (s, ev) =>
            {
                if (s is Border b && b.Tag is GraphNodeDto clickedNode)
                {
                    ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("graphNodeTransition", b);
                    _pendingConnectedAnimationKey = "graphNodeTransition";
                    await ViewModel.PivotToNodeInternalAsync(clickedNode.Id, clickedNode.Term);
                }
            };

            // Measure & arrange
            nodeBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double nw = Math.Max(nodeBorder.DesiredSize.Width + 14, 110);
            double nh = Math.Max(nodeBorder.DesiredSize.Height + 4, 52);
            nodeBorder.Width = nw;
            nodeBorder.Height = nh;

            // Initial position along the ellipse with subtle staggering if count >= 8 to maximize spacing
            double angle = (2.0 * Math.PI * i / count) - (Math.PI / 2.0);
            double stagger = (count >= 8) ? (i % 2 == 0 ? 0.94 : 1.06) : 1.0;
            double nx = cx + (radiusX * Math.Cos(angle) * stagger);
            double ny = cy + (radiusY * Math.Sin(angle) * stagger);

            nodeItems[i] = (nodeBorder, node, nw, nh, nx, ny);
        }

        // Step 2: Collision avoidance relaxation pass (prevents cards from overlapping each other and center card)
        for (int iter = 0; iter < 6; iter++)
        {
            bool anyOverlap = false;

            // Repulsion from center card to prevent orbit nodes from occluding center concept
            double minCenterDistX = 130.0;
            double minCenterDistY = 65.0;

            for (int i = 0; i < count; i++)
            {
                double cdx = nodeItems[i].X - cx;
                double cdy = nodeItems[i].Y - cy;
                double absCdx = Math.Abs(cdx);
                double absCdy = Math.Abs(cdy);

                if (absCdx < minCenterDistX && absCdy < minCenterDistY)
                {
                    anyOverlap = true;
                    double pushX = minCenterDistX - absCdx;
                    double pushY = minCenterDistY - absCdy;
                    if (pushX < pushY)
                    {
                        nodeItems[i].X += (cdx >= 0 ? 1 : -1) * pushX;
                    }
                    else
                    {
                        nodeItems[i].Y += (cdy >= 0 ? 1 : -1) * pushY;
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    double dx = nodeItems[j].X - nodeItems[i].X;
                    double dy = nodeItems[j].Y - nodeItems[i].Y;
                    double minSeparationX = (nodeItems[i].Width + nodeItems[j].Width) / 2.0 + 10.0;
                    double minSeparationY = (nodeItems[i].Height + nodeItems[j].Height) / 2.0 + 8.0;

                    double overlapX = minSeparationX - Math.Abs(dx);
                    double overlapY = minSeparationY - Math.Abs(dy);

                    if (overlapX > 0 && overlapY > 0)
                    {
                        anyOverlap = true;
                        if (overlapX < overlapY)
                        {
                            double push = (overlapX / 2.0) + 2.0;
                            double sign = dx >= 0 ? 1 : -1;
                            nodeItems[j].X += sign * push;
                            nodeItems[i].X -= sign * push;
                        }
                        else
                        {
                            double push = (overlapY / 2.0) + 2.0;
                            double sign = dy >= 0 ? 1 : -1;
                            nodeItems[j].Y += sign * push;
                            nodeItems[i].Y -= sign * push;
                        }
                    }
                }

                // Keep nodes within canvas bounds with margin
                double halfW = nodeItems[i].Width / 2.0;
                double halfH = nodeItems[i].Height / 2.0;
                nodeItems[i].X = Math.Clamp(nodeItems[i].X, halfW + 12.0, width - halfW - 12.0);
                nodeItems[i].Y = Math.Clamp(nodeItems[i].Y, halfH + 12.0, height - halfH - 12.0);
            }

            if (!anyOverlap) break;
        }

        // Clip canvas overflow cleanly during zoom scaling
        GraphCanvas.Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };

        // Step 3: Draw batched cubic Bezier curves grouped by relation type (1 PathGeometry per category)
        var edgeGeometries = new Dictionary<KnowledgeGraphNodeType, PathGeometry>();
        for (int i = 0; i < count; i++)
        {
            double nx = nodeItems[i].X;
            double ny = nodeItems[i].Y;
            double halfW = nodeItems[i].Width / 2.0;
            double halfH = nodeItems[i].Height / 2.0;

            // Viewport bounds culling when zoom extends outside visible area
            if (nx + halfW < -24 || nx - halfW > width + 24 ||
                ny + halfH < -24 || ny - halfH > height + 24)
            {
                continue;
            }

            var nodeType = nodeItems[i].Node.NodeType;
            if (!edgeGeometries.TryGetValue(nodeType, out var geometry))
            {
                geometry = new PathGeometry();
                edgeGeometries[nodeType] = geometry;
            }

            double dx = nx - cx;
            var cp1 = new Point(cx + (dx * 0.38), cy);
            var cp2 = new Point(cx + (dx * 0.62), ny);

            var figure = new PathFigure
            {
                StartPoint = new Point(cx, cy),
                IsClosed = false,
                IsFilled = false
            };
            figure.Segments.Add(new BezierSegment
            {
                Point1 = cp1,
                Point2 = cp2,
                Point3 = new Point(nx, ny)
            });
            geometry.Figures.Add(figure);
        }

        foreach (var kvp in edgeGeometries)
        {
            var path = new Microsoft.UI.Xaml.Shapes.Path
            {
                Data = kvp.Value,
                Stroke = GetRelationLineBrush(kvp.Key),
                StrokeThickness = 2.0,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };

            if (kvp.Key == KnowledgeGraphNodeType.Antonym)
            {
                path.StrokeDashArray = new DoubleCollection { 4, 3 };
                path.StrokeDashCap = PenLineCap.Round;
            }

            GraphCanvas.Children.Add(path);
        }

        // Step 4: Add visible node cards to canvas (viewport culled)
        for (int i = 0; i < count; i++)
        {
            double halfW = nodeItems[i].Width / 2.0;
            double halfH = nodeItems[i].Height / 2.0;
            if (nodeItems[i].X + halfW < -24 || nodeItems[i].X - halfW > width + 24 ||
                nodeItems[i].Y + halfH < -24 || nodeItems[i].Y - halfH > height + 24)
            {
                continue;
            }

            Canvas.SetLeft(nodeItems[i].Border, nodeItems[i].X - halfW);
            Canvas.SetTop(nodeItems[i].Border, nodeItems[i].Y - halfH);
            GraphCanvas.Children.Add(nodeItems[i].Border);
        }

        // Step 5: Draw Central Core Concept Node with Click Selection & Dynamic Auto-Sizing
        bool isCenterSelected = ViewModel.SelectedNode != null &&
                                (ReferenceEquals(ViewModel.SelectedNode, ViewModel.ActiveGraph.CenterNode) ||
                                 ViewModel.SelectedNode.Id == ViewModel.ActiveGraph.CenterNode.Id);

        var centerBorder = new Border
        {
            Background = ThemeResourceHelper.GetThemeBrush(this, "AccentFillColorDefaultBrush"),
            BorderBrush = isCenterSelected
                ? ThemeResourceHelper.GetThemeBrush(this, "TextOnAccentFillColorPrimaryBrush")
                : ThemeResourceHelper.GetThemeBrush(this, "CardStrokeColorDefaultBrush"),
            BorderThickness = new Thickness(isCenterSelected ? 3.0 : 1.5),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(24, 12, 24, 12),
            MinWidth = 150,
            MinHeight = 62,
            Tag = ViewModel.ActiveGraph.CenterNode
        };

        ToolTipService.SetToolTip(centerBorder, string.IsNullOrWhiteSpace(ViewModel.ActiveGraph.CenterNode.MeaningVi)
            ? ViewModel.ActiveGraph.CenterNode.Term
            : $"{ViewModel.ActiveGraph.CenterNode.Term} ({ViewModel.ActiveGraph.CenterNode.PartOfSpeech}) — {ViewModel.ActiveGraph.CenterNode.MeaningVi}");

        var centerPanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2
        };

        var centerLabel = new TextBlock
        {
            Text = Loc.GetString("KnowledgeGraph_CoreConcept"),
            FontSize = 10.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextOnAccentFillColorPrimaryBrush"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap
        };

        var centerTerm = new TextBlock
        {
            Text = ViewModel.ActiveGraph.CenterNode.Term,
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextOnAccentFillColorPrimaryBrush"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap
        };

        var centerMeaning = new TextBlock
        {
            Text = !string.IsNullOrWhiteSpace(ViewModel.ActiveGraph.CenterNode.MeaningVi)
                ? ViewModel.ActiveGraph.CenterNode.MeaningVi
                : ViewModel.ActiveGraph.CenterNode.MeaningEn,
            FontSize = 10.5,
            Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextOnAccentFillColorPrimaryBrush"),
            Opacity = 0.92,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            MaxWidth = 180
        };

        centerPanel.Children.Add(centerLabel);
        centerPanel.Children.Add(centerTerm);
        if (!string.IsNullOrWhiteSpace(centerMeaning.Text))
        {
            centerPanel.Children.Add(centerMeaning);
        }
        centerBorder.Child = centerPanel;

        centerBorder.Tapped += (s, ev) =>
        {
            ViewModel.SelectNode(ViewModel.ActiveGraph.CenterNode);
            RenderGraphCanvas();
        };

        centerBorder.DoubleTapped += (s, ev) =>
        {
            ViewModel.NavigateToVocabulary(ViewModel.ActiveGraph.CenterNode.Id);
        };

        centerBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double cw = Math.Max(centerBorder.DesiredSize.Width + 24, 160);
        double ch = Math.Max(centerBorder.DesiredSize.Height + 6, 68);
        centerBorder.Width = cw;
        centerBorder.Height = ch;

        Canvas.SetLeft(centerBorder, cx - (cw / 2.0));
        Canvas.SetTop(centerBorder, cy - (ch / 2.0));
        GraphCanvas.Children.Add(centerBorder);

        if (!string.IsNullOrEmpty(_pendingConnectedAnimationKey))
        {
            var animKey = _pendingConnectedAnimationKey;
            _pendingConnectedAnimationKey = null;
            var anim = ConnectedAnimationService.GetForCurrentView().GetAnimation(animKey);
            if (anim != null)
            {
                DispatcherQueue.TryEnqueue(() => anim.TryStart(centerBorder));
            }
        }
    }

    private Brush GetRelationLineBrush(KnowledgeGraphNodeType type) => type switch
    {
        KnowledgeGraphNodeType.Synonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush"),
        KnowledgeGraphNodeType.Antonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush"),
        KnowledgeGraphNodeType.WordFamily => ThemeResourceHelper.GetThemeBrush(this, "AccentFillColorDefaultBrush"),
        KnowledgeGraphNodeType.Collocation => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush"),
        KnowledgeGraphNodeType.TopicCluster => ThemeResourceHelper.GetThemeBrush(this, "AccentFillColorDefaultBrush"),
        _ => ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush")
    };

    private Brush GetRelationBadgeBackground(KnowledgeGraphNodeType type) => type switch
    {
        KnowledgeGraphNodeType.Synonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBackgroundBrush"),
        KnowledgeGraphNodeType.Antonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBackgroundBrush"),
        KnowledgeGraphNodeType.Collocation => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBackgroundBrush"),
        KnowledgeGraphNodeType.TopicCluster => ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush"),
        KnowledgeGraphNodeType.WordFamily => ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush"),
        _ => ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush")
    };

    private Brush GetRelationTextForeground(KnowledgeGraphNodeType type) => type switch
    {
        KnowledgeGraphNodeType.Synonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush"),
        KnowledgeGraphNodeType.Antonym => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush"),
        KnowledgeGraphNodeType.WordFamily => ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush"),
        KnowledgeGraphNodeType.Collocation => ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush"),
        KnowledgeGraphNodeType.TopicCluster => ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush"),
        _ => ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush")
    };

    private string GetShortRelLabel(KnowledgeGraphNodeType type) => type switch
    {
        KnowledgeGraphNodeType.Synonym => Loc.GetString("KnowledgeGraph_SynonymsTab"),
        KnowledgeGraphNodeType.Antonym => Loc.GetString("KnowledgeGraph_AntonymsTab"),
        KnowledgeGraphNodeType.WordFamily => Loc.GetString("KnowledgeGraph_FamilyTab"),
        KnowledgeGraphNodeType.Collocation => Loc.GetString("KnowledgeGraph_CollocationsTab"),
        KnowledgeGraphNodeType.TopicCluster => Loc.GetString("KnowledgeGraph_TopicTab"),
        _ => "Rel"
    };

    // Event Handlers
    private async void HeaderSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            _headerSearchCts?.Cancel();
            var cts = new CancellationTokenSource();
            _headerSearchCts = cts;

            try
            {
                await Task.Delay(180, cts.Token);
                if (cts.IsCancellationRequested) return;

                await ViewModel.SearchSuggestionsAsync(sender.Text);
                if (!cts.IsCancellationRequested)
                {
                    sender.ItemsSource = ViewModel.SearchSuggestions;
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
            {
                // Ignore cancelled keystroke debounce
            }
        }
    }

    private async void HeaderSearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is WordDto word)
        {
            sender.Text = word.Term;
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(word.Id), nameof(HeaderSearchBox_SuggestionChosen));
        }
    }

    private async void HeaderSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            if (args.ChosenSuggestion is WordDto word)
            {
                await ViewModel.LoadGraphAsync(word.Id);
            }
            else if (!string.IsNullOrWhiteSpace(args.QueryText))
            {
                await ViewModel.LoadGraphForTermAsync(args.QueryText);
            }
        }, nameof(HeaderSearchBox_QuerySubmitted));
    }

    private async void CatalogSearchTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PerformSearchAsync(CatalogSearchTextBox.Text), nameof(CatalogSearchTextBox_KeyDown));
        }
    }

    private async void LevelFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag) return;

        ResetLevelFilterButtons();
        btn.Style = (Style)App.Current.Resources["AccentButtonStyle"];

        CefrLevel? level = tag switch
        {
            "A1" => CefrLevel.A1,
            "A2" => CefrLevel.A2,
            "B1" => CefrLevel.B1,
            "B2" => CefrLevel.B2,
            "C1" => CefrLevel.C1,
            "C2" => CefrLevel.C2,
            _ => null
        };

        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.FilterByLevelAsync(level), nameof(LevelFilter_Click));
    }

    private void ResetLevelFilterButtons()
    {
        var defaultStyle = (Style)App.Current.Resources["DefaultButtonStyle"];
        LevelFilterAllBtn.Style = defaultStyle;
        LevelFilterA1Btn.Style = defaultStyle;
        LevelFilterA2Btn.Style = defaultStyle;
        LevelFilterB1Btn.Style = defaultStyle;
        LevelFilterB2Btn.Style = defaultStyle;
        LevelFilterC1Btn.Style = defaultStyle;
        LevelFilterC2Btn.Style = defaultStyle;
    }

    private async void FilterTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag) return;

        ResetFilterTabButtons();
        btn.Style = (Style)App.Current.Resources["AccentButtonStyle"];

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.FilterByCategoryAsync(tag);
            RenderGraphCanvas();
        }, nameof(FilterTab_Click));
    }

    private void ResetFilterTabButtons()
    {
        var defaultStyle = (Style)App.Current.Resources["DefaultButtonStyle"];
        TabAllBtn.Style = defaultStyle;
        TabSynBtn.Style = defaultStyle;
        TabAntBtn.Style = defaultStyle;
        TabFamBtn.Style = defaultStyle;
        TabColBtn.Style = defaultStyle;
        TabTopBtn.Style = defaultStyle;
    }

    private async void ConceptsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListView listView &&
            listView.SelectedItem is Lexora.Application.DTOs.KnowledgeGraphConceptSummaryDto concept)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(concept.Id), nameof(ConceptsListView_SelectionChanged));
        }
    }

    private async void ConceptItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid wordId)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(wordId), nameof(ConceptItem_Click));
        }
    }

    private async void RecommendItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid wordId)
        {
            BtnRecommendations.Flyout?.Hide();
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadGraphAsync(wordId), nameof(RecommendItem_Click));
        }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PreviousPageAsync(), nameof(PrevPage_Click));
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.NextPageAsync(), nameof(NextPage_Click));
    }

    private async void BtnHistoryBack_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.NavigateBackAsync(), nameof(BtnHistoryBack_Click));
    }

    private void BtnViewMode_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleViewMode();
        Bindings.Update();
        if (ViewModel.IsVisualMapMode)
        {
            RenderGraphCanvas();
        }
    }

    private async void PlayAudioUs_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayCenterPronunciationAsync("us"), nameof(PlayAudioUs_Click));
    }

    private async void PlayAudioUk_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayCenterPronunciationAsync("uk"), nameof(PlayAudioUk_Click));
    }

    private async void PlaySelectedAudio_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlaySelectedPronunciationAsync("us"), nameof(PlaySelectedAudio_Click));
    }

    private async void PlayNodeItemAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            if (btn.Tag is string term)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayTermPronunciationAsync(term, "us"), nameof(PlayNodeItemAudio_Click));
            }
            else if (btn.Tag is GraphNodeDto node)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PlayTermPronunciationAsync(node.Term, "us"), nameof(PlayNodeItemAudio_Click));
            }
        }
    }

    private void CardItem_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is GraphNodeDto node)
        {
            ViewModel.SelectNode(node);
        }
    }

    private void ViewInVocab_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NavigateToVocabulary();
    }

    private async void PivotToNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            if (btn.Tag is Guid targetId)
            {
                var term = ViewModel.ActiveGraph?.ConnectedNodes?.FirstOrDefault(n => n.Id == targetId)?.Term;
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(targetId, term), nameof(PivotToNode_Click));
            }
            else if (btn.Tag is GraphNodeDto node)
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(node.Id, node.Term), nameof(PivotToNode_Click));
            }
        }
    }

    private async void PivotSelectedNode_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedNode != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PivotToNodeInternalAsync(ViewModel.SelectedNode.Id, ViewModel.SelectedNode.Term), nameof(PivotSelectedNode_Click));
        }
    }

    private void InspectNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is GraphNodeDto node)
        {
            ViewModel.SelectNode(node);
        }
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ZoomIn();
        RenderGraphCanvas();
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ZoomOut();
        RenderGraphCanvas();
    }

    private void ResetZoom_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ResetZoom();
        RenderGraphCanvas();
    }

    private void CopySelectedTerm_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CopySelectedTerm();
    }

    private void CopySelectedMeaning_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CopySelectedMeaning();
    }

    private void ViewSelectedInVocab_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedNode != null)
        {
            ViewModel.NavigateToVocabulary(ViewModel.SelectedNode.Id);
        }
    }

    private async void BtnSmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new KnowledgeGraphImportDialog
            {
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            await dialog.ShowAsyncSafe();
            if (dialog.WasCommitted)
            {
                await ViewModel.LoadCatalogPageAsync(ViewModel.CurrentPage);
                if (ViewModel.CurrentCenterWordId.HasValue)
                {
                    await ViewModel.LoadGraphAsync(ViewModel.CurrentCenterWordId.Value, addToHistory: false);
                }
                RenderGraphCanvas();
            }
        }
        catch (Exception ex)
        {
            App.LogCrash("KnowledgeGraphPage.BtnSmartImport_Click", ex);
        }
    }

    private async void ExportJson_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("json");
    private async void ExportCsv_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("csv");
    private async void ExportMarkdown_Click(object sender, RoutedEventArgs e) => await ExportToFileAsync("md");

    private async Task ExportToFileAsync(string format)
    {
        try
        {
            var content = await ViewModel.ExportAsync(format);
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"Lexora_SemanticGraph_{DateTime.Now:yyyyMMdd}"
            };

            var ext = format switch
            {
                "csv" => ".csv",
                "md" or "markdown" => ".md",
                _ => ".json"
            };
            picker.FileTypeChoices.Add($"Knowledge Graph Export ({ext})", [ext]);

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Current.MainWindow);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            var file = await picker.PickSaveFileAsync();
            if (file != null)
            {
                await Windows.Storage.FileIO.WriteTextAsync(file, content);
                _toastService?.ShowSuccess(string.Format(Loc.GetString("KnowledgeGraph_ExportSuccess"), file.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[KnowledgeGraphPage] ExportToFileAsync error: {ex.Message}");
            _toastService?.ShowError(ex.Message);
        }
    }

    private void OpenHelp_Click(object sender, RoutedEventArgs e)
    {
        App.Current.Services.GetService<INavigationService>()?.Navigate(typeof(Help.HelpPage), "KnowledgeGraph");
    }
}
