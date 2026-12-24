shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile of an aspect with a glyph of its own, for the groups of a catalogue and for filters. Matches CatalogueTile.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
uniform vec4 border : source_color = vec4(0.47, 0.95, 0.98, 1.0);
uniform int glyph = 0;
// The width of the tile in pixels. Its quad is enlarged to make room for the glow.
uniform float size = 48.0;

// 1.0 for a filter that is on. Others are a dark place in which the tile can lie.
uniform float lit = 1.0;
uniform float hover = 0.0;

const float HALF = 20.0;
const float MARGIN = 5.0;
const float COLOR_HALF = 16.4;
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

float turned_box(vec2 p, float half_width) {
	return (abs(p.x) + abs(p.y) - half_width) * 0.7071;
}

float star(vec2 p, float points, float inner, float outer) {
	float part = TAU / points;
	float turn = abs(mod(atan(p.x, -p.y) + part * 0.5, part) - part * 0.5);
	vec2 q = length(p) * vec2(cos(turn), sin(turn));
	vec2 tip = vec2(outer, 0.0);
	vec2 edge = inner * vec2(cos(part * 0.5), sin(part * 0.5)) - tip;
	vec2 across = q - tip;
	return dot(across, normalize(vec2(edge.y, -edge.x)));
}

// x: what is printed in ink, y: what stays bare paper on it.
vec2 mark(vec2 p, float aa) {
	float r = length(p);
	if (glyph == 1) {
		// A gate.
		float arch = max(min(box(p - vec2(0.0, 4.5), vec2(8.5, 7.0), 0.0), length(p + vec2(0.0, 2.5)) - 8.5), p.y - 11.0);
		float way = min(box(p - vec2(0.0, 5.5), vec2(4.2, 6.5), 0.0), length(p + vec2(0.0, 1.5)) - 4.2);
		return vec2(fill(arch, aa), fill(max(way, p.y - 11.0), aa));
	}
	if (glyph == 2) {
		return vec2(fill(r - 9.0, aa), fill(r - 5.4, aa));
	}
	if (glyph == 3) {
		return vec2(fill(turned_box(p, 12.5), aa), fill(turned_box(p, 7.2), aa));
	}
	if (glyph == 4) {
		return vec2(fill(star(p, 8.0, 5.6, 13.5), aa), fill(r - 3.4, aa));
	}
	if (glyph == 5) {
		// A coin with a square hole.
		return vec2(fill(r - 10.5, aa), max(line(r - 7.8, 0.7, aa), fill(box(p, vec2(3.0), 0.0), aa)));
	}
	if (glyph == 6) {
		// An eye.
		float lids = max(length(p - vec2(0.0, 7.5)), length(p + vec2(0.0, 7.5))) - 14.6;
		float rays = line(abs(fract(atan(p.x, -p.y) / TAU * 16.0) - 0.5) * r * TAU / 16.0, 0.7, aa) * fill(abs(r - 12.6) - 1.4, aa);
		return vec2(max(fill(lids, aa), rays * step(2.0, abs(p.y))), max(fill(max(lids + 1.8, 4.6 - r), aa), fill(r - 1.6, aa)));
	}
	if (glyph == 7) {
		// The moon between two stars.
		float moon = max(length(p + vec2(1.0, 0.0)) - 10.0, 8.6 - length(p - vec2(3.6, -1.6)));
		return vec2(max(fill(moon, aa), fill(star(p - vec2(5.0, -1.0), 4.0, 1.5, 5.4), aa)), 0.0);
	}
	if (glyph == 8) {
		vec2 q = abs(p) - 5.4;
		return vec2(fill(length(q) - 3.6, aa), 0.0);
	}
	if (glyph == 9) {
		// A pair of crossed blades.
		vec2 q = vec2(abs(p.x + p.y), p.x - p.y) * 0.7071;
		vec2 w = vec2(abs(p.x - p.y), -p.x - p.y) * 0.7071;
		float blade = min(max(q.x - 1.7, abs(q.y) - 13.0), max(w.x - 1.7, abs(w.y) - 13.0));
		float guard = min(box(vec2(p.x + p.y, p.x - p.y) * 0.7071 - vec2(0.0, -7.6), vec2(4.6, 1.2), 0.4),
			box(vec2(p.x - p.y, -p.x - p.y) * 0.7071 - vec2(0.0, -7.6), vec2(4.6, 1.2), 0.4));
		return vec2(max(fill(blade, aa), fill(guard, aa)), 0.0);
	}
	if (glyph == 10) {
		// A shield.
		float shield = max(max(abs(p.x) - 9.0, -p.y - 10.0), length(p + vec2(0.0, 1.5) - vec2(-sign(p.x) * 5.0, 0.0)) - 14.2);
		return vec2(fill(shield, aa), fill(max(shield + 2.6, -p.x * p.y), aa));
	}
	if (glyph == 11) {
		// A burning star.
		return vec2(max(fill(star(p, 4.0, 4.2, 14.0), aa), line(r - 9.4, 0.9, aa)), fill(turned_box(p, 3.6), aa));
	}
	return vec2(0.0);
}

void vertex() {
	VERTEX += (UV - 0.5) * size * MARGIN / HALF;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0 * (HALF + MARGIN);
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float tile = box(p, vec2(HALF - 0.5), 4.0);

	vec2 printed = mark(p, aa);
	vec3 bright = mix(flat_color.rgb, INK, printed.x);
	bright = mix(bright, PAPER, printed.y);
	vec3 unlit = mix(NIGHT * 0.8, flat_color.rgb, 0.12);
	unlit = mix(unlit, mix(vec3(0.24, 0.36, 0.4), flat_color.rgb, 0.4), printed.x * (1.0 - printed.y));
	vec3 paint = mix(unlit, bright, lit);
	vec3 rim = mix(vec3(0.16, 0.27, 0.3), INK, lit);

	vec4 result = vec4(0.0);
	over(result, border.rgb, hover * 0.35 * (1.0 - smoothstep(0.0, MARGIN, tile)));
	over(result, border.rgb, hover * fill(tile - 2.4, aa));
	over(result, INK, fill(tile, aa));
	over(result, rim, fill(tile, aa) * (1.0 - fill(tile + 1.4, aa)));
	over(result, paint, fill(box(p, vec2(COLOR_HALF), 1.5), aa));
	COLOR = result * modulate_color;
}
