extends "res://EudenThePrince/scenes/dl_model_sprite.gd"
## The Prince. Animations play on his AnimationPlayer (BaseLib finds it and plays them by trigger name).
## While shapeshifted he's hidden, and the dragon shown in his place plays the same animations.

## Where each of the texture's expressions is, from the default one (same numbers as in the dl-model viewer).
const FACES := {
	1: Vector2(2, -1), 2: Vector2(0, 0), 3: Vector2(1, 0), 4: Vector2(2, 0), 5: Vector2(3, 0),
	6: Vector2(0, 1), 7: Vector2(1, 1), 8: Vector2(2, 1), 9: Vector2(3, 1),
}
const DEFAULT_FACE := 2
## Expression during an animation, when it isn't the default one.
const ANIMATION_FACES := { &"hit": 5, &"hit_heavy": 5, &"die": 5 }

## What he holds: the nodes of his hands to show. Other classes' are the Battleworn ones.
const SWORD: Array[String] = ["WeaponR/Sword"]
const BLADE: Array[String] = ["WeaponR/Blade", "WeaponL/Sheath"]
const DAGGERS: Array[String] = ["WeaponR/Dagger", "WeaponL/Dagger"]
const AXE: Array[String] = ["WeaponR/Axe"]
const BOW: Array[String] = ["WeaponR/Bow"]
const WAND: Array[String] = ["WeaponR/Wand"]
const STAFF: Array[String] = ["WeaponR/Staff"]
const LANCE: Array[String] = ["WeaponR/Lance"]
const MANACASTER: Array[String] = ["WeaponR/Manacaster"]
## Weapon during an animation, when it isn't a sword's (see tools/import_dl_animations.py).
const ANIMATION_WEAPONS := {
	&"combustion_slash": BLADE,
	&"shadow_weaver": DAGGERS,
	&"silent_reaper": DAGGERS,
	&"renegade_dragonfall": DAGGERS,
	&"tornado_bash": AXE,
	&"counter_fang": AXE,
	&"radiant_bonds": BOW,
	&"bolt_of_light": BOW,
	&"celestial_prayer": WAND,
	&"twilight_crown": WAND,
	&"elder_cure": STAFF,
	&"sorrows_requiem": STAFF,
	&"bon_appetit": BLADE,
	&"pom_pom_pump": LANCE,
	&"snappy_selfie": LANCE,
	&"clemens_punishment": LANCE,
	&"dragons_claw": LANCE,
	&"loves_liberation": BOW,
	&"loves_liberation_fast": BOW,
	&"blazing_retreat": BOW,
	&"onmyoji_incantation": WAND,
	&"drive_buster": MANACASTER,
	&"carbunculus_balletto": MANACASTER,
	&"lightstream_shot": MANACASTER,
	&"ravens_ridicule": BLADE,
	&"lethal_stratagem": BLADE,
	&"sacred_blade": BLADE,
	&"imperial_castling": BLADE,
	&"faerie_punishment": DAGGERS,
	&"victoria_strategy": DAGGERS,
	&"dragonbrood_demonspear": LANCE,
	&"butterfly_kiss": BOW,
	&"sanctus_arrow": BOW,
	&"graceful_bullet": MANACASTER,
}

## Textures of the weapons whose files don't name theirs, by mesh. Not looked up from the model's path: it's empty in game.
const WEAPON_TEXTURES := {
	&"mKatana": preload("res://EudenThePrince/models/weapons/w302001_01.png"),
	&"mSaya": preload("res://EudenThePrince/models/weapons/w302001_02.png"),
}

const FADE := 0.2

@export var shows_sword := true

var _face_materials: Array[ShaderMaterial] = []
var _dragon: Sprite2D
var _fade: Tween


func _ready() -> void:
	super()
	_hold(SWORD)
	animations.current_animation_changed.connect(_on_animation_changed)
	animations.animation_started.connect(_on_animation_started)


func set_face(face: int) -> void:
	for material in _face_materials:
		material.set_shader_parameter(&"uv_offset", FACES[face] * 0.25)


func _hold(weapon: Array) -> void:
	for hand: String in ["WeaponR", "WeaponL"]:
		for node: Node3D in skeleton.get_node(hand).get_children():
			node.visible = weapon.has("%s/%s" % [hand, node.name])
	if not shows_sword:
		skeleton.get_node(SWORD[0]).visible = false


