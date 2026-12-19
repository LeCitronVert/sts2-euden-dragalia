extends Node3D
## Plays one of Dragalia Lost's effects (effects/*.json, made by tools/import_dl_effects.py), then frees itself.
##
## An effect is a set of units that live for some frames. Some are drawn: a mesh, a quad, a swarm of sprites, a trail. The
## others emit more units. Their settings are numbers, or curves over their life (see curve() in tools/dl_vfxb.py).
## Times are in frames, 60 a second. Everything is purely visual: it uses its own random numbers, not the fight's.

const SHADER := preload("res://EudenThePrince/shaders/dl_effect_3d.gdshader")
const TEXTURES := "res://EudenThePrince/images/vfx/dl/%s.png"

const FPS := 60.0
## What trigger 1 is for, in every effect.
const STOP := 1
const MAX_UNITS := 250
## Once stopped, what hasn't ended after this many frames fades.
const FADE_AFTER := 30.0
const FADE := 20.0

const TRANSITIONS: Array[Tween.TransitionType] = [
	Tween.TRANS_QUAD, Tween.TRANS_CUBIC, Tween.TRANS_QUART, Tween.TRANS_QUINT, Tween.TRANS_SINE, Tween.TRANS_EXPO, Tween.TRANS_CIRC,
]
const EASES: Array[Tween.EaseType] = [Tween.EASE_IN, Tween.EASE_OUT, Tween.EASE_IN_OUT]

## How much each of the game's blend modes hides what's behind it. The ones that aren't here add their light.
const COVERS := { 0: 1.0, 1: 1.0, MULTIPLY: 1.0 }
const MULTIPLY := 4

## How a unit faces the camera. The others keep their own rotation.
enum Facing { NONE, FREE_1, FREE_2, FREE_3, AROUND_X, AROUND_Y, AROUND_Z }

## Already read ones: the same attack is likely to be used again.
static var _loaded := {}
static var _meshes := {}


class Unit:
	var data: Dictionary
	var parent: Unit
	## Where it was emitted from, if it doesn't follow its parent.
	var base := Transform3D.IDENTITY
	## Frames. Can be below 0: not started yet.
	var age := 0.0
	var life := 60.0
	## Its curves' own speed: an emitter can make a unit last less.
	var rate := 1.0
	var random := 0.0
	var velocity := Vector3.ZERO
	var spread := Vector3.ZERO
	var transform := Transform3D.IDENTITY
	var color := Color.WHITE
	var node: GeometryInstance3D
	var material: ShaderMaterial
	## Which of its children it has already emitted, and how many times each of its generators did.
	var done: Array[bool] = []
	var emitted: Array[float] = []
	var particles: Array[Dictionary] = []
	var particle_count := 0.0
	var trail: PackedVector3Array = []
	var stopped := false


var speed := 1.0
## What's below this height fades.
var ground := -INF

## Frames since it was stopped. Below 0 if it wasn't.
var _stopping := -1.0
var _data: Dictionary
var _textures: Array[Texture2D] = []
var _units: Array[Unit] = []
## [timeline, frame it's at, frames since the last loop]
var _timelines: Array[Array] = []
var _mesh_key: String


## Null if there's no such effect.
static func read(effect: String) -> Dictionary:
	if not _loaded.has(effect):
		var path := "res://EudenThePrince/effects/%s.json" % effect
		var json: JSON = load(path) if ResourceLoader.exists(path) else null
		var data: Dictionary = json.data if json != null else {}
		var textures: Array[Texture2D] = []
		for texture: String in data.get("textures", []):
			textures.append(load(TEXTURES % texture))
		_loaded[effect] = [data, textures]
	return _loaded[effect][0]


func setup(effect: String, trigger: int) -> void:
	_data = read(effect)
	_textures = _loaded[effect][1]
	_mesh_key = effect
	for start: Array in _data.get("always", []):
		_start(start)
	if trigger != 0:
		self.trigger(trigger)


func trigger(number: int) -> void:
	var start: Variant = _data.get("triggers", {}).get(str(number))
	if start != null:
		_start(start)


## Nothing more is emitted, and what's there ends normally.
func stop() -> void:
	if _stopping >= 0.0:
		return
	_stopping = 0.0
	_timelines.clear()
	for unit in _units:
		unit.stopped = true
	trigger(STOP)


