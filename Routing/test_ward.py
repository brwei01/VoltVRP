import json

with open('/Users/apple/Dev/Cs/VoltVRP/Routing/data/background/IoW_wards.json', 'r') as f:
    data = json.load(f)
    
print("=== TopoJSON Structure ===")
print(f"Type: {data['type']}")
print(f"Arcs count: {len(data['arcs'])}")
print(f"\nFirst arc (first 3 points):")
for i, point in enumerate(data['arcs'][0][:3]):
    print(f"  Point {i}: {point}")

print(f"\nTransform:")
print(f"  Scale: {data['transform']['scale']}")
print(f"  Translate: {data['transform']['translate']}")

print(f"\n=== First Geometry (Polygon) ===")
first_geom = data['objects']['E06000046']['geometries'][0]
print(f"Type: {first_geom['type']}")
print(f"Name: {first_geom['properties']['WD13NM']}")
print(f"Arcs structure: {first_geom['arcs']}")

print(f"\n=== Third Geometry (MultiPolygon) ===")
third_geom = data['objects']['E06000046']['geometries'][2]
print(f"Type: {third_geom['type']}")
print(f"Name: {third_geom['properties']['WD13NM']}")
print(f"Arcs structure: {third_geom['arcs']}")

# Test decoding first arc
print(f"\n=== Decoding First Arc ===")
arc = data['arcs'][0]
transform = data['transform']
x, y = 0, 0
coords = []
for point in arc[:5]:  # First 5 points
    x += point[0]
    y += point[1]
    real_x = x * transform['scale'][0] + transform['translate'][0]
    real_y = y * transform['scale'][1] + transform['translate'][1]
    coords.append((real_x, real_y))
    print(f"  ({real_x:.6f}, {real_y:.6f})")

