shader_type canvas_item;
render_mode blend_add;

// The light around the End Turn button. It calls the player from the corner of the screen, so it is brighter than the
// one of buttons under the pointer, which is pill_light.
const vec2 SIZE = vec2(256.0, 128.0);

void fragment() {
	vec2 q = abs((UV - 0.5) * SIZE) - vec2(71.0, 0.0);
	float d = length(max(q, 0.0)) - 29.0;
	// Only the halo: the paper itself must not wash out.
	float glow = 1.0 - smoothstep(0.0, 24.0, d);
	COLOR.a *= glow * glow * smoothstep(-2.0, 1.0, d);
}
