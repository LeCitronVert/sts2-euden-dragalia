shader_type spatial;
// Dragalia Lost models have their shading painted in the texture, so they're drawn unlit.
render_mode unshaded, cull_back;

uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, repeat_enable;
// Moves the eyes and mouth to another expression of the texture
uniform vec2 uv_offset = vec2(0.0);

void fragment() {
	ALBEDO = texture(albedo_texture, UV + uv_offset).rgb;
}
