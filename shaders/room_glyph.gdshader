shader_type canvas_item;

#include "table_view.gdshaderinc"

// Drawings on the tiles of verbs outside of fights: bare paper with thick ink outlines. Matches VerbGlyph.
uniform int kind = 0;

const float INKED = 0.05;
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

vec2 turned(vec2 p, float angle) {
	return vec2(p.x * cos(angle) + p.y * sin(angle), p.y * cos(angle) - p.x * sin(angle));
}

float capsule(vec2 p, vec2 a, vec2 b, float r) {
	vec2 along = b - a;
	return length(p - a - along * clamp(dot(p - a, along) / dot(along, along), 0.0, 1.0)) - r;
}

float ellipse(vec2 p, vec2 r) {
	return (length(p / r) - 1.0) * min(r.x, r.y);
}

// A drop with its tip at the top.
float drop(vec2 p, vec2 middle, float r, float tip) {
	p -= middle;
	float t = clamp(-p.y / (tip * r), 0.0, 1.0);
	float wide = r * sqrt(max(1.0 - t, 0.0)) * (1.0 - 0.35 * t);
	return p.y > 0.0 ? length(p) - r : max(abs(p.x) - wide, -p.y - tip * r);
}

// An almond with an iris.
float eye(vec2 p, float size, float aa) {
	float lids = max(length(p - vec2(0.0, 0.6 * size)), length(p + vec2(0.0, 0.6 * size))) - size;
	return max(line(lids, INKED * 0.6, aa), fill(length(p) - 0.22 * size, aa));
}

float zed(vec2 p, float size, float aa) {
	p /= size;
	float mark = min(capsule(p, vec2(-0.5, -0.6), vec2(0.5, -0.6), 0.2), capsule(p, vec2(-0.5, 0.6), vec2(0.5, 0.6), 0.2));
	return fill(min(mark, capsule(p, vec2(0.5, -0.6), vec2(-0.5, 0.6), 0.2)), aa / size);
}

float zigzag(float x) {
	return abs(fract(x) - 0.5) - 0.25;
}

// Paper with an ink outline.
void cut(inout vec4 result, float shape, float aa) {
	over(result, INK, fill(shape - INKED, aa));
	over(result, PAPER, fill(shape + INKED, aa));
}

