shader_type canvas_item;

#include "table_view.gdshaderinc"

// A coin that faces the player, in pale tones of one color: a rim, a ring of beads, and a sign. Matches Coin.
uniform vec4 flat_color : source_color = vec4(0.86, 0.79, 0.09, 1.0);

// Shrinks the picture around a point, to leave room for the border of the tile behind it.
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);

const vec3 PALE = vec3(0.985, 0.965, 0.9);
const float RADIUS = 0.86;
const float BEADS = 26.0;

void vertex() {
	VERTEX = mix(middle, VERTEX, inset);
}

float stroke(vec2 p, vec2 from, vec2 to) {
	vec2 way = to - from;
	return length(p - from - way * clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0)) - 0.075;
}

// The sign on the coins of the game: two strokes that meet at the left, and a taller one through both of them.
float sign_on_it(vec2 p) {
	p = vec2(-p.y, p.x);
	float legs = stroke(vec2(abs(p.x), p.y), vec2(0.0, -0.44), vec2(0.31, 0.43));
	return min(legs, stroke(p, vec2(-0.47, 0.06), vec2(0.47, 0.06)));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0 / RADIUS;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float r = length(p);
	vec3 tone = flat_color.rgb;
	vec3 shade = tone * 0.74;
	vec4 result = vec4(0.0);

	over(result, tone * 0.5, 0.7 * fill(length(p - vec2(0.015, 0.11)) - 1.0, aa));
	over(result, mix(tone, PALE, 0.78), fill(r - 1.0, aa));
	over(result, shade, line(r - 0.88, max(0.022, aa * 0.8), aa));
	over(result, mix(tone, PALE, 0.4), fill(r - 0.86, aa));
	float turn = (fract(atan(p.y, p.x) / TAU * BEADS) - 0.5) * TAU / BEADS * r;
	over(result, mix(tone, PALE, 0.85), fill(length(vec2(turn, r - 0.76)) - 0.045, aa));
	over(result, shade, 0.8 * fill(sign_on_it(p - vec2(0.01, 0.06)), aa));
	over(result, PALE, fill(sign_on_it(p), aa));
	COLOR = result * modulate_color;
}
