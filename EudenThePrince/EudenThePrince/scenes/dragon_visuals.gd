extends "res://EudenThePrince/scenes/dl_model_sprite.gd"
## A dragon the Prince shapeshifts into (see prince_visuals.gd).

## The attacks last over 3 seconds: they're sped up to land about when the Prince's do (see AttackAnimations.cs).
const ATTACK_SPEED := 1.5

## Meshes to hide: the models have one for each state of their eyes.
@export var hidden_meshes: Array[StringName] = []


func _ready() -> void:
	super()
	for mesh in hidden_meshes:
		model.get_node("Skeleton3D/" + mesh).visible = false


## Plays the animation with this name, or the closest one (every "attack_..." is an attack).
func play_like(animation: StringName) -> void:
	if not animations.has_animation(animation) and animation.begins_with("attack"):
		animation = &"attack"
	if animation == &"powerup":
		animation = &"cast"
	if not animations.has_animation(animation):
		return
	animations.stop(true)
	animations.play(animation, -1, ATTACK_SPEED if animation in [&"attack", &"ultimate"] else 1.0)