void ink(inout vec4 result, float cover) {
	over(result, INK, cover);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec4 result = vec4(0.0);

	if (kind == 0) {
		// A card torn in two.
		for (float side = -1.0; side < 2.0; side += 2.0) {
			vec2 q = turned(p - vec2(side * 0.1, side * 0.05), side * 0.13);
			float half_card = max(box(q, vec2(0.52, 0.78), 0.07), 0.04 - side * (q.x - zigzag(q.y * 1.25) * 0.55));
			cut(result, half_card, aa);
			ink(result, eye(q, 0.5, aa) * fill(half_card + INKED, aa));
		}
	} else if (kind == 1) {
		// Rest: a crescent moon, and sleep.
		float moon = max(length(p - vec2(-0.12, 0.08)) - 0.74, 0.6 - length(p - vec2(0.24, -0.14)));
		cut(result, moon, aa);
		ink(result, zed(p - vec2(0.2, 0.12), 0.24, aa));
		ink(result, zed(p - vec2(0.6, -0.34), 0.17, aa));
		ink(result, zed(p - vec2(0.36, -0.74), 0.11, aa));
	} else if (kind == 2) {
		// Smith: a hammer that strikes sparks.
		vec2 q = turned(p - vec2(0.06, -0.06), -0.7);
		cut(result, box(q - vec2(0.0, 0.28), vec2(0.1, 0.62), 0.05), aa);
		cut(result, box(q - vec2(-0.04, -0.4), vec2(0.5, 0.24), 0.06), aa);
		ink(result, line(q.x - 0.24, INKED * 0.6, aa) * fill(abs(q.y + 0.4) - 0.24, aa));
		float spark = min(capsule(p, vec2(-0.86, -0.1), vec2(-0.7, 0.0), 0.045), capsule(p, vec2(-0.72, 0.42), vec2(-0.6, 0.28), 0.045));
		ink(result, fill(min(spark, capsule(p, vec2(-0.92, 0.24), vec2(-0.74, 0.2), 0.045)), aa));
	} else if (kind == 3) {
		// Dig: a spade.
		vec2 q = turned(p, 0.6);
		cut(result, capsule(q, vec2(0.0, -0.62), vec2(0.0, 0.2), 0.085), aa);
		cut(result, capsule(q, vec2(-0.2, -0.76), vec2(0.2, -0.76), 0.1), aa);
		float blade = max(box(q - vec2(0.0, 0.42), vec2(0.34, 0.5), 0.1), abs(q.x) * 0.8 + q.y - 0.94);
		cut(result, blade, aa);
		ink(result, fill(capsule(q, vec2(0.0, 0.06), vec2(0.0, 0.42), 0.035), aa));
	} else if (kind == 4) {
		// Lift: a dumbbell.
		vec2 q = turned(p, -0.45);
		cut(result, box(q, vec2(0.6, 0.08), 0.02), aa);
		q.x = abs(q.x);
		cut(result, box(q - vec2(0.72, 0.0), vec2(0.13, 0.3), 0.06), aa);
		cut(result, box(q - vec2(0.46, 0.0), vec2(0.15, 0.5), 0.06), aa);
	} else if (kind == 5) {
		// Cook: a steaming pot.
		cut(result, capsule(vec2(abs(p.x), p.y), vec2(0.6, 0.2), vec2(0.8, 0.12), 0.08), aa);
		cut(result, max(length(p - vec2(0.0, 0.1)) - 0.68, 0.1 - p.y), aa);
		cut(result, box(p - vec2(0.0, 0.08), vec2(0.74, 0.1), 0.05), aa);
		for (float x = -0.34; x < 0.4; x += 0.34) {
			float steam = abs(p.x - x - 0.07 * sin(p.y * 9.0 + x * 5.0)) - 0.045;
			ink(result, fill(max(steam, abs(p.y + 0.5) - 0.28), aa));
		}
	} else if (kind == 6) {
		// Hatch: an egg with a crack.
		float egg = ellipse(p - vec2(0.0, 0.1), vec2(0.6, p.y < 0.1 ? 0.92 : 0.74));
		cut(result, egg, aa);
		ink(result, line(p.y + 0.02 - zigzag(p.x * 2.6) * 0.62, INKED * 1.1, aa) * fill(egg, aa));
	} else if (kind == 7) {
		// Clone: the same card twice.
		cut(result, box(p - vec2(0.2, -0.14), vec2(0.46, 0.64), 0.07), aa);
		cut(result, box(p - vec2(-0.16, 0.14), vec2(0.46, 0.64), 0.07), aa);
		ink(result, eye(p - vec2(-0.16, 0.14), 0.42, aa));
	} else if (kind == 8) {
		// Mend: a heart with stitches.
		vec2 q = vec2(abs(p.x), p.y);
		float heart = min(length(q - vec2(0.36, -0.26)) - 0.42, max((q.x + q.y - 0.75) * 0.7071, max(-q.y - 0.26, q.x - 0.78)));
		cut(result, heart, aa);
		vec2 stitch = turned(p - vec2(0.0, 0.05), 0.5);
		ink(result, fill(capsule(stitch, vec2(0.0, -0.42), vec2(0.0, 0.42), 0.04), aa));
		stitch.y = abs(abs(stitch.y) - 0.2);
		ink(result, fill(capsule(stitch, vec2(-0.16, 0.1), vec2(0.16, 0.1), 0.04), aa));
	} else if (kind == 9) {
		// Kindle: a flame.
		vec2 q = p + vec2(0.12 * sin(p.y * 4.2 + 0.6), 0.0);
		cut(result, drop(q, vec2(0.0, 0.32), 0.54, 2.1), aa);
		ink(result, fill(drop(q, vec2(0.02, 0.5), 0.26, 2.0), aa));
	} else if (kind == 10) {
		// Evolve: a feather.
		vec2 q = turned(p, 0.6);
		float vane = max(length(q - vec2(0.62, -0.12)) - 0.98, length(q + vec2(0.62, 0.12)) - 0.98);
		cut(result, vane, aa);
		float barbs = line(fract((q.y + abs(q.x) * 0.9) * 3.4) - 0.5, 0.1, aa * 3.4);
		ink(result, barbs * fill(vane + 0.1, aa) * step(0.05, q.x));
		ink(result, fill(capsule(q, vec2(0.0, -0.5), vec2(0.0, 0.94), 0.045), aa));
	} else {
		// Restore: a bone.
		vec2 q = abs(turned(p, 0.7));
		cut(result, min(box(q, vec2(0.13, 0.6), 0.02), length(q - vec2(0.17, 0.62)) - 0.22), aa);
	}
	COLOR = result * modulate_color;
}
