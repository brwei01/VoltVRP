using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Routing.Models.Business;
using Routing.Models.Data;

// 类型别名避免属性名和类型名冲突
using BgMap = Routing.Models.Data.BackgroundMap;

namespace Routing.Views;

public class RoadNetworkCanvas : Control
{
    #region 视觉常量
    
    // 缩放相关
    private const double ZoomFactor = 1.1;
    private const double MinZoom = 0.1;
    private const double MaxZoom = 10.0;
    
    // 线条宽度
    private const double RoadLineWidth = 1.5;
    private const double OneWayRoadLineWidth = 2.0;
    private const double TspPathLineWidth = 3.0;
    private const double VrpPathLineWidth = 4.0;
    private const double WardBorderLineWidth = 1.5;
    private const double SelectedWardBorderLineWidth = 3.0;
    
    // 节点和标记大小
    private const double NodeRadius = 1.5;  // 路网节点（小而透明）
    private const double BinRadius = 8.0;
    private const double StartPointRadius = 12.0;
    private const double ArrowSize = 8.0;
    private const double TspArrowSize = 12.0;
    private const double NodeOpacity = 0.4;  // 节点透明度
    
    // VRP 不同车辆路径的颜色
    private static readonly Color[] VehicleColors = new[]
    {
        Color.Parse("#E91E63"),  // Pink
        Color.Parse("#2196F3"),  // Blue
        Color.Parse("#4CAF50"),  // Green
        Color.Parse("#FF9800"),  // Orange
        Color.Parse("#9C27B0"),  // Purple
        Color.Parse("#00BCD4"),  // Cyan
        Color.Parse("#F44336"),  // Red
        Color.Parse("#FFEB3B"),  // Yellow
        Color.Parse("#795548"),  // Brown
        Color.Parse("#607D8B"),  // Blue Grey
    };
    
    // 序号和标签
    private const double LabelFontSize = 12.0;
    private const double LabelOffsetX = 10.0;
    private const double LabelOffsetY = -10.0;
        
    #endregion
    
    // 用于鼠标拖动的私有字段
    private bool _isDragging = false;
    private Point _lastMousePosition;
    
    // 公开属性（使用 Avalonia 的 StyledProperty 以支持数据绑定和样式）
    public static readonly StyledProperty<RoadNetwork?> RoadNetworkProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, RoadNetwork?>(nameof(RoadNetwork));
        
    public static readonly StyledProperty<WasteCollectionService?> WasteCollectionServiceProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, WasteCollectionService?>(nameof(WasteCollectionService));

    public static readonly StyledProperty<List<int>?> TspRouteProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<int>?>(nameof(TspRoute));

    public static readonly StyledProperty<double> ZoomLevelProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, double>(nameof(ZoomLevel), 1.0);

    public static readonly StyledProperty<double> OffsetXProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, double>(nameof(OffsetX));

    public static readonly StyledProperty<double> OffsetYProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, double>(nameof(OffsetY));
    
    public static readonly StyledProperty<List<Ward>?> WardsProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<Ward>?>(nameof(Wards));
    
    public static readonly StyledProperty<Ward?> SelectedWardProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, Ward?>(nameof(SelectedWard));
    
    public static readonly StyledProperty<List<Bin>?> FilteredBinsProperty = 
        AvaloniaProperty.Register<RoadNetworkCanvas, List<Bin>?>(nameof(FilteredBins));
    
    public static readonly StyledProperty<List<Bin>?> TspBinsProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<Bin>?>(nameof(TspBins));
    
    public static readonly StyledProperty<List<List<Coordinate>>?> TspPathCoordinatesProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<List<Coordinate>>?>(nameof(TspPathCoordinates));
    
    public static readonly StyledProperty<List<List<int>>?> VrpRoutesProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<List<int>>?>(nameof(VrpRoutes));
    
    public static readonly StyledProperty<List<List<List<Coordinate>>>?> VrpPathCoordinatesProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, List<List<List<Coordinate>>>?>(nameof(VrpPathCoordinates));
    
    public static readonly StyledProperty<BgMap?> BackgroundMapDataProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, BgMap?>(nameof(BackgroundMapData));
    
    public static readonly StyledProperty<bool> ShowBackgroundMapProperty =
        AvaloniaProperty.Register<RoadNetworkCanvas, bool>(nameof(ShowBackgroundMap), true);
    
