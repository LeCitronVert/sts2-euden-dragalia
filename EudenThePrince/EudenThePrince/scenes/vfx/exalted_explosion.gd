extends Node2D
## Exalted Glory's explosion on the Architect (Visuals/StrifeFinaleInterop.cs): it starts with nothing, grows with the colour of
## each ally (add_color), then goes off in all of them at once (burst).

## Of the whole thing, in pixels, with one colour and for each other one.
const FIRST_SIZE := 150.0
const SIZE_PER_COLOR := 55.0
const TRAVEL := 0.16
const FIRE := preload("res://EudenThePrince/shaders/exalted_explosion.gdshader")
## Of the glow texture.
const GLOW := 256.0

var _colors: Array[Color] = []
var _layers: Array[Sprite2D] = []
var _core: Sprite2D
var _time := 0.0
var _size := 0.0
var _resize: Tween


static func _glow(color: Color, additive := true, ring := false) -> Sprite2D:
	var gradient := Gradient.new()
	if ring:
		gradient.offsets = PackedFloat32Array([0.0, 0.72, 0.88, 1.0])
		gradient.colors = PackedColorArray([Color(1, 1, 1, 0), Color(1, 1, 1, 0.08), Color.WHITE, Color(1, 1, 1, 0)])
	else:
		gradient.offsets = PackedFloat32Array([0.0, 0.3, 0.65, 1.0])
		gradient.colors = PackedColorArray([Color.WHITE, Color(1, 1, 1, 0.75), Color(1, 1, 1, 0.2), Color(1, 1, 1, 0)])
	var texture := GradientTexture2D.new()
	texture.width = int(GLOW)
	texture.height = int(GLOW)
	texture.fill = GradientTexture2D.FILL_RADIAL
	texture.fill_from = Vector2(0.5, 0.5)
	texture.fill_to = Vector2(1.0, 0.5)
	texture.gradient = gradient
	var sprite := Sprite2D.new()
	sprite.texture = texture
	sprite.modulate = color
	if additive:
		sprite.material = CanvasItemMaterial.new()
		sprite.material.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	return sprite


## A ball of fire of that colour. Not additive: several would turn white.
func _fire(color: Color) -> Sprite2D:
	var sprite := _glow(color, false)
	sprite.material = ShaderMaterial.new()
	sprite.material.shader = FIRE
	sprite.material.set_shader_parameter(&"seed", randf())
	return sprite


## A colour comes from there (global) and joins.
func add_color(color: Color, from: Vector2) -> void:
	var ball := _glow(color.lightened(0.3))
	add_child(ball)
	ball.global_position = from
	ball.scale = Vector2(0.45, 0.3)
	ball.rotation = (global_position - from).angle()
	var trail := Line2D.new()
	trail.width = 34.0
	trail.default_color = color
	trail.width_curve = Curve.new()
	trail.width_curve.add_point(Vector2(0.0, 0.0))
	trail.width_curve.add_point(Vector2(1.0, 1.0))
	trail.material = ball.material
	trail.points = PackedVector2Array([to_local(from), to_local(from)])
	add_child(trail)

	var tween := create_tween()
	tween.tween_method(func(t: float) -> void:
		ball.position = to_local(from).lerp(Vector2.ZERO, t)
		trail.set_point_position(1, ball.position), 0.0, 1.0, TRAVEL)
	tween.tween_callback(_join.bind(color))
	tween.tween_callback(ball.queue_free)
	tween.tween_property(trail, "modulate:a", 0.0, 0.25)
	tween.tween_callback(trail.queue_free)


func _join(color: Color) -> void:
	_colors.append(color)
	var layer := _fire(Color(color, 0.9))
	layer.scale = Vector2.ZERO
	add_child(layer)
	_layers.append(layer)
	if _core == null:
		_core = _glow(Color(1, 1, 1, 0.6))
		_core.scale = Vector2.ZERO
		add_child(_core)
	move_child(_core, -1)
	if _resize != null:
		_resize.kill()
	_resize = create_tween()
	_resize.tween_property(self, "_size", FIRST_SIZE + SIZE_PER_COLOR * (_colors.size() - 1), 0.3).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	_wave(color, _colors.size() * 60.0 + 260.0, 0.35, 0.0)
	_sparks(color, 18, 420.0)


