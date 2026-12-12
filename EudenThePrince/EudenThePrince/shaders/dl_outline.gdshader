shader_type spatial;
// Second pass: the back faces, pushed outwards by a constant width on screen.
render_mode unshaded, cull_front;

uniform vec4 outline_color : source_color = vec4(0.05, 0.03, 0.05, 1.0);
// In pixels of the viewport
uniform float width = 2.0;

void vertex() {
	vec4 clip = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vec2 direction = (PROJECTION_MATRIX * vec4(MODELVIEW_NORMAL_MATRIX * NORMAL, 0.0)).xy * VIEWPORT_SIZE;
	if (length(direction) > 0.0001) {
		clip.xy += normalize(direction) * width * 2.0 / VIEWPORT_SIZE * clip.w;
	}
	POSITION = clip;
}

void fragment() {
	ALBEDO = outline_color.rgb;
}
