using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Routing.Models.Data;
using Routing.Models.Utils;

namespace Routing.Models.Data;

public class RouteInfoData
{
    [JsonPropertyName("oneway")] 
    public List<List<string>>? Oneway { get; set; }
}
public class RoadData
{
    [JsonPropertyName("primary")]
    public bool Primary { get; set; }
    
    [JsonPropertyName("roadName")]
    public string? RoadName { get; set; }
    
    [JsonPropertyName("links")]
    public List<string>? Links { get; set; }
}
public class RoadNetworkData
{
    [JsonPropertyName("roadlinks")]
    public Dictionary<string, RoadLink>? RoadLinks { get; set; }
    
    [JsonPropertyName("roadnodes")]
    public Dictionary<string, object>? RoadNodes { get; set; }
    
    [JsonPropertyName("routeinfo")]
    public Dictionary<string, RouteInfoData>? RouteInfo { get; set; }

    [JsonPropertyName("roads")] 
    public Dictionary<string, RoadData>? Roads { get; set; }
}
public class RoadNetwork
{
    // <summary>
    // Represents the road network as a graph structure.
    // Nodes are identified by their IDs and have coordinates.
    // Links represent the collection of road segments connecting nodes, with attributes like length and nature of road.
    // This class provides methods to build the graph from raw data and to perform operations like distance calculations.
    // </summary>
    
    // nodes and links
    public Dictionary<string, Coordinate> Nodes { get; set; } = new();
    
    public Dictionary<string, RoadLink> Links { get; set; } = new();
    
    // indexing: accelerate lookups of links connected to a node
    private Dictionary<string, List<string>> _nodeToLinks = new();
    
    // for handling one-way roads: link ID -> direction ("forward" or "reverse")
    private Dictionary<string, string?> LinkDirections { get; set; } = new();
    
    public void Clear()
    {
        Nodes.Clear();
        Links.Clear();
        _nodeToLinks.Clear();
        LinkDirections.Clear();
    }
    
    /// <summary>
    /// 获取从某个节点出发的所有可通行的边（考虑方向限制）
    /// </summary>
    public List<string> GetOutgoingLinks(string nodeId)
    {
        return _nodeToLinks.ContainsKey(nodeId) ? _nodeToLinks[nodeId] : new List<string>();
    }
    
    /// <summary>
    /// 获取道路的方向信息：null=双向, "+"=正向(start->end), "-"=反向(end->start)
    /// </summary>
    public string? GetLinkDirection(string linkId)
    {
        return LinkDirections.ContainsKey(linkId) ? LinkDirections[linkId] : null;
    }
    
