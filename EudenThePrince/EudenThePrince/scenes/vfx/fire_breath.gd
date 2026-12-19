extends Node2D
## Flames from a dragon's mouth to its target. Follows the animation rather than a timer: the head moves while it breathes.

## When the head faces the enemies in Brunhilda's animation. It then turns away, still breathing.
const FROM := 0.9
const TO := 1.25
## The same for the dragons that don't have it (Chronos Nyx), since the start.
const OTHER_FROM := 0.75
const OTHER_TO := 1.1
## Seconds the flames take to reach the target.
const TRAVEL := 0.25
## In case the animation is interrupted.
const TIMEOUT := 3.0

var _dragon: Sprite2D
var _target: Vector2
var _time := 0.0
var _started := false

@onready var emitters: Array[Node] = find_children("*", "CPUParticles2D")


## To call before adding it to the tree. The target's position is global.
func setup(dragon: Sprite2D, target: Vector2) -> void:
	_dragon = dragon
	_target = target


func _process(delta: float) -> void:
	_time += delta
	var breathing := is_instance_valid(_dragon) and _dragon.is_inside_tree() and _is_breathing()
	if breathing:
		_aim()
	elif _started or _time > TIMEOUT:
		_finish()
		return
	if breathing and not _started:
		_started = true
		for emitter: CPUParticles2D in emitters:
			emitter.emitting = true


func _is_breathing() -> bool:
	var animations: AnimationPlayer = _dragon.animations
	if animations.current_animation == &"fire_breath":
		var at := animations.current_animation_position
		return at >= FROM and at <= TO
	return not animations.has_animation(&"fire_breath") and _time >= OTHER_FROM and _time <= OTHER_TO


func _aim() -> void:
	var mouth := to_local(_dragon.mouth_position())
	var path := to_local(_target) - mouth
	for emitter: CPUParticles2D in emitters:
		emitter.position = mouth
		emitter.direction = path.normalized()
		# Some are slower than others, or they'd all be in the same place
		emitter.initial_velocity_max = path.length() / TRAVEL
		emitter.initial_velocity_min = emitter.initial_velocity_max * 0.8


func _finish() -> void:
	set_process(false)
	var longest := 0.0
	for emitter: CPUParticles2D in emitters:
		emitter.emitting = false
		longest = maxf(longest, emitter.lifetime)
	get_tree().create_timer(longest).timeout.connect(queue_free)
