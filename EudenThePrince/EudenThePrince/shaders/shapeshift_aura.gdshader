shader_type canvas_item;
render_mode blend_add;
// A fiery glow around a model: its silhouette, spread outwards and upwards, with flames licking the edge.
// Goes on a sprite with the model's viewport as texture, behind the model.

uniform vec4 inner_color : source_color = vec4(1.0, 0.9, 0.4, 1.0);
uniform vec4 outer_color : source_color = vec4(1.0, 0.62, 0.02, 1.0);
// From 0 (nothing) to 1 (full size)
uniform float power = 0.0;
// In pixels of the viewport
uniform float radius = 130.0;

const int DIRECTIONS = 14;
const int RINGS = 12;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float bottom = mix(hash(cell), hash(cell + vec2(1.0, 0.0)), f.x);
	float top = mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), f.x);
	return mix(bottom, top, f.y);
}

void fragment() {
	vec2 pixel = UV / TEXTURE_PIXEL_SIZE;
	// Rises, faster for the small flames
	float flames = 0.6 * noise(pixel / vec2(60.0, 110.0) + vec2(0.0, TIME * 4.0))
			+ 0.4 * noise(pixel / vec2(26.0, 48.0) + vec2(7.3, TIME * 7.0));
	float reach = radius * power * (0.35 + 1.1 * flames);

	// How close the model is: 1 on it, down to 0 at the end of the reach
	float glow = texture(TEXTURE, UV).a;
	for (int ring = 1; ring <= RINGS; ring++) {
		float share = float(ring) / float(RINGS);
		for (int i = 0; i < DIRECTIONS; i++) {
			float angle = TAU * (float(i) + 0.5 * float(ring)) / float(DIRECTIONS);
			// Looks further down than up, so the flames point up
			vec2 offset = vec2(cos(angle), sin(angle)) * share * reach;
			offset.y = offset.y > 0.0 ? offset.y * 1.7 : offset.y * 0.6;
			vec2 uv = UV + offset * TEXTURE_PIXEL_SIZE;
			if (uv.x > 0.0 && uv.y > 0.0 && uv.x < 1.0 && uv.y < 1.0) {
				glow = max(glow, texture(TEXTURE, uv).a * (1.0 - share));
			}
		}
	}

	COLOR = vec4(mix(outer_color.rgb, inner_color.rgb, glow * glow), glow * clamp(power, 0.0, 1.0));
}
