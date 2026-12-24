shader_type canvas_item;

#include "table_view.gdshaderinc"

// A large card to choose from: a border of paper around a picture, and paper below it for text. Cards that are locked
// lie face down. The quad is enlarged to make room for the glow. Set by MenuCards.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
uniform vec4 border : source_color = vec4(0.47, 0.95, 0.98, 1.0);
// The height of the picture.
uniform float picture = 260.0;

// Draws rings in place of a picture, for an emblem.
uniform float emblem = 0.0;
// 1.0 for a place on the table where such a card can lie.
uniform float empty = 0.0;

// Vanilla animates these: v goes from the resting value to at least 0.2 more on hover, s is 0.0 while the card is locked.
uniform float resting = 0.8;
uniform float v = 0.8;
uniform float s = 1.0;

const float MARGIN = 26.0;
const float RIM = 9.0;
const vec3 PAPER = vec3(0.965, 0.945, 0.87);
const vec3 LINE = vec3(0.725, 0.682, 0.56);

varying vec2 at;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float padlock(vec2 p, float aa) {
	float body = box(p - vec2(0.0, 12.0), vec2(23.0, 18.0), 3.0);
	float arch = max(abs(length(vec2(p.x, min(p.y + 14.0, 0.0))) - 14.0) - 3.2, p.y + 6.0);
	float hole = min(length(p - vec2(0.0, 9.0)) - 4.5, box(p - vec2(0.0, 15.0), vec2(1.8, 7.0), 0.5));
	return max(fill(body, aa) * (1.0 - fill(hole, aa)), fill(arch, aa));
}

vec3 ground(vec2 q, float aa) {
	if (emblem < 0.5) {
		return flat_color.rgb * vec3(0.62, 0.6, 0.68);
	}
	float r = length(q);
	float turn = atan(q.x, -q.y) / TAU * 24.0;
	float across = abs(fract(turn) - 0.5) * r * TAU / 24.0;
	float mark = max(line(r - 92.0, 1.6, aa), line(r - 82.0, 0.7, aa));
	mark = max(mark, line(across, 0.8, aa) * step(98.0, r));
	return mix(flat_color.rgb * mix(1.0, 0.88, step(0.0, q.x)), mix(flat_color.rgb, PAPER, 0.45), mark);
}

vec3 face(vec2 p, vec2 size, float aa) {
	vec3 paint = PAPER * (0.975 + 0.035 * noise(p * vec2(0.5, 0.7) + 40.0));
	// The color of the print comes back at the foot of the card.
	paint = mix(paint, mix(PAPER, flat_color.rgb, 0.62), smoothstep(size.y - 120.0, size.y - RIM, p.y));
	paint = mix(paint, flat_color.rgb * 0.62, fill(size.y - RIM - 16.0 - p.y, aa));
	paint = mix(paint, INK, fill(p.y - RIM - picture - 2.5, aa));
	// Some pictures do not reach the edges.
	paint = mix(paint, ground(p - vec2(size.x * 0.5, RIM + picture * 0.5), aa), fill(p.y - RIM - picture, aa));
	paint = mix(paint, PAPER, 1.0 - fill(box(p - size * 0.5, size * 0.5 - RIM, 2.0), aa));
	paint = mix(paint, INK, line(box(p - size * 0.5, size * 0.5 - RIM, 2.0), 0.9, aa));
	return mix(paint, LINE, line(p.y - RIM - picture - 72.0, 0.8, aa) * fill(abs(p.x - size.x * 0.5) - size.x * 0.33, aa));
}

vec3 back(vec2 p, vec2 size, float aa) {
	vec3 paint = vec3(0.02, 0.035, 0.045);
	// Specks like stars.
	vec2 cell = floor(p / 13.0);
	vec2 speck = p - cell * 13.0 - vec2(hash(cell + 7.0), hash(cell + 31.0)) * 9.0 - 2.0;
	float chance = hash(cell + 53.0);
	paint += vec3(0.42, 0.55, 0.58) * step(0.5, chance) * (0.25 + 0.6 * step(0.9, chance)) * (1.0 - smoothstep(0.4, 1.5, length(speck)));
	vec2 q = p - vec2(size.x * 0.5, RIM + picture * 0.5);
	float r = length(q);
	float turn = atan(q.x, -q.y) / TAU * 24.0;
	float across = abs(fract(turn) - 0.5) * r * TAU / 24.0;
	float mark = max(line(r - 74.0, 1.2, aa), line(r - 66.0, 0.6, aa));
	mark = max(mark, line(across, 0.7, aa) * step(80.0, r) * step(r, mod(floor(turn), 2.0) < 0.5 ? 100.0 : 90.0));
	paint = mix(paint, vec3(0.2, 0.42, 0.46), mark);
	paint = mix(paint, vec3(0.42, 0.62, 0.66), padlock(q, aa));
	return mix(paint, vec3(0.13, 0.3, 0.34), line(box(p - size * 0.5, size * 0.5 - RIM, 2.0), 1.0, aa));
}

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 q = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float card = box(q, size * 0.5, 7.0);
	float lit = clamp((v - resting) * 5.0, 0.0, 1.0);

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), (0.6 - 0.6 * empty) * (1.0 - smoothstep(-6.0, 14.0, box(q - vec2(5.0, 9.0), size * 0.5, 9.0))));
	over(result, border.rgb, lit * 0.5 * (1.0 - smoothstep(4.0, MARGIN - 2.0, card)));
	over(result, border.rgb, lit * fill(card - 6.0, aa));
	if (empty > 0.5) {
		over(result, vec3(0.015, 0.045, 0.055), 0.82 * fill(card, aa));
		over(result, vec3(0.2, 0.45, 0.48), max(line(card + 1.5, 1.2, aa), 0.5 * line(card + 9.0, 0.7, aa)));
	} else {
		over(result, INK, fill(card - 2.0, aa));
		over(result, s > 0.5 ? face(at, size, aa) : back(at, size, aa), fill(card, aa));
	}
	COLOR = result * modulate_color;
}
