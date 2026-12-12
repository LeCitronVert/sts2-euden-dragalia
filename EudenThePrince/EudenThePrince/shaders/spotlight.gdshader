shader_type canvas_item;
// Covers everything but a circle.

// All in pixels
uniform vec2 size = vec2(1920.0, 1080.0);
uniform vec2 center = vec2(0.0);
uniform float radius = 0.0;

void fragment() {
	COLOR.a = radius > 0.0 ? smoothstep(radius - 2.0, radius, distance(UV * size, center)) : 1.0;
}
