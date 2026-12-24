shader_type canvas_item;

uniform vec4 paper : source_color = vec4(0.96, 0.94, 0.86, 1.0);

const vec2 SIZE = vec2(300.0, 422.0);
const vec3 INK = vec3(0.03, 0.05, 0.065);
// The picture ends here; everything below is paper.
const float FOLD = -53.0;

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float card = box(p, vec2(148.0, 209.0), 9.0);

	// Paper: faint fibres, slightly dirty towards the edges.
	vec3 color = paper.rgb * (0.965 + 0.05 * noise(p * vec2(0.12, 0.9)));
	color *= 1.0 - 0.13 * smoothstep(-26.0, 0.0, card);

	float is_paper = smoothstep(FOLD - aa, FOLD + aa, p.y);
	float edge = smoothstep(-2.6 - aa, -2.6 + aa, card);
	color = mix(color, INK, edge);

	float alpha = (1.0 - smoothstep(-aa, aa, card)) * max(is_paper, edge);
	COLOR = vec4(color, alpha) * modulate_color;
}