func _process(delta: float) -> void:
	_time += delta
	for i in _layers.size():
		# Around each other, every colour seen
		var angle := _time * 5.0 + TAU * i / _layers.size()
		_layers[i].position = Vector2.from_angle(angle) * _size * (0.42 if _layers.size() > 1 else 0.0)
		_layers[i].scale = Vector2.ONE * _size * (1.7 + 0.15 * sin(_time * 23.0 + i * 2.0)) / GLOW
	if _core != null:
		_core.scale = Vector2.ONE * _size * (0.55 + 0.1 * sin(_time * 31.0)) / GLOW


## Goes off, then is gone. With one more colour: the one who sets it off.
func burst(last: Color) -> void:
	_colors.append(last)
	set_process(false)
	if _resize != null:
		_resize.kill()
	var flash := _glow(Color.WHITE)
	add_child(flash)
	flash.scale = Vector2.ONE * _size / GLOW
	var out := create_tween().set_parallel()
	out.tween_property(flash, "scale", Vector2.ONE * 800.0 / GLOW, 0.12).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	out.tween_property(flash, "modulate:a", 0.0, 0.22).set_delay(0.06)
	for node: Sprite2D in _layers + [_core]:
		if node != null:
			out.tween_property(node, "modulate:a", 0.0, 0.2)
	for i in _colors.size():
		var color := _colors[i]
		var way := Vector2.from_angle(TAU * i / _colors.size() - PI / 2.0)
		var cloud := _fire(Color(color, 0.95))
		add_child(cloud)
		cloud.scale = Vector2.ONE * _size / GLOW
		out.tween_property(cloud, "position", way * 210.0, 0.5).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
		out.tween_property(cloud, "scale", Vector2.ONE * 700.0 / GLOW, 0.5).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
		out.tween_property(cloud, "modulate:a", 0.0, 0.5).set_delay(0.3)
		_wave(color, 700.0 + i * 130.0, 0.6, i * 0.05)
		_sparks(color, 40, 1100.0)
	out.chain().tween_interval(0.5)
	out.chain().tween_callback(queue_free)


func _wave(color: Color, size: float, time: float, delay: float) -> void:
	var ring := _glow(color, true, true)
	ring.scale = Vector2.ZERO
	add_child(ring)
	var tween := create_tween().set_parallel()
	tween.tween_property(ring, "scale", Vector2.ONE * size / GLOW, time).set_trans(Tween.TRANS_QUART).set_ease(Tween.EASE_OUT).set_delay(delay)
	tween.tween_property(ring, "modulate:a", 0.0, time).set_delay(delay)
	tween.chain().tween_callback(ring.queue_free)


func _sparks(color: Color, amount: int, speed: float) -> void:
	var sparks := CPUParticles2D.new()
	sparks.material = CanvasItemMaterial.new()
	sparks.material.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	sparks.amount = amount
	sparks.one_shot = true
	sparks.explosiveness = 1.0
	sparks.lifetime = 0.6
	sparks.spread = 180.0
	sparks.gravity = Vector2.ZERO
	sparks.initial_velocity_min = speed * 0.3
	sparks.initial_velocity_max = speed
	sparks.damping_min = speed
	sparks.damping_max = speed * 1.5
	sparks.scale_amount_min = 4.0
	sparks.scale_amount_max = 10.0
	sparks.color = color.lightened(0.25)
	var fade := Curve.new()
	fade.add_point(Vector2(0.0, 1.0))
	fade.add_point(Vector2(1.0, 0.0))
	sparks.scale_amount_curve = fade
	add_child(sparks)
	sparks.finished.connect(sparks.queue_free)
	sparks.emitting = true
