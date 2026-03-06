using System;
using System.Collections.Generic;
using System.Linq;
using Google.OrTools.LinearSolver;
using Routing.Models.Business;
using Routing.Models.Data;

namespace Routing.Models.Optimization;

/// <summary>
/// 使用 MILP + Big-M 方法求解 VRP，支持显式的距离、坡度、电量约束
/// </summary>
public class MilpVrpSolver
{
    private RoadNetwork _roadNetwork;
    private List<Bin> _bins;
    private double[,] _distanceMatrix;
    private double[,]? _elevationGainMatrix;
    private double[,] _energyConsumptionMatrix;
    
    // 参数
    public double InitialBattery { get; set; } = 100.0;
    public double MinBattery { get; set; } = 20.0;
    public double MaxClimb { get; set; } = 500.0;
    public double MaxGradient { get; set; } = 0.12;
    
    // 权重
    public double DistanceWeight { get; set; } = 1.0;
    public double ClimbWeight { get; set; } = 0.5;
    public double ChargeWeight { get; set; } = 100.0;
    
    public MilpVrpSolver(
        RoadNetwork roadNetwork, 
        List<Bin> bins,
        double[,] distanceMatrix,
        double[,]? elevationGainMatrix = null)
    {
        _roadNetwork = roadNetwork;
        _bins = bins;
        _distanceMatrix = distanceMatrix;
        _elevationGainMatrix = elevationGainMatrix;
        _energyConsumptionMatrix = CalculateEnergyConsumption(distanceMatrix);
    }
    
