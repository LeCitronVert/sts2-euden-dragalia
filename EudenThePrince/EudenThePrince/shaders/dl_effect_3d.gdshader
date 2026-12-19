shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, blend_premul_alpha, shadows_disabled, fog_disabled;
// Dragalia Lost's effects (see scenes/vfx/dl_effect.gd): up to 3 textures mixed together, that another one may warp. Most are
// greyscale, colored by a ramp.

uniform int layers = 1;
uniform sampler2D texture_1 : repeat_enable, filter_linear;
uniform sampler2D texture_2 : repeat_enable, filter_linear;
uniform sampler2D texture_3 : repeat_enable, filter_linear;
uniform sampler2D warp_texture : repeat_enable, filter_linear;
uniform sampler2D ramp_texture : repeat_disable, filter_linear;

// For the 3 textures, then the warp. Scale and scroll, then rotation
uniform vec4 uv_transforms[4];
uniform vec4 uv_rotations = vec4(0.0);
// 0: clamp, 1: repeat, 2: mirror
uniform ivec2 wraps[4];
// Which channels are used. See sample_layer()
uniform ivec3 channels = ivec3(0);
uniform ivec3 mixes = ivec3(0);
uniform ivec3 alpha_mixes = ivec3(0);
uniform vec3 boosts = vec3(1.0);

uniform bool has_ramp = false;
uniform float ramp_shift = 0.0;
uniform int ramp_alpha = 0;
uniform int ramp_channel = 0;
uniform float warp_power = 0.0;
uniform vec3 warp_targets = vec3(0.0);
uniform float cut = 0.0;

uniform vec2 cells = vec2(1.0);
uniform vec2 cell = vec2(0.0);
uniform vec4 tint = vec4(1.0);
// 0 adds its light, 1 hides what's behind
uniform float cover : hint_range(0.0, 1.0) = 0.0;

// Multiplies what's behind instead
uniform bool darkens = false;
uniform float ground = -1000.0;

varying vec4 uvs_12;
varying vec4 uvs_3w;
varying vec4 color;
varying float height;

vec2 transform(vec2 uv, int i) {
	vec4 t = uv_transforms[i];
	float angle = uv_rotations[i];
	vec2 p = (uv - 0.5) * t.xy;
	p = vec2(p.x * cos(angle) - p.y * sin(angle), p.x * sin(angle) + p.y * cos(angle));
	return p + 0.5 + t.zw;
}

void vertex() {
	vec2 at = cell + INSTANCE_CUSTOM.xy;
	// The same between cells
	float inset = cells.x * cells.y > 1.0 ? 0.03 : 0.0;
	uvs_12 = vec4(transform((mix(vec2(inset), vec2(1.0 - inset), UV) + at) / cells, 0), transform((UV2 + at) / cells, 1));
	uvs_3w = vec4(transform((CUSTOM0.xy + at) / cells, 2), transform(CUSTOM0.zw, 3));
	color = COLOR * tint;
	height = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
}

// Not up to the texture's edge, whose pixels are mixed with the opposite side's
float wrap_axis(float x, int mode, float edge) {
	if (mode == 0) {
		return clamp(x, edge, 1.0 - edge);
	}
	return mode == 2 ? clamp(1.0 - abs(mod(x, 2.0) - 1.0), edge, 1.0 - edge) : x;
}

vec2 wrap(vec2 uv, int i, ivec2 size) {
	vec2 edge = 0.5 / vec2(size);
	return vec2(wrap_axis(uv.x, wraps[i].x, edge.x), wrap_axis(uv.y, wraps[i].y, edge.y));
}

float channel(vec4 c, int i) {
	return i == 1 ? c.g : i == 2 ? c.b : i == 4 ? c.a : c.r;
}

// What's used of a texture, by groups of 5: its color, one channel for everything, or one for the color with its own alpha
vec4 channels_of(vec4 c, int kind) {
	if (kind < 5) {
		return c;
	}
	if (kind < 10) {
		return vec4(c.rgb, kind >= 8 ? c.a : channel(c, kind - 5));
	}
	return kind < 15 ? vec4(channel(c, kind - 10)) : vec4(vec3(channel(c, (kind - 15) % 5)), c.a);
}

// If its alpha is the texture's own, not one of its colors: that's the shape, whatever the ramp says
bool has_shape(int kind) {
	return kind < 5 || kind == 8 || kind == 9 || kind >= 14;
}

vec4 mix_layers(vec4 a, vec4 b, int kind, int alpha_kind) {
	vec4 c = a;
	if (kind == 1) {
		c.rgb = max(a.rgb - b.rgb, vec3(0.0));
	} else if (kind == 0 || kind == 5) {
		c.rgb = a.rgb * b.rgb;
	}
	if (alpha_kind == 0) {
		c.a = a.a * b.a;
	} else if (alpha_kind == 1) {
		c.a = max(a.a - b.a, 0.0);
	} else if (alpha_kind == 2) {
		c.a = min(1.0, a.a + b.a);
	}
	return c;
}

void fragment() {
	vec2 warp = vec2(0.0);
	if (warp_power != 0.0) {
		warp = (texture(warp_texture, wrap(uvs_3w.zw, 3, textureSize(warp_texture, 0))).rg - 0.5) * 2.0 * warp_power;
	}
	vec4 c = channels_of(texture(texture_1, wrap(uvs_12.xy + warp * warp_targets.x, 0, textureSize(texture_1, 0))), channels.x);
	c.rgb *= boosts.x;
	float shape = has_shape(channels.x) ? c.a : 1.0;
	if (layers > 1) {
		vec4 other = channels_of(texture(texture_2, wrap(uvs_12.zw + warp * warp_targets.y, 1, textureSize(texture_2, 0))), channels.y);
		other.rgb *= boosts.y;
		c = mix_layers(c, other, mixes.y, alpha_mixes.y);
		shape *= alpha_mixes.y == 0 && has_shape(channels.y) ? other.a : 1.0;
	}
	if (layers > 2) {
		vec4 other = channels_of(texture(texture_3, wrap(uvs_3w.xy + warp * warp_targets.z, 2, textureSize(texture_3, 0))), channels.z);
		other.rgb *= boosts.z;
		c = mix_layers(c, other, mixes.z, alpha_mixes.z);
		shape *= alpha_mixes.z == 0 && has_shape(channels.z) ? other.a : 1.0;
	}
	if (has_ramp) {
		// Along their longest side
		ivec2 size = textureSize(ramp_texture, 0);
		float at = clamp(channel(c, ramp_channel) + ramp_shift, 0.004, 0.996);
		vec4 ramped = texture(ramp_texture, size.y > size.x ? vec2(0.5, at) : vec2(at, 0.5));
		c = vec4(ramped.rgb, ramped.a * (ramp_alpha == 0 ? shape * min(1.0, c.a * 8.0) : c.a));
	}
	if (c.a <= cut) {
		discard;
	}
	c *= color;
	// Dragalia's floor hides what's below it. There's no such line here
	float alpha = clamp(c.a, 0.0, 1.0) * smoothstep(ground - 1.2, ground, height);
	if (darkens) {
		alpha *= 1.0 - clamp(dot(c.rgb, vec3(0.299, 0.587, 0.114)), 0.0, 1.0);
	}
	// The viewport turns linear colors into sRGB ones, but these already are
	ALBEDO = pow(max(c.rgb * alpha, vec3(0.0)), vec3(2.2));
	ALPHA = alpha * cover;
}
