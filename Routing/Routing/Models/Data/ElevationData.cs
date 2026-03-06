using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

namespace Routing.Models.Data;

/// <summary>
/// 高程数据模型（支持 ESRI ASCII Grid 格式 .asc）
/// </summary>
public class ElevationData
{
    /// <summary>
    /// 列数
    /// </summary>
    public int NCols { get; private set; }
    
    /// <summary>
    /// 行数
    /// </summary>
    public int NRows { get; private set; }
    
    /// <summary>
    /// 左下角 X 坐标 (OSGB36 Easting)
    /// </summary>
    public double XllCorner { get; private set; }
    
    /// <summary>
    /// 左下角 Y 坐标 (OSGB36 Northing)
    /// </summary>
    public double YllCorner { get; private set; }
    
    /// <summary>
    /// 单元格大小（米）
    /// </summary>
    public double CellSize { get; private set; }
    
    /// <summary>
    /// 无数据值
    /// </summary>
    public double NoDataValue { get; private set; } = -9999;
    
    /// <summary>
    /// 高程数据数组 [row, col]，row 0 是北边（顶部）
    /// </summary>
    public float[,]? Data { get; private set; }
    
    /// <summary>
    /// 是否已加载数据
    /// </summary>
    public bool IsLoaded => Data != null;
    
    /// <summary>
    /// 从 ESRI ASCII Grid 文件加载高程数据
    /// </summary>
    public void LoadFromAscFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"高程文件不存在: {filePath}");
        }
        
        using var reader = new StreamReader(filePath);
        
        // 读取头部信息
        NCols = ReadHeaderInt(reader, "ncols");
        NRows = ReadHeaderInt(reader, "nrows");
        XllCorner = ReadHeaderDouble(reader, "xllcorner");
        YllCorner = ReadHeaderDouble(reader, "yllcorner");
        CellSize = ReadHeaderDouble(reader, "cellsize");
        
        // 读取可选的 nodata_value
        var line = reader.ReadLine();
        if (line != null && line.ToLower().StartsWith("nodata_value"))
        {
            NoDataValue = double.Parse(line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture);
        }
        
        // 读取高程数据
        Data = new float[NRows, NCols];
        
        for (int row = 0; row < NRows; row++)
        {
            line = reader.ReadLine();
            if (line == null) break;
            
            var values = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int col = 0; col < Math.Min(values.Length, NCols); col++)
            {
                if (float.TryParse(values[col], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                {
                    Data[row, col] = value;
                }
                else
                {
                    Data[row, col] = (float)NoDataValue;
                }
            }
        }
        
        System.Diagnostics.Debug.WriteLine($"高程数据加载完成: {NCols}x{NRows}, 范围: ({XllCorner}, {YllCorner}) - ({XllCorner + NCols * CellSize}, {YllCorner + NRows * CellSize})");
    }
    
    /// <summary>
    /// 获取指定坐标的高程值
    /// </summary>
    /// <param name="easting">OSGB36 东向坐标</param>
    /// <param name="northing">OSGB36 北向坐标</param>
    /// <returns>高程值（米），如果坐标超出范围或无数据则返回 null</returns>
    public double? GetElevation(double easting, double northing)
    {
        if (Data == null) return null;
        
        // 计算列和行索引
        int col = (int)((easting - XllCorner) / CellSize);
        int row = NRows - 1 - (int)((northing - YllCorner) / CellSize);
        
        // 边界检查
        if (col < 0 || col >= NCols || row < 0 || row >= NRows)
        {
            return null;
        }
        
        float value = Data[row, col];
        
        // 检查是否为无数据值
        if (Math.Abs(value - NoDataValue) < 0.001)
        {
            return null;
        }
        
        return value;
    }
    
    /// <summary>
    /// 使用双线性插值获取更精确的高程值
    /// </summary>
    public double? GetElevationInterpolated(double easting, double northing)
    {
        if (Data == null) return null;
        
        // 计算精确的列和行位置
        double colExact = (easting - XllCorner) / CellSize;
        double rowExact = NRows - 1 - (northing - YllCorner) / CellSize;
        
        int col0 = (int)Math.Floor(colExact);
        int row0 = (int)Math.Floor(rowExact);
        int col1 = col0 + 1;
        int row1 = row0 + 1;
        
        // 边界检查
        if (col0 < 0 || col1 >= NCols || row0 < 0 || row1 >= NRows)
        {
            return GetElevation(easting, northing);
        }
        
        // 获取四个角的高程
        float z00 = Data[row0, col0];
        float z01 = Data[row0, col1];
        float z10 = Data[row1, col0];
        float z11 = Data[row1, col1];
        
        // 检查无数据值
        if (Math.Abs(z00 - NoDataValue) < 0.001 || 
            Math.Abs(z01 - NoDataValue) < 0.001 ||
            Math.Abs(z10 - NoDataValue) < 0.001 || 
            Math.Abs(z11 - NoDataValue) < 0.001)
        {
            return GetElevation(easting, northing);
        }
        
        // 双线性插值
        double dx = colExact - col0;
        double dy = rowExact - row0;
        
        double z0 = z00 * (1 - dx) + z01 * dx;
        double z1 = z10 * (1 - dx) + z11 * dx;
        double z = z0 * (1 - dy) + z1 * dy;
        
        return z;
    }
    
    /// <summary>
    /// 计算路径的累计爬升
    /// </summary>
    public double CalculateClimb(List<Coordinate> path)
    {
        if (Data == null || path.Count < 2) return 0;
        
        double totalClimb = 0;
        double? prevElevation = GetElevationInterpolated(path[0].X, path[0].Y);
        
        for (int i = 1; i < path.Count; i++)
        {
            double? currentElevation = GetElevationInterpolated(path[i].X, path[i].Y);
            
            if (prevElevation.HasValue && currentElevation.HasValue)
            {
                double diff = currentElevation.Value - prevElevation.Value;
                if (diff > 0)
                {
                    totalClimb += diff;
                }
            }
            
            prevElevation = currentElevation;
        }
        
        return totalClimb;
    }
    
    /// <summary>
    /// 计算路径的累计下降
    /// </summary>
    public double CalculateDescent(List<Coordinate> path)
    {
        if (Data == null || path.Count < 2) return 0;
        
        double totalDescent = 0;
        double? prevElevation = GetElevationInterpolated(path[0].X, path[0].Y);
        
        for (int i = 1; i < path.Count; i++)
        {
            double? currentElevation = GetElevationInterpolated(path[i].X, path[i].Y);
            
            if (prevElevation.HasValue && currentElevation.HasValue)
            {
                double diff = prevElevation.Value - currentElevation.Value;
                if (diff > 0)
                {
                    totalDescent += diff;
                }
            }
            
            prevElevation = currentElevation;
        }
        
        return totalDescent;
    }
    
    #region Helper Methods
    
    private static int ReadHeaderInt(StreamReader reader, string expectedKey)
    {
        var line = reader.ReadLine();
        if (line == null) throw new FormatException($"Expected {expectedKey} but got end of file");
        
        var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !parts[0].Equals(expectedKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"Expected {expectedKey} but got: {line}");
        }
        
        return int.Parse(parts[1]);
    }
    
    private static double ReadHeaderDouble(StreamReader reader, string expectedKey)
    {
        var line = reader.ReadLine();
        if (line == null) throw new FormatException($"Expected {expectedKey} but got end of file");
        
        var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !parts[0].Equals(expectedKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"Expected {expectedKey} but got: {line}");
        }
        
        return double.Parse(parts[1], CultureInfo.InvariantCulture);
    }
    
    #endregion
}
