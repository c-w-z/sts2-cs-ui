shader_type canvas_item;

// A black label with rounded corners, like the timer above a verb.
const vec3 INK = vec3(0.02, 0.035, 0.045);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 64.0;
	float aa = max(fwidth(p.x), 0.001);
	vec2 q = abs(p) - vec2(24.0, 19.0) + 8.0;
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - 8.0;
	COLOR = vec4(INK, 1.0 - smoothstep(-aa, aa, d)) * modulate_color;
}
