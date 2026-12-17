extends SceneTree
## Renders the Prince's arm for the multiplayer relic fights (rock, paper, scissors, and pointing at relics).
##
## The arm is his model's, seen from behind the hand. Its hand is a closed fist without finger bones, so jointed fingers are
## built on its knuckles here. Every pose opens from the fist, in STEPS frames: the last one is the sprite of the pose, the
## ones before go to its "_opening" sheet (see EudenThePrinceCode/Visuals/HandAnimation.cs).
##
## Usage: <Godot> --path . -s res://tools/render_rps_hands.gd [-- output folder]

const MODEL := "res://EudenThePrince/models/prince/c100001_01.fbx"
const OUT := "res://EudenThePrince/images/hands"

const SIZE := Vector2i(424, 1200)  # Same as the game's
const SUPERSAMPLING := 2
const STEPS := 5
const OUTLINE := 2.5

## In the model's rest pose the arm is straight: X goes to the little finger, Y to the fingertips, Z to the viewer.
const WRIST := Vector3(-0.2245, 0.426, -0.03214)
const ARM_BONES: Array[String] = ["jArmR", "jElbowR", "jHandR"]
const PIXELS_PER_UNIT := 2400.0
const WRIST_AT := Vector2(207, 378)
## The model's arms are short: how much longer the forearm and the sleeve are made.
const FOREARM_STRETCH := 1.3
const SLEEVE_STRETCH := 2.2
const SLEEVE_START := -0.1
## Where the arm fades out, in pixels from the top.
const FADE := Vector2(930, 1060)

## Fingers, from the index to the little one: knuckle, length, radius.
const KNUCKLES: Array[Vector3] = [
	Vector3(-0.0265, 0.0895, -0.003), Vector3(-0.0085, 0.0910, -0.001), Vector3(0.0095, 0.0885, -0.002), Vector3(0.0255, 0.0815, -0.005)]
const LENGTHS: Array[float] = [0.059, 0.062, 0.058, 0.047]
const RADII: Array[float] = [0.0095, 0.0098, 0.0094, 0.0084]
const THUMB := Vector3(-0.040, 0.032, -0.018)
const THUMB_LENGTH := 0.056
const THUMB_RADIUS := 0.0108
const THUMB_ANGLE := 0.62

## Each finger's angle (to the little finger's side) when it's open. Those missing stay closed.
const POSES := {
	"rock": {},
	"point": {0: 0.0},
	"paper": {0: -0.14, 1: -0.03, 2: 0.08, 3: 0.24, 4: 0.0},
	"scissors": {0: -0.17, 1: 0.17},
}
const THUMB_INDEX := 4

## His texture is small for this size: it's smoothed with a bicubic filter instead of the usual one.
const ARM_SHADER := "
shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D albedo_texture : source_color, filter_linear;
vec4 weights(float t) {
	vec4 n = vec4(1.0, 2.0, 3.0, 4.0) - t;
	vec4 s = n * n * n;
	float x = s.x;
	float y = s.y - 4.0 * s.x;
	float z = s.z - 4.0 * s.y + 6.0 * s.x;
	return vec4(x, y, z, 6.0 - x - y - z) / 6.0;
}
void fragment() {
	vec2 at = UV * vec2(textureSize(albedo_texture, 0)) - 0.5;
	vec2 cell = floor(at);
	vec4 wx = weights(at.x - cell.x);
	vec4 wy = weights(at.y - cell.y);
	vec3 color = vec3(0.0);
	for (int y = 0; y < 4; y++) {
		for (int x = 0; x < 4; x++) {
			color += texelFetch(albedo_texture, ivec2(cell) + ivec2(x - 1, y - 1), 0).rgb * wx[x] * wy[y];
		}
	}
	ALBEDO = color;
}"

