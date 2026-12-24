shader_type canvas_item;

const vec2 SIZE = vec2(300.0, 422.0);

void fragment() {
	vec2 q = abs((UV - 0.5) * SIZE) - vec2(138.0, 199.0);
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
	COLOR.a *= 1.0 - smoothstep(0.0, 12.0, d);
}
