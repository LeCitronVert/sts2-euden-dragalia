extends TextureRect
## Places the picture relative to the screen, not to its parent (the game scales and slides the character select background).
## Done every frame, so window resizes and the slide-in animation don't throw it off.

## Fill the whole screen, cropping what's too much. Otherwise the picture is height_share tall.
@export var cover := false
## Height as a share of the screen's.
@export var height_share := 1.0
## Point of the picture (0 to 1) put on screen_point. When covering, only picks which part is cropped.
@export var picture_point := Vector2(0.5, 0.5)
## Point of the screen (0 to 1).
@export var screen_point := Vector2(0.5, 0.5)


func _ready() -> void:
	set_anchors_preset(Control.PRESET_TOP_LEFT)
	stretch_mode = TextureRect.STRETCH_SCALE
	expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_fit()


func _process(_delta: float) -> void:
	_fit()


func _fit() -> void:
	var parent := get_parent() as Control
	if texture == null or parent == null:
		return
	var screen := get_viewport_rect().size
	var picture := texture.get_size()
	var factor := screen.y * height_share / picture.y
	if cover:
		factor = maxf(screen.x / picture.x, screen.y / picture.y)
	var target_size := picture * factor
	var target_position := (screen - target_size) * picture_point if cover else screen * screen_point - target_size * picture_point
	var to_parent := parent.get_global_transform().affine_inverse()
	position = to_parent * target_position
	size = to_parent.basis_xform(target_size)
