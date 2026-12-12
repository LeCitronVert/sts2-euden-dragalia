shader_type canvas_item;
// A transparent viewport's edges are already multiplied by their alpha: undo it, or they'd get a dark fringe.
// (COLOR starts as the texture times the node's modulate.)

void fragment() {
	float alpha = texture(TEXTURE, UV).a;
	if (alpha > 0.0) {
		COLOR.rgb /= alpha;
	}
}
