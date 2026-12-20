shader_type canvas_item;
// A ball of coloured fire: Exalted Glory's explosion (scenes/vfx/exalted_explosion.gd)

uniform float seed = 0.0;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 from_middle = UV * 2.0 - 1.0;
	float far = length(from_middle);
	// Flames going outwards
	vec2 at = from_middle * 3.0 - normalize(from_middle + 0.001) * TIME * 3.0 + seed * 17.0;
	float flames = noise(at) * 0.65 + noise(at * 2.3) * 0.35;
	float strength = 1.0 - far - (flames - 0.3) * 0.75 * smoothstep(0.1, 0.8, far);
	float alpha = smoothstep(0.02, 0.3, strength);
	// Brighter inside
	COLOR.rgb = mix(COLOR.rgb, mix(COLOR.rgb, vec3(1.0), 0.6), smoothstep(0.35, 0.9, strength));
	COLOR.a *= alpha;
}
