shader_type canvas_item;

// A verb window with one empty card slot. Matches PanelSize and CardScale in CardSlots.
const vec2 SIZE = vec2(236.0, 328.0);
const vec2 PANEL = vec2(104.0, 150.0);
const vec2 SLOT = vec2(88.0, 134.5);

const vec3 NIGHT = vec3(0.035, 0.085, 0.115);
const vec3 INK = vec3(0.008, 0.014, 0.02);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);
const vec3 GLOW = vec3(0.72, 0.96, 0.98);

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

void over(inout vec4 base, vec3 color, float alpha) {
	base.a = alpha + base.a * (1.0 - alpha);
	base.rgb = mix(base.rgb, color, alpha / max(base.a, 0.001));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	vec4 result = vec4(0.0);

	float panel = box(p, PANEL, 8.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-4.0, 13.0, box(p - vec2(0.0, 3.0), PANEL, 10.0))));
	over(result, mix(NIGHT * 1.35, NIGHT * 0.7, UV.y), 0.95 * (1.0 - smoothstep(-aa, aa, panel)));
	over(result, BRONZE, 0.45 * (1.0 - smoothstep(0.8 - aa, 0.8 + aa, abs(panel + 3.0))));

	// The slot is a black hole in the window with a lit edge.
	float slot = box(p, SLOT, 7.0);
	over(result, GLOW, 0.4 * exp(-max(slot, 0.0) * 0.28) * (1.0 - smoothstep(-aa, aa, panel)));
	over(result, INK, 1.0 - smoothstep(-aa, aa, slot));
	over(result, GLOW, 1.0 - smoothstep(1.3 - aa, 1.3 + aa, abs(slot)));

	COLOR = result * modulate_color;
}
