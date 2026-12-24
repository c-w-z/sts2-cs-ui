shader_type canvas_item;
render_mode blend_add;

const vec2 SIZE = vec2(256.0, 128.0);

void fragment() {
	vec2 q = abs((UV - 0.5) * SIZE) - vec2(106.0, 33.0);
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
	float glow = d > 0.0 ? 1.0 - smoothstep(0.0, 20.0, d) : exp(d * 0.12);
	COLOR.a *= glow * glow;
}
