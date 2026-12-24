shader_type canvas_item;

#include "table_view.gdshaderinc"

// Ink drawings on the verb blocks of the piles.
// 0: a deck with an eye on it, 1: a card that falls, 2: a flame.
uniform int kind = 0;

const float WIDTH = 0.065;

vec2 turned(vec2 p, float angle) {
	return vec2(p.x * cos(angle) + p.y * sin(angle), p.y * cos(angle) - p.x * sin(angle));
}

// A drop with its tip at the top.
float drop(vec2 p, vec2 middle, float r, float tip) {
	p -= middle;
	float t = clamp(-p.y / (tip * r), 0.0, 1.0);
	float wide = r * sqrt(max(1.0 - t, 0.0)) * (1.0 - 0.35 * t);
	return p.y > 0.0 ? length(p) - r : max(abs(p.x) - wide, -p.y - tip * r);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float ink = 0.0;

	if (kind == 0) {
		float behind = box(p - vec2(0.2, -0.14), vec2(0.44, 0.62), 0.08);
		float front = box(p - vec2(-0.12, 0.12), vec2(0.44, 0.62), 0.08);
		ink = line(behind, WIDTH, aa) * (1.0 - fill(front - WIDTH, aa));
		ink = max(ink, line(front, WIDTH, aa));
		vec2 eye = p - vec2(-0.12, 0.12);
		float lids = max(length(eye - vec2(0.0, 0.3)), length(eye + vec2(0.0, 0.3))) - 0.42;
		ink = max(ink, line(lids, WIDTH * 0.8, aa));
		ink = max(ink, fill(length(eye) - 0.09, aa));
	} else if (kind == 1) {
		vec2 q = turned(p - vec2(0.1, 0.16), -0.38);
		ink = line(box(q, vec2(0.42, 0.58), 0.08), WIDTH, aa);
		vec2 arrow = q;
		ink = max(ink, fill(max(abs(arrow.x) - WIDTH, abs(arrow.y + 0.08) - 0.24), aa));
		ink = max(ink, fill(max(abs(arrow.x) * 0.85 + arrow.y - 0.34, -arrow.y + 0.08), aa));
		float trail = max(line(turned(p - vec2(-0.62, -0.42), -0.38).x, WIDTH * 0.7, aa), line(turned(p - vec2(-0.34, -0.7), -0.38).x, WIDTH * 0.7, aa));
		ink = max(ink, trail * fill(length(p - vec2(-0.56, -0.62)) - 0.3, aa));
	} else {
		vec2 q = p + vec2(0.12 * sin(p.y * 4.2 + 0.6), 0.0);
		float flame = drop(q, vec2(0.0, 0.3), 0.55, 2.1);
		float heart = drop(q, vec2(0.02, 0.46), 0.26, 2.0);
		ink = fill(flame, aa) * (1.0 - fill(heart, aa));
	}
	COLOR = vec4(INK, ink) * modulate_color;
}
