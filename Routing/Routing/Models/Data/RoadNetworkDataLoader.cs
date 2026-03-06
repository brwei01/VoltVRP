using System;
using System.IO;
using System.Text.Json;

namespace Routing.Models.Data;

public static class RoadNetworkDataLoader
{
    public static RoadNetworkData LoadFromJson(string filePath)
    {
        var jsonString = File.ReadAllText(filePath);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        
        var data = JsonSerializer.Deserialize<RoadNetworkData>(jsonString, options);
        return data ?? new RoadNetworkData();
    }
}