func _start(start: Array) -> void:
	_timelines.append([_data["timelines"][int(start[0])], -float(start[1])])


func advance(delta: float) -> void:
	var frames := delta * FPS * speed
	if _stopping >= 0.0:
		_stopping += frames
	_advance_timelines(frames)
	# Those emitted meanwhile are added at the end, so they're reached too
	var i := 0
	while i < _units.size():
		_advance_unit(_units[i], frames)
		i += 1
	var alive: Array[Unit] = []
	for unit in _units:
		if unit.age < unit.life:
			alive.append(unit)
		elif unit.node != null:
			unit.node.queue_free()
	_units = alive
	if _units.is_empty() and _timelines.is_empty() or _stopping >= FADE_AFTER + FADE:
		queue_free()


func _advance_timelines(frames: float) -> void:
	var running: Array[Array] = []
	for state in _timelines:
		var timeline: Dictionary = state[0]
		var before: float = state[1]
		var now := before + frames
		var last := 0.0
		for entry: Array in timeline["units"]:
			last = maxf(last, entry[1])
			if before <= entry[1] and now > entry[1]:
				var unit := _add(int(entry[0]), null)
				if unit != null:
					unit.age = -frames
		state[1] = now
		if now <= last:
			running.append(state)
	_timelines = running


func _add(number: int, parent: Unit) -> Unit:
	var data: Variant = _data["units"][number] if number < _data["units"].size() else null
	if data == null or _units.size() >= MAX_UNITS:
		return null
	var unit := Unit.new()
	unit.data = data
	unit.parent = parent
	unit.life = maxf(1.0, data["life"])
	unit.random = randf()
	if data.has("emit"):
		unit.done.resize(data["emit"]["children"].size())
		unit.emitted.resize(data["emit"]["generators"].size())
	_units.append(unit)
	return unit


func _advance_unit(unit: Unit, frames: float) -> void:
	unit.age += frames
	if unit.age < 0.0:
		return
	var data := unit.data
	if data.has("loop") and not unit.stopped and unit.age >= data["loop"][1]:
		var start: float = data["loop"][0]
		unit.age = start + fmod(unit.age - start, maxf(1.0, data["loop"][1] - start))
	if unit.age >= unit.life:
		return
	var t := unit.age * unit.rate

	unit.spread += unit.velocity * frames
	var base := unit.base
	if unit.parent != null:
		base = unit.parent.transform * base
	var position: Vector3 = _vector(data.get("position"), t, unit.random, Vector3.ZERO) + unit.spread
	var rotation: Vector3 = _vector(data.get("rotation"), t, unit.random, Vector3.ZERO)
	var scale: Vector3 = _vector(data.get("scale"), t, unit.random, Vector3.ONE)
	scale *= data.get("resize", 1.0)
	unit.transform = base * Transform3D(Basis.from_euler(rotation) * Basis.from_scale(scale), position)
	unit.color = _color(data.get("color"), t, unit.random)

	if data.has("emit"):
		_emit(unit)
	elif data.has("draw") and data.get("resize", 1.0) > 0.0:
		_draw(unit, t, frames)


func _emit(unit: Unit) -> void:
	var emit: Dictionary = unit.data["emit"]
	if unit.stopped:
		return
	var children: Array = emit["children"]
	for i in children.size():
		var child: Variant = children[i]
		if child != null and child["count"] > 0.0 and not unit.done[i] and unit.age >= child["delay"]:
			unit.done[i] = true
			_emit_child(unit, emit, child, int(child["count"]))
	for i in emit["generators"].size():
		var generator: Array = emit["generators"][i]
		var child: Variant = children[int(generator[0])] if generator[0] < children.size() else null
		var end: float = generator[2] if generator[2] >= 0.0 else unit.life
		if child == null or unit.age < generator[1]:
			continue
		var interval := maxf(1.0, generator[4])
		var due := floorf((minf(unit.age, end) - generator[1]) / interval) + 1.0
		# At most one per frame: they'd all be in the same place
		if unit.emitted[i] < due:
			unit.emitted[i] = due
			_emit_child(unit, emit, child, maxi(1, int(generator[3])))


