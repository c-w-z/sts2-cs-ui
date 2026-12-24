shader_type canvas_item;

#include "table_view.gdshaderinc"

// A verb that faces the player: a square stone block with sloped sides around a black-framed tile, on a dark disc.
// One unit is half the width of the stone. Matches VerbFront.
uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);
// The part of the disc's rim that glows, clockwise from the top.
uniform float ring = 0.0;
// 1.0 while the verb is hovered.
uniform float lit = 0.0;
// 1.0 when the verb can not be used.
uniform float spent = 0.0;

const float HALF = 1.5;
const float RADIUS = 1.36;
const float FRAME = 0.74;
const float TILE = 0.63;
const float RAYS = 22.0;

const vec3 LIT = vec3(0.0, 0.957, 0.988);

float slope(vec2 p) {
	return abs(p.x) > abs(p.y) ? (p.x < 0.0 ? 1.02 : 0.74) : (p.y < 0.0 ? 1.3 : 0.55);
}

// Hairline cracks across the sides of the stone.
float cracks(vec2 p, float aa) {
	float crack = line(p.x - 0.45 - 0.35 * (p.y + 0.9), 0.008, aa) * step(p.y, -0.84);
	crack = max(crack, line(p.y - 0.2 + 0.5 * (p.x - 0.8), 0.008, aa) * step(0.79, p.x));
	crack = max(crack, line(p.x + 0.15 - 0.6 * (p.y - 0.8), 0.008, aa) * step(0.82, p.y));
	return max(crack, line(p.y + 0.4 - 0.4 * (p.x + 0.8), 0.008, aa) * step(p.x, -0.86));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0 * HALF;
	float aa = max(fwidth(p.x), 0.0001) * 0.75;
	float r = length(p);
	vec4 result = vec4(0.0);

	over(result, INK, 0.34 * fill(r - RADIUS, aa));
	over(result, STONE, 0.6 * line(r - RADIUS, 0.008, aa));
	float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
	float glowing = step(turn, ring) * step(0.001, ring);
	over(result, GLOW, 0.3 * glowing * (1.0 - smoothstep(0.0, 0.09, abs(r - RADIUS))));
	over(result, GLOW, glowing * line(r - RADIUS, 0.024, aa));

	float stone = box(p, vec2(1.0), 0.05);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-0.1, 0.16, box(p - vec2(0.05, 0.1), vec2(1.0), 0.1))));
	over(result, LIT, lit * 0.4 * (1.0 - smoothstep(0.06, 0.2, stone)));
	over(result, LIT, lit * fill(stone - 0.075, aa));
	over(result, INK, fill(stone - 0.03, aa));

	float side = max(abs(p.x), abs(p.y));
	float grain = 0.94 + 0.1 * hash(floor(p * 60.0));
	vec3 rock = mix(STONE, vec3(dot(STONE, vec3(0.333))) * 0.95, spent * 0.7) * 1.25;
	vec3 color = rock * slope(p) * grain;
	color = mix(color, rock * 1.18 * grain, step(side, 0.87));
	color = mix(color, rock * (1.75 - slope(p)) * 0.75, step(side, 0.79));
	color = mix(color, INK, 0.65 * cracks(p, aa));

	vec3 paint = flat_color.rgb;
	// Rays from the frame.
	float place = (atan(p.y, p.x) / TAU + 0.5) * RAYS;
	float reach = 0.06 + 0.17 * hash(vec2(floor(place), 5.0));
	float across = abs(fract(place) - 0.5) * TAU / RAYS * r;
	paint = mix(paint, INK, fill(across - 0.02, aa) * fill(TILE - reach - side, aa));
	paint = mix(paint, mix(vec3(dot(paint, vec3(0.3, 0.5, 0.2))), rock, 0.5) * 0.55, spent);
	color = mix(color, INK, fill(box(p, vec2(FRAME), 0.05), aa));
	color = mix(color, paint, fill(box(p, vec2(TILE), 0.03), aa));
	over(result, color, fill(stone, aa));
	COLOR = result * modulate_color;
}
