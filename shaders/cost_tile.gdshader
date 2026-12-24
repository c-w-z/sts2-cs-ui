shader_type canvas_item;

uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);

const vec3 INK = vec3(0.03, 0.05, 0.065);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 64.0;
	float aa = max(fwidth(p.x), 0.001);
	vec2 q = abs(p) - vec2(26.0);
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - 2.0;

	// Uneven inner edge, like a stamped aspect icon.
	float wobble = sin(p.x * 0.45 + 1.0) * 0.6 + sin(p.y * 0.38) * 0.6;
	vec3 color = mix(flat_color.rgb, INK, smoothstep(-5.5 - aa, -5.5 + aa, d + wobble));
	COLOR = vec4(color, 1.0 - smoothstep(-aa, aa, d)) * modulate_color;
}