func _emit_child(unit: Unit, emit: Dictionary, child: Dictionary, count: int) -> void:
	for i in count:
		var from := _emission_point(unit, emit, i, count)
		var new := _add(int(child["unit"]), null)
		if new == null:
			return
		var direction := from.normalized() if from != Vector3.ZERO else Vector3.UP
		var turn := Vector3(child["turn"][0], child["turn"][1], child["turn"][2]) * i
		var base := Transform3D(Basis.from_euler(turn), from)
		var inherit: Array = child["inherit"]
		if inherit == [1.0, 1.0, 1.0]:
			new.parent = unit
		else:
			var origin := unit.transform.origin if inherit[2] else Vector3.ZERO
			var basis := unit.transform.basis
			if not inherit[0]:
				basis = basis.orthonormalized()
			if not inherit[1]:
				basis = Basis.from_scale(basis.get_scale())
			base = Transform3D(basis, origin) * base
		new.base = base
		if emit.has("speed"):
			new.velocity = direction * _value(emit["speed"], unit.age, new.random)
		var life: Array = child["life"]
		var own := new.life
		match int(life[0]):
			1, 2:
				if life[1] + life[2] > 0.0:
					new.life = maxf(1.0, life[1] + randf() * life[2])
			3:
				new.life = maxf(1.0, unit.life - unit.age)
		if child["stretch"]:
			new.rate = own / new.life


func _emission_point(unit: Unit, emit: Dictionary, i: int, count: int) -> Vector3:
	var point := Vector3.ZERO
	if emit.has("points"):
		var points: Array = emit["points"]
		var p: Array = points[(i * points.size() / count if count > 1 else randi()) % points.size()]
		point = Vector3(p[0], p[1], p[2])
	elif emit.has("model") and _data["models"][int(emit["model"])] != null:
		var v: Array = _data["models"][int(emit["model"])]["v"]
		var at := randi() % (v.size() / 3) * 3
		return Vector3(v[at], v[at + 1], v[at + 2])
	elif emit.has("radius"):
		point = _random_direction()
	if emit.has("radius"):
		var random := randf()
		point *= lerpf(_value(emit["radius"][0], unit.age, random), _value(emit["radius"][1], unit.age, random), random)
	if emit.has("size"):
		var size: Vector3 = _vector(emit["size"], unit.age, unit.random, Vector3.ONE)
		point *= size
	return point


func _draw(unit: Unit, t: float, frames: float) -> void:
	var draw: Dictionary = unit.data["draw"]
	if unit.node == null:
		_make_node(unit, draw)
	var color := unit.color * _color(draw.get("color"), t, unit.random)
	if _stopping > FADE_AFTER:
		color.a *= maxf(0.0, 1.0 - (_stopping - FADE_AFTER) / FADE)
	_update_material(unit, draw, t, color)

	var size: Vector3 = _vector(draw.get("size"), t, unit.random, Vector3.ONE)
	var offset: Vector3 = _vector(draw.get("offset"), t, unit.random, Vector3.ZERO)
	var turn: Vector3 = _vector(draw.get("turn"), t, unit.random, Vector3.ZERO)
	match draw["kind"]:
		"particles":
			_advance_swarm(unit, draw["swarm"], frames)
		"trail":
			_update_trail(unit, draw["trail"], t)
		"stripe":
			var stripe: Dictionary = draw["stripe"]
			var length: float = _value(stripe["length"], t, unit.random)
			var width: float = _value(stripe["width"], t, unit.random)
			var at := unit.transform * Transform3D(Basis.IDENTITY, offset)
			unit.node.transform = _facing(at, Facing.AROUND_Z) * Transform3D(Basis.from_scale(Vector3(width * size.x, 1.0, length * size.z)))
		_:
			var local := Transform3D(Basis.from_euler(turn) * Basis.from_scale(size), offset)
			var facing := int(unit.data["facing"])
			if facing == Facing.NONE:
				unit.node.transform = unit.transform * local
			else:
				unit.node.transform = _facing(unit.transform, facing) * local


