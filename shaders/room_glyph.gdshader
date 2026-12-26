shader_type canvas_item;

#include "table_view.gdshaderinc"

// Drawings on the tiles of verbs outside of fights: thick ink outlines on the color of the tile. Matches VerbGlyph.
uniform int kind = 0;

const float INKED = 0.07;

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

// An almond with an iris.
float eye(vec2 p, float size, float aa) {
	float lids = max(length(p - vec2(0.0, 0.6 * size)), length(p + vec2(0.0, 0.6 * size))) - size;
	return max(line(lids, INKED * 0.6, aa), fill(length(p) - 0.22 * size, aa));
}

float zigzag(float x) {
	return abs(fract(x) - 0.5) - 0.25;
}

// A shape with an ink outline, which hides what is drawn behind it.
void cut(inout vec4 result, float shape, float aa) {
	over(result, INK, fill(shape - INKED, aa));
	result.a *= 1.0 - fill(shape + INKED, aa);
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
		// Dig: a spade.
		vec2 q = turned(p, 0.6);
		cut(result, capsule(q, vec2(0.0, -0.62), vec2(0.0, 0.2), 0.085), aa);
		cut(result, capsule(q, vec2(-0.2, -0.76), vec2(0.2, -0.76), 0.1), aa);
		float blade = max(box(q - vec2(0.0, 0.42), vec2(0.34, 0.5), 0.1), abs(q.x) * 0.8 + q.y - 0.94);
		cut(result, blade, aa);
		ink(result, fill(capsule(q, vec2(0.0, 0.06), vec2(0.0, 0.42), 0.035), aa));
	} else if (kind == 2) {
		// Lift: a dumbbell.
		vec2 q = turned(p, -0.45);
		cut(result, box(q, vec2(0.6, 0.08), 0.02), aa);
		q.x = abs(q.x);
		cut(result, box(q - vec2(0.72, 0.0), vec2(0.13, 0.3), 0.06), aa);
		cut(result, box(q - vec2(0.46, 0.0), vec2(0.15, 0.5), 0.06), aa);
	} else if (kind == 3) {
		// Cook: a steaming pot.
		cut(result, capsule(vec2(abs(p.x), p.y), vec2(0.6, 0.2), vec2(0.8, 0.12), 0.08), aa);
		cut(result, max(length(p - vec2(0.0, 0.1)) - 0.68, 0.1 - p.y), aa);
		cut(result, box(p - vec2(0.0, 0.08), vec2(0.74, 0.1), 0.05), aa);
		for (float x = -0.34; x < 0.4; x += 0.34) {
			float steam = abs(p.x - x - 0.07 * sin(p.y * 9.0 + x * 5.0)) - 0.045;
			ink(result, fill(max(steam, abs(p.y + 0.5) - 0.28), aa));
		}
	} else if (kind == 4) {
		// Hatch: an egg with a crack.
		float egg = ellipse(p - vec2(0.0, 0.1), vec2(0.6, p.y < 0.1 ? 0.92 : 0.74));
		cut(result, egg, aa);
		ink(result, line(p.y + 0.02 - zigzag(p.x * 2.6) * 0.62, INKED * 1.1, aa) * fill(egg, aa));
	} else if (kind == 5) {
		// Clone: the same card twice.
		cut(result, box(p - vec2(0.2, -0.14), vec2(0.46, 0.64), 0.07), aa);
		cut(result, box(p - vec2(-0.16, 0.14), vec2(0.46, 0.64), 0.07), aa);
		ink(result, eye(p - vec2(-0.16, 0.14), 0.42, aa));
	} else if (kind == 6) {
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