    // 属性访问器
    public BgMap? BackgroundMapData
    {
        get => GetValue(BackgroundMapDataProperty);
        set => SetValue(BackgroundMapDataProperty, value);
    }
    
    public bool ShowBackgroundMap
    {
        get => GetValue(ShowBackgroundMapProperty);
        set => SetValue(ShowBackgroundMapProperty, value);
    }

    public List<List<int>>? VrpRoutes
    {
        get => GetValue(VrpRoutesProperty);
        set => SetValue(VrpRoutesProperty, value);
    }
    
    public List<List<List<Coordinate>>>? VrpPathCoordinates
    {
        get => GetValue(VrpPathCoordinatesProperty);
        set => SetValue(VrpPathCoordinatesProperty, value);
    }

    public List<Ward>? Wards
    {
        get => GetValue(WardsProperty);
        set => SetValue(WardsProperty, value);
    }

    public Ward? SelectedWard
    {
        get => GetValue(SelectedWardProperty);
        set => SetValue(SelectedWardProperty, value);
    }
    
    public List<Bin>? FilteredBins
    {
        get => GetValue(FilteredBinsProperty);
        set => SetValue(FilteredBinsProperty, value);
    }
    
    public List<Bin>? TspBins
    {
        get => GetValue(TspBinsProperty);
        set => SetValue(TspBinsProperty, value);
    }

    public RoadNetwork? RoadNetwork
    {
        get => GetValue(RoadNetworkProperty);
        set => SetValue(RoadNetworkProperty, value);
    }
    
    public WasteCollectionService? WasteCollectionService
    {
        get => GetValue(WasteCollectionServiceProperty);
        set => SetValue(WasteCollectionServiceProperty, value);
    }
    
    public List<int>? TspRoute
    {
        get => GetValue(TspRouteProperty);
        set => SetValue(TspRouteProperty, value);
    }
    
    public List<List<Coordinate>>? TspPathCoordinates
    {
        get => GetValue(TspPathCoordinatesProperty);
        set => SetValue(TspPathCoordinatesProperty, value);
    }

    public double ZoomLevel
    {
        get => GetValue(ZoomLevelProperty);
        set => SetValue(ZoomLevelProperty, value);
    }

    public double OffsetX
    {
        get => GetValue(OffsetXProperty);
        set => SetValue(OffsetXProperty, value);
    }

    public double OffsetY
    {
        get => GetValue(OffsetYProperty);
        set => SetValue(OffsetYProperty, value);
    }

    static RoadNetworkCanvas()
    {
        AffectsRender<RoadNetworkCanvas>(
            RoadNetworkProperty,
            WasteCollectionServiceProperty,
            TspRouteProperty,
            ZoomLevelProperty,
            OffsetXProperty,
            OffsetYProperty,
            WardsProperty,
            SelectedWardProperty,
            FilteredBinsProperty,
            TspBinsProperty,
            TspPathCoordinatesProperty,
            VrpRoutesProperty,
            VrpPathCoordinatesProperty,
            BackgroundMapDataProperty,
            ShowBackgroundMapProperty);
    }
    
    public RoadNetworkCanvas()
    {
        // 启用鼠标事件
        Cursor = new Cursor(StandardCursorType.Hand);
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        
        var point = e.GetPosition(this);
        var properties = e.GetCurrentPoint(this).Properties;
        
        // 左键按下开始拖动
        if (properties.IsLeftButtonPressed)
        {
            _isDragging = true;
            _lastMousePosition = point;
            Cursor = new Cursor(StandardCursorType.Hand);
        }
    }
    
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        
        if (_isDragging)
        {
            var currentPosition = e.GetPosition(this);
            
            // 计算偏移量
            double deltaX = currentPosition.X - _lastMousePosition.X;
            double deltaY = currentPosition.Y - _lastMousePosition.Y;
            
            // 更新偏移量
            OffsetX += deltaX;
            OffsetY += deltaY;
            
            // 更新上次鼠标位置
            _lastMousePosition = currentPosition;
            
            // 强制重绘
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        
        _isDragging = false;
        Cursor = new Cursor(StandardCursorType.Hand);
    }
    
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        
        // 鼠标滚轮缩放
        double zoomMultiplier = e.Delta.Y > 0 ? ZoomFactor : 1.0 / ZoomFactor;
        double newZoom = ZoomLevel * zoomMultiplier;
        