## Turned to the camera: entirely, or only around one of its axes.
func _facing(from: Transform3D, facing: int) -> Transform3D:
	var local_camera := _camera_basis()
	var scale := from.basis.get_scale().abs()
	var world := global_transform.basis * from.basis
	if facing <= Facing.FREE_3:
		# Keeps how much it's rolled
		var up := (local_camera.inverse() * world.y)
		var side := (local_camera.inverse() * world.x)
		var roll := atan2(side.y, side.x) if Vector2(side.x, side.y).length_squared() > Vector2(up.x, up.y).length_squared() \
				else atan2(up.y, up.x) - PI / 2.0
		var flat := local_camera * Basis(Vector3.BACK, roll)
		return Transform3D((global_transform.basis.orthonormalized().inverse() * flat) * Basis.from_scale(scale), from.origin)
	var axis := from.basis[facing - Facing.AROUND_X].normalized()
	var view := (global_transform.basis.inverse() * local_camera.z).normalized()
	var across := axis.cross(view)
	if across.length_squared() < 0.0001:
		return from
	across = across.normalized()
	var normal := across.cross(axis)
	var basis := Basis(across, axis, normal)
	if facing == Facing.AROUND_X:
		basis = Basis(axis, across, normal)
	elif facing == Facing.AROUND_Z:
		basis = Basis(across, normal, axis)
	return Transform3D(basis * Basis.from_scale(scale), from.origin)


func _camera_basis() -> Basis:
	var camera := get_viewport().get_camera_3d()
	return camera.global_basis if camera != null else Basis.IDENTITY


func _make_node(unit: Unit, draw: Dictionary) -> void:
	unit.material = ShaderMaterial.new()
	unit.material.shader = SHADER
	unit.material.render_priority = clampi(int(draw["order"]), -120, 120)
	_fill_material(unit.material, draw)
	unit.material.set_shader_parameter(&"ground", ground)
	match draw["kind"]:
		"particles":
			var swarm: Dictionary = draw["swarm"]
			var multimesh := MultiMesh.new()
			multimesh.transform_format = MultiMesh.TRANSFORM_3D
			multimesh.use_colors = true
			multimesh.use_custom_data = true
			multimesh.mesh = _quad([0.5, 0.5], [0.0, 0.0])
			multimesh.instance_count = clampi(int(swarm["count"]), 1, 100)
			multimesh.visible_instance_count = 0
			var node := MultiMeshInstance3D.new()
			node.multimesh = multimesh
			# They're simulated in the world: they stay behind when the effect moves
			node.top_level = true
			unit.node = node
		_:
			var node := MeshInstance3D.new()
			unit.node = node
			match draw["kind"]:
				"quad":
					node.mesh = _quad(draw["extents"], draw["pivot"])
				"mesh":
					node.mesh = _mesh(draw)
				"stripe":
					node.mesh = _stripe()
				"trail":
					node.mesh = ImmediateMesh.new()
					node.top_level = true
	unit.node.material_override = unit.material
	unit.node.extra_cull_margin = 1000.0
	add_child(unit.node)


func _fill_material(material: ShaderMaterial, draw: Dictionary) -> void:
	var layers: Array = draw["layers"]
	var wraps: Array[Vector2i] = []
	var channels := Vector3i.ZERO
	var mixes := Vector3i.ZERO
	var alpha_mixes := Vector3i.ZERO
	var boosts := Vector3.ONE
	for i in layers.size():
		var layer: Dictionary = layers[i]
		wraps.append(Vector2i(int(layer["wrap"][0]), int(layer["wrap"][1])))
		channels[i] = int(layer["channels"])
		mixes[i] = int(layer["mix"])
		alpha_mixes[i] = int(layer["mix_alpha"])
		boosts[i] = maxf(1.0, layer.get("boost", 1.0))
	while wraps.size() < 3:
		wraps.append(Vector2i.ZERO)
	var warp: Variant = draw.get("warp")
	wraps.append(Vector2i(int(warp["wrap"][0]), int(warp["wrap"][1])) if warp != null else Vector2i.ZERO)
	material.set_shader_parameter(&"layers", layers.size())
	material.set_shader_parameter(&"wraps", wraps)
	material.set_shader_parameter(&"channels", channels)
	material.set_shader_parameter(&"mixes", mixes)
	material.set_shader_parameter(&"alpha_mixes", alpha_mixes)
	material.set_shader_parameter(&"boosts", boosts)
	material.set_shader_parameter(&"cover", COVERS.get(int(draw["blend"]), 0.0))
	material.set_shader_parameter(&"darkens", int(draw["blend"]) == MULTIPLY)
	if draw.has("ramp"):
		material.set_shader_parameter(&"has_ramp", true)
		material.set_shader_parameter(&"ramp_alpha", int(draw["ramp"]["alpha"]))
		material.set_shader_parameter(&"ramp_channel", int(draw["ramp"]["channel"]))
	if warp != null:
		var targets: Array = warp["targets"]
		material.set_shader_parameter(&"warp_targets", Vector3(targets[0], targets[1], targets[2]))
	if draw.has("swarm"):
		material.set_shader_parameter(&"cells", Vector2(draw["swarm"]["columns"], draw["swarm"]["rows"]))
	elif draw.has("cells"):
		material.set_shader_parameter(&"cells", Vector2(draw["cells"][0], draw["cells"][1]))


