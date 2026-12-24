shader_type canvas_item;

uniform vec4 tint : source_color = vec4(0.6, 0.2, 0.18, 1.0);
uniform float fill : hint_range(0.0, 1.0) = 1.0;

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
	vec2 p = (UV - 0.5) * 128.0;
	float aa = max(fwidth(p.x), 0.001);
	float tile = box(p, vec2(62.0), 6.0);
	float radius = length(p);

	vec3 color = mix(tint.rgb * 0.42, tint.rgb * 0.16, clamp(radius / 80.0, 0.0, 1.0)) + INK * 0.6;
	color = mix(color, GOLD, line(tile + 5.0, 1.4, aa));

	// The ring empties clockwise from the top.
	float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
	float lit = step(turn, fill) * step(0.001, fill);
	float ring = line(radius - 48.0, 4.0, aa);
	color = mix(color, INK, line(radius - 48.0, 6.0, aa));
	color = mix(color, mix(vec3(0.16, 0.14, 0.12), mix(GOLD, vec3(1.0, 0.9, 0.62), 0.45), lit), ring);

	// Twelve ticks between the ring and the tile edge.
	float tick_angle = (fract(atan(p.y, p.x) / TAU * 12.0 + 0.5) - 0.5) * TAU / 12.0;
	float tick = line(tick_angle * radius, 0.8, aa) * step(55.0, radius) * step(tile, -8.0);
	color = mix(color, GOLD * 0.8, tick);

	color = mix(color, INK, smoothstep(-2.5 - aa, -2.5 + aa, tile));
	COLOR = vec4(color, 1.0 - smoothstep(-aa, aa, tile)) * modulate_color;
}