const FINGER_SHADER := "
shader_type spatial;
render_mode unshaded, cull_back;
// UV.x goes around the finger (0.5 is the back of it), UV.y from the knuckle to the tip. UV2.x: 1 on the thumb
varying vec3 normal;
void vertex() { normal = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	vec3 n = normalize(normal);
	float light = dot(n, normalize(vec3(-0.45, 0.35, 0.8)));
	vec3 skin = mix(vec3(0.89, 0.63, 0.53), vec3(1.0, 0.885, 0.80), smoothstep(0.15, 0.55, light));
	float across = (UV.x - 0.5) * 6.2832;
	// Creases on the joints
	for (int i = 0; i < 2; i++) {
		float joint = i == 0 ? 0.47 : 0.75;
		float crease = smoothstep(0.011, 0.003, abs(UV.y - joint - 0.012 * across * across)) * smoothstep(0.85, 0.45, abs(across));
		skin = mix(skin, vec3(0.83, 0.56, 0.47), crease * 0.65 * (1.0 - UV2.x * float(i == 1)));
	}
	// Nail
	vec2 nail = vec2(across / 0.62, (UV.y - 0.905) / 0.068);
	float d = pow(abs(nail.x), 2.6) + pow(abs(nail.y), 2.6);
	skin = mix(skin, vec3(0.84, 0.56, 0.49), smoothstep(1.45, 1.2, d));
	skin = mix(skin, vec3(1.0, 0.86, 0.81), smoothstep(1.05, 0.85, d));
	// His gloves leave the fingers out from the first joint
	vec3 glove = mix(vec3(0.09, 0.088, 0.095), vec3(0.195, 0.19, 0.195), smoothstep(-0.5, 0.35, light));
	float edge = 0.36 + 0.012 * across * across;
	vec3 color = mix(glove, skin * mix(0.72, 1.0, smoothstep(edge, edge + 0.035, UV.y)), step(edge, UV.y));
	color = mix(color, vec3(0.05, 0.05, 0.06), smoothstep(0.012, 0.004, abs(UV.y - edge)));
	ALBEDO = pow(color, vec3(2.2));
}"

var _viewport: SubViewport
var _fingers: Array[MeshInstance3D] = []
var _thumb_skin: MeshInstance3D


func _init() -> void:
	_run()


func _run() -> void:
	var args := OS.get_cmdline_user_args()
	var out := args[0] if args.size() > 0 else ProjectSettings.globalize_path(OUT)
	DirAccess.make_dir_recursive_absolute(out)
	_build_scene()
	for pose: String in POSES:
		var steps := 1 if POSES[pose].is_empty() else STEPS
		var sheet := Image.create_empty(SIZE.x * maxi(steps - 1, 1), SIZE.y, false, Image.FORMAT_RGBA8)
		for step in range(1, steps + 1):
			var frame := await _render(POSES[pose], float(step) / steps)
			if step == steps:
				frame.save_png(out.path_join("%s.png" % pose))
			else:
				sheet.blit_rect(frame, Rect2i(Vector2i.ZERO, SIZE), Vector2i(SIZE.x * (step - 1), 0))
		if steps > 1:
			sheet.save_png(out.path_join("%s_opening.png" % pose))
		print(pose)
	quit()


func _build_scene() -> void:
	_viewport = SubViewport.new()
	_viewport.own_world_3d = true
	_viewport.transparent_bg = true
	_viewport.size = SIZE * SUPERSAMPLING
	_viewport.msaa_3d = Viewport.MSAA_4X
	_viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(_viewport)

	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = SIZE.y / PIXELS_PER_UNIT
	camera.position = Vector3(SIZE.x / 2.0 - WRIST_AT.x, WRIST_AT.y - SIZE.y / 2.0, 0) / PIXELS_PER_UNIT + Vector3(0, 0, 1)
	camera.far = 2.0
	_viewport.add_child(camera)
	camera.current = true

	_add_arm()
	for i in KNUCKLES.size() + 1:
		var finger := MeshInstance3D.new()
		finger.material_override = _with_outline(FINGER_SHADER)
		_viewport.add_child(finger)
		_fingers.append(finger)


func _with_outline(code: String) -> ShaderMaterial:
	var material := ShaderMaterial.new()
	material.shader = Shader.new()
	material.shader.code = code
	var outline := ShaderMaterial.new()
	outline.shader = load("res://EudenThePrince/shaders/dl_outline.gdshader")
	outline.set_shader_parameter(&"width", OUTLINE * SUPERSAMPLING)
	material.next_pass = outline
	return material


