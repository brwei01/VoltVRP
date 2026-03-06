using System;
using System.IO;
using Avalonia.Media.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Routing.Models.Data;

/// <summary>
/// 底图数据模型（支持 GeoTIFF 和带 TFW 世界文件的 TIFF）
/// </summary>
public class BackgroundMap
{
    /// <summary>
    /// 底图图像（Avalonia Bitmap）
    /// </summary>
    public Bitmap? Image { get; private set; }
    
    /// <summary>
    /// 图像宽度（像素）
    /// </summary>
    public int Width { get; private set; }
    
    /// <summary>
    /// 图像高度（像素）
    /// </summary>
    public int Height { get; private set; }
    
    /// <summary>
    /// 像素大小 X（米/像素）
    /// </summary>
    public double PixelSizeX { get; private set; }
    
    /// <summary>
    /// 像素大小 Y（米/像素，通常为负数）
    /// </summary>
    public double PixelSizeY { get; private set; }
    
    /// <summary>
    /// 左上角 X 坐标 (OSGB36 Easting)
    /// </summary>
    public double OriginX { get; private set; }
    
    /// <summary>
    /// 左上角 Y 坐标 (OSGB36 Northing)
    /// </summary>
    public double OriginY { get; private set; }
    
    /// <summary>
    /// 是否已加载
    /// </summary>
    public bool IsLoaded => Image != null;
    
    /// <summary>
    /// 地图边界（左下角 X）
    /// </summary>
    public double MinX => OriginX;
    
    /// <summary>
    /// 地图边界（右上角 X）
    /// </summary>
    public double MaxX => OriginX + Width * PixelSizeX;
    
    /// <summary>
    /// 地图边界（左下角 Y）
    /// </summary>
    public double MinY => OriginY + Height * PixelSizeY; // PixelSizeY 通常为负
    
    /// <summary>
    /// 地图边界（右上角 Y）
    /// </summary>
    public double MaxY => OriginY;
    
    /// <summary>
    /// 加载 TIFF 图像和对应的 TFW 世界文件
    /// </summary>
    /// <param name="tifPath">TIFF 文件路径</param>
    public void LoadFromTiffWithTfw(string tifPath)
    {
        if (!File.Exists(tifPath))
        {
            throw new FileNotFoundException($"底图文件不存在: {tifPath}");
        }
        
        // 查找对应的 TFW 文件
        string tfwPath = Path.ChangeExtension(tifPath, ".tfw");
        if (!File.Exists(tfwPath))
        {
            // 尝试其他扩展名
            tfwPath = Path.ChangeExtension(tifPath, ".tifw");
            if (!File.Exists(tfwPath))
            {
                tfwPath = tifPath + "w"; // .tifw
                if (!File.Exists(tfwPath))
                {
                    throw new FileNotFoundException($"找不到世界文件: {tfwPath}");
                }
            }
        }
        
        // 读取 TFW 世界文件
        LoadTfwFile(tfwPath);
        
        // 加载 TIFF 图像
        LoadTiffImage(tifPath);
        
        System.Diagnostics.Debug.WriteLine($"底图加载完成: {Width}x{Height}");
        System.Diagnostics.Debug.WriteLine($"  范围: ({MinX:F0}, {MinY:F0}) - ({MaxX:F0}, {MaxY:F0})");
        System.Diagnostics.Debug.WriteLine($"  像素大小: {PixelSizeX} x {Math.Abs(PixelSizeY)} 米");
    }
    
    /// <summary>
    /// 读取 TFW 世界文件
    /// 格式：
    /// Line 1: 像素 X 方向大小
    /// Line 2: 旋转（通常为 0）
    /// Line 3: 旋转（通常为 0）
    /// Line 4: 像素 Y 方向大小（负数）
    /// Line 5: 左上角 X 坐标
    /// Line 6: 左上角 Y 坐标
    /// </summary>
    private void LoadTfwFile(string tfwPath)
    {
        var lines = File.ReadAllLines(tfwPath);
        
        if (lines.Length < 6)
        {
            throw new FormatException($"TFW 文件格式错误，需要至少 6 行: {tfwPath}");
        }
        
        PixelSizeX = double.Parse(lines[0].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        // lines[1] 和 lines[2] 是旋转参数，这里忽略
        PixelSizeY = double.Parse(lines[3].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        OriginX = double.Parse(lines[4].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        OriginY = double.Parse(lines[5].Trim(), System.Globalization.CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// 加载 TIFF 图像
    /// </summary>
    private void LoadTiffImage(string tifPath)
    {
        try
        {
            // 使用 ImageSharp 读取 TIFF
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(tifPath);
            
            Width = image.Width;
            Height = image.Height;
            
            // 转换为 Avalonia Bitmap
            using var memoryStream = new MemoryStream();
            image.SaveAsPng(memoryStream);
            memoryStream.Position = 0;
            
            Image = new Bitmap(memoryStream);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"加载 TIFF 失败: {ex.Message}");
            throw;
        }
    }
    
    /// <summary>
    /// 将地理坐标转换为图像像素坐标
    /// </summary>
    /// <param name="easting">OSGB36 东向坐标</param>
    /// <param name="northing">OSGB36 北向坐标</param>
    /// <returns>像素坐标 (x, y)，如果超出范围返回 null</returns>
    public (int x, int y)? GeoToPixel(double easting, double northing)
    {
        if (!IsLoaded) return null;
        
        int x = (int)((easting - OriginX) / PixelSizeX);
        int y = (int)((northing - OriginY) / PixelSizeY);
        
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return null;
        }
        
        return (x, y);
    }
    
    /// <summary>
    /// 检查坐标是否在底图范围内
    /// </summary>
    public bool ContainsPoint(double easting, double northing)
    {
        return easting >= MinX && easting <= MaxX &&
               northing >= MinY && northing <= MaxY;
    }
    
    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        Image?.Dispose();
        Image = null;
    }
}

