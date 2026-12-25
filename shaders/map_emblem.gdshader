shader_type canvas_item;

#include "table_view.gdshaderinc"

// A place on the map, printed like the doors of the Mansus: a disc of one pale color inside an uneven line of blue ink,
// with short strokes across the paper around it. Matches MapEmblems.
uniform vec4 flat_color : source_color = vec4(0.8, 0.8, 0.7, 1.0);
uniform float size = 160.0;
uniform float radius = 30.0;
// Makes the hand that drew one place differ from the next.
uniform float seed = 0.0;
// 0: out of reach, 1: can be reached now, 2: visited.
uniform int state = 0;
uniform float lamp = 0.0;
// The size of the screen, for places that bend with the sheet of the map.
uniform vec2 view = vec2(0.0);

const vec3 PAPER = vec3(0.985, 0.965, 0.9);
const vec3 BLUE_INK = vec3(0.095, 0.15, 0.29);
const vec3 SHADE = vec3(0.27, 0.43, 0.55);

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

varying vec2 spot;

void vertex() {
	spot = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size;
	p.y += view.x > 0.0 ? bend_shift(spot, view) * dFdy(p.y) / dFdy(spot.y) : 0.0;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	// One for the disc's radius.
	vec2 n = p / radius;
	vec2 hand = n * 5.0 + 50.0 + seed * 7.0;
	float r = length(p) + (noise(hand) - 0.5) * radius * 0.045;

	vec3 paint = flat_color.rgb;
	if (state == 0) {
		paint = mix(paint, SHADE, 0.3);
	} else if (state == 2) {
		paint = PAPER;
	}
	paint *= 0.97 + 0.05 * noise(p * 0.8 + seed);

	vec4 result = vec4(0.0);
	// Light spills over the chart around places that can be reached.
	float spill = max(1.0 - max(r - radius, 0.0) / (size * 0.5 - radius), 0.0);
	over(result, GLOW, spill * spill * 0.9 * lamp);

	float pitch = clamp(radius * 0.105, 2.4, 7.0);
	float row = floor(p.y / pitch);
	float middle = (row + 0.5) * pitch;
	float side = step(0.0, p.x);
	float reach = radius * (1.17 + 0.27 * hash(vec2(row + 90.0, side + seed)));
	float end = sqrt(max(reach * reach - middle * middle, 0.0));
	float stroke = fill(abs(p.y - middle) - pitch * (0.2 + 0.14 * noise(hand * 1.7)), aa);
	stroke *= 1.0 - smoothstep(end - radius * 0.12, end, abs(p.x));
	over(result, BLUE_INK, 0.62 * stroke * step(radius, r));

	// The line is heavier at the lower right.
	float thick = radius * (0.062 + 0.026 * dot(n / max(length(n), 0.001), vec2(0.6, 0.8)) + 0.02 * noise(hand * 1.3 + 9.0));
	over(result, BLUE_INK, 0.96 * fill(r - radius, aa));
	over(result, paint, fill(r - radius + thick, aa));
	result.rgb *= view.x > 0.0 ? bend_shade(spot.y - view.y * 0.5) : 1.0;
	COLOR = result * modulate_color;
}