func _update_material(unit: Unit, draw: Dictionary, t: float, color: Color) -> void:
	var material := unit.material
	var layers: Array = draw["layers"]
	for i in layers.size():
		material.set_shader_parameter([&"texture_1", &"texture_2", &"texture_3"][i], _texture(layers[i], t, unit.random))
	var transforms: Array[Vector4] = []
	var rotations := Vector4.ZERO
	var warp: Variant = draw.get("warp")
	for i in 4:
		var uv_set := -1
		if i < layers.size():
			uv_set = int(layers[i]["uv"])
		elif i == 3 and warp != null:
			uv_set = int(warp["uv"])
		if uv_set < 0 or uv_set >= draw["uvs"].size():
			transforms.append(Vector4(1.0, 1.0, 0.0, 0.0))
			continue
		var set: Array = draw["uvs"][uv_set]
		transforms.append(Vector4(_value(set[0], t, unit.random), _value(set[1], t, unit.random), _value(set[2], t, unit.random),
				_value(set[3], t, unit.random)))
		rotations[i] = _value(set[4], t, unit.random)
	material.set_shader_parameter(&"uv_transforms", transforms)
	material.set_shader_parameter(&"uv_rotations", rotations)
	if warp != null:
		material.set_shader_parameter(&"warp_texture", _texture(warp, t, unit.random))
		material.set_shader_parameter(&"warp_power", _value(warp["power"], t, unit.random))
	if draw.has("ramp"):
		material.set_shader_parameter(&"ramp_texture", _texture(draw["ramp"], t, unit.random))
		material.set_shader_parameter(&"ramp_shift", _value(draw["ramp"]["shift"], t, unit.random))
	if draw.has("cut"):
		material.set_shader_parameter(&"cut", _value(draw["cut"], t, unit.random) / 255.0)
	if draw.has("cells"):
		var cells: Array = draw["cells"]
		var number := int(t / cells[2])
		material.set_shader_parameter(&"cell", Vector2(number % int(cells[0]), number / int(cells[0]) % int(cells[1])))
	material.set_shader_parameter(&"tint", color)


func _texture(layer: Dictionary, t: float, random: float) -> Texture2D:
	var numbers: Array = layer["textures"]
	var number := int(_value(layer["number"], t, random)) if layer.has("number") else 0
	var at := int(numbers[clampi(number, 0, numbers.size() - 1)])
	return _textures[at] if at < _textures.size() else null


func _advance_swarm(unit: Unit, swarm: Dictionary, frames: float) -> void:
	var place := global_transform * unit.transform
	var size := place.basis.get_scale().abs().x
	var count := clampi(int(swarm["count"]), 1, 100)
	if not unit.stopped:
		var due: float = count if swarm["interval"] <= 0.0 else minf(count, floorf(unit.age / swarm["interval"]) + 1.0)
		while unit.particle_count < due:
			unit.particle_count += 1.0
			unit.particles.append(_particle(swarm, place, size))
	var multimesh: MultiMesh = (unit.node as MultiMeshInstance3D).multimesh
	var camera := _camera_basis()
	var gravity := Vector3(swarm["gravity"][0], swarm["gravity"][1], swarm["gravity"][2]) * size
	var drag := Vector3(pow(swarm["drag"][0], frames), pow(swarm["drag"][1], frames), pow(swarm["drag"][2], frames))
	var shown := 0
	for particle in unit.particles:
		particle.age += frames
		if particle.age >= particle.life:
			continue
		particle.velocity = particle.velocity * drag + gravity * frames
		particle.position += particle.velocity * frames
		particle.size = (particle.size + particle.growth * frames).max(Vector2.ZERO)
		particle.roll += particle.spin * frames
		var basis := camera
		var scale: Vector2 = particle.size * size
		if swarm["type"] >= 3.0 and particle.velocity.length_squared() > 0.0000001:
			# Along the way they go
			var along: Vector3 = particle.velocity.normalized()
			var across := along.cross(camera.z)
			if across.length_squared() > 0.0001:
				basis = Basis(across.normalized(), along, across.normalized().cross(along))
		else:
			basis = camera * Basis(Vector3.BACK, particle.roll)
		multimesh.set_instance_transform(shown, Transform3D(basis * Basis.from_scale(Vector3(scale.x, scale.y, 1.0)), particle.position))
		multimesh.set_instance_color(shown, _key_color(swarm["colors"], particle.age))
		multimesh.set_instance_custom_data(shown, _cell(swarm, particle))
		shown += 1
	multimesh.visible_instance_count = shown
	# The unit's own life is only how long it emits
	if unit.age + frames >= unit.life and shown > 0 and not unit.data.has("loop"):
		unit.life += frames
		unit.particle_count = count