## Shows a dragon (a scene with dragon_visuals.gd) in the Prince's place, until revert(). At once, or with a fade.
func shapeshift(dragon_scene: PackedScene, at_once: bool) -> void:
	_remove_dragon()
	_dragon = dragon_scene.instantiate()
	add_child(_dragon)
	# At its own size, standing where the Prince stands. The game mirrors him when he faces left (Surrounded): so is the dragon
	_dragon.scale /= scale.abs()
	_dragon.position = feet_position() - _dragon.feet_position() * _dragon.scale
	_dragon.animations.play(&"shapeshift")
	if at_once:
		self_modulate.a = 0.0
	else:
		_dragon.modulate.a = 0.0
		_fade_to(0.0, 1.0)


## Another of his models (an imported .fbx) from now on, in the middle of whatever animation he's playing.
func change_model(scene: PackedScene) -> void:
	var old_model := model
	var old_skeleton := skeleton
	model = scene.instantiate()
	model.transform = old_model.transform
	viewport.remove_child(old_model)
	viewport.add_child(model)
	skeleton = model.find_children("*", "Skeleton3D", true, false)[0]
	_face_materials.clear()
	for mesh: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
		_apply_materials(mesh)
	for hand: String in ["WeaponR", "WeaponL"]:
		var attachment: BoneAttachment3D = old_skeleton.get_node(hand)
		var bone := attachment.bone_name
		attachment.owner = null
		old_skeleton.remove_child(attachment)
		skeleton.add_child(attachment)
		attachment.bone_name = bone
	old_model.queue_free()
	animations.root_node = animations.get_path_to(skeleton.get_parent())
	set_face(ANIMATION_FACES.get(animations.current_animation, DEFAULT_FACE))


## The dragon shown in his place. Null when there's none.
func current_dragon() -> Sprite2D:
	return _dragon


# The dragon has its own.
func has_effects() -> bool:
	return _dragon == null


## Seconds until the dragon's ultimate is over. 0 when there's none.
func ultimate_time_left() -> float:
	return _dragon.ultimate_time_left() if _dragon != null else 0.0


## Back to the Prince, once the dragon's ultimate is over: it may be the attack that ends the fight.
func revert(at_once := false) -> void:
	if _dragon == null:
		return
	if not at_once and ultimate_time_left() > 0.0:
		var dragon := _dragon
		await dragon.animations.animation_finished
		if _dragon != dragon:
			return
	_fade_to(1.0, 0.0)
	_fade.chain().tween_callback(_remove_dragon)


## Plays his victory animation and keeps the pose, once what he or the dragon is doing (likely the final blow) is over.
func celebrate() -> void:
	if ultimate_time_left() > 0.0:
		await _dragon.animations.animation_finished
	elif animations.is_playing() and animations.current_animation != default_animation:
		await animations.animation_finished
	animations.play(&"victory")


func _fade_to(prince_alpha: float, dragon_alpha: float) -> void:
	if _fade != null:
		_fade.kill()
	_fade = create_tween().set_parallel()
	_fade.tween_property(self, "self_modulate:a", prince_alpha, FADE)
	_fade.tween_property(_dragon, "modulate:a", dragon_alpha, FADE)


func _remove_dragon() -> void:
	if _fade != null:
		_fade.kill()
		_fade = null
	if _dragon != null:
		_dragon.queue_free()
		_dragon = null
	self_modulate.a = 1.0


func _missing_texture(mesh_name: StringName) -> Texture2D:
	return WEAPON_TEXTURES[mesh_name] if WEAPON_TEXTURES.has(mesh_name) else super(mesh_name)


func _on_material_applied(material_name: String, material: ShaderMaterial) -> void:
	if material_name in ["mtEyeCH", "mtMouthCH"]:
		_face_materials.append(material)


func _on_animation_finished(animation: StringName) -> void:
	if animation == &"victory":
		animations.play(&"victory_pose")
	else:
		super(animation)


func _on_animation_changed(animation: StringName) -> void:
	if animation != &"":
		set_face(ANIMATION_FACES.get(animation, DEFAULT_FACE))
		_hold(ANIMATION_WEAPONS.get(animation, SWORD))


# The dragon goes back to idle by itself: its animations don't have the same length.
func _on_animation_started(animation: StringName) -> void:
	if _dragon == null or animation == default_animation:
		return
	if animation == &"die":
		revert(true)
	else:
		_dragon.play_like(animation)
