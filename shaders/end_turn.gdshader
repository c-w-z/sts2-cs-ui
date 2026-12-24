shader_type canvas_item;

// Driven by NEndTurnButton: 1.5 on hover, 1.0 at rest.
uniform float v = 1.0;

// The node is 512x256 at half scale around a 220x90 button.
const vec2 SIZE = vec2(256.0, 128.0);
const vec3 GOLD = vec3(0.79, 0.64, 0.36);
const vec3 INK = vec3(0.055, 0.05, 0.05);

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

float line(float d, float half_width, float aa) {
	return 1.0 - smoothstep(half_width - aa, half_width + aa, abs(d));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float slab = box(p, vec2(108.0, 35.0), 5.0);

	vec3 color = mix(vec3(0.15, 0.27, 0.27), vec3(0.06, 0.11, 0.12), UV.y);
	color = mix(color, GOLD, line(slab + 5.0, 1.2, aa));
	color = mix(color, GOLD * 0.55, line(slab + 9.0, 0.5, aa));

	// Diamonds set into both ends.
	vec2 stud = abs(vec2(abs(p.x) - 103.0, p.y));
	float diamond = stud.x + stud.y - 9.0;
	color = mix(color, INK, 1.0 - smoothstep(-aa, aa, diamond));
	color = mix(color, GOLD, 1.0 - smoothstep(-aa, aa, diamond + 2.5));

	color = mix(color, INK, smoothstep(-2.5 - aa, -2.5 + aa, slab));
	float alpha = 1.0 - smoothstep(-aa, aa, slab);
	COLOR = vec4(color * v, alpha) * modulate_color;
}
