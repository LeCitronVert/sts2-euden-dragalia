shader_type canvas_item;
render_mode blend_premul_alpha;
// Dragalia Lost's effect textures: greyscale, coloured by a ramp whose dark end is transparent.
// The particle's alpha cools it down, through the ramp's darker colours, until it's gone.
// Between adding and covering: flames on top of each other melt together, and still show on a light background.

uniform sampler2D ramp : source_color, repeat_disable, filter_linear;

uniform float cover : hint_range(0.0, 1.0) = 0.45;

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

void fragment() {
	float heat = texture(TEXTURE, UV).r * tint.a;
	vec4 color = texture(ramp, vec2(heat, 0.5));
	COLOR = vec4(color.rgb * tint.rgb * color.a, color.a * cover);
}