## His arm's part of the mesh, upright. The tip of the thumb is apart: it's hidden once the hand opens.
func _add_arm() -> void:
	var model: Node3D = load(MODEL).instantiate()
	var source: MeshInstance3D = model.find_children("*", "MeshInstance3D", true, false)[0]
	var skin := {}
	for i in source.skin.get_bind_count():
		skin[i] = String(source.skin.get_bind_name(i))
	var arrays := source.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var uvs: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
	var per_vertex := bones.size() / vertices.size()

	var up := Vector3(-1, -1, 0).normalized()
	var to_arm := Basis(Vector3(0, 0, -1), up, Vector3(0, 0, -1).cross(up)).transposed()
	# The hand is rounded: its normals are shared by all the vertices of a same place, so that it has no cracks
	var smooth := {}
	for i in vertices.size():
		var key := vertices[i].snapped(Vector3.ONE * 0.0001)
		smooth[key] = smooth.get(key, Vector3.ZERO) + to_arm * normals[i]
	var arm := SurfaceTool.new()
	var thumb := SurfaceTool.new()
	arm.begin(Mesh.PRIMITIVE_TRIANGLES)
	thumb.begin(Mesh.PRIMITIVE_TRIANGLES)
	for t in range(0, indices.size(), 3):
		var is_arm := true
		var is_thumb := true
		for j in 3:
			var v := indices[t + j]
			var weight := 0.0
			for k in per_vertex:
				if skin[bones[v * per_vertex + k]] in ARM_BONES:
					weight += weights[v * per_vertex + k]
			is_arm = is_arm and weight > 0.5
			is_thumb = is_thumb and Rect2(295, 82, 85, 50).has_point(uvs[v] * 1024.0)
		if not is_arm:
			continue
		var surface := thumb if is_thumb else arm
		var corners: Array[Vector3] = []
		var corner_normals: Array[Vector3] = []
		var corner_uvs: Array[Vector2] = []
		for j in 3:
			var v := indices[t + j]
			var at := to_arm * (vertices[v] - WRIST)
			if at.y < SLEEVE_START:
				at.y = SLEEVE_START * FOREARM_STRETCH + (at.y - SLEEVE_START) * SLEEVE_STRETCH
			elif at.y < 0:
				at.y *= FOREARM_STRETCH
			corners.append(at)
			corner_normals.append(to_arm * normals[v])
			corner_uvs.append(uvs[v])
		if corners.all(func(at: Vector3) -> bool: return at.y > 0.0):
			for j in 3:
				corner_normals[j] = smooth[vertices[indices[t + j]].snapped(Vector3.ONE * 0.0001)].normalized()
			_add_rounded(surface, corners, corner_normals, corner_uvs)
		else:
			for j in 3:
				surface.set_normal(corner_normals[j])
				surface.set_uv(corner_uvs[j])
				surface.add_vertex(corners[j])
	var material := _with_outline(ARM_SHADER)
	material.set_shader_parameter(&"albedo_texture", source.mesh.surface_get_material(0).albedo_texture)
	for surface: SurfaceTool in [arm, thumb]:
		var mesh := MeshInstance3D.new()
		mesh.mesh = surface.commit()
		mesh.material_override = material
		_viewport.add_child(mesh)
		_thumb_skin = mesh
	model.free()


## A curved triangle (PN triangle) with the same corners and normals, cut into small ones.
func _add_rounded(surface: SurfaceTool, p: Array[Vector3], n: Array[Vector3], uv: Array[Vector2]) -> void:
	const CUTS := 8
	var edge := func(i: int, j: int) -> Vector3: return (2.0 * p[i] + p[j] - (p[j] - p[i]).dot(n[i]) * n[i]) / 3.0
	var b: Array[Vector3] = [edge.call(0, 1), edge.call(1, 0), edge.call(1, 2), edge.call(2, 1), edge.call(2, 0), edge.call(0, 2)]
	var middle := (b[0] + b[1] + b[2] + b[3] + b[4] + b[5]) / 6.0
	middle += (middle - (p[0] + p[1] + p[2]) / 3.0) / 2.0
	var add := func(i: int, j: int) -> void:
		var v := float(i) / CUTS
		var w := float(j) / CUTS
		var u := 1.0 - v - w
		surface.set_normal((n[0] * u + n[1] * v + n[2] * w).normalized())
		surface.set_uv(uv[0] * u + uv[1] * v + uv[2] * w)
		surface.add_vertex(p[0] * u * u * u + p[1] * v * v * v + p[2] * w * w * w
				+ 3.0 * (b[0] * u * u * v + b[1] * u * v * v + b[2] * v * v * w + b[3] * v * w * w + b[4] * w * w * u + b[5] * w * u * u)
				+ 6.0 * middle * u * v * w)
	for i in CUTS:
		for j in CUTS - i:
			add.call(i, j)
			add.call(i + 1, j)
			add.call(i, j + 1)
			if i + j < CUTS - 1:
				add.call(i + 1, j)
				add.call(i + 1, j + 1)
				add.call(i, j + 1)


