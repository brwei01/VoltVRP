#!/usr/bin/env python3
import json

# 读取 Ward 数据
with open('/Users/apple/Dev/Cs/VoltVRP/Routing/data/background/IoW_wards.json', 'r') as f:
    ward_data = json.load(f)

# 解码第一个 arc 的几个点
arcs = ward_data['arcs']
transform = ward_data['transform']
scale_x, scale_y = transform['scale']
translate_x, translate_y = transform['translate']

print("=== Ward 坐标范围分析 ===\n")

# 解码所有 arcs
all_x = []
all_y = []

for arc in arcs:
    x, y = 0, 0
    for point in arc:
        x += point[0]
        y += point[1]
        real_x = x * scale_x + translate_x
        real_y = y * scale_y + translate_y
        all_x.append(real_x)
        all_y.append(real_y)

print(f"Ward 坐标系统: WGS84 经纬度")
print(f"经度范围: {min(all_x):.6f} ~ {max(all_x):.6f}")
print(f"纬度范围: {min(all_y):.6f} ~ {max(all_y):.6f}")

print("\n=== 对比道路网络坐标 ===\n")

# 读取道路网络数据
with open('/Users/apple/Dev/Cs/VoltVRP/Routing/data/itn/solent_itn.json', 'r') as f:
    road_data = json.load(f)

# 提取几个道路节点坐标
nodes = road_data.get('roadnodes', {})
sample_coords = []
for node_id, node in list(nodes.items())[:5]:
    coords = node.get('coords', [])
    if coords:
        sample_coords.append(coords)
        
print(f"道路网络坐标系统: OSGB36 英国网格")
if sample_coords:
    print(f"示例坐标:")
    for i, coord in enumerate(sample_coords[:3]):
        print(f"  节点 {i+1}: ({coord[0]:.0f}, {coord[1]:.0f})")
    
    all_road_x = [c[0] for c in sample_coords]
    all_road_y = [c[1] for c in sample_coords]
    print(f"\n示例范围:")
    print(f"  X (Easting): {min(all_road_x):.0f} ~ {max(all_road_x):.0f}")
    print(f"  Y (Northing): {min(all_road_y):.0f} ~ {max(all_road_y):.0f}")

print("\n" + "="*50)
print("⚠️  结论: 坐标系统完全不同！")
print("   Ward 使用经纬度 (WGS84)")
print("   道路网络使用英国网格坐标 (OSGB36)")
print("   数量级相差 100,000+ 倍")
print("   需要坐标转换才能在同一地图上显示")
print("="*50)

