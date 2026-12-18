extends RefCounted
# Derived from David Grueneis, MIT. See legal/PolygonFracture.txt.
# https://github.com/SoloByte/godot-polygon2d-fracture/tree/2c2bfcc07af920ef69a9c7ed3b6323949a1afe6d
var _rng := RandomNumberGenerator.new()


func _init(key: int):
	_rng.seed = key


func fractureDelaunayRectangle(size: Vector2, fracture_number : int, min_discard_area : float) -> Array:
	var half = size * .5
	var rectangle_polygon := PackedVector2Array([-half, Vector2(half.x,-half.y), half, Vector2(-half.x, half.y)])
	var source_global_trans := Transform2D.IDENTITY
	var points = getRandomPointsInRectangle(Rect2(-half, size), fracture_number)
	# Sample the edges too. Otherwise the Delaunay hull has full-panel slivers.
	for axis in [0,1]:
		var other = 1 - axis
		var cuts = maxi(2,ceili(size[axis]/.63))
		for limb in [-1.,1.]:
			for k in range(1,cuts):
				var pt = Vector2.ZERO
				pt[axis] = size[axis]*((k+_rng.randf_range(-.24,.24))/cuts-.5)
				pt[other] = limb*half[other]
				points.append(pt)
	var triangulation : Dictionary = triangulatePolygonDelaunay(points + rectangle_polygon, true, true)

	var fracture_info : Array = []
	for triangle in triangulation.triangles:
		if triangle.area < min_discard_area:
			continue

		var centroid : Vector2 = getTriangleCentroid(triangle.points)
		var centered_shape = translatePolygon(triangle.points, -centroid)
		var spawn_pos : Vector2 = centroid
		fracture_info.append(makeShapeInfo(triangle.points, centered_shape, centroid, spawn_pos, triangle.area, source_global_trans))

	return fracture_info


func getRandomPointsInRectangle(rectangle : Rect2, number : int) -> PackedVector2Array:
	var points : PackedVector2Array = []

	for i in range(number):
		var x : float = _rng.randf_range(rectangle.position.x, rectangle.end.x)
		var y : float = _rng.randf_range(rectangle.position.y, rectangle.end.y)
		points.append(Vector2(x, y))
	return points


static func makeTriangles(poly : PackedVector2Array, triangle_points : PackedInt32Array, with_area : bool = true, with_centroid : bool = true) -> Dictionary:
	var triangles : Array = []
	var total_area : float = 0.0
	for i in range(triangle_points.size() / 3 as int):
		var index : int = i * 3
		var points : PackedVector2Array = [poly[triangle_points[index]], poly[triangle_points[index + 1]], poly[triangle_points[index + 2]]]

		var area : float = 0.0
		if with_area:
			area = absf((points[1]-points[0]).cross(points[2]-points[0]))*.5

		var centroid := Vector2.ZERO
		if with_centroid:
			centroid = getTriangleCentroid(points)

		total_area += area

		triangles.append(makeTriangle(points, area, centroid))
	return {"triangles" : triangles, "area" : total_area}

static func makeTriangle(points : PackedVector2Array, area : float, centroid : Vector2) -> Dictionary:
	return {"points" : points, "area" : area, "centroid" : centroid}


static func triangulatePolygonDelaunay(poly : PackedVector2Array, with_area : bool = true, with_centroid : bool = true) -> Dictionary:
	var triangle_points = Geometry2D.triangulate_delaunay(poly)
	return makeTriangles(poly, triangle_points, with_area, with_centroid)


static func translatePolygon(poly : PackedVector2Array, offset : Vector2) -> PackedVector2Array:
	var new_poly : PackedVector2Array = []
	for p in poly:
		new_poly.append(p + offset)
	return new_poly


static func getTriangleCentroid(points : PackedVector2Array) -> Vector2:
	var ab : Vector2 = points[1] - points[0]
	var ac : Vector2 = points[2] - points[0]
	var centroid : Vector2 = points[0] + (ab + ac) / 3.0
	return centroid


static func makeShapeInfo(shape : PackedVector2Array, centered_shape : PackedVector2Array, centroid : Vector2, spawn_pos : Vector2, area : float, source_global_trans : Transform2D) -> Dictionary:
	return {"shape" : shape, "centered_shape" : centered_shape, "centroid" : centroid, "spawn_pos" : spawn_pos, "spawn_rot" : source_global_trans.get_rotation(), "area" : area, "source_global_trans" : source_global_trans}
