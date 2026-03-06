namespace Routing.Models.Optimization;

/// <summary>
/// VRP/TSP 求解器配置参数
/// </summary>
public class SolverConfig
{
    #region 电量相关
    
    /// <summary>
    /// 初始电量百分比
    /// </summary>
    public double InitialBattery { get; set; } = 100.0;
    
    /// <summary>
    /// 最低允许电量百分比
    /// </summary>
    public double MinBattery { get; set; } = 20.0;
    
    /// <summary>
    /// 每公里基础能耗（电量百分比）
    /// </summary>
    public double EnergyPerKm { get; set; } = 1.0;
    
    /// <summary>
    /// 每米爬升额外能耗（电量百分比）
    /// </summary>
    public double EnergyPerMeterClimb { get; set; } = 0.01;
    
    #endregion
    
    #region 坡度相关
    
    /// <summary>
    /// 单次最大爬升高度（米）
    /// </summary>
    public double MaxClimb { get; set; } = 500.0;
    
    /// <summary>
    /// 最大允许坡度
    /// </summary>
    public double MaxGradient { get; set; } = 0.12;
    
    #endregion
    
    #region 权重相关
    
    /// <summary>
    /// 距离权重（目标函数中）
    /// </summary>
    public double DistanceWeight { get; set; } = 1.0;
    
    /// <summary>
    /// 爬升权重（目标函数中）
    /// </summary>
    public double ClimbWeight { get; set; } = 0.5;
    
    /// <summary>
    /// 充电惩罚权重
    /// </summary>
    public double ChargeWeight { get; set; } = 100.0;
    
    #endregion
    
    #region 求解器相关
    
    /// <summary>
    /// 求解时间限制（秒）
    /// </summary>
    public int TimeLimitSeconds { get; set; } = 60;
    
    #endregion
    
    /// <summary>
    /// 获取默认配置
    /// </summary>
    public static SolverConfig Default => new SolverConfig();
}

