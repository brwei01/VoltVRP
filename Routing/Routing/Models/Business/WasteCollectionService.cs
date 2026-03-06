using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Routing.Models.Data;
using Routing.Models.Utils;

namespace Routing.Models.Business;


public class WasteCollectionService
{
    private RoadNetwork _roadNetwork;
    public List<Bin> Bins { get; set; } = new List<Bin>();

    public WasteCollectionService(RoadNetwork roadNetwork)
    {
        _roadNetwork = roadNetwork;
    }

    public void LoadBins(string binFilePath)
    {
        // 从 GeoJSON 文件加载 bin 数据
        var jsonString = File.ReadAllText(binFilePath);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        
        var geoJson = JsonSerializer.Deserialize<GeoJsonRoot>(jsonString, options);
        
        if (geoJson?.Features != null)
        {
            Bins.Clear();
            int id = 1;
            
            foreach (var feature in geoJson.Features)
            {
                if (feature.Geometry?.Coordinates != null && feature.Geometry.Coordinates.Count >= 2)
                {
                    var bin = new Bin
                    {
                        Id = id++,
                        Name = feature.Id ?? $"POI_{id}",
                        Longitude = feature.Geometry.Coordinates[0], // GeoJSON 格式：[经度, 纬度]
                        Latitude = feature.Geometry.Coordinates[1],
                        Capacity = 100.0 // 默认容量
                    };
                    
                    Bins.Add(bin);
                }
            }
        }
    }
    
    public void SnapBinsToNetwork()
    {
        foreach (var bin in Bins)
        {
            var nearestNodeId = _roadNetwork.FindNearestNode(bin.Latitude, bin.Longitude);
            bin.SnappedNodeId = nearestNodeId;
        }
    }
    
    /// <summary>
    /// 添加一个 Bin 到服务中
    /// </summary>
    public void AddBin(Bin bin)
    {
        Bins.Add(bin);
    }
    
    /// <summary>
    /// 获取某个 Bin 被捕捉到的节点坐标（OSGB36）
    /// </summary>
    public Coordinate? GetBinSnappedCoordinate(Bin bin)
    {
        if (string.IsNullOrEmpty(bin.SnappedNodeId))
            return null;
        
        return _roadNetwork.Nodes.ContainsKey(bin.SnappedNodeId) 
            ? _roadNetwork.Nodes[bin.SnappedNodeId] 
            : null;
    }

    /// <summary>
    /// assign each bin to its ward
    /// </summary>
    public void AssignBinsToWards(List<Ward> wards)
    {
        System.Diagnostics.Debug.WriteLine($"=== AssignBinsToWards called ===");
        System.Diagnostics.Debug.WriteLine($"Total bins to assign: {Bins.Count}");
        System.Diagnostics.Debug.WriteLine($"Total wards: {wards.Count}");
        
        int assignedCount = 0;
        
        foreach (var bin in Bins)
        {
            // 转换 bin 坐标到 OSGB36
            var binCoord = GeometryUtils.Wgs84ToOsgb36(bin.Latitude, bin.Longitude);
            
            System.Diagnostics.Debug.WriteLine($"Bin {bin.Id} ({bin.Name}): WGS84({bin.Latitude:F6}, {bin.Longitude:F6}) -> OSGB36({binCoord.X:F2}, {binCoord.Y:F2})");

            bool found = false;
            foreach (var ward in wards)
            {
                foreach (var boundary in ward.Boundaries)
                {
                    // 使用 GeometryUtils 中的 IsPointInPolygon 方法
                    if (GeometryUtils.IsPointInPolygon(binCoord, boundary))
                    {
                        bin.WardId = ward.Id;
                        bin.WardName = ward.Name;
                        assignedCount++;
                        System.Diagnostics.Debug.WriteLine($"  -> Assigned to ward: {ward.Name}");
                        found = true;
                        break;
                    }
                }
                if (found) break;
            }
            
            if (!found)
            {
                System.Diagnostics.Debug.WriteLine($"  -> NOT assigned to any ward");
            }
        }
        
        System.Diagnostics.Debug.WriteLine($"=== Assignment complete: {assignedCount}/{Bins.Count} bins assigned ===");
    }

    public List<Bin> GetBinsByWard(Ward ward)
    {
        return Bins.Where(b => b.WardId == ward.Id).ToList();
    }
    
    public List<Bin> GetBinsByWardName(string wardName)
    {
        return Bins.Where(b => b.WardName == wardName).ToList();
    }
    

}