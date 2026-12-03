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

public sealed partial class KnowledgeGraphPage
{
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
}