    /// <summary>
    /// 获取通过某条 link 从 fromNode 可以到达的目标节点
    /// </summary>
    public string? GetTargetNode(string fromNodeId, string linkId)
    {
        if (!Links.ContainsKey(linkId)) return null;
        var link = Links[linkId];
        
        string? direction = LinkDirections.ContainsKey(linkId) ? LinkDirections[linkId] : null;
        
        // 如果从 start 出发
        if (link.Start == fromNodeId)
        {
            // "+" 或 null（双向）可以到达 end
            if (direction == "+" || direction == null)
                return link.End;
        }
        // 如果从 end 出发
        else if (link.End == fromNodeId)
        {
            // "-" 或 null（双向）可以到达 start
            if (direction == "-" || direction == null)
                return link.Start;
        }
        
        return null;
    }
    public void BuildFromRoadNetworkData(RoadNetworkData data)
    {
        if (data.RoadLinks == null) return;
        
        // Step 1: 先处理单向道路信息，建立方向字典
        LinkDirections.Clear();
        if (data.RouteInfo != null)
        {
            foreach (var kvp in data.RouteInfo)
            {
                var routeInfo = kvp.Value;
                if (routeInfo.Oneway != null)
                {
                    foreach (var directionPair in routeInfo.Oneway)
                    {
                        if (directionPair.Count >= 2)
                        {
                            string linkId = directionPair[0];
                            string direction = directionPair[1];
                            LinkDirections[linkId] = direction;
                        }
                    }
                }
            }
        }
        
        // Step 2: 添加所有 roadlink 连接
        Links = new Dictionary<string, RoadLink>(data.RoadLinks);

        // Step 3: 提取节点并建立有向图的邻接表
        Nodes.Clear();
        _nodeToLinks.Clear();
        
        foreach (var kvp in data.RoadLinks)
        {
            var linkId = kvp.Key;
            var link = kvp.Value;
            
            if (link.Coords != null && link.Coords.Count > 0)
            {
                // Add start node
                if (!string.IsNullOrEmpty(link.Start) && link.Coords.Count > 0)
                {
                    var firstCoord = link.Coords[0];
                    if (firstCoord.Count >= 2)
                    {
                        Nodes[link.Start] = new Coordinate(firstCoord[0], firstCoord[1]);
                    }
                }
                
                // Add end node
                if (!string.IsNullOrEmpty(link.End) && link.Coords.Count > 0)
                {
                    var lastCoord = link.Coords[link.Coords.Count - 1];
                    if (lastCoord.Count >= 2)
                    {
                        Nodes[link.End] = new Coordinate(lastCoord[0], lastCoord[1]);
                    }
                }
                
                // Step 4: 根据方向信息建立有向边
                // 获取这条 link 的方向限制
                string? direction = LinkDirections.ContainsKey(linkId) ? LinkDirections[linkId] : null;
                
                // "+" 表示 start -> end (正向)
                // "-" 表示 end -> start (反向)
                // null 表示双向通行
                
                if (direction == "+" || direction == null)
                {
                    // 可以从 start 出发，通过这条 link 到达 end
                    if (!_nodeToLinks.ContainsKey(link.Start))
                    {
                        _nodeToLinks[link.Start] = new List<string>();
                    }
                    _nodeToLinks[link.Start].Add(linkId);
                }
                
                if (direction == "-" || direction == null)
                {
                    // 可以从 end 出发，通过这条 link 到达 start（反向）
                    if (!_nodeToLinks.ContainsKey(link.End))
                    {
                        _nodeToLinks[link.End] = new List<string>();
                    }
                    _nodeToLinks[link.End].Add(linkId);
                }
            }
        }
    }
    
    public double GetDistance(string fromNodeId, string toNodeId)
    {
        // This is a placeholder implementation. In a real application, you would compute the distance
        // based on the road network topology and the coordinates of the nodes.
        if (Nodes.ContainsKey(fromNodeId) && Nodes.ContainsKey(toNodeId))
        {
            var fromCoord = Nodes[fromNodeId];
            var toCoord = Nodes[toNodeId];
            return EuclideanDistance(fromCoord, toCoord);
        }
        return double.MaxValue; // Return a large value if nodes are not found
    }
    
    /// <summary>
    /// 计算两个坐标之间的欧几里得距离（适用于 OSGB36 投影坐标）
    /// </summary>
    private double EuclideanDistance(Coordinate fromCoord, Coordinate toCoord)
    {
        double dx = toCoord.X - fromCoord.X;
        double dy = toCoord.Y - fromCoord.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>
    /// 找到离给定经纬度最近的路网节点
    /// </summary>
    /// <param name="latitude">纬度（WGS84）</param>
    /// <param name="longitude">经度（WGS84）</param>
    /// <returns>最近节点的 ID</returns>
    public string FindNearestNode(double latitude, double longitude)
    {
        // 将 WGS84 经纬度转换为 OSGB36 坐标（使用 ProjNet）
        var osgbCoord = GeometryUtils.Wgs84ToOsgb36(latitude, longitude);
        
        string? nearestNodeId = null;
        double minDistance = double.MaxValue;
        
        foreach (var kvp in Nodes)
        {
            var nodeId = kvp.Key;
            var nodeCoord = kvp.Value;
            
            double distance = EuclideanDistance(osgbCoord, nodeCoord);
            
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestNodeId = nodeId;
            }
        }
        
        return nearestNodeId ?? string.Empty;
    }
    
