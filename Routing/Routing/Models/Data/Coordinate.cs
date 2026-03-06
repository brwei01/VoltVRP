namespace Routing.Models.Data;

using System.Collections.Generic;

public class Coordinate
{
    public string Id { get; set; } = string.Empty;
    // ITN uses OSGB36 coordinate system (Easting, Northing)
    public double X { get; set; }  // Easting
    public double Y { get; set; }  // Northing
    public List<string> AdjacentLinkIds { get; set; } = new();

    public Coordinate(double x, double y)
    {
        X = x;
        Y = y;
    }

    public Coordinate() : this(0, 0)
    {
    }
}

