using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Routing.Models.Data;

public class Ward
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<List<Coordinate>> Boundaries { get; set; } = new List<List<Coordinate>>(); // 支持多边形和多孔洞
}

// <summary>
// topojson parser
//TopoJSON 需要解析 arcs 数组并应用 transform（scale 和 translate）
// 支持 Polygon 和 MultiPolygon 类型
// </summary>
public class TopoJsonRoot
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("objects")]
    public Dictionary<string, TopoJsonObject>? Objects { get; set; }
    
    [JsonPropertyName("arcs")]
    public List<List<List<double>>>? Arcs { get; set; }
    
    [JsonPropertyName("transform")]
    public TopoJsonTransform? Transform { get; set; }
}

public class TopoJsonObject
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("geometries")]
    public List<TopoJsonGeometry>? Geometries { get; set; }
}

public class TopoJsonGeometry
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("id")]
    public string? Id { get; set; }
    
    [JsonPropertyName("properties")]
    public Dictionary<string, JsonElement>? Properties { get; set; }
    
    [JsonPropertyName("arcs")]
    public JsonElement? Arcs { get; set; }  // 使用 JsonElement 支持动态解析
}

public class TopoJsonTransform
{
    [JsonPropertyName("scale")]
    public List<double>? Scale { get; set; }
    
    [JsonPropertyName("translate")]
    public List<double>? Translate { get; set; }
}
    