        // 限制缩放范围
        if (newZoom > MinZoom && newZoom < MaxZoom)
        {
            ZoomLevel = newZoom;
            InvalidateVisual();
        }
        
        e.Handled = true;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        
        // 调试信息
        System.Diagnostics.Debug.WriteLine($"=== Render called: Wards={Wards?.Count ?? 0}, RoadNetwork nodes={RoadNetwork?.Nodes.Count ?? 0} ===");
        
        // 计算道路网络的边界（用于坐标转换）
        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;

        if (RoadNetwork != null && RoadNetwork.Nodes.Count > 0)
        {
            foreach (var node in RoadNetwork.Nodes.Values)
            {
                if (node.X < minX) minX = node.X;
                if (node.X > maxX) maxX = node.X;
                if (node.Y < minY) minY = node.Y;
                if (node.Y > maxY) maxY = node.Y;
            }
            
            System.Diagnostics.Debug.WriteLine($"Road network bounds: X={minX:F0}-{maxX:F0}, Y={minY:F0}-{maxY:F0}");
        }

        double centerX = (minX + maxX) / 2;
        double centerY = (minY + maxY) / 2;
        double xRange = maxX - minX;
        double yRange = maxY - minY;

        if (xRange == 0) xRange = 1;
        if (yRange == 0) yRange = 1;
        
        // 0. 绘制底图（最底层）
        if (ShowBackgroundMap && BackgroundMapData != null && BackgroundMapData.IsLoaded)
        {
            DrawBackgroundMap(context, centerX, centerY, xRange, yRange);
        }
        
        // 1. 绘制所有Ward边界
        if (Wards != null && Wards.Count > 0)
        {
            System.Diagnostics.Debug.WriteLine($"Drawing {Wards.Count} wards");
            
            // 显示第一个 Ward 的坐标（验证转换）
            if (Wards[0].Boundaries.Count > 0 && Wards[0].Boundaries[0].Count > 0)
            {
                var firstPoint = Wards[0].Boundaries[0][0];
                System.Diagnostics.Debug.WriteLine($"First ward point (OSGB36): ({firstPoint.X:F0}, {firstPoint.Y:F0})");
            }
            
            var wardPen = new Pen(Brushes.LightGray, 1.5);
            var wardBrush = new SolidColorBrush(Colors.LightBlue, 0.1);

            foreach (var ward in Wards)
            {
                DrawWardBoundary(context, ward, wardPen, wardBrush, 
                    centerX, centerY, xRange, yRange);
            }
        }

        // 2. 高亮显示选中的 Ward
        if (SelectedWard != null)
        {
            var highlightPen = new Pen(Brushes.DarkBlue, SelectedWardBorderLineWidth);
            var highlightBrush = new SolidColorBrush(Colors.Blue, 0.2);
            
            DrawWardBoundary(context, SelectedWard, highlightPen, highlightBrush,
                centerX, centerY, xRange, yRange);
        }
        
        
        // 3. 绘制道路网络
        if (RoadNetwork == null || RoadNetwork.Links.Count == 0)
            return;

        var pen = new Pen(Brushes.Gray, RoadLineWidth);
        var oneWayPen = new Pen(Brushes.DarkBlue, OneWayRoadLineWidth);  // 单向道路用蓝色
        var arrowBrush = Brushes.Red;  // 箭头用红色

        // Draw links (roads)
        foreach (var kvp in RoadNetwork.Links)
        {
            var linkId = kvp.Key;
            var link = kvp.Value;
            var coordinates = link.GetCoordinates();
            if (coordinates.Count < 2)
                continue;

            // 判断是否是单向道路
            string? direction = RoadNetwork.GetLinkDirection(linkId);
            var usePen = direction != null ? oneWayPen : pen;

            // 绘制道路线段
            for (int i = 0; i < coordinates.Count - 1; i++)
            {
                var p1 = TransformCoordinate(coordinates[i], centerX, centerY, xRange, yRange);
                var p2 = TransformCoordinate(coordinates[i + 1], centerX, centerY, xRange, yRange);
                context.DrawLine(usePen, p1, p2);
            }

            // 如果是单向道路，绘制箭头
            if (direction != null)
            {
                DrawArrow(context, coordinates, centerX, centerY, xRange, yRange, 
                    arrowBrush, direction == "+");
            }
        }

