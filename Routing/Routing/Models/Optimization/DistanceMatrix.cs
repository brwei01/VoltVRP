using System.Collections.Generic;

namespace Routing.Models.Optimization;

using Routing.Models.Data;
using Routing.Models.Business;

public class DistanceMatrix
{
    private RoadNetwork _roadNetwork;
    private List<Bin> _bins;
    
    public double[,] Matrix { get; private set; }

    public DistanceMatrix(RoadNetwork roadNetwork, List<Bin> bins)
    {
        _roadNetwork = roadNetwork;
        _bins = bins;
        Matrix = new double[0, 0]; // 初始化为空矩阵
    }

    public void Compute()
    {
        int n = _bins.Count;
        Matrix = new double[n, n];
        
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (i == j)
                {
                    Matrix[i, j] = 0;
                }
                else
                {
                    var fromNodeId = _bins[i].SnappedNodeId;
                    var toNodeId = _bins[j].SnappedNodeId;
                    
                    // 空值检查：如果 SnappedNodeId 为空，设为最大值
                    if (string.IsNullOrEmpty(fromNodeId) || string.IsNullOrEmpty(toNodeId))
                    {
                        Matrix[i, j] = double.MaxValue;
                        System.Diagnostics.Debug.WriteLine(
                            $"警告: Bin {_bins[i].Id} 或 Bin {_bins[j].Id} 未绑定到路网节点");
                        continue;
                    }
                    
                    Matrix[i, j] = _roadNetwork.GetShortestPathDistance(fromNodeId, toNodeId);
                }
            }
        }
    }

}