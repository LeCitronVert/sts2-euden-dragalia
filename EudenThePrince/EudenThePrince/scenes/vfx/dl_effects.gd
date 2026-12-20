extends Sprite2D
## The effects of a model's animations, as in Dragalia Lost: slashes, projectiles, explosions...
##
## Made by the model itself (see dl_model_sprite.gd). effects/<its animation library>.json lists what each animation starts
## (made by tools/import_dl_effects.py). They follow the animation's position rather than a timer, so they stay in time with it
## whatever its speed, and stop with it.
## Drawn in their own viewport, seen by the same camera as the model but reaching up to the enemies.

const Effect := preload("res://EudenThePrince/scenes/vfx/dl_effect.gd")
const PREMULTIPLIED := preload("res://EudenThePrince/shaders/dl_effects_sprite.gdshader")

## What's seen around the model's feet, in the game's pixels. It faces the right.
const AREA := Rect2(-700.0, -900.0, 2200.0, 1250.0)
## Of the viewport, compared to the screen: effects are blurry enough.
const RESOLUTION := 0.75

## Where the enemies are when nobody said, from the model's feet, in the game's pixels.
const DEFAULT_TARGET := Vector2(800.0, -130.0)

## Which way the effects around the model go, in degrees: 0 is to the camera, 90 to the right. The model is turned to 30, for its
## face to be seen, but a slash or a beam has to go to the enemies.
const DIRECTION := 65.0
## Dragalia Lost's axes are mirrored compared to Godot's.
const MIRROR := Vector3(-1.0, 1.0, 1.0)

## Of all the effects, compared to the models. They were made for a camera that's much further away.
const SIZE := 0.5
## On top of it, for those that would still cover most of the fight.
const SIZES := {
	"EFF_AXE_020400_001": 0.8,
	"EFF_AXE_04s0301_006": 0.4,
	"EFF_BOW_030204_002": 0.85,
	"EFF_BOW_04s0101_001": 0.65,
	"EFF_BOW_04s0102_001": 0.55,
	"EFF_BOW_04s0203_006": 0.6,
	"EFF_CAN_04s0205_001": 0.4,
	"EFF_CMN_IN_000": 0.7,
	"EFF_CMN_IN_001": 0.7,
	"EFF_DAG_030400_001": 0.65,
	"EFF_DAG_04s0303_ate_002": 0.8,
	"EFF_DAG_04s0305_003": 0.8,
	"EFF_DRG_21002201_004": 0.65,
	"EFF_DRG_21013101_002": 0.75,
	"EFF_DRG_21013201_002": 0.6,
	"EFF_DRG_21013201_003": 0.7,
	"EFF_DRG_21015401_002": 0.55,
	"EFF_DRG_21015401_smon_003": 0.5,
	"EFF_DRG_21016301_002": 0.5,
	"EFF_DRG_21016301_004": 0.6,
	"EFF_DRG_21016401_002": 0.8,
	"EFF_DRG_21017301_002": 0.75,
	"EFF_DRG_21017301_003": 0.6,
	"EFF_GUN_04s0002_002": 0.28,
	"EFF_GUN_04s0101_003": 0.85,
	"EFF_KAT_03s0001_001": 0.6,
	"EFF_KAT_04s0003_002": 0.4,
	"EFF_LAN_04s0101_002": 0.5,
	"EFF_LAN_04s0105_001": 0.55,
	"EFF_LAN_04s0404_002": 0.65,
	"EFF_ROD_040204_001": 0.55,
	"EFF_ROD_04s0301_001": 0.65,
	"EFF_ROD_04s0405_001": 0.45,
	"EFF_ROD_04s0405_002": 0.35,
	"EFF_SWD_04s0002_002": 0.6,
	"EFF_SWD_04s0201_001": 0.8,
	"EFF_SWD_04s0203_003": 0.4,
	"EFF_SWD_04s0304_001": 0.45,
	"EFF_SWD_04s0304_002": 0.7,
	"EFF_SWD_04s0304_006": 0.6,
}
## Those around the model shrink towards this height, in meters: at its feet, slashes would end up around its ankles.
const SHRINK_HEIGHT := 0.25

## Seconds a projectile takes to reach the enemies.
const TRAVEL := 0.2
## The same, from the sky.
const FALL := 0.25

## Effects that don't show, for when something else does it better.
var without: Array = []

var _model: Sprite2D
## The game's pixels for one of the model's, and where this is in it.
var _pixel: Vector2
var _place_in_model := Transform2D.IDENTITY
var _table: Dictionary
var _viewport: SubViewport
var _camera: Camera3D
var _pending: Array = []
var _animation := &""
var _position := 0.0
## Effects that move: {effect, spawn, from, to, time}
var _moving: Array[Dictionary] = []
## Those that stop with the animation.
var _lasting: Array[Dictionary] = []
var _target := DEFAULT_TARGET
var _target_feet := Vector2(DEFAULT_TARGET.x, 0.0)


