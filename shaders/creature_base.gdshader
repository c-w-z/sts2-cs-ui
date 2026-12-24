shader_type canvas_item;

// A round stone base on the table, seen at the same angle as the table under the creatures' feet.
uniform vec2 size = vec2(300.0, 180.0);
uniform vec4 accent : source_color = vec4(0.85, 0.34, 0.31, 1.0);
// 1.0 while the creature is targeted.
uniform float lit = 0.0;

// Match CreatureBases.
const float MARGIN = 30.0;
const float DEPTH = 0.357;

const vec3 STONE = vec3(0.075, 0.27, 0.31);
const vec3 INK = vec3(0.03, 0.05, 0.065);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);
const vec3 GLOW = vec3(0.72, 0.96, 0.98);

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

float line(float d, float half_width, float aa) {
	return 1.0 - smoothstep(half_width - aa, half_width + aa, abs(d));
}

void over(inout vec4 base, vec3 color, float alpha) {
	base.a = alpha + base.a * (1.0 - alpha);
	base.rgb = mix(base.rgb, color, alpha / max(base.a, 0.001));
}

void fragment() {
	vec4 modulate_color = COLOR;
	float radius = size.x * 0.5 - MARGIN;
	float thickness = clamp(radius * 0.12, 10.0, 24.0);
	vec2 p = UV * size - vec2(size.x * 0.5, radius * DEPTH + MARGIN);
	float pixel = max(fwidth(p.x), 0.001);
	vec4 result = vec4(0.0);

	// Shadow on the cloth.
	float shade = length(vec2(p.x, (p.y - thickness) / DEPTH)) - radius;
	over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(-14.0, 26.0, shade)));

	// The side wall below the front half of the rim.
	float across = clamp(p.x / radius, -1.0, 1.0);
	float rim_y = radius * DEPTH * sqrt(1.0 - across * across);
	float wall = (1.0 - smoothstep(rim_y + thickness - pixel, rim_y + thickness + pixel, p.y))
		* (1.0 - smoothstep(radius - pixel, radius + pixel, abs(p.x))) * step(0.0, p.y);
	vec3 side = STONE * mix(0.62, 0.3, clamp((p.y - rim_y) / thickness, 0.0, 1.0)) * (1.0 - 0.45 * abs(across));
	over(result, side, wall);

	// The top, measured on the stone itself.
	vec2 q = vec2(p.x, p.y / DEPTH);
	float r = length(q);
	float aa = max(fwidth(r), 0.001);
	vec3 top = STONE * (1.05 + 0.18 * hash(floor(q * 0.35))) * (1.0 - 0.25 * q.y / radius * 0.5);
	top *= 1.0 - 0.4 * exp(-pow(r / (radius * 0.55), 2.0));
	top = mix(top, STONE * 1.9, 0.8 * line(r - radius + 3.0, 2.5, aa));

	// Two engraved rings with ticks between them, like the star chart, and the creature's color inside.
	float outer = radius * 0.9;
	float inner = radius * 0.76;
	float ticks = 48.0;
	float turn = fract(atan(q.x, -q.y) / TAU + 1.0);
	float tick = abs(fract(turn * ticks) - 0.5) / ticks * TAU * r;
	float between = step(inner, r) * step(r, outer);
	top = mix(top, BRONZE, 0.55 * max(max(line(r - outer, 1.2, aa), line(r - inner, 1.2, aa)), line(tick, 0.9, aa) * between));
	top = mix(top, accent.rgb, 0.75 * line(r - inner + 7.0, 2.2, aa));
	over(result, top, 1.0 - smoothstep(radius - aa, radius + aa, r));

	// The ring of light of a running verb.
	float ring = abs(r - (outer + inner) * 0.5);
	over(result, GLOW, lit * 0.55 * exp(-ring * 0.09));
	over(result, GLOW, lit * (1.0 - smoothstep(3.5 - aa, 3.5 + aa, ring)));

	COLOR = result * modulate_color;
}
