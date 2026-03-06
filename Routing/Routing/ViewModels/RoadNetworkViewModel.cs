using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Routing.Models.Business;
using Routing.Models.Data;
using Routing.Models.Optimization;
using System.Linq;

namespace Routing.ViewModels;

public partial class RoadNetworkViewModel : ViewModelBase
{
    // 数据文件基础路径（相对于可执行文件）
    private static readonly string DataBasePath = Path.GetFullPath(
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "data"));
    
    [ObservableProperty] private RoadNetwork _roadNetwork = new();
    
    [ObservableProperty] private WasteCollectionService? _wasteCollectionService;

    [ObservableProperty] private int _nodeCount;

    [ObservableProperty] private int _edgeCount;
    
    [ObservableProperty] private int _binCount;

    [ObservableProperty] private double _zoomLevel = 1.0;

    [ObservableProperty] private double _offsetX;

    [ObservableProperty] private double _offsetY;

    [ObservableProperty] private List<Ward> _wards = new();

    [ObservableProperty] private Ward? _selectedWard;
    
    [ObservableProperty] private string? _selectedWardName;
    
    [ObservableProperty] private List<Bin> _filteredBins = new(); // 根据选中 ward 筛选后的 bins 列表

    [ObservableProperty] private List<string> _wardNames = new(); // for combobox binding
    
    [ObservableProperty] private List<Bin> _tspBins = new(); // TSP 求解时使用的 Bins 列表（用于绘制）
    
    [ObservableProperty] private List<int>? _tspRoute;  // TSP 求解结果：Bin 的访问顺序（索引列表）
    
    [ObservableProperty] private List<List<Coordinate>> _tspPathCoordinates = new(); // TSP 路径的坐标列表（每条边对应一段坐标序列）结构： List<边>，每条边是 List<Coordinate>
    
    /// <summary>
    /// TSP 路径的总距离
    /// </summary>
    [ObservableProperty] private double _tspTotalDistance;
    
    /// <summary>
    /// 是否正在求解 TSP
    /// </summary>
    [ObservableProperty] private bool _isSolvingTsp;
    
    /// <summary>
    /// VRP 求解结果：多条路径，每条路径是 Bin 索引列表
    /// </summary>
    [ObservableProperty] private List<List<int>>? _vrpRoutes;
    
    /// <summary>
    /// VRP 路径数量
    /// </summary>
    [ObservableProperty] private int _vrpRouteCount;
    
    /// <summary>
    /// VRP 车辆数量配置
    /// </summary>
    [ObservableProperty] private int _numVehicles = 3;
    
    /// <summary>
    /// 每辆车的容量
    /// </summary>
    [ObservableProperty] private long _vehicleCapacity = 100;
    
    /// <summary>
    /// VRP 每辆车的路径坐标（用于绘制）
    /// </summary>
    [ObservableProperty] private List<List<List<Coordinate>>>? _vrpPathCoordinates;
    
    /// <summary>
    /// 底图
    /// </summary>
    [ObservableProperty] private BackgroundMap? _backgroundMap;
    
    /// <summary>
    /// 高程数据
    /// </summary>
    [ObservableProperty] private ElevationData? _elevationData;
    
    /// <summary>
    /// 是否显示底图
    /// </summary>
    [ObservableProperty] private bool _showBackgroundMap = true;

    public void LoadRoadNetwork(RoadNetworkData data)
    {
        var newNetwork = new RoadNetwork(); 
        newNetwork.BuildFromRoadNetworkData(data); //创建新对象为了触发对象引用变化

        RoadNetwork = newNetwork;
        NodeCount = RoadNetwork.Nodes.Count;
        EdgeCount = RoadNetwork.Links.Count;
        
        // 初始化 WasteCollectionService
        WasteCollectionService = new WasteCollectionService(RoadNetwork);
    }

    /// <summary>
    /// 从 GeoJSON 文件加载 POI 数据作为 Bins
    /// </summary>
    [RelayCommand]
    private void LoadBins()
    {
        if (WasteCollectionService == null || RoadNetwork.Nodes.Count == 0)
            return;
        
        try
        {
            string poiFilePath = Path.Combine(DataBasePath, "poi", "poi.geojson");
            
            System.Diagnostics.Debug.WriteLine($"=== Loading Bins from {poiFilePath} ===");
            
            // 加载 POI 数据
            WasteCollectionService.LoadBins(poiFilePath);
            System.Diagnostics.Debug.WriteLine($"Loaded {WasteCollectionService.Bins.Count} bins from file");
            
            // 将 Bins 捕捉到路网节点
            WasteCollectionService.SnapBinsToNetwork();
            System.Diagnostics.Debug.WriteLine($"Snapped bins to network");
            
            // 如果已经加载了 ward 数据，分配 bins 到 wards
            if (Wards.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Assigning bins to {Wards.Count} wards...");
                WasteCollectionService.AssignBinsToWards(Wards);
                
                // 统计每个 ward 的 bin 数量
                var wardBinCounts = WasteCollectionService.Bins
                    .GroupBy(b => b.WardName ?? "Unassigned")
                    .Select(g => $"{g.Key}: {g.Count()}")
                    .ToList();
                System.Diagnostics.Debug.WriteLine($"Bins per ward: {string.Join(", ", wardBinCounts)}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("No wards loaded yet, bins not assigned to wards");
            }
            
            // 初始化 FilteredBins（显示所有或根据当前选中的 Ward）
            if (SelectedWard != null)
            {
                FilteredBins = WasteCollectionService.GetBinsByWard(SelectedWard);
                System.Diagnostics.Debug.WriteLine($"FilteredBins initialized with {FilteredBins.Count} bins for ward '{SelectedWard.Name}'");
            }
            else
            {
                FilteredBins = WasteCollectionService.Bins.ToList();
                System.Diagnostics.Debug.WriteLine($"FilteredBins initialized with all {FilteredBins.Count} bins");
            }
            
            BinCount = FilteredBins.Count;
        }
        catch (System.Exception ex)
        {
            // 如果加载失败，显示错误信息
            System.Diagnostics.Debug.WriteLine($"Failed to load bins: {ex.Message}");
            BinCount = 0;
        }
    }
    
    /// <summary>
    /// 加载底图
    /// </summary>
    [RelayCommand]
    private void LoadBackgroundMap()
    {
        try
        {
            string mapPath = Path.Combine(DataBasePath, "background", "raster-50k_2724246.tif");
            System.Diagnostics.Debug.WriteLine($"Loading background map from: {mapPath}");
            
            var map = new Routing.Models.Data.BackgroundMap();
            map.LoadFromTiffWithTfw(mapPath);
            
            BackgroundMap = map;
            ShowBackgroundMap = true;
            
            System.Diagnostics.Debug.WriteLine("Background map loaded successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load background map: {ex.Message}");
            BackgroundMap = null;
        }
    }
    
    /// <summary>
    /// 加载高程数据
    /// </summary>
    [RelayCommand]
    private void LoadElevation()
    {
        try
        {
            // 查找高程文件（.asc 格式）
            string elevationDir = Path.Combine(DataBasePath, "elevation");
            var ascFiles = Directory.GetFiles(elevationDir, "*.asc");
            
            if (ascFiles.Length == 0)
            {
                System.Diagnostics.Debug.WriteLine("未找到高程数据文件 (.asc)");
                System.Diagnostics.Debug.WriteLine($"请将 ESRI ASCII Grid 格式的高程文件放置在: {elevationDir}");
                return;
            }
            
            var elevation = new Routing.Models.Data.ElevationData();
            elevation.LoadFromAscFile(ascFiles[0]);
            
            ElevationData = elevation;
            
            System.Diagnostics.Debug.WriteLine($"Elevation data loaded: {elevation.NCols.ToString()}x{elevation.NRows.ToString()}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load elevation data: {ex.Message}");
            ElevationData = null;
        }
    }
    
    /// <summary>
    /// 切换底图显示
    /// </summary>
    [RelayCommand]
    private void ToggleBackgroundMap()
    {
        ShowBackgroundMap = !ShowBackgroundMap;
    }

    [RelayCommand]
    private void ZoomIn()
    {
        ZoomLevel *= 1.2;
    }

    [RelayCommand]
    private void ZoomOut()
    {
        ZoomLevel /= 1.2;
    }

    [RelayCommand]
    private void ResetView()
    {
        ZoomLevel = 1.0;
        OffsetX = 0;
        OffsetY = 0;
    }
    
    /// <summary>
    /// 求解 TSP 问题（异步执行，避免阻塞 UI）
    /// </summary>
    [RelayCommand]
    private async Task SolveTsp()
    {
        if (WasteCollectionService == null || FilteredBins.Count < 2)
        {
            System.Diagnostics.Debug.WriteLine("需要至少 2 个 Bin 才能求解 TSP");
            return;
        }
        
        try
        {
            IsSolvingTsp = true;
            
            System.Diagnostics.Debug.WriteLine($"开始求解 TSP，共 {FilteredBins.Count} 个 Bins");
            
            // 0. 保存 TSP 使用的 Bins 列表（用于后续绘制）
            var binsToSolve = FilteredBins.ToList();
            TspBins = binsToSolve;
            
            // 在后台线程执行计算密集型操作
            var (route, pathCoordinates, totalDistance) = await Task.Run(() =>
            {
                // 1. 计算距离矩阵
                var distanceMatrix = new DistanceMatrix(RoadNetwork, binsToSolve);
                distanceMatrix.Compute();
                
                // 2. 使用 OR-Tools 求解 TSP
                var solver = new VRPSolver(distanceMatrix.Matrix);
                var solvedRoute = solver.SolveTSP();
                
                // 3. 计算 TSP 路径的详细坐标列表
                var pathCoords = new List<List<Coordinate>>();
                for (int i = 0; i < solvedRoute.Count; i++)
                {
                    int fromIndex = solvedRoute[i];
                    int toIndex = solvedRoute[(i + 1) % solvedRoute.Count];

                    var fromBin = binsToSolve[fromIndex];
                    var toBin = binsToSolve[toIndex];

                    if (!string.IsNullOrEmpty(fromBin.SnappedNodeId) &&
                        !string.IsNullOrEmpty(toBin.SnappedNodeId))
                    {
                        var nodePath = RoadNetwork.GetShortestPath(fromBin.SnappedNodeId, toBin.SnappedNodeId);
                        var coords = RoadNetwork.GetPathCoordinates(nodePath);
                        pathCoords.Add(coords);
                    }
                    else
                    {
                        pathCoords.Add(new List<Coordinate>());
                    }
                }
                
                // 4. 计算总距离
                double distance = 0;
                if (solvedRoute.Count > 1)
                {
                    for (int i = 0; i < solvedRoute.Count - 1; i++)
                    {
                        distance += distanceMatrix.Matrix[solvedRoute[i], solvedRoute[i + 1]];
                    }
                    distance += distanceMatrix.Matrix[solvedRoute[^1], solvedRoute[0]];
                }
                
                return (solvedRoute, pathCoords, distance);
            });
            
            // 回到 UI 线程更新属性
            TspRoute = route;
            TspPathCoordinates = pathCoordinates;
            TspTotalDistance = totalDistance;
            
            System.Diagnostics.Debug.WriteLine($"TSP 求解完成！访问顺序: {string.Join(" -> ", route)}, 总距离: {TspTotalDistance:F2}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"TSP 求解失败: {ex.Message}");
            TspRoute = null;
            TspTotalDistance = 0;
        }
        finally
        {
            IsSolvingTsp = false;
        }
    }

    /// <summary>
    /// 使用 MILP 求解 TSP（显式建模，支持电量/坡度约束）- 异步执行
    /// </summary>
    [RelayCommand]
    private async Task SolveTspMilp()
    {
        if (WasteCollectionService == null || FilteredBins.Count < 2)
        {
            System.Diagnostics.Debug.WriteLine("需要至少 2 个 Bin 才能求解 TSP");
            return;
        }
        
        try
        {
            IsSolvingTsp = true;
            
            System.Diagnostics.Debug.WriteLine($"\n=== 开始 MILP TSP 求解 ===");
            System.Diagnostics.Debug.WriteLine($"节点数: {FilteredBins.Count}");
            
            // 0. 保存 TSP 使用的 Bins 列表
            var binsToSolve = FilteredBins.ToList();
            TspBins = binsToSolve;
            
            // 在后台线程执行计算密集型操作
            var result = await Task.Run(() =>
            {
                // 1. 计算距离矩阵
                var distanceMatrix = new DistanceMatrix(RoadNetwork, binsToSolve);
                distanceMatrix.Compute();
                
                // 2. 计算高程增益矩阵（如果有高程数据）
                double[,]? elevationGainMatrix = null;
                // TODO: 当实现高程数据后，取消注释
                
                // 3. 创建 MILP 求解器
                var milpSolver = new MilpVrpSolver(
                    RoadNetwork,
                    binsToSolve,
                    distanceMatrix.Matrix,
                    elevationGainMatrix);
                
                // 4. 设置参数
                milpSolver.InitialBattery = 100.0;
                milpSolver.MinBattery = 20.0;
                milpSolver.DistanceWeight = 1.0;
                milpSolver.ClimbWeight = 0.5;
                
                // 5. 求解
                var (route, metrics) = milpSolver.SolveTspMilp();
                
                // 6. 计算路径坐标
                var pathCoords = new List<List<Coordinate>>();
                if (route.Count > 0)
                {
                    for (int i = 0; i < route.Count; i++)
                    {
                        int fromIndex = route[i];
                        int toIndex = route[(i + 1) % route.Count];
                        
                        var fromBin = binsToSolve[fromIndex];
                        var toBin = binsToSolve[toIndex];
                        
                        if (!string.IsNullOrEmpty(fromBin.SnappedNodeId) &&
                            !string.IsNullOrEmpty(toBin.SnappedNodeId))
                        {
                            var nodePath = RoadNetwork.GetShortestPath(
                                fromBin.SnappedNodeId, 
                                toBin.SnappedNodeId);
                            var coords = RoadNetwork.GetPathCoordinates(nodePath);
                            pathCoords.Add(coords);
                        }
                        else
                        {
                            pathCoords.Add(new List<Coordinate>());
                        }
                    }
                }
                
                return (route, metrics, pathCoords);
            });
            
            // 回到 UI 线程更新属性
            if (result.route.Count > 0)
            {
                TspRoute = result.route;
                TspPathCoordinates = result.pathCoords;
                
                if (result.metrics.ContainsKey("TotalDistance"))
                {
                    TspTotalDistance = result.metrics["TotalDistance"];
                    System.Diagnostics.Debug.WriteLine($"总距离: {TspTotalDistance:F2} m");
                }
                
                if (result.metrics.ContainsKey("TotalClimb"))
                {
                    System.Diagnostics.Debug.WriteLine($"累计爬升: {result.metrics["TotalClimb"]:F2} m");
                }
                
                System.Diagnostics.Debug.WriteLine($"=== MILP TSP 求解完成 ===\n");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("MILP 求解失败：未找到可行解");
                TspRoute = null;
                TspTotalDistance = 0;
                TspPathCoordinates.Clear();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"MILP TSP 求解失败: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"堆栈: {ex.StackTrace}");
            TspRoute = null;
            TspTotalDistance = 0;
        }
        finally
        {
            IsSolvingTsp = false;
        }
    }
    
    /// <summary>
    /// 求解多车辆 VRP 问题
    /// </summary>
    [RelayCommand]
    private async Task SolveVrp()
    {
        if (WasteCollectionService == null || FilteredBins.Count < 2)
        {
            System.Diagnostics.Debug.WriteLine("需要至少 2 个 Bin 才能求解 VRP");
            return;
        }
        
        try
        {
            IsSolvingTsp = true;
            
            // 清空之前的 TSP 结果
            TspRoute = null;
            TspPathCoordinates = new List<List<Coordinate>>();
            
            System.Diagnostics.Debug.WriteLine($"\n=== 开始 VRP 求解 ===");
            System.Diagnostics.Debug.WriteLine($"节点数: {FilteredBins.Count}, 车辆数: {NumVehicles}, 容量: {VehicleCapacity}");
            
            // 保存求解使用的 Bins
            var binsToSolve = FilteredBins.ToList();
            TspBins = binsToSolve;
            
            // 在后台线程执行计算
            var result = await Task.Run(() =>
            {
                // 1. 计算距离矩阵
                var distanceMatrix = new DistanceMatrix(RoadNetwork, binsToSolve);
                distanceMatrix.Compute();
                
                // 2. 创建需求数组（简化：每个 bin 需求为 1）
                long[] demands = new long[binsToSolve.Count];
                demands[0] = 0; // depot 无需求
                for (int i = 1; i < binsToSolve.Count; i++)
                {
                    demands[i] = 1; // 每个 bin 需求为 1
                }
                
                // 3. 求解 VRP
                var solver = new VRPSolver(distanceMatrix.Matrix);
                var routes = solver.SolveVRP(NumVehicles, VehicleCapacity, demands);
                
                // 4. 为每辆车计算路径坐标（按车辆分组）
                var vrpPaths = new List<List<List<Coordinate>>>();
                double totalDistance = 0;
                
                foreach (var route in routes)
                {
                    if (route.Count < 1) continue;
                    
                    var vehiclePath = new List<List<Coordinate>>();
                    
                    // 计算该车辆的每段路径
                    for (int i = 0; i < route.Count - 1; i++)
                    {
                        var fromBin = binsToSolve[route[i]];
                        var toBin = binsToSolve[route[i + 1]];
                        
                        if (!string.IsNullOrEmpty(fromBin.SnappedNodeId) &&
                            !string.IsNullOrEmpty(toBin.SnappedNodeId))
                        {
                            var nodePath = RoadNetwork.GetShortestPath(
                                fromBin.SnappedNodeId, toBin.SnappedNodeId);
                            var coords = RoadNetwork.GetPathCoordinates(nodePath);
                            vehiclePath.Add(coords);
                            
                            totalDistance += distanceMatrix.Matrix[route[i], route[i + 1]];
                        }
                    }
                    
                    // 回到 depot
                    if (route.Count > 0)
                    {
                        var lastBin = binsToSolve[route[^1]];
                        var depotBin = binsToSolve[0];
                        
                        if (!string.IsNullOrEmpty(lastBin.SnappedNodeId) &&
                            !string.IsNullOrEmpty(depotBin.SnappedNodeId))
                        {
                            var nodePath = RoadNetwork.GetShortestPath(
                                lastBin.SnappedNodeId, depotBin.SnappedNodeId);
                            var coords = RoadNetwork.GetPathCoordinates(nodePath);
                            vehiclePath.Add(coords);
                            
                            totalDistance += distanceMatrix.Matrix[route[^1], 0];
                        }
                    }
                    
                    vrpPaths.Add(vehiclePath);
                }
                
                return (routes, vrpPaths, totalDistance);
            });
            
            // 更新 UI
            VrpRoutes = result.routes;
            VrpRouteCount = result.routes.Count;
            VrpPathCoordinates = result.vrpPaths;
            TspTotalDistance = result.totalDistance;
            
            System.Diagnostics.Debug.WriteLine($"VRP 求解完成！共 {result.routes.Count} 条路径，总距离: {result.totalDistance:F2} m");
            foreach (var (route, idx) in result.routes.Select((r, i) => (r, i)))
            {
                System.Diagnostics.Debug.WriteLine($"  车辆 {idx + 1}: {string.Join(" -> ", route)} ({route.Count} 个点)");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"VRP 求解失败: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"堆栈: {ex.StackTrace}");
            VrpRoutes = null;
            VrpRouteCount = 0;
            VrpPathCoordinates = null;
        }
        finally
        {
            IsSolvingTsp = false;
        }
    }
    
    // TODO: 当实现高程数据后实现此方法
    // private double[,] CalculateElevationGainMatrix(List<Bin> bins)
    // {
    //     int n = bins.Count;
    //     var matrix = new double[n, n];
    //     
    //     for (int i = 0; i < n; i++)
    //     {
    //         for (int j = 0; j < n; j++)
    //         {
    //             if (i != j &&
    //                 !string.IsNullOrEmpty(bins[i].SnappedNodeId) &&
    //                 !string.IsNullOrEmpty(bins[j].SnappedNodeId))
    //             {
    //                 var fromElevation = RoadNetwork.GetNodeElevation(bins[i].SnappedNodeId);
    //                 var toElevation = RoadNetwork.GetNodeElevation(bins[j].SnappedNodeId);
    //                 
    //                 if (fromElevation.HasValue && toElevation.HasValue)
    //                 {
    //                     matrix[i, j] = toElevation.Value - fromElevation.Value;
    //                 }
    //             }
    //         }
    //     }
    //     
    //     return matrix;
    // }

    [RelayCommand]
    private void LoadWards()
    {
        try
        {
            string wardFilePath = Path.Combine(DataBasePath, "background", "IoW_wards.json");
            System.Diagnostics.Debug.WriteLine($"Loading wards from: {wardFilePath}");
            
            Wards = WardDataLoader.LoadFromTopoJson(wardFilePath);
            WardNames = Wards.Select(w => w.Name).ToList();
            
            System.Diagnostics.Debug.WriteLine($"Successfully loaded {Wards.Count} wards");
            System.Diagnostics.Debug.WriteLine($"Ward names: {string.Join(", ", WardNames.Take(5))}...");
            
            // 显示坐标范围（验证转换是否成功）DELETE
            if (Wards.Count > 0 && Wards[0].Boundaries.Count > 0 && Wards[0].Boundaries[0].Count > 0)
            {
                var allPoints = Wards.SelectMany(w => w.Boundaries.SelectMany(b => b)).ToList();
                double minX = allPoints.Min(p => p.X);
                double maxX = allPoints.Max(p => p.X);
                double minY = allPoints.Min(p => p.Y);
                double maxY = allPoints.Max(p => p.Y);
                
                System.Diagnostics.Debug.WriteLine($"Ward coordinate range (OSGB36):");
                System.Diagnostics.Debug.WriteLine($"  X (Easting): {minX:F0} ~ {maxX:F0}");
                System.Diagnostics.Debug.WriteLine($"  Y (Northing): {minY:F0} ~ {maxY:F0}");
            }

            if (WasteCollectionService != null && WasteCollectionService.Bins.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Assigning {WasteCollectionService.Bins.Count} bins to {Wards.Count} wards...");
                WasteCollectionService.AssignBinsToWards(Wards);
                
                // 统计每个 ward 的 bin 数量
                var wardBinCounts = WasteCollectionService.Bins
                    .GroupBy(b => b.WardName ?? "Unassigned")
                    .Select(g => $"{g.Key}: {g.Count()}")
                    .ToList();
                System.Diagnostics.Debug.WriteLine($"Bins per ward: {string.Join(", ", wardBinCounts)}");
                
                // 初始化 FilteredBins
                if (SelectedWard != null)
                {
                    FilteredBins = WasteCollectionService.GetBinsByWard(SelectedWard);
                }
                else
                {
                    FilteredBins = WasteCollectionService.Bins.ToList();
                }
                System.Diagnostics.Debug.WriteLine($"FilteredBins initialized with {FilteredBins.Count} bins");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"failed loading wards: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }
    
    // re-filter bins when selected ward changes
    // OnSelectedWardChanged 是 CommunityToolkit.Mvvm 自动生成的钩子函数
    partial void OnSelectedWardChanged(Ward? value)
    {
        System.Diagnostics.Debug.WriteLine($"=== OnSelectedWardChanged called ===");
        System.Diagnostics.Debug.WriteLine($"Selected Ward: {value?.Name ?? "null"}");
        System.Diagnostics.Debug.WriteLine($"WasteCollectionService is null: {WasteCollectionService == null}");
        System.Diagnostics.Debug.WriteLine($"Total Bins: {WasteCollectionService?.Bins.Count ?? 0}");
        
        if (value == null || WasteCollectionService == null)
        {
            FilteredBins = WasteCollectionService?.Bins.ToList() ?? new List<Bin>(); // 显示所有 bins
            System.Diagnostics.Debug.WriteLine($"Showing all bins: {FilteredBins.Count}");
        }
        else
        {
            FilteredBins = WasteCollectionService.GetBinsByWard(value);
            System.Diagnostics.Debug.WriteLine($"Filtered bins for ward '{value.Name}': {FilteredBins.Count}");
            
            // 调试：显示前几个 bin 的 ward 信息
            foreach (var bin in FilteredBins.Take(5))
            {
                System.Diagnostics.Debug.WriteLine($"  - Bin {bin.Id}: WardId={bin.WardId}, WardName={bin.WardName}");
            }
        }
        
        BinCount = FilteredBins.Count;
        
        // 清空之前的 TSP 结果（因为 Bins 已经改变）
        TspRoute = null;
        TspBins.Clear();
        TspTotalDistance = 0;
        TspPathCoordinates.Clear();
        System.Diagnostics.Debug.WriteLine("TSP 结果已清空（Ward 已改变）");
    }
    
    // 当选择 ward 名称时，查找对应的 ward 对象
    partial void OnSelectedWardNameChanged(string? value)
    {
        if (string.IsNullOrEmpty(value) || Wards.Count == 0)
        {
            SelectedWard = null;
            return;
        }
        
        SelectedWard = Wards.FirstOrDefault(w => w.Name == value);
        System.Diagnostics.Debug.WriteLine($"Selected ward: {SelectedWard?.Name ?? "null"}");
    }
}