func _render(pose: Dictionary, open: float) -> Image:
	for i in KNUCKLES.size():
		var amount := open if pose.has(i) else 0.0
		_fingers[i].mesh = _finger(KNUCKLES[i], LENGTHS[i], RADII[i], pose.get(i, 0.0) * amount, 1.0 - amount, false)
	# It starts behind the hand: until then it's still the fist's
	var thumb_out := pose.has(THUMB_INDEX) and open > 0.3
	_thumb_skin.visible = not thumb_out
	_fingers[THUMB_INDEX].visible = thumb_out
	if pose.has(THUMB_INDEX):
		_fingers[THUMB_INDEX].mesh = _finger(THUMB, THUMB_LENGTH * lerpf(0.7, 1.0, open), THUMB_RADIUS,
				-THUMB_ANGLE * lerpf(0.3, 1.0, open), (1.0 - open) * 0.5, true)
	for i in 3:
		await process_frame
	await RenderingServer.frame_post_draw

	var image := _viewport.get_texture().get_image()
	image.convert(Image.FORMAT_RGBA8)
	# Still multiplied by its alpha, which is what scaling it down needs
	image.resize(SIZE.x, SIZE.y, Image.INTERPOLATE_LANCZOS)
	for y in SIZE.y:
		for x in SIZE.x:
			var color := image.get_pixel(x, y)
			if color.a > 0.0:
				var fade := 1.0 - smoothstep(FADE.x, FADE.y, y)
				image.set_pixel(x, y, Color(minf(color.r / color.a, 1), minf(color.g / color.a, 1), minf(color.b / color.a, 1), color.a * fade))
	return image


## A finger bent towards the palm by its three joints: curl is 1 in a fist, 0 when it's straight.
func _finger(knuckle: Vector3, length: float, radius: float, angle: float, curl: float, is_thumb: bool) -> ArrayMesh:
	const SIDES := 20
	const RINGS := 40
	var bends: Array[float] = [1.6 * curl, 1.75 * curl, 1.0 * curl]
	var joints: Array[float] = [0.0, 0.47, 0.75]

	var surface := SurfaceTool.new()
	surface.begin(Mesh.PRIMITIVE_TRIANGLES)
	var side := Vector3(cos(angle), -sin(angle), 0)
	var center := knuckle
	var last := 0.0
	for ring in RINGS + 1:
		# The first rings round the knuckle, the last ones the tip
		var part := float(ring) / RINGS
		var along := lerpf(-radius / length, 1.0, part)
		var bend := 0.0
		for j in 3:
			bend += bends[j] * smoothstep(joints[j] - 0.07, joints[j] + 0.07, along)
		var forward := Vector3(sin(angle) * cos(bend), cos(angle) * cos(bend), -sin(bend))
		if ring > 0:
			center += forward * (along - last) * length
		else:
			center += Vector3(sin(angle), cos(angle), 0) * along * length
		last = along
		var back := side.cross(forward)

		var size := radius * lerpf(1.0, 0.8, clampf(along, 0, 1))
		size *= 1.0 + 0.05 * (exp(-pow((along - 0.47) / 0.07, 2)) + exp(-pow((along - 0.75) / 0.06, 2)))
		var tip := radius * 0.95 / length
		var slope := 0.0
		if along > 1.0 - tip:
			slope = minf((along - 1.0 + tip) / tip, 1.0)
		elif along < 0.0:
			slope = maxf(along * length / radius, -1.0)
		size *= sqrt(maxf(1.0 - slope * slope, 0.0))
		for s in SIDES + 1:
			var turn := TAU * (float(s) / SIDES - 0.5)
			var out := side * sin(turn) + back * cos(turn)
			surface.set_normal((out * sqrt(maxf(1.0 - slope * slope, 0.0)) + forward * slope).normalized())
			surface.set_uv(Vector2(float(s) / SIDES, along))
			surface.set_uv2(Vector2(float(is_thumb), 0))
			surface.add_vertex(center + out * size)
	for ring in RINGS:
		for s in SIDES:
			var a := ring * (SIDES + 1) + s
			var b := a + SIDES + 1
			for v: int in [a, b, a + 1, a + 1, b, b + 1]:
				surface.add_index(v)
	return surface.commit()