func _cell(swarm: Dictionary, particle: Dictionary) -> Color:
	var columns := maxi(1, int(swarm["columns"]))
	var total := columns * maxi(1, int(swarm["rows"]))
	var number: int = particle.cell
	if swarm["cell_frames"] > 0.0:
		number += int(particle.age / swarm["cell_frames"])
	number %= total
	return Color(number % columns, number / columns, 0.0, 0.0)


func _particle(swarm: Dictionary, place: Transform3D, size: float) -> Dictionary:
	var from := Vector3.ZERO
	var outward := _random_direction()
	var model: Variant = _data["models"][int(swarm["mesh"])] if swarm["mesh"] >= 0.0 else null
	if model != null:
		var v: Array = model["v"]
		var at := randi() % (v.size() / 3) * 3
		from = Vector3(v[at], v[at + 1], v[at + 2])
	else:
		if swarm["shape"] in [5.0, 6.0, 9.0]:
			outward = Vector3(outward.x, 0.0, outward.z).normalized()
		from = outward * lerpf(swarm["radius_min"], swarm["radius_max"], randf())
	from *= Vector3(swarm["spread"][0], swarm["spread"][1], swarm["spread"][2])
	var direction := outward
	if swarm["aim"] < 1.0 or swarm["aim"] > 3.0:
		var angle := lerpf(swarm["angle_min"], swarm["angle_max"], randf())
		direction = Vector3(sin(angle), cos(angle), 0.0).rotated(Vector3.UP, randf() * TAU)
	var random := randf()
	var scale := Vector2(lerpf(swarm["size_min"][0], swarm["size_max"][0], random), lerpf(swarm["size_min"][1], swarm["size_max"][1], random))
	var growth := Vector2(lerpf(swarm["growth_min"][0], swarm["growth_max"][0], random),
			lerpf(swarm["growth_min"][1], swarm["growth_max"][1], random))
	if swarm["linked"]:
		scale.y = scale.x
		growth.y = growth.x
	return {
		"age": 0.0, "life": maxf(1.0, swarm["life"] + randf() * swarm["life_random"]),
		"position": place * from,
		"velocity": place.basis * direction * lerpf(swarm["speed_min"], swarm["speed_max"], randf()),
		"size": scale * Vector2(swarm["board"][0], swarm["board"][1]), "growth": growth,
		"roll": lerpf(swarm["roll_min"], swarm["roll_max"], randf()), "spin": lerpf(swarm["spin_min"], swarm["spin_max"], randf()),
		"cell": randi() if swarm["random_cell"] else 0,
	}


func _update_trail(unit: Unit, settings: Dictionary, t: float) -> void:
	var points := unit.trail
	points.insert(0, global_transform * unit.transform.origin)
	var most := int(settings["points"])
	if points.size() > most:
		points.resize(most)
	unit.trail = points
	var mesh: ImmediateMesh = (unit.node as MeshInstance3D).mesh
	mesh.clear_surfaces()
	if points.size() < 2 or points[0].distance_to(points[-1]) < 0.01:
		return
	var width: float = _value(settings["width"], t, unit.random) * unit.transform.basis.get_scale().x * global_basis.get_scale().x / 2.0
	var view := _camera_basis().z
	mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP)
	for i in points.size():
		var at := float(i) / (points.size() - 1)
		var along := points[maxi(0, i - 1)] - points[mini(points.size() - 1, i + 1)]
		var across := along.cross(view).normalized() * width * _along(settings["widths"], at, t, unit.random)
		var color := _color_along(settings["colors"], at, t, unit.random)
		for side: float in [0.0, 1.0]:
			mesh.surface_set_color(color)
			mesh.surface_set_uv(Vector2(at, side))
			mesh.surface_set_uv2(Vector2(at, side))
			mesh.surface_add_vertex(points[i] + across * (side * 2.0 - 1.0))
	mesh.surface_end()


