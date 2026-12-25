shader_type canvas_item;

#include "table_view.gdshaderinc"

// A verb that faces the player: a square stone block with a gently sloped border around a black-framed tile, on a dark disc.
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
const float SHOULDER = 0.83;
const float FRAME = 0.77;
const float TILE = 0.65;
const float FOOT = 0.09;

const vec3 LIT = vec3(0.0, 0.957, 0.988);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0 * HALF;
	float aa = max(fwidth(p.x), 0.0001) * 0.75;
	float r = length(p);
	vec4 result = vec4(0.0);

	over(result, INK, 0.34 * fill(r - RADIUS, aa));
	float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
	float glowing = step(turn, ring) * step(0.001, ring);
	over(result, GLOW, 0.3 * glowing * (1.0 - smoothstep(0.0, 0.09, abs(r - RADIUS))));
	over(result, GLOW, glowing * line(r - RADIUS, 0.024, aa));

	float edge = box(p, vec2(1.0), 0.07);
	// Its foot shows below it.
	float stone = box(p - vec2(0.0, FOOT * 0.5), vec2(1.0, 1.0 + FOOT * 0.5), 0.07);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-0.1, 0.16, box(p - vec2(0.05, 0.1), vec2(1.0), 0.1))));
	over(result, LIT, lit * 0.4 * (1.0 - smoothstep(0.06, 0.2, stone)));
	over(result, LIT, lit * fill(stone - 0.075, aa));
	over(result, INK, 0.45 * fill(stone - 0.012, aa));

	vec2 at = p * 80.0;
	vec3 color = rock(0.0, at) * 0.62;
	vec4 sides = vec4(-p.y, p.x, p.y, -p.x);
	vec4 climb = up_the_slope(sides - 1.0, sides - SHOULDER);
	vec3 border = bevel(climb, at);
	border = mix(border, border * 0.45, 0.8 * dents(p, climb, aa));
	color = mix(color, border, fill(edge, aa * 1.4));
	color = mix(color, rock(0.3, at) * 0.62, fill(box(p, vec2(SHOULDER), 0.05), aa * 1.8));
	color = mix(color, vec3(dot(color, vec3(0.333))) * 0.95, spent * 0.7);

	vec3 paint = flat_color.rgb;
	paint = mix(paint, INK, strokes(p / TILE, false, aa / TILE));
	paint = mix(paint, mix(vec3(dot(paint, vec3(0.3, 0.5, 0.2))), STONE, 0.5) * 0.55, spent);
	color = mix(color, INK, fill(box(p, vec2(FRAME), 0.09), aa));
	color = mix(color, paint, fill(box(p, vec2(TILE), 0.03), aa));
	over(result, color, fill(stone, aa));
	COLOR = result * modulate_color;
}