        // Draw nodes (小而透明)
        var nodeBrush = new SolidColorBrush(Colors.DarkSlateGray, NodeOpacity);
        foreach (var node in RoadNetwork.Nodes.Values)
        {
            var point = TransformCoordinate(node, centerX, centerY, xRange, yRange);
            context.DrawEllipse(nodeBrush, null, point, NodeRadius, NodeRadius);
        }
        
        // 4. 绘制垃圾桶以及TSP路径
        // Draw bins (if available)
        if (FilteredBins != null && FilteredBins.Count > 0)
        {
            var binBrush = Brushes.Orange;
            var binPen = new Pen(Brushes.DarkOrange, 2);
            
            foreach (var bin in FilteredBins)
            {
                if (!string.IsNullOrEmpty(bin.SnappedNodeId) &&
                    RoadNetwork != null &&
                    RoadNetwork.Nodes.ContainsKey(bin.SnappedNodeId))
                {
                    var nodeCoord = RoadNetwork.Nodes[bin.SnappedNodeId];
                    var point = TransformCoordinate(nodeCoord, centerX, centerY, xRange, yRange);
                    
                    // 绘制 Bin（较大的圆圈，带边框）
                    context.DrawEllipse(binBrush, binPen, point, BinRadius, BinRadius);
                }
            }
            
            // Draw TSP route (if available)
            if (TspRoute != null && TspRoute.Count > 1 && 
                TspBins != null && TspBins.Count > 0 &&
                TspPathCoordinates != null && TspPathCoordinates.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Drawing TSP route with {TspRoute.Count} points using {TspBins.Count} bins");
                
                var tspPen = new Pen(Brushes.Green, TspPathLineWidth);
    
                // 绘制每段路径
                for (int i = 0; i < TspPathCoordinates.Count; i++)
                {
                    var pathCoords = TspPathCoordinates[i];
        
                    if (pathCoords.Count < 2)
                        continue;
                    // 绘制这段路径的多段线
                    for (int j = 0; j < pathCoords.Count - 1; j++)
                    {
                        var p1 = TransformCoordinate(pathCoords[j], centerX, centerY, xRange, yRange);
                        var p2 = TransformCoordinate(pathCoords[j + 1], centerX, centerY, xRange, yRange);
            
                        // 根据是否是回程使用不同的样式
                        if (i == TspPathCoordinates.Count - 1)
                        {
                            // 最后一段（回到起点）用虚线
                            var dashedPen = new Pen(Brushes.Green, TspPathLineWidth, DashStyle.Dash);
                            context.DrawLine(dashedPen, p1, p2);
                        }
                        else
                        {
                            // 正常路径用实线
                            context.DrawLine(tspPen, p1, p2);
                        }
                    }
                    
                    // 在每段路径的终点绘制方向箭头
                    if (pathCoords.Count >= 2)
                    {
                        var arrowStart = TransformCoordinate(pathCoords[^2], centerX, centerY, xRange, yRange);
                        var arrowEnd = TransformCoordinate(pathCoords[^1], centerX, centerY, xRange, yRange);
                        DrawTspArrow(context, arrowStart, arrowEnd, Brushes.Green);
                    }
                }
                  
                // 绘制起点标记（第一个 Bin）
                if (TspBins.Count > 0 && TspRoute.Count > 0)
                {
                    var startBin = TspBins[TspRoute[0]];
                    if (!string.IsNullOrEmpty(startBin.SnappedNodeId) &&
                        RoadNetwork != null &&
                        RoadNetwork.Nodes.ContainsKey(startBin.SnappedNodeId))
                    {
                        var startCoord = RoadNetwork.Nodes[startBin.SnappedNodeId];
                        var startPoint = TransformCoordinate(startCoord, centerX, centerY, xRange, yRange);
            
                        // 绘制一个红色的大圆圈标记起点
                        var startBrush = Brushes.Red;
                        var startPen = new Pen(Brushes.DarkRed, TspPathLineWidth);
                        context.DrawEllipse(startBrush, startPen, startPoint, StartPointRadius, StartPointRadius);
                    }
                }
                
                // 绘制TSP路径上的序号
                for (int i = 0; i < TspRoute.Count; i++)
                {
                    int binIndex = TspRoute[i];
                    if (binIndex < TspBins.Count)
                    {
                        var bin = TspBins[binIndex];
                        if (!string.IsNullOrEmpty(bin.SnappedNodeId)
                            && RoadNetwork != null
                            && RoadNetwork.Nodes.ContainsKey(bin.SnappedNodeId))
                        {
                            var nodeCoord = RoadNetwork.Nodes[bin.SnappedNodeId];
                            var point = TransformCoordinate(nodeCoord, centerX, centerY, xRange, yRange);
                            
                            DrawOrderLabel(context, point, i+1, Brushes.DarkGreen);
                        }
                    }
                }
            }
            
            // 5. 绘制 VRP 多车辆路径（使用不同颜色）
            if (VrpPathCoordinates != null && VrpPathCoordinates.Count > 0 && 
                VrpRoutes != null && VrpRoutes.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Drawing VRP routes: {VrpRoutes.Count} vehicles");
                
                for (int vehicleIdx = 0; vehicleIdx < VrpPathCoordinates.Count; vehicleIdx++)
                {
                    var vehiclePath = VrpPathCoordinates[vehicleIdx];
                    if (vehiclePath.Count == 0) continue;
                    
                    // 获取该车辆的颜色
                    var vehicleColor = VehicleColors[vehicleIdx % VehicleColors.Length];
                    var vehicleBrush = new SolidColorBrush(vehicleColor);
                    var vehiclePen = new Pen(vehicleBrush, VrpPathLineWidth);
                    var dashedPen = new Pen(vehicleBrush, VrpPathLineWidth, DashStyle.Dash);
                    
                    // 绘制该车辆的所有路段
                    for (int segmentIdx = 0; segmentIdx < vehiclePath.Count; segmentIdx++)
                    {
                        var segment = vehiclePath[segmentIdx];
                        if (segment.Count < 2) continue;
                        
                        // 判断是否是最后一段（回到 depot）
                        bool isReturnSegment = (segmentIdx == vehiclePath.Count - 1);
                        var usePen = isReturnSegment ? dashedPen : vehiclePen;
                        
                        // 绘制路段
                        for (int j = 0; j < segment.Count - 1; j++)
                        {
                            var p1 = TransformCoordinate(segment[j], centerX, centerY, xRange, yRange);
                            var p2 = TransformCoordinate(segment[j + 1], centerX, centerY, xRange, yRange);
                            context.DrawLine(usePen, p1, p2);
                        }
                        
                        // 绘制方向箭头
                        if (segment.Count >= 2)
                        {
                            var arrowStart = TransformCoordinate(segment[^2], centerX, centerY, xRange, yRange);
                            var arrowEnd = TransformCoordinate(segment[^1], centerX, centerY, xRange, yRange);
                            DrawTspArrow(context, arrowStart, arrowEnd, vehicleBrush);
                        }
                    }
                }
                
                // 绘制 depot（起点/终点）标记
                if (TspBins != null && TspBins.Count > 0)
                {
                    var depotBin = TspBins[0];
                    if (!string.IsNullOrEmpty(depotBin.SnappedNodeId) &&
                        RoadNetwork != null &&
                        RoadNetwork.Nodes.ContainsKey(depotBin.SnappedNodeId))
                    {
                        var depotCoord = RoadNetwork.Nodes[depotBin.SnappedNodeId];
                        var depotPoint = TransformCoordinate(depotCoord, centerX, centerY, xRange, yRange);
                        
                        // 绘制 depot 标记（黑色大圆圈）
                        var depotBrush = Brushes.Black;
                        var depotPen = new Pen(Brushes.White, 2);
                        context.DrawEllipse(depotBrush, depotPen, depotPoint, StartPointRadius + 2, StartPointRadius + 2);
                        
                        // 绘制 "D" 字母
                        // 由于 Avalonia 绘制文本比较复杂，这里用一个小圆圈代替
                        context.DrawEllipse(Brushes.White, null, depotPoint, 4, 4);
                    }
                }

                for (int vehicleIdx = 0; vehicleIdx < VrpRoutes.Count; vehicleIdx++)
                {
                    var route = VrpRoutes[vehicleIdx];
                    var vehicleColor = VehicleColors[vehicleIdx % VehicleColors.Length];
                    var labelBrush = new SolidColorBrush(vehicleColor);

                    // stopOrder 用于记录该车辆的经停顺序（从1开始，不包括depot）
                    int stopOrder = 0;
                    for (int i = 0; i < route.Count; i++)
                    {
                        int binIndex = route[i];
                        
                        // 跳过 depot（通常是索引0）
                        if (binIndex == 0)
                        {
                            continue;
                        }
                        
                        if (TspBins != null && binIndex < TspBins.Count)
                        {
                            var bin = TspBins[binIndex];
                            if (!string.IsNullOrEmpty(bin.SnappedNodeId)
                                && RoadNetwork != null
                                && RoadNetwork.Nodes.ContainsKey(bin.SnappedNodeId))
                            {
                                stopOrder++;  // 只有在成功绘制时才增加序号
                                
                                var nodeCoord = RoadNetwork.Nodes[bin.SnappedNodeId];
                                var point = TransformCoordinate(nodeCoord, centerX, centerY, xRange, yRange);

                                // 显示格式：V{车辆号}-{该车辆的经停顺序}
                                DrawVrpOrderLabel(context, point, vehicleIdx + 1, stopOrder, labelBrush);
                            }
                        }
                    }
                }
            }
        }
    }

    private Point TransformCoordinate(Coordinate coord, double centerX, double centerY, 
        double xRange, double yRange)
    {
        // Convert OSGB36 coordinates to screen coordinates
        double x = ((coord.X - centerX) / xRange) * Bounds.Width * 0.9 + Bounds.Width / 2;
        double y = ((centerY - coord.Y) / yRange) * Bounds.Height * 0.9 + Bounds.Height / 2;

        // Apply zoom and offset
        x = (x - Bounds.Width / 2) * ZoomLevel + Bounds.Width / 2 + OffsetX;
        y = (y - Bounds.Height / 2) * ZoomLevel + Bounds.Height / 2 + OffsetY;

        return new Point(x, y);
    }
    
    private void DrawArrow(DrawingContext context, List<Coordinate> coordinates, 
        double centerX, double centerY, double xRange, double yRange, 
        IBrush brush, bool forward)
    {
        // 在道路中点绘制箭头
        int midIndex = coordinates.Count / 2;
        
        Point p1, p2;
        if (forward)
        {
            // 正向：从 start -> end
            p1 = TransformCoordinate(coordinates[midIndex - 1], centerX, centerY, xRange, yRange);
            p2 = TransformCoordinate(coordinates[midIndex], centerX, centerY, xRange, yRange);
        }
        else
        {
            // 反向：从 end -> start
            p1 = TransformCoordinate(coordinates[midIndex], centerX, centerY, xRange, yRange);
            p2 = TransformCoordinate(coordinates[midIndex - 1], centerX, centerY, xRange, yRange);
        }
        
        // 计算箭头方向
        double dx = p2.X - p1.X;
        double dy = p2.Y - p1.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        
        if (length < 1) return;  // 避免除以零
        
        // 归一化方向向量
        dx /= length;
        dy /= length;
        
        // 箭头尺寸
        double arrowAngle = Math.PI / 6;  // 30度
        
        // 箭头顶点（在线段中点）
        Point arrowTip = new Point((p1.X + p2.X) / 2, (p1.Y + p2.Y) / 2);
        
        // 箭头两侧的点
        double backX = arrowTip.X - dx * ArrowSize;
        double backY = arrowTip.Y - dy * ArrowSize;
        
        Point arrow1 = new Point(
            backX + dy * ArrowSize * Math.Sin(arrowAngle),
            backY - dx * ArrowSize * Math.Sin(arrowAngle)
        );
        
        Point arrow2 = new Point(
            backX - dy * ArrowSize * Math.Sin(arrowAngle),
            backY + dx * ArrowSize * Math.Sin(arrowAngle)
        );
        
        // 绘制箭头（三角形）
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(arrowTip, true);
            ctx.LineTo(arrow1);
            ctx.LineTo(arrow2);
            ctx.EndFigure(true);
        }
        
        context.DrawGeometry(brush, null, geometry);
    }
    
    /// <summary>
    /// 绘制 TSP 路径上的方向箭头
    /// </summary>
    private void DrawTspArrow(DrawingContext context, Point p1, Point p2, IBrush brush)
    {
        // 计算箭头方向
        double dx = p2.X - p1.X;
        double dy = p2.Y - p1.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        
        if (length < 1) return;  // 避免除以零
        
        // 归一化方向向量
        dx /= length;
        dy /= length;
        
        // 箭头尺寸
        double arrowAngle = Math.PI / 6;  // 30度
        
        // 箭头顶点（在线段中点偏后一点）
        Point arrowTip = new Point(
            p1.X + dx * length * 0.6,
            p1.Y + dy * length * 0.6
        );
        
        // 箭头两侧的点
        double backX = arrowTip.X - dx * TspArrowSize;
        double backY = arrowTip.Y - dy * TspArrowSize;
        
        Point arrow1 = new Point(
            backX + dy * TspArrowSize * Math.Sin(arrowAngle),
            backY - dx * TspArrowSize * Math.Sin(arrowAngle)
        );
        
        Point arrow2 = new Point(
            backX - dy * TspArrowSize * Math.Sin(arrowAngle),
            backY + dx * TspArrowSize * Math.Sin(arrowAngle)
        );
        
        // 绘制箭头（三角形）
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(arrowTip, true);
            ctx.LineTo(arrow1);
            ctx.LineTo(arrow2);
            ctx.EndFigure(true);
        }
        
        context.DrawGeometry(brush, null, geometry);
    }

    private void DrawWardBoundary(DrawingContext context, Ward ward, IPen pen, IBrush brush,
        double centerX, double centerY, double xRange, double yRange)
    {
        foreach (var boundary in ward.Boundaries)
        {
            if (boundary.Count < 3) continue;
            
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                var firstPoint = TransformCoordinate(boundary[0], centerX, centerY, xRange, yRange);
                ctx.BeginFigure(firstPoint, true);

                for (int i = 1; i < boundary.Count; i++)
                {
                    var point = TransformCoordinate(boundary[i], centerX, centerY, xRange, yRange);
                    ctx.LineTo(point);
                }
                
                ctx.EndFigure(true); // true = close
            }
            
            context.DrawGeometry(brush, pen, geometry);
        }
    }
    
    /// <summary>
    /// 绘制底图
    /// </summary>
    private void DrawBackgroundMap(DrawingContext context, 
        double centerX, double centerY, double xRange, double yRange)
    {
        var map = BackgroundMapData;
        if (map?.Image == null) return;
        
        // 计算底图四个角在屏幕上的位置
        var topLeft = TransformCoordinate(
            new Coordinate(map.MinX, map.MaxY), 
            centerX, centerY, xRange, yRange);
        var bottomRight = TransformCoordinate(
            new Coordinate(map.MaxX, map.MinY), 
            centerX, centerY, xRange, yRange);
        
        // 创建目标矩形
        var destRect = new Rect(
            topLeft.X,
            topLeft.Y,
            bottomRight.X - topLeft.X,
            bottomRight.Y - topLeft.Y);
        
        // 源矩形（整个图像）
        var srcRect = new Rect(0, 0, map.Width, map.Height);
        
        // 绘制图像（带透明度）
        using (context.PushOpacity(0.7))
        {
            context.DrawImage(map.Image, srcRect, destRect);
        }
    }

    /// <summary>
    /// 在指定位置绘制序号标签
    /// </summary>
    private void DrawOrderLabel(DrawingContext context, Point position, int order, IBrush brush)
    {
        var formattedText = new FormattedText(
            order.ToString(),
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, FontWeight.Bold),
            LabelFontSize,
            brush);
        
        // white background
        var bgRect = new Rect(
            position.X + LabelOffsetX - 2, 
            position.Y + LabelOffsetY - 2, 
            formattedText.Width + 4, 
            formattedText.Height + 4);
        context.DrawRectangle(new SolidColorBrush(Colors.White, 0.8), null, bgRect, 3, 3);
        context.DrawText(formattedText, new Point(position.X + LabelOffsetX, position.Y + LabelOffsetY));
    }
    
    /// <summary>
    /// 在指定位置绘制 VRP 序号标签（带车辆编号）
    /// 格式：V{vehicleNumber}-{stopOrder}
    /// </summary>
    private void DrawVrpOrderLabel(DrawingContext context, Point position, int vehicleNumber, int stopOrder, IBrush brush)
    {
        string labelText = $"V{vehicleNumber}-{stopOrder}";
        
        var formattedText = new FormattedText(
            labelText,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, FontWeight.Bold),
            LabelFontSize,
            brush);
        
        // white background
        var bgRect = new Rect(
            position.X + LabelOffsetX - 2, 
            position.Y + LabelOffsetY - 2, 
            formattedText.Width + 4, 
            formattedText.Height + 4);
        context.DrawRectangle(new SolidColorBrush(Colors.White, 0.8), null, bgRect, 3, 3);
        context.DrawText(formattedText, new Point(position.X + LabelOffsetX, position.Y + LabelOffsetY));
    }
}