    /// <summary>
    /// 计算两个节点之间的最短路径距离（考虑道路网络的拓扑结构和单向限制）
    /// 使用 Dijkstra 算法
    /// </summary>
    public double GetShortestPathDistance(string fromNodeId, string toNodeId)
    {
        if (!Nodes.ContainsKey(fromNodeId) || !Nodes.ContainsKey(toNodeId))
        {
            return double.MaxValue;
        }

        // 如果是同一个节点，距离为 0
        if (fromNodeId == toNodeId)
        {
            return 0.0;
        }

        // Dijkstra 算法
        var distances = new Dictionary<string, double>();
        var visited = new HashSet<string>();
        var priorityQueue = new SortedSet<(double distance, string nodeId)>();

        // 初始化距离
        foreach (var nodeId in Nodes.Keys)
        {
            distances[nodeId] = double.MaxValue;
        }
        distances[fromNodeId] = 0.0;
        priorityQueue.Add((0.0, fromNodeId));

        while (priorityQueue.Count > 0)
        {
            var (currentDistance, currentNode) = priorityQueue.Min;
            priorityQueue.Remove(priorityQueue.Min);

            if (visited.Contains(currentNode))
                continue;

            visited.Add(currentNode);

            // 如果到达目标节点，返回距离
            if (currentNode == toNodeId)
            {
                return currentDistance;
            }

            // 遍历所有出边
            var outgoingLinks = GetOutgoingLinks(currentNode);
            foreach (var linkId in outgoingLinks)
            {
                var targetNodeId = GetTargetNode(currentNode, linkId);
                if (targetNodeId == null || visited.Contains(targetNodeId))
                    continue;

                var link = Links[linkId];
                double edgeWeight = link.Length ?? EuclideanDistance(Nodes[currentNode], Nodes[targetNodeId]);
                double newDistance = currentDistance + edgeWeight;

                if (newDistance < distances[targetNodeId])
                {
                    // 移除旧的距离（如果存在）
                    priorityQueue.Remove((distances[targetNodeId], targetNodeId));
                    distances[targetNodeId] = newDistance;
                    priorityQueue.Add((newDistance, targetNodeId));
                }
            }
        }

        return distances.ContainsKey(toNodeId) ? distances[toNodeId] : double.MaxValue;
    }

    /// <summary>
    /// 获取两个节点之间的最短路径（节点序列）
    /// 使用 Dijkstra 算法
    /// </summary>
    public List<string> GetShortestPath(string fromNodeId, string toNodeId)
    {
        if (!Nodes.ContainsKey(fromNodeId) || !Nodes.ContainsKey(toNodeId))
        {
            return new List<string>();
        }

        // 如果是同一个节点
        if (fromNodeId == toNodeId)
        {
            return new List<string> { fromNodeId };
        }

        // Dijkstra 算法 + 路径记录
        var distances = new Dictionary<string, double>();
        var previous = new Dictionary<string, string>();
        var visited = new HashSet<string>();
        var priorityQueue = new SortedSet<(double distance, string nodeId)>();

        // 初始化距离
        foreach (var nodeId in Nodes.Keys)
        {
            distances[nodeId] = double.MaxValue;
        }
        distances[fromNodeId] = 0.0;
        priorityQueue.Add((0.0, fromNodeId));

        while (priorityQueue.Count > 0)
        {
            var (currentDistance, currentNode) = priorityQueue.Min;
            priorityQueue.Remove(priorityQueue.Min);

            if (visited.Contains(currentNode))
                continue;

            visited.Add(currentNode);

            // 如果到达目标节点，回溯路径
            if (currentNode == toNodeId)
            {
                var path = new List<string>();
                var node = toNodeId;
                while (node != fromNodeId)
                {
                    path.Add(node);
                    if (!previous.ContainsKey(node))
                        return new List<string>(); // 路径中断
                    node = previous[node];
                }
                path.Add(fromNodeId);
                path.Reverse();
                return path;
            }

            // 遍历所有出边
            var outgoingLinks = GetOutgoingLinks(currentNode);
            foreach (var linkId in outgoingLinks)
            {
                var targetNodeId = GetTargetNode(currentNode, linkId);
                if (targetNodeId == null || visited.Contains(targetNodeId))
                    continue;

                var link = Links[linkId];
                double edgeWeight = link.Length ?? EuclideanDistance(Nodes[currentNode], Nodes[targetNodeId]);
                double newDistance = currentDistance + edgeWeight;

                if (newDistance < distances[targetNodeId])
                {
                    // 移除旧的距离（如果存在）
                    priorityQueue.Remove((distances[targetNodeId], targetNodeId));
                    distances[targetNodeId] = newDistance;
                    previous[targetNodeId] = currentNode;
                    priorityQueue.Add((newDistance, targetNodeId));
                }
            }
        }

        return new List<string>(); // 没有找到路径
    }