## Between the head's, the middle's and the tail's.
func _along(values: Array, at: float, t: float, random: float) -> float:
	var from := 0 if at < 0.5 else 1
	return lerpf(_value(values[from], t, random), _value(values[from + 1], t, random), at * 2.0 - from)


func _color_along(colors: Array, at: float, t: float, random: float) -> Color:
	var from := 0 if at < 0.5 else 1
	return _color(colors[from], t, random).lerp(_color(colors[from + 1], t, random), at * 2.0 - from)


static func _random_direction() -> Vector3:
	var z := randf_range(-1.0, 1.0)
	return Vector3(sqrt(1.0 - z * z), 0.0, 0.0).rotated(Vector3.UP, randf() * TAU) + Vector3(0.0, z, 0.0)


static func _quad(extents: Array, pivot: Array) -> ArrayMesh:
	var key := "quad %s %s" % [extents, pivot]
	if not _meshes.has(key):
		var x: float = extents[0]
		var y: float = extents[1]
		var offset := Vector3(pivot[0], pivot[1], 0.0)
		_meshes[key] = _flat_mesh([Vector3(-x, y, 0.0) - offset, Vector3(x, y, 0.0) - offset, Vector3(-x, -y, 0.0) - offset,
				Vector3(x, -y, 0.0) - offset])
	return _meshes[key]


## A unit long, forward.
static func _stripe() -> ArrayMesh:
	if not _meshes.has("stripe"):
		_meshes["stripe"] = _flat_mesh([Vector3(-0.5, 0.0, 0.0), Vector3(-0.5, 0.0, 1.0), Vector3(0.5, 0.0, 0.0), Vector3(0.5, 0.0, 1.0)])
	return _meshes["stripe"]


static func _flat_mesh(corners: Array[Vector3]) -> ArrayMesh:
	return _array_mesh(PackedVector3Array(corners), PackedInt32Array([0, 1, 2, 2, 1, 3]),
			[PackedVector2Array([Vector2(0, 0), Vector2(1, 0), Vector2(0, 1), Vector2(1, 1)])], [0, 0, 0, 0], [])


func _mesh(draw: Dictionary) -> ArrayMesh:
	var key := "%s %s" % [_mesh_key, _data["units"].find_custom(func(u: Variant) -> bool: return u != null and u.get("draw") == draw)]
	if not _meshes.has(key):
		var source: Variant = draw["mesh"] if draw.has("mesh") else _data["models"][int(draw["model"])]
		if source == null:
			return null
		var vertices := PackedVector3Array()
		for i in range(0, source["v"].size(), 3):
			vertices.append(Vector3(source["v"][i], source["v"][i + 1], source["v"][i + 2]))
		var sets: Array[PackedVector2Array] = []
		for values: Array in source["uv"]:
			var uvs := PackedVector2Array()
			for i in range(0, values.size(), 2):
				uvs.append(Vector2(values[i], values[i + 1]))
			sets.append(uvs if not uvs.is_empty() else sets[0])
		# Which set each texture uses, then the warp
		var used := [0, 0, 0, 0]
		for i in draw["layers"].size():
			used[i] = int(draw["layers"][i]["uv"])
		if draw.has("warp"):
			used[3] = int(draw["warp"]["uv"])
		_meshes[key] = _array_mesh(vertices, PackedInt32Array(source["i"]), sets, used, source.get("a", []))
	return _meshes[key]


static func _array_mesh(vertices: PackedVector3Array, indices: PackedInt32Array, sets: Array, used: Array, alphas: Array) -> ArrayMesh:
	var uvs: Array = used.map(func(i: int) -> PackedVector2Array: return sets[i] if i < sets.size() else sets[0])
	var custom := PackedFloat32Array()
	var colors := PackedColorArray()
	for i in vertices.size():
		custom.append_array([uvs[2][i].x, uvs[2][i].y, uvs[3][i].x, uvs[3][i].y])
		colors.append(Color(1.0, 1.0, 1.0, alphas[i] if i < alphas.size() else 1.0))
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_INDEX] = indices
	arrays[Mesh.ARRAY_TEX_UV] = uvs[0]
	arrays[Mesh.ARRAY_TEX_UV2] = uvs[1]
	arrays[Mesh.ARRAY_CUSTOM0] = custom
	arrays[Mesh.ARRAY_COLOR] = colors
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {},
			Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
	return mesh


