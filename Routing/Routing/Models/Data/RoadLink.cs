using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Routing.Models.Data;

public class RoadLink
{
    [JsonPropertyName("coords")]
    public List<List<double>>? Coords { get; set; }
    
    [JsonPropertyName("start")]
    public string Start { get; set; } = string.Empty;
    
    [JsonPropertyName("end")]
    public string End { get; set; } = string.Empty;
    
    [JsonPropertyName("length")]
    public double? Length { get; set; }
    
    [JsonPropertyName("natureOfRoad")]
    public string? NatureOfRoad { get; set; }
    
    [JsonPropertyName("descriptiveTerm")]
    public string? DescriptiveTerm { get; set; }

    // Helper method to get coordinates as Coordinate objects
    public List<Coordinate> GetCoordinates()
    {
        var result = new List<Coordinate>();
        if (Coords != null)
        {
            foreach (var coord in Coords)
            {
                if (coord.Count >= 2)
                {
                    result.Add(new Coordinate(coord[0], coord[1]));
                }
            }
        }
        return result;
    }
}

