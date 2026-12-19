extends Node2D
## Flames bursting on an enemy. Frees itself.

const FLASH := 0.22

@onready var flash: Sprite2D = $Flash


func _ready() -> void:
	var longest := 0.0
	for emitter: CPUParticles2D in find_children("*", "CPUParticles2D"):
		emitter.emitting = true
		longest = maxf(longest, emitter.lifetime)

	flash.rotation = randf() * TAU
	var size := flash.scale
	flash.scale = size * 0.4
	var tween := create_tween().set_parallel()
	tween.tween_property(flash, "scale", size, FLASH).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	tween.tween_property(flash, "modulate:a", 0.0, FLASH).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	# Explosive emitters still take a whole lifetime to be done
	get_tree().create_timer(longest * 2.0).timeout.connect(queue_free)