    /// <summary>
    /// 获取连接两个相邻节点的Roadlink
    /// </summary>
    public RoadLink? GetLinkBetweenNodes(string fromNodeId, string toNodeId)
    {
        if (!_nodeToLinks.ContainsKey(fromNodeId)) return null;
        
        var outgoingLinks = _nodeToLinks[fromNodeId];
        foreach (var linkId in outgoingLinks)
        {
            var link = Links[linkId];
            // 检查这条link是否连接这两个节点
            if ((link.Start == fromNodeId && link.End == toNodeId) ||
                (link.End == fromNodeId && link.Start == toNodeId))
            {
                return link;
            }
        }
        return null;
    }

    /// <summary>
    /// 获取完整路径所有坐标点(用于绘制平滑路径)
    /// </summary>
    /// <param name="nodePath"> 节点ID序列 (从GetShortestPath获得) </param>
    /// <returns> 完整路径的坐标点列表 </returns>
    public List<Coordinate> GetPathCoordinates(List<string> nodePath)
    {
        var pathCoords = new List<Coordinate>();
        
        if (nodePath.Count < 2) return pathCoords;

        for (int i = 0; i < nodePath.Count - 1; i++)
        {
            string fromNodeId = nodePath[i];
            string toNodeId = nodePath[i + 1];
            // 获取连接这两个节点的 link
            var link = GetLinkBetweenNodes(fromNodeId, toNodeId);

            if (link != null && link.Coords != null && link.Coords.Count > 0)
            {
                // 获取 link 的坐标点
                var linkCoords = link.GetCoordinates();
                // 判断是否需要反向（如果 link 的 start 和 end 与 fromNodeId 和 toNodeId 的顺序相反）
                bool shouldReverse = (link.End == fromNodeId && link.Start == toNodeId);
                if (shouldReverse) { linkCoords.Reverse(); }
                // 添加坐标点到路径坐标列表（跳过第一个点如果它和山一段的最后一个点重复）
                for (int j = 0; j < linkCoords.Count; j++)
                {
                    if (i > 0 && j == 0 && pathCoords.Count > 0)
                    {
                        // 检查是否和上一段最后一个点重复
                        var lastCoord = pathCoords[^1];
                        if (Math.Abs(lastCoord.X - linkCoords[j].X) < 1e-6 && Math.Abs(lastCoord.Y - linkCoords[j].Y) < 1e-6)
                        {
                            continue; // 跳过重复点
                        }
                    }
                    pathCoords.Add(linkCoords[j]);
                }
            }
            else
            {
                // 如果找不到link的详细坐标，用节点坐标代替（虽然这可能会导致路径不够平滑）
                if (i == 0)
                {
                    pathCoords.Add(Nodes[fromNodeId]);
                    pathCoords.Add(Nodes[toNodeId]);
                }
            }
        }
        return pathCoords;
    }
}
