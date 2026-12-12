extends Sprite2D
## A live 3D Dragalia Lost model, drawn in a viewport and shown as this sprite: flat materials, outline and animations.
## Expects Viewport/Model (an imported .fbx) and Viewport/AnimationPlayer.

const MODEL_SHADER := preload("res://EudenThePrince/shaders/dl_model.gdshader")
const OUTLINE_SHADER := preload("res://EudenThePrince/shaders/dl_outline.gdshader")

const BLEND := 0.12

@export var outline_width := 2.0
## Played whenever nothing else is.
@export var default_animation := &"idle"

@onready var viewport: SubViewport = $Viewport
@onready var model: Node3D = $Viewport/Model
@onready var animations: AnimationPlayer = $Viewport/AnimationPlayer


func _ready() -> void:
	texture = viewport.get_texture()
	for mesh: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
		_apply_materials(mesh)
	animations.playback_default_blend_time = BLEND
	animations.animation_finished.connect(_on_animation_finished)
	animations.play(default_animation)


## Where the model stands, from this sprite's center and before its scale.
func feet_position() -> Vector2:
	var camera: Camera3D = $Viewport/Camera
	return camera.unproject_position(Vector3.ZERO) - Vector2(viewport.size) / 2.0


func _apply_materials(mesh: MeshInstance3D) -> void:
	var outline := ShaderMaterial.new()
	outline.shader = OUTLINE_SHADER
	outline.set_shader_parameter(&"width", outline_width)
	for surface in mesh.mesh.get_surface_count():
		var imported := mesh.mesh.surface_get_material(surface) as BaseMaterial3D
		var material := ShaderMaterial.new()
		material.shader = MODEL_SHADER
		material.set_shader_parameter(&"albedo_texture", imported.albedo_texture)
		material.next_pass = outline
		mesh.set_surface_override_material(surface, material)
		_on_material_applied(imported.resource_name, material)


func _on_material_applied(_name: String, _material: ShaderMaterial) -> void:
	pass


# Back to the default one once a one-shot animation ends. "die" stays on its last frame.
func _on_animation_finished(animation: StringName) -> void:
	if animation != &"die":
		animations.play(default_animation)