    /// <summary>
    /// 计算能耗矩阵（基于距离和坡度的简单模型）
    /// </summary>
    private double[,] CalculateEnergyConsumption(double[,] distanceMatrix)
    {
        int n = distanceMatrix.GetLength(0);
        var energyMatrix = new double[n, n];
        
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                double distanceKm = distanceMatrix[i, j] / 1000.0;
                double baseEnergy = distanceKm * 1.0;  // 每公里 1% 电量
                
                if (_elevationGainMatrix != null)
                {
                    double climb = Math.Max(0, _elevationGainMatrix[i, j]);
                    double climbEnergy = climb * 0.01;  // 每米爬升 0.01% 电量
                    energyMatrix[i, j] = baseEnergy + climbEnergy;
                }
                else
                {
                    energyMatrix[i, j] = baseEnergy;
                }
            }
        }
        
        return energyMatrix;
    }
    
    /// <summary>
    /// 求解 TSP（使用 MILP 显式建模）
    /// </summary>
    public (List<int> route, Dictionary<string, double> metrics) SolveTspMilp()
    {
        int n = _bins.Count;
        
        // 创建求解器
        Solver solver = Solver.CreateSolver("SCIP");
        if (solver == null)
        {
            System.Diagnostics.Debug.WriteLine("无法创建 MILP 求解器");
            return (new List<int>(), new Dictionary<string, double>());
        }
        
        System.Diagnostics.Debug.WriteLine($"=== MILP TSP 求解开始 ===");
        System.Diagnostics.Debug.WriteLine($"求解器: {solver.SolverVersion()}");
        System.Diagnostics.Debug.WriteLine($"节点数: {n}");
        
        // ==================== 决策变量 ====================
        
        // x[i,j] = 1 表示从 i 到 j
        Variable[,] x = new Variable[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                x[i, j] = solver.MakeBoolVar($"x_{i}_{j}");
            }
        }
        
        // u[i] = 节点访问顺序（MTZ 约束）
        Variable[] u = new Variable[n];
        for (int i = 0; i < n; i++)
        {
            u[i] = solver.MakeIntVar(0, n - 1, $"u_{i}");
        }
        
        // battery[i] = 到达节点 i 时的电量
        Variable[] battery = new Variable[n];
        for (int i = 0; i < n; i++)
        {
            battery[i] = solver.MakeNumVar(MinBattery, 100.0, $"battery_{i}");
        }
        
        System.Diagnostics.Debug.WriteLine($"变量数: {n * n} 个二进制 + {n * 2} 个数值");
        
        // ==================== 约束 ====================
        
        // 1. 每个节点恰好离开一次
        for (int i = 0; i < n; i++)
        {
            Constraint ct = solver.MakeConstraint(1, 1, $"leave_{i}");
            for (int j = 0; j < n; j++)
            {
                if (i != j)
                    ct.SetCoefficient(x[i, j], 1);
            }
        }
        
        // 2. 每个节点恰好进入一次
        for (int j = 0; j < n; j++)
        {
            Constraint ct = solver.MakeConstraint(1, 1, $"enter_{j}");
            for (int i = 0; i < n; i++)
            {
                if (i != j)
                    ct.SetCoefficient(x[i, j], 1);
            }
        }
        
        // 3. 禁止自环
        for (int i = 0; i < n; i++)
        {
            solver.Add(x[i, i] == 0);
        }
        
        // 4. MTZ 约束（防止子环路，使用 Big-M）
        double M = n + 10;
        for (int i = 1; i < n; i++)
        {
            for (int j = 1; j < n; j++)
            {
                if (i != j)
                {
                    Constraint ct = solver.MakeConstraint(
                        double.NegativeInfinity, 
                        n - 1, 
                        $"mtz_{i}_{j}");
                    ct.SetCoefficient(u[i], 1);
                    ct.SetCoefficient(u[j], -1);
                    ct.SetCoefficient(x[i, j], n);
                }
            }
        }
        
        // 5. 起点访问顺序为 0
        solver.Add(u[0] == 0);
        
        // 6. 电量约束（Big-M）
        double batteryM = 200;  // Big-M for battery constraints
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (i != j)
                {
                    double energyCost = _energyConsumptionMatrix[i, j];
                    
                    // battery[j] = battery[i] - energyCost (when x[i,j] = 1)
                    // 使用 Big-M: battery[i] - battery[j] - energyCost <= M * (1 - x[i,j])
                    Constraint ct1 = solver.MakeConstraint(
                        double.NegativeInfinity, 
                        energyCost + batteryM, 
                        $"battery_ub_{i}_{j}");
                    ct1.SetCoefficient(battery[i], 1);
                    ct1.SetCoefficient(battery[j], -1);
                    ct1.SetCoefficient(x[i, j], -batteryM);
                    
                    // battery[i] - battery[j] - energyCost >= -M * (1 - x[i,j])
                    Constraint ct2 = solver.MakeConstraint(
                        energyCost - batteryM, 
                        double.PositiveInfinity, 
                        $"battery_lb_{i}_{j}");
                    ct2.SetCoefficient(battery[i], 1);
                    ct2.SetCoefficient(battery[j], -1);
                    ct2.SetCoefficient(x[i, j], batteryM);
                }
            }
        }
        
        // 7. 起点电量
        solver.Add(battery[0] == InitialBattery);
        
        System.Diagnostics.Debug.WriteLine($"约束数: {solver.NumConstraints()}");
        
        // ==================== 目标函数 ====================
        
        Objective objective = solver.Objective();
        
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (i != j)
                {
                    double cost = _distanceMatrix[i, j] * DistanceWeight;
                    
                    // 添加爬升惩罚
                    if (_elevationGainMatrix != null)
                    {
                        double elevGain = Math.Max(0, _elevationGainMatrix[i, j]);
                        cost += elevGain * ClimbWeight;
                    }
                    
                    objective.SetCoefficient(x[i, j], cost);
                }
            }
        }
        
        objective.SetMinimization();
        
        // ==================== 求解 ====================
        
        System.Diagnostics.Debug.WriteLine("开始求解...");
        solver.SetTimeLimit(60000);  // 60 秒
        
        Solver.ResultStatus resultStatus = solver.Solve();
        
        System.Diagnostics.Debug.WriteLine($"求解状态: {resultStatus}");
        System.Diagnostics.Debug.WriteLine($"求解时间: {solver.WallTime()} ms");
        
        // ==================== 提取解 ====================
        
        List<int> route = new List<int>();
        var metrics = new Dictionary<string, double>();
        
        if (resultStatus == Solver.ResultStatus.OPTIMAL || 
            resultStatus == Solver.ResultStatus.FEASIBLE)
        {
            System.Diagnostics.Debug.WriteLine($"目标值: {solver.Objective().Value():F2}");
            
            // 从 x[i,j] 提取路径
            int current = 0;
            route.Add(current);
            HashSet<int> visited = new HashSet<int> { 0 };
            
            while (visited.Count < n)
            {
                bool found = false;
                for (int j = 0; j < n; j++)
                {
                    if (!visited.Contains(j) && x[current, j].SolutionValue() > 0.5)
                    {
                        route.Add(j);
                        visited.Add(j);
                        current = j;
                        found = true;
                        break;
                    }
                }
                
                if (!found)
                {
                    System.Diagnostics.Debug.WriteLine("警告: 路径提取失败");
                    break;
                }
            }
            
            // 计算指标
            double totalDistance = 0;
            double totalClimb = 0;
            double finalBattery = battery[route[^1]].SolutionValue();
            
            for (int i = 0; i < route.Count - 1; i++)
            {
                int from = route[i];
                int to = route[i + 1];
                totalDistance += _distanceMatrix[from, to];
                
                if (_elevationGainMatrix != null)
                {
                    totalClimb += Math.Max(0, _elevationGainMatrix[from, to]);
                }
            }
            
            metrics["TotalDistance"] = totalDistance;
            metrics["TotalClimb"] = totalClimb;
            metrics["FinalBattery"] = finalBattery;
            metrics["MinBatteryUsed"] = battery.Min(b => b.SolutionValue());
            metrics["SolveTime"] = solver.WallTime();
            metrics["Objective"] = solver.Objective().Value();
            
            System.Diagnostics.Debug.WriteLine($"路径: {string.Join(" -> ", route)}");
            System.Diagnostics.Debug.WriteLine($"总距离: {totalDistance:F2} m");
            System.Diagnostics.Debug.WriteLine($"总爬升: {totalClimb:F2} m");
            System.Diagnostics.Debug.WriteLine($"最终电量: {finalBattery:F2} %");
            System.Diagnostics.Debug.WriteLine($"最低电量: {metrics["MinBatteryUsed"]:F2} %");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("未找到可行解!");
        }
        
        System.Diagnostics.Debug.WriteLine($"=== MILP 求解完成 ===\n");
        
        return (route, metrics);
    }
}

