extends "res://EudenThePrince/scenes/dl_model_sprite.gd"
## A dragon the Prince shapeshifts into (see prince_visuals.gd).

## The attacks last over 3 seconds: they're sped up to land about when the Prince's do (see AttackAnimations.cs).
const ATTACK_SPEED := 1.5

## The animations of single dragons' abilities. The others attack instead: Chronos Nyx can use any of them.
const ABILITIES: Array[StringName] = [
	&"fire_breath", &"thunder_bolt", &"killer_shadow", &"gold_fumble", &"primal_sweep", &"celestial_skewer", &"angelic_jab",
]

## Meshes to hide: the models have one for each state of their eyes.
@export var hidden_meshes: Array[StringName] = []


func _ready() -> void:
	super()
	for mesh in hidden_meshes:
		model.get_node("Skeleton3D/" + mesh).visible = false


## Plays the animation with this name, or the closest one (every "attack_..." is an attack).
func play_like(animation: StringName) -> void:
	if not animations.has_animation(animation) and (animation.begins_with("attack") or animation in ABILITIES):
		animation = &"attack"
	if animation == &"powerup":
		animation = &"cast"
	if not animations.has_animation(animation):
		return
	animations.stop(true)
	animations.play(animation, -1, ATTACK_SPEED if animation in [&"attack", &"ultimate"] else 1.0)


## Seconds until its ultimate is over. 0 when it isn't playing it.
func ultimate_time_left() -> float:
	if animations.current_animation != &"ultimate":
		return 0.0
	return (animations.current_animation_length - animations.current_animation_position) / animations.get_playing_speed()
