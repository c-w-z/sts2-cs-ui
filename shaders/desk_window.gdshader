shader_type canvas_item;

#include "table_view.gdshaderinc"

// A large window of a verb that faces the player: a head for the title or the tabs above a bright line, a dark body
// with a faint star dial, and the tile of the verb over the corner. For a node of any size.

// Height of the head, in pixels.
uniform float head = 100.0;
uniform vec3 tile_color = vec3(0.89, 0.8, 0.11);
// 0: three levers, 1: an open book.
uniform int glyph = 0;

const float MARGIN = 48.0;
const float TILE = 31.0;

varying vec2 at;

float segment(vec2 p, vec2 from, vec2 to) {
	vec2 way = to - from;
	return length(p - from - way * clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0));
}

float ring(vec2 p, float radius) {
	return abs(length(p) - radius);
}

// Bronze lines of an astrolabe, only just visible.
float dial(vec2 p) {
	float d = min(min(ring(p, 300.0), ring(p, 290.0)), min(ring(p, 205.0), ring(p, 96.0)));
	float angle = atan(p.y, p.x);
	float r = length(p);
	float spoke = abs(fract(angle / TAU * 12.0) - 0.5) * TAU / 12.0 * r;
	d = min(d, r > 205.0 && r < 290.0 ? spoke : 1e3);
	float tick = abs(fract(angle / TAU * 72.0) - 0.5) * TAU / 72.0 * r;
	d = min(d, r > 290.0 && r < 300.0 ? tick : 1e3);
	for (int i = 0; i < 3; i++) {
		float a = float(i) * TAU / 3.0 - TAU / 4.0;
		d = min(d, ring(p - 96.0 * vec2(cos(a), sin(a)), 109.0));
	}
	return d;
}

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 p = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);

	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-10.0, 34.0, box(p - vec2(6.0, 12.0), size * 0.5, 8.0))));
	float panel = box(p, size * 0.5, 7.0);
	float inside = fill(panel, aa);
	over(result, vec3(0.04, 0.085, 0.12), 0.97 * inside);
	over(result, BRONZE, 0.13 * line(dial(at - vec2(size.x - 330.0, head + (size.y - head) * 0.56)), 0.8, aa) * step(head, at.y) * inside);
	over(result, vec3(0.018, 0.034, 0.05), inside * fill(at.y - head, aa));
	over(result, GLOW, 0.28 * line(panel + 1.2, 1.0, aa));
	float title = line(at.y - head, 1.1, aa) * step(TILE + 16.0, at.x) * step(at.x, size.x - 22.0);
	over(result, GLOW * vec3(0.6, 0.85, 0.88), 0.85 * title);

	// The tile hangs over the corner.
	vec2 i = at - vec2(12.0, 12.0);
	float square = box(i, vec2(TILE), 4.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 9.0, box(i - vec2(3.0, 5.0), vec2(TILE), 4.0))));
	float edge = max(abs(i.x), abs(i.y));
	float turn = (atan(i.y, i.x) / TAU + 0.5) * 24.0;
	float ray = fill(abs(fract(turn) - 0.5) * TAU / 24.0 * length(i) - 1.1, aa) * step(TILE - 6.5 - 4.0 * hash(vec2(floor(turn), 3.0)), edge);
	float mark = 1e3;
	if (glyph == 0) {
		for (int k = -1; k <= 1; k++) {
			float y = float(k) * 9.0;
			mark = min(mark, segment(i, vec2(-13.0, y), vec2(13.0, y)) - 1.3);
			mark = min(mark, length(i - vec2(k == 0 ? -5.0 : 5.0 + float(k), y)) - 3.6);
		}
	} else {
		vec2 page = vec2(abs(i.x), i.y - 2.0 * sin(abs(i.x) * 0.22));
		mark = abs(box(page - vec2(7.6, -1.0), vec2(7.0, 10.0), 1.0)) - 1.3;
		mark = min(mark, max(abs(abs(page.y + 1.0) - 3.0) - 0.8, abs(page.x - 7.6) - 3.6));
	}
	vec3 paint = mix(tile_color, INK, max(ray, fill(mark, aa)));
	over(result, mix(INK, paint, fill(edge - TILE + 4.0, aa)), fill(square, aa));

	// The size of the node cannot be told at the very edge of the quad.
	result.a *= step(1.5, min(at.x, at.y) + MARGIN);
	COLOR = result * modulate_color;
}