## Null if none of the model's animations has effects.
static func create(model: Sprite2D) -> Sprite2D:
	var library: AnimationLibrary = model.animations.get_animation_library(&"")
	var path := "res://EudenThePrince/effects/%s.json" % library.resource_path.get_file().get_basename()
	if not ResourceLoader.exists(path):
		return null
	var effects := new()
	effects.name = "Effects"
	effects._model = model
	effects._pixel = model.scale.abs()
	effects._table = (load(path) as JSON).data
	return effects


func _ready() -> void:
	visible = false
	set_process(false)
	_model.animations.animation_started.connect(_on_animation_started)


# Only once it's needed
func _make_viewport() -> void:
	material = ShaderMaterial.new()
	material.shader = PREMULTIPLIED
	var model_camera: Camera3D = _model.get_node("Viewport/Camera")
	var feet: Vector2 = _model.feet_position()
	# The model's own pixels
	var area := Rect2(feet + AREA.position / _pixel, AREA.size / _pixel)

	_viewport = SubViewport.new()
	_viewport.own_world_3d = true
	_viewport.transparent_bg = true
	_viewport.handle_input_locally = false
	_viewport.size = Vector2i(AREA.size * RESOLUTION)
	_viewport.render_target_update_mode = SubViewport.UPDATE_DISABLED
	_place_in_model = Transform2D(0.0, area.size / Vector2(_viewport.size), 0.0, area.get_center())
	_camera = Camera3D.new()
	_camera.transform = model_camera.transform
	_camera.environment = model_camera.environment
	_camera.near = 0.5
	_camera.far = 60.0
	# The same view as the model's camera, cut out elsewhere
	var pixel: float = 2.0 * _camera.near * tan(deg_to_rad(model_camera.fov) / 2.0) / _model.viewport.size.y
	_camera.projection = Camera3D.PROJECTION_FRUSTUM
	_camera.size = area.size.y * pixel
	_camera.frustum_offset = Vector2(area.get_center().x, -area.get_center().y) * pixel
	_viewport.add_child(_camera)
	add_child(_viewport)
	texture = _viewport.get_texture()


## Who the next effects are for: their middle and their feet, in global coordinates. They're drawn in this layer from now on.
func aim(middle: Vector2, feet: Vector2, layer: Node) -> void:
	var origin: Vector2 = _model.feet_position()
	_target = (_model.to_local(middle) - origin) * _pixel
	_target_feet = (_model.to_local(feet) - origin) * _pixel
	if get_parent() != layer:
		if get_parent() == _model:
			_model.tree_exiting.connect(queue_free)
		reparent(layer)


func _on_animation_started(animation: StringName) -> void:
	_stop_lasting()
	_animation = animation
	_position = 0.0
	_pending = (_table.get(String(animation), []) as Array).duplicate() if _model.has_effects() else []
	_pending = _pending.filter(func(spawn: Dictionary) -> bool: return not without.has(spawn["effect"]))
	if not _pending.is_empty():
		if _viewport == null:
			_make_viewport()
		_viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		visible = true
		set_process(true)


func _process(delta: float) -> void:
	global_transform = _model.global_transform * _place_in_model
	var animations: AnimationPlayer = _model.animations
	if animations.current_animation == _animation:
		_position = animations.current_animation_position
		while not _pending.is_empty() and _pending[0]["at"] <= _position:
			_spawn(_pending.pop_front())
	else:
		_pending.clear()
		_stop_lasting()
	for lasting in _lasting:
		if lasting.has("until") and _position >= lasting["until"]:
			lasting["effect"].stop()
	_lasting = _lasting.filter(func(l: Dictionary) -> bool: return is_instance_valid(l["effect"]) and _position < l.get("until", INF))
	_move(delta)

	var playing := 0
	for node in _viewport.get_children():
		if node is Effect and not node.is_queued_for_deletion():
			node.advance(delta)
			playing += 1
	if playing == 0 and _pending.is_empty():
		_viewport.render_target_update_mode = SubViewport.UPDATE_DISABLED
		visible = false
		set_process(false)


func _stop_lasting() -> void:
	for lasting in _lasting:
		if is_instance_valid(lasting["effect"]):
			lasting["effect"].stop()
	_lasting.clear()


