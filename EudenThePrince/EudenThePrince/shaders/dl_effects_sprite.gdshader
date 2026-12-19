shader_type canvas_item;
render_mode blend_premul_alpha;
// The viewport of the models' effects (scenes/vfx/dl_effects.gd): what adds its light has no alpha, so it has to stay as it is.

// In fragment(), COLOR is already multiplied by the texture
varying vec4 modulate;

void vertex() {
	modulate = COLOR;
}

void fragment() {
	COLOR = texture(TEXTURE, UV) * modulate.a;
}
