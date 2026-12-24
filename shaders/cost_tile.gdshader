shader_type canvas_item;

uniform vec4 tint : source_color = vec4(0.6, 0.2, 0.18, 1.0);

const vec3 GOLD = vec3(0.79, 0.64, 0.36);
const vec3 INK = vec3(0.055, 0.05, 0.05);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 64.0;
	float aa = max(fwidth(p.x), 0.001);
	vec2 q = abs(p) - vec2(24.0);
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - 3.0;

	vec3 color = mix(tint.rgb * 0.55, tint.rgb * 0.22, clamp(length(p) / 38.0, 0.0, 1.0));
	color = mix(color, GOLD, 1.0 - smoothstep(1.2 - aa, 1.2 + aa, abs(d + 3.5)));
	color = mix(color, INK, smoothstep(-2.0 - aa, -2.0 + aa, d));
	COLOR = vec4(color, 1.0 - smoothstep(-aa, aa, d)) * modulate_color;
}
