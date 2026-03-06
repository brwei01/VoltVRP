using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Routing.Models.Utils;

namespace Routing.Models.Data;

public class WardDataLoader
{
    
    public static List<Ward> LoadFromTopoJson(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var root = JsonSerializer.Deserialize<TopoJsonRoot>(json);

        if (root?.Objects == null || root.Arcs == null || root.Transform == null)
        {
            System.Diagnostics.Debug.WriteLine("WardDataLoader: Failed to parse TopoJSON root");
            return new List<Ward>();
        }
        
        System.Diagnostics.Debug.WriteLine($"WardDataLoader: Loaded {root.Arcs.Count} arcs");
        
        var wards = new List<Ward>();
        var firstObject = root.Objects.Values.First();

        if (firstObject.Geometries == null)
        {
            System.Diagnostics.Debug.WriteLine("WardDataLoader: No geometries found");
            return wards;
        }

        System.Diagnostics.Debug.WriteLine($"WardDataLoader: Found {firstObject.Geometries.Count} geometries");

        foreach (var geometry in firstObject.Geometries)
        {
            if (geometry.Properties == null || !geometry.Properties.ContainsKey("WD13NM"))
                continue;
                
            var ward = new Ward
            {
                Id = geometry.Id ?? "",
                Name = geometry.Properties["WD13NM"].GetString() ?? ""
            };
            
            ward.Boundaries = ParseArcs(geometry, root.Arcs, root.Transform);
            wards.Add(ward);
            
            // 调试信息：显示转换后的坐标范围
            if (ward.Boundaries.Count > 0 && ward.Boundaries[0].Count > 0)
            {
                var firstPoint = ward.Boundaries[0][0];
                System.Diagnostics.Debug.WriteLine($"  Loaded ward: {ward.Name}, Boundaries: {ward.Boundaries.Count}, First point (OSGB36): ({firstPoint.X:F0}, {firstPoint.Y:F0})");
            }
        }
        
        System.Diagnostics.Debug.WriteLine($"WardDataLoader: Successfully loaded {wards.Count} wards (converted to OSGB36)");
        return wards;
    }
    
    // <summary>
    //TopoJSON 的坐标是压缩的，需要通过索引查找 arcs 数组
    // 应用 transform 公式：realValue = (quantizedValue × scale) + translate
    // </summary>
    
    private static List<List<Coordinate>> ParseArcs(
        TopoJsonGeometry geometry,
        List<List<List<double>>> arcs,
        TopoJsonTransform transform)
    {
        var boundaries = new List<List<Coordinate>>();
        
        if (geometry.Arcs == null || transform.Scale == null || transform.Translate == null)
            return boundaries;
        
        // 获取 scale 和 translate 参数
        double scaleX = transform.Scale[0];
        double scaleY = transform.Scale[1];
        double translateX = transform.Translate[0];
        double translateY = transform.Translate[1];
        
        // 根据几何类型处理（Polygon 或 MultiPolygon）
        if (geometry.Type == "Polygon")
        {
            // Polygon: arcs 是 [[0, 1, 2, ...]]  (二层嵌套)
            var ringsList = JsonSerializer.Deserialize<List<List<int>>>(geometry.Arcs.Value.GetRawText());
            
            if (ringsList != null)
            {
                foreach (var ring in ringsList)
                {
                    var coordinates = DecodeRing(ring, arcs, scaleX, scaleY, translateX, translateY);
                    if (coordinates.Count > 0)
                        boundaries.Add(coordinates);
                }
            }
        }
        else if (geometry.Type == "MultiPolygon")
        {
            // MultiPolygon: arcs 是 [[[17]], [[-2, 18, ...]]]  (三层嵌套)
            var polygonsList = JsonSerializer.Deserialize<List<List<List<int>>>>(geometry.Arcs.Value.GetRawText());
            
            if (polygonsList != null)
            {
                foreach (var polygon in polygonsList)
                {
                    foreach (var ring in polygon)
                    {
                        var coordinates = DecodeRing(ring, arcs, scaleX, scaleY, translateX, translateY);
                        if (coordinates.Count > 0)
                            boundaries.Add(coordinates);
                    }
                }
            }
        }
        
        return boundaries;
    }
    
    /// <summary>
    /// 解码单个环（ring）的坐标
    /// </summary>
    private static List<Coordinate> DecodeRing(
        List<int> ring,
        List<List<List<double>>> arcs,
        double scaleX, double scaleY,
        double translateX, double translateY)
    {
        var coordinates = new List<Coordinate>();
        
        foreach (var arcIndex in ring)
        {
            // arcIndex 可能是负数（表示反向）
            bool reverse = arcIndex < 0;
            int index = reverse ? ~arcIndex : arcIndex; // ~arcIndex 是按位取反，等于 -(arcIndex + 1)
            
            if (index >= arcs.Count)
                continue;
            
            var arc = arcs[index];
            var arcCoords = DecodeArc(arc, scaleX, scaleY, translateX, translateY);
            
            if (reverse)
                arcCoords.Reverse();
            
            // 避免重复添加连接点
            if (coordinates.Count > 0 && arcCoords.Count > 0)
                arcCoords.RemoveAt(0);
            
            coordinates.AddRange(arcCoords);
        }
        
        return coordinates;
    }
    
    /// <summary>
    /// 解码单个 arc 的压缩坐标
    /// TopoJSON 使用增量编码（delta encoding）
    /// </summary>
    private static List<Coordinate> DecodeArc(
        List<List<double>> arc,
        double scaleX, double scaleY,
        double translateX, double translateY)
    {
        var coordinates = new List<Coordinate>();
        double x = 0, y = 0; // 累加器
        
        foreach (var point in arc)
        {
            // TopoJSON 使用增量编码
            x += point[0];
            y += point[1];
            
            // 应用 transform 得到 WGS84 经纬度
            double longitude = x * scaleX + translateX;
            double latitude = y * scaleY + translateY;
            
            // 转换为 OSGB36 坐标（使用统一的 GeometryUtils）
            var osgb36Coord = GeometryUtils.Wgs84ToOsgb36(latitude, longitude);
            
            coordinates.Add(osgb36Coord);
        }
        
        return coordinates;
    }
}