static func _vector(value: Variant, t: float, random: float, default: Vector3) -> Vector3:
	if value == null:
		return default
	var vector := default
	for i in value.size():
		if value[i] is not Array:
			vector[i] = value[i]
			continue
		# Each axis has its own random number, unless it's the same curve
		var same: bool = value[0] is Array and value[i] == value[0]
		vector[i] = _value(value[i], t, random if same else fposmod(random * (7.31 + i * 5.17), 1.0))
	return vector


static func _color(value: Variant, t: float, random: float) -> Color:
	if value == null:
		return Color.WHITE
	var color := _key_color(value["keys"], t)
	if value.size() > 1:
		var bright: float = _value(value.get("bright", 1.0), t, random)
		color.r *= bright * _value(value.get("r", 1.0), t, random)
		color.g *= bright * _value(value.get("g", 1.0), t, random)
		color.b *= bright * _value(value.get("b", 1.0), t, random)
		color.a *= _value(value.get("a", 1.0), t, random)
	return color


## [[frame, r, g, b, a], ...]
static func _key_color(keys: Array, t: float) -> Color:
	if keys.is_empty():
		return Color.WHITE
	var previous: Array = keys[0]
	for key: Array in keys:
		if key[0] >= t:
			var length: float = key[0] - previous[0]
			var at: float = (t - previous[0]) / length if length > 0.0 else 1.0
			return Color(previous[1], previous[2], previous[3], previous[4]).lerp(Color(key[1], key[2], key[3], key[4]), maxf(0.0, at))
		previous = key
	return Color(previous[1], previous[2], previous[3], previous[4])


## A number, or a curve: see curve() in tools/dl_vfxb.py. The random number (0 to 1) stays the same for the unit's whole life.
static func _value(curve: Variant, t: float, random: float) -> float:
	if curve is not Array:
		return curve
	match curve[0]:
		"random":
			if curve[4]:
				return curve[1] + (curve[2] if random < 0.5 else curve[3])
			return curve[1] + lerpf(curve[2], curve[3], random)
		"loop":
			var value: float = curve[1] + (curve[2] + lerpf(curve[5], curve[6], random)) * t
			return wrapf(value, curve[3], curve[4]) if curve[4] > curve[3] else value
		"ease":
			return _ease(curve, t, random)
		"keys":
			return _keys(curve[3], t)
	return 0.0


static func _ease(curve: Array, t: float, random: float) -> float:
	var length := maxf(0.001, curve[5])
	var start: float = curve[6] + curve[8] * random
	var end: float = curve[7] + curve[9] * random
	var at := _repeated(t - curve[4], length, int(curve[2]), int(curve[3]))
	var easing := int(curve[1])
	if easing == 0:
		return lerpf(start, end, at / length)
	if easing > 21:
		return lerpf(start, end, sin(PI * at / length))
	return Tween.interpolate_value(start, end - start, at, length, TRANSITIONS[(easing - 1) / 3], EASES[(easing - 1) % 3])


## What a curve does before and after its own length: 1 repeats, 2 goes back and forth, the others stay.
static func _repeated(t: float, length: float, before: int, after: int) -> float:
	match before if t < 0.0 else after:
		1:
			return fposmod(t, length)
		2:
			return pingpong(t, length)
	return clampf(t, 0.0, length)


static func _keys(keys: Array, t: float) -> float:
	var previous: Array = keys[0]
	if t <= previous[1]:
		return previous[2]
	for key: Array in keys:
		if key[1] >= t:
			var length: float = key[1] - previous[1]
			if length <= 0.0:
				return key[2]
			var at: float = (t - previous[1]) / length
			if previous[0] == 1.0:
				return lerpf(previous[2], key[2], at)
			# The tangents of both ends are in the first key
			var squared := at * at
			var cubed := squared * at
			return (2.0 * cubed - 3.0 * squared + 1.0) * previous[2] + (cubed - 2.0 * squared + at) * previous[3] \
					+ (3.0 * squared - 2.0 * cubed) * key[2] + (cubed - squared) * previous[4]
		previous = key
	return previous[2]
