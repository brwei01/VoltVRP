using System;
using System.IO;
using Routing.Models.Data;

namespace Routing;

public static class ItnTest
{
    public static void TestLoad()
    {
        try
        {
            // 从 bin/Debug/net8.0 往上4层到解决方案根目录，然后到 data
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var dataPath = Path.Combine(baseDir, "..", "..", "..", "..", "data", "itn", "solent_itn.json");
            var fullPath = Path.GetFullPath(dataPath);
            
            Console.WriteLine($"Attempting to load: {fullPath}");
            Console.WriteLine($"File exists: {File.Exists(fullPath)}");
            
            if (!File.Exists(fullPath))
            {
                Console.WriteLine("File not found!");
                Console.WriteLine($"Current directory: {Directory.GetCurrentDirectory()}");
                Console.WriteLine($"Base directory: {baseDir}");
                return;
            }
            
            Console.WriteLine("Loading JSON data...");
            var data = RoadNetworkDataLoader.LoadFromJson(fullPath);
            
            if (data.RoadLinks == null)
            {
                Console.WriteLine("!!! No road links found in data");
                return;
            }
            
            Console.WriteLine($"✓ Loaded {data.RoadLinks.Count} road links");
            
            Console.WriteLine("Building road network...");
            var network = new RoadNetwork();
            network.BuildFromRoadNetworkData(data);
            
            Console.WriteLine($"✓ Nodes: {network.Nodes.Count}");
            Console.WriteLine($"✓ Links: {network.Links.Count}");
            
            Console.WriteLine("\nFirst 3 road links:");
            // Print first few links
            int count = 0;
            foreach (var kvp in data.RoadLinks)
            {
                if (count++ >= 3) break;
                Console.WriteLine($"\n  Link ID: {kvp.Key}");
                Console.WriteLine($"    Start: {kvp.Value.Start}");
                Console.WriteLine($"    End: {kvp.Value.End}");
                Console.WriteLine($"    Coords: {kvp.Value.Coords?.Count ?? 0} points");
                Console.WriteLine($"    Nature: {kvp.Value.NatureOfRoad}");
                Console.WriteLine($"    Term: {kvp.Value.DescriptiveTerm}");
            }
            
            Console.WriteLine("\n=== Test Completed Successfully ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n!!! Error: {ex.Message}");
            Console.WriteLine($"Stack: {ex.StackTrace}");
        }
    }
}

