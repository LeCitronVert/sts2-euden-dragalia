extends Node2D
## The Prince at the merchant's: he idles, strolls to one side, idles, turns around, and so on back and forth.
## Expects Visuals (prince_model.tscn), with "merchant" (his idle here) as default animation.

## How far he goes to each side.
@export var reach := 200.0
## Seconds between two moves.
@export var idle_time := 4.2
## Where he faces when he goes right, from the camera. The opposite when he goes left.
@export var facing_degrees := 60.0

## Twice the animation, at about the speed of its steps for the default reach.
const STROLL_TIME := 2.1
const TURN_TIME := 0.97
## The part of it when his body turns.
const BODY_TURN_TIME := 0.55

@onready var _visuals: Sprite2D = $Visuals

var _cycle: Tween


func _ready() -> void:
	var right := deg_to_rad(facing_degrees)
	position.x = -reach
	_visuals.model.rotation.y = right
	_visuals.animations.animation_started.connect(_on_animation_started)

	_cycle = create_tween().set_loops()
	_stroll_to(reach)
	# He turns the way the animation's steps go: his back to us first, then his face
	_turn(right, TAU - right)
	_stroll_to(-reach)
	_turn(-right, right)


func _stroll_to(x: float) -> void:
	_cycle.tween_interval(idle_time)
	_cycle.tween_callback(_play.bind(&"stroll"))
	_cycle.tween_property(self, "position:x", x, STROLL_TIME)
	_cycle.tween_callback(_play.bind(&"merchant"))


func _turn(from: float, to: float) -> void:
	_cycle.tween_interval(idle_time)
	_cycle.tween_callback(_play.bind(&"turn_around"))
	_cycle.tween_method(_face, from, to, BODY_TURN_TIME).set_trans(Tween.TRANS_SINE)
	_cycle.tween_interval(TURN_TIME - BODY_TURN_TIME)


func _play(animation: StringName) -> void:
	_visuals.animations.play(animation)


func _face(angle: float) -> void:
	_visuals.model.rotation.y = angle


# If the run is abandoned here, he falls where he is.
func _on_animation_started(animation: StringName) -> void:
	if animation == &"die":
		_cycle.kill()
