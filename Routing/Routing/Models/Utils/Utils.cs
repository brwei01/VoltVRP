using Routing.Models.Data;
using System.Collections.Generic;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;

namespace Routing.Models.Utils;

public static class GeometryUtils
{
    // 坐标转换器（静态实例，避免重复创建）
    private static readonly ICoordinateTransformation Wgs84ToOsgb36Transform;
    
    static GeometryUtils()
    {
        // 初始化坐标转换器
        var ctFactory = new CoordinateTransformationFactory();
        var csFactory = new CoordinateSystemFactory();
        
        // WGS84 (EPSG:4326) - 经纬度坐标系统
        var wgs84 = GeographicCoordinateSystem.WGS84;
        
        // OSGB36 / British National Grid (EPSG:27700)
        var osgb36Wkt = @"PROJCS[""OSGB 1936 / British National Grid"",
            GEOGCS[""OSGB 1936"",
                DATUM[""OSGB_1936"",
                    SPHEROID[""Airy 1830"",6377563.396,299.3249646,AUTHORITY[""EPSG"",""7001""]],
                    AUTHORITY[""EPSG"",""6277""]],
                PRIMEM[""Greenwich"",0,AUTHORITY[""EPSG"",""8901""]],
                UNIT[""degree"",0.0174532925199433,AUTHORITY[""EPSG"",""9122""]],
                AUTHORITY[""EPSG"",""4277""]],
            PROJECTION[""Transverse_Mercator""],
            PARAMETER[""latitude_of_origin"",49],
            PARAMETER[""central_meridian"",-2],
            PARAMETER[""scale_factor"",0.9996012717],
            PARAMETER[""false_easting"",400000],
            PARAMETER[""false_northing"",-100000],
            UNIT[""metre"",1,AUTHORITY[""EPSG"",""9001""]],
            AXIS[""Easting"",EAST],
            AXIS[""Northing"",NORTH],
            AUTHORITY[""EPSG"",""27700""]]";
        
        var osgb36 = csFactory.CreateFromWkt(osgb36Wkt);
        
        // 创建转换器：WGS84 → OSGB36
        Wgs84ToOsgb36Transform = ctFactory.CreateFromCoordinateSystems(wgs84, osgb36);
    }
    
    /// <summary>
    /// 将 WGS84 经纬度转换为 OSGB36 英国网格坐标
    /// </summary>
    /// <param name="latitude">纬度 (WGS84)</param>
    /// <param name="longitude">经度 (WGS84)</param>
    /// <returns>OSGB36 坐标 (Easting, Northing)</returns>
    public static Coordinate Wgs84ToOsgb36(double latitude, double longitude)
    {
        // 输入：[经度, 纬度]（注意顺序！）
        double[] fromPoint = { longitude, latitude };
        
        // 转换
        double[] toPoint = Wgs84ToOsgb36Transform.MathTransform.Transform(fromPoint);
        
        // 输出：[Easting, Northing]
        return new Coordinate 
        { 
            X = toPoint[0],  // Easting
            Y = toPoint[1]   // Northing
        };
    }
    
    /// <summary>
    /// 点在多边形内判断（Ray Casting Algorithm / 射线法）
    /// </summary>
    /// <param name="point">待判断的点</param>
    /// <param name="polygon">多边形顶点列表</param>
    /// <returns>点是否在多边形内</returns>
    public static bool IsPointInPolygon(Coordinate point, List<Coordinate> polygon)
    {
        if (polygon.Count < 3)
            return false;
            
        // Ray-casting algorithm
        int crossings = 0;

        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            if (((polygon[i].Y > point.Y) != (polygon[j].Y > point.Y)) &&
                (point.X < (polygon[j].X - polygon[i].X) * (point.Y - polygon[i].Y) /
                    (polygon[j].Y - polygon[i].Y) + polygon[i].X))
            {
                crossings++;
            }
        }
        return crossings % 2 == 1;
    }
}