func _spawn(spawn: Dictionary) -> void:
	var effect := _start(spawn["effect"], int(spawn["trigger"]), spawn.get("speed", 1.0) * _model.animations.get_playing_speed())
	if effect == null:
		return
	var offset := _vector(spawn["offset"]) * MIRROR
	var moving := { "effect": effect, "spawn": spawn }
	match spawn["place"]:
		"shot":
			moving["from"] = _bone(spawn["bone"]).origin if spawn.has("bone") else _owner() * offset
			moving["to"] = _at(_target)
			moving["duration"] = TRAVEL
		"sky":
			var ground := _at(_target_feet)
			moving["to"] = ground + Vector3(offset.x, 0.0, offset.z) * 0.3
			moving["from"] = moving["to"] + Vector3(-1.0, offset.y, 0.0)
			moving["duration"] = FALL
		"target":
			effect.transform = Transform3D(_towards() * Basis.from_scale(MIRROR * _size(spawn)), _at(_target_feet) + offset)
		_:
			effect.transform = _place(spawn)
			if spawn.get("follows", false):
				_moving.append(moving)
	if moving.has("to"):
		moving["time"] = 0.0
		effect.transform = Transform3D(_looking(moving["to"] - moving["from"]) * Basis.from_scale(MIRROR * _size(spawn)), moving["from"])
		_moving.append(moving)
	else:
		var lasting := { "effect": effect }
		if spawn.has("lasts"):
			lasting["until"] = spawn["at"] + spawn["lasts"]
		_lasting.append(lasting)


func _start(effect_name: String, trigger: int, speed: float) -> Effect:
	if Effect.read(effect_name).is_empty():
		return null
	var effect := Effect.new()
	_viewport.add_child(effect)
	effect.ground = minf(_model.model.global_position.y, _at(_target_feet).y) - 0.05
	effect.setup(effect_name, trigger)
	effect.speed = speed
	return effect


func _move(delta: float) -> void:
	var still: Array[Dictionary] = []
	for moving in _moving:
		var effect: Variant = moving["effect"]
		if not is_instance_valid(effect):
			continue
		if not moving.has("to"):
			if _model.animations.current_animation == _animation:
				effect.transform = _place(moving["spawn"])
				still.append(moving)
			continue
		moving["time"] += delta
		var at: float = minf(1.0, moving["time"] / moving["duration"])
		effect.position = moving["from"].lerp(moving["to"], at)
		if at < 1.0:
			still.append(moving)
			continue
		effect.stop()
		if moving["spawn"].has("hit"):
			var hit: Dictionary = moving["spawn"]["hit"]
			var burst := _start(hit["effect"], int(hit["trigger"]), effect.speed)
			if burst != null:
				burst.transform = Transform3D(_towards() * Basis.from_scale(MIRROR * _size(hit)), moving["to"])
				_lasting.append({ "effect": burst })
	_moving = still


static func _size(spawn: Dictionary) -> float:
	return SIZE * SIZES.get(spawn["effect"], 1.0)


## Where an effect of the model itself is now.
func _place(spawn: Dictionary) -> Transform3D:
	var size := _size(spawn)
	var offset := _vector(spawn["offset"]) * MIRROR
	var turn := _vector(spawn.get("turn", [0.0, 0.0, 0.0])) * Vector3(1.0, -1.0, -1.0) * PI / 180.0
	var local := Transform3D(Basis.from_euler(turn) * Basis.from_scale(MIRROR * size * spawn.get("scale", 1.0)), offset)
	if spawn["place"] != "bone":
		if spawn["place"] != "ground":
			local.origin.y += maxf(0.0, SHRINK_HEIGHT - offset.y) * (1.0 - size)
		return _owner() * local
	var bone := _bone(spawn["bone"])
	if not spawn["turns"]:
		bone.basis = _owner().basis
	return bone * local


## Where the model is, on the ground, and turned to the enemies. Animations move its root, not the model.
func _owner() -> Transform3D:
	var root := _bone("jRoot").origin
	return Transform3D(_towards(), Vector3(root.x, _model.model.global_position.y, root.z))


func _towards() -> Basis:
	return Basis(Vector3.UP, deg_to_rad(DIRECTION))


## With its Z axis along the way.
func _looking(way: Vector3) -> Basis:
	var up := Vector3.UP if absf(way.normalized().y) < 0.99 else Vector3.RIGHT
	return Basis.looking_at(way, up, true)


func _bone(bone_name: String) -> Transform3D:
	var skeleton: Skeleton3D = _model.skeleton
	var bone := skeleton.find_bone(bone_name)
	if bone < 0:
		# The muzzle, which is the weapon's, and those that only some models have
		bone = maxi(0, skeleton.find_bone("jWeaponR"))
	var pose := skeleton.global_transform * skeleton.get_bone_global_pose(bone)
	return Transform3D(pose.basis.orthonormalized(), pose.origin)


## The point of the model's plane that's seen there, in the game's pixels from its feet.
func _at(from_feet: Vector2) -> Vector3:
	var model_camera: Camera3D = _model.get_node("Viewport/Camera")
	var pixel: Vector2 = _model.feet_position() + from_feet / _pixel + Vector2(_model.viewport.size) / 2.0
	var distance := model_camera.global_position.z
	return model_camera.project_position(pixel, distance)


static func _vector(values: Array) -> Vector3:
	return Vector3(values[0], values[1], values[2])
