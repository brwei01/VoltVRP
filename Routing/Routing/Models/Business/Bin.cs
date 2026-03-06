using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Routing.Models.Business;

public class Bin
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? SnappedNodeId { get; set; } // ID of the nearest node in the ITN network
    public double Capacity { get; set; } // in kg or volume
    public double CurrentFillLevel { get; set; } // in kg or volume
    public double BatteryLevel { get; set; }
    
    // ward information for filtering and visualization
    public string? WardId { get; set; }
    public string? WardName { get; set; }
}

// GeoJSON 数据模型
public class GeoJsonRoot
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("features")]
    public List<GeoJsonFeature>? Features { get; set; }
}

public class GeoJsonFeature
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("id")]
    public string? Id { get; set; }
    
    [JsonPropertyName("geometry")]
    public GeoJsonGeometry? Geometry { get; set; }
    
    [JsonPropertyName("properties")]
    public Dictionary<string, object>? Properties { get; set; }
}

public class GeoJsonGeometry
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("coordinates")]
    public List<double>? Coordinates { get; set; }
}
