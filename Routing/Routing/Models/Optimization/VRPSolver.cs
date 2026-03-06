using System;
using System.Collections.Generic;
using System.Linq;
using Google.OrTools.ConstraintSolver;

namespace Routing.Models.Optimization;

public class VRPSolver
{
    private long[,] _distanceMatrix;

    public VRPSolver(double[,] distanceMatrix)
    {
        int n = distanceMatrix.GetLength(0);
        _distanceMatrix = new long[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                _distanceMatrix[i, j] = (long)(distanceMatrix[i, j] * 1000); // Convert to long and scale to avoid precision issues
            }
        }
    }
    
    // <summary>
    // Solves the TSP problem (single vehicle traversing all nodes) using Google OR-Tools.
    // </summary>
    public List<int> SolveTSP()
    {
        // Create Routing Index Manager
        RoutingIndexManager manager = new RoutingIndexManager(
            _distanceMatrix.GetLength(0), // number of nodes
            1, // number of vehicles
            0 // depot node index
        );
        
        // Create Routing Model
        RoutingModel routing = new RoutingModel(manager);
        
        // Define the distance callback
        int transitCallbackIndex = routing.RegisterTransitCallback(
            (long fromIndex, long toIndex) =>
            {
                int fromNode = manager.IndexToNode(fromIndex);
                int toNode = manager.IndexToNode(toIndex);
                return _distanceMatrix[fromNode, toNode];
            });
        
        // Set the cost of travel
        routing.SetArcCostEvaluatorOfAllVehicles(transitCallbackIndex);
        
        // set search parameters
        RoutingSearchParameters searchParameters = operations_research_constraint_solver.DefaultRoutingSearchParameters();
        searchParameters.FirstSolutionStrategy = FirstSolutionStrategy.Types.Value.PathCheapestArc;
        
        // Solve the problem
        Assignment solution = routing.SolveWithParameters(searchParameters);
        
        // Extract the route
        List<int> route = new List<int>();
        if (solution != null)
        {
            long index = routing.Start(0);
            while (!routing.IsEnd(index))
            {
                route.Add(manager.IndexToNode(index));
                index = solution.Value(routing.NextVar(index));
            } 
        }
        return route;
    }

    public List<List<int>> SolveVRP(int numVehicles, long vehicleCapacity, long[] demands)
    {
        int nodeCount = _distanceMatrix.GetLength(0);
        
        // 创建 Routing Index Manager
        RoutingIndexManager manager = new RoutingIndexManager(
            nodeCount,
            numVehicles,
            0  // depot
        );
        
        // 创建 Routing Model
        RoutingModel routing = new RoutingModel(manager);
        
        // 定义距离回调
        int transitCallbackIndex = routing.RegisterTransitCallback(
            (long fromIndex, long toIndex) =>
            {
                int fromNode = manager.IndexToNode(fromIndex);
                int toNode = manager.IndexToNode(toIndex);
                return _distanceMatrix[fromNode, toNode];
            });
        
        // 设置所有车辆的行驶成本
        routing.SetArcCostEvaluatorOfAllVehicles(transitCallbackIndex);
        
        // 添加容量约束
        int demandCallbackIndex = routing.RegisterUnaryTransitCallback(
            (long fromIndex) =>
            {
                int fromNode = manager.IndexToNode(fromIndex);
                return demands[fromNode];
            });
        
        routing.AddDimensionWithVehicleCapacity(
            demandCallbackIndex,
            0,  // 无 slack
            Enumerable.Repeat(vehicleCapacity, numVehicles).ToArray(),  // 每辆车的容量
            true,  // 从 0 开始
            "Capacity");
        
        // 设置搜索参数
        RoutingSearchParameters searchParameters = operations_research_constraint_solver.DefaultRoutingSearchParameters();
        searchParameters.FirstSolutionStrategy = FirstSolutionStrategy.Types.Value.PathCheapestArc;
        searchParameters.LocalSearchMetaheuristic = LocalSearchMetaheuristic.Types.Value.GuidedLocalSearch;
        searchParameters.TimeLimit = new Google.Protobuf.WellKnownTypes.Duration { Seconds = 30 };
        
        // 求解
        Assignment solution = routing.SolveWithParameters(searchParameters);
        
        // 提取所有车辆的路径
        List<List<int>> routes = new List<List<int>>();
        
        if (solution != null)
        {
            for (int vehicle = 0; vehicle < numVehicles; vehicle++)
            {
                List<int> route = new List<int>();
                long index = routing.Start(vehicle);
                
                while (!routing.IsEnd(index))
                {
                    route.Add(manager.IndexToNode(index));
                    index = solution.Value(routing.NextVar(index));
                }
                
                // 只添加非空路径
                if (route.Count > 1 || (route.Count == 1 && route[0] != 0))
                {
                    routes.Add(route);
                }
            }
        }
        
        return routes;
    }
}