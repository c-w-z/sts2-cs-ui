shader_type canvas_item;

uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);
// One orb on the ring per point of energy.
uniform int orbs = 3;
uniform int lit_orbs = 3;

// Matches the node size set in EnergyPatches.
const float SIZE = 208.0;
const float RING = 92.0;
const vec3 INK = vec3(0.03, 0.05, 0.065);
const vec3 STONE = vec3(0.075, 0.27, 0.31);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);
const vec3 GLOW = vec3(0.72, 0.96, 0.98);

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

void over(inout vec4 base, vec3 color, float alpha) {
	base.a = alpha + base.a * (1.0 - alpha);
	base.rgb = mix(base.rgb, color, alpha / max(base.a, 0.001));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float radius = length(p);
	vec4 result = vec4(0.0);

	// The timer: a dark disc on the table and an arc of light that ends at the last lit orb.
	over(result, INK, 0.38 * (1.0 - smoothstep(RING - aa, RING + aa, radius)));
	float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
	float count = float(max(orbs, 1));
	float lit = step(turn * count, float(lit_orbs)) * step(1.0, float(lit_orbs));
	float arc = abs(radius - RING);
	over(result, GLOW, lit * 0.35 * exp(-arc * 0.35));
	over(result, GLOW, lit * (1.0 - smoothstep(1.6 - aa, 1.6 + aa, arc)));

	float index = floor(turn * count);
	float orb_angle = (index + 0.5) / count * TAU;
	float orb = length(p - RING * vec2(sin(orb_angle), -cos(orb_angle)));
	float is_lit = step(index + 0.5, float(lit_orbs));
	over(result, INK, 1.0 - smoothstep(10.5 - aa, 10.5 + aa, orb));
	vec3 orb_color = mix(BRONZE * 0.4, mix(flat_color.rgb, vec3(1.0), 0.75 * smoothstep(7.0, 0.0, orb)), is_lit);
	over(result, orb_color, 1.0 - smoothstep(7.5 - aa, 7.5 + aa, orb));

	// The verb: a thick stone block, lit from above.
	float shadow = box(p - vec2(3.0, 7.0), vec2(65.0), 6.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-2.0, 9.0, shadow)));
	float block = box(p, vec2(64.0), 5.0);
	vec2 a = abs(p);
	float facing = a.y > a.x ? (p.y < 0.0 ? 1.45 : 0.55) : (p.x < 0.0 ? 1.1 : 0.8);
	float top = box(p, vec2(54.0), 3.0);
	vec3 stone = STONE * mix(1.0, facing, smoothstep(-aa, aa, top));
	stone *= 0.92 + 0.16 * hash(floor(p * 0.5));
	over(result, stone, 1.0 - smoothstep(-aa, aa, block));

	// The icon: flat color with a black border and rays cut in from the edge.
	float wobble = sin(p.x * 0.31 + 1.0) * 0.7 + sin(p.y * 0.27) * 0.7;
	float tile = box(p, vec2(47.0), 2.0);
	float ray_angle = (fract(atan(p.y, p.x) / TAU * 20.0 + 0.25) - 0.5) * TAU / 20.0;
	float ray_length = 34.0 + 5.0 * hash(vec2(floor(atan(p.y, p.x) / TAU * 20.0 + 0.25), 3.0));
	float ray = step(ray_length, max(a.x, a.y)) * (1.0 - smoothstep(1.3 - aa, 1.3 + aa, abs(ray_angle * radius)));
	vec3 icon = mix(flat_color.rgb, INK, max(ray, smoothstep(-5.0 - aa, -5.0 + aa, tile + wobble)));
	over(result, icon, 1.0 - smoothstep(-aa, aa, tile));

	COLOR = result * modulate_color;
}
