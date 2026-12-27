shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile that is clipped to the sheet of a popup and tells what kind of message it is: a flat color in a thick ink
// border with an ink drawing. Like the aspects of Cultist Simulator it is plain and drawn by an unsteady hand.
uniform vec3 paint = vec3(0.13, 0.76, 0.82);
// 0: an open eye, 1: a closed eye, 2: a skull, 3: a triangle with a mark.
uniform int glyph = 0;

const float SIZE = 104.0;

float segment(vec2 p, vec2 from, vec2 to) {
	vec2 way = to - from;
	return length(p - from - way * clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0));
}

// The place where two circles overlap: an almond.
float almond(vec2 p, float half_width, float half_height) {
	float radius = (half_width * half_width + half_height * half_height) / (2.0 * half_height);
	return length(vec2(p.x, abs(p.y) + radius - half_height)) - radius;
}

float eye(vec2 p) {
	// The upper lid is heavier.
	float lid = abs(almond(p, 33.0, 18.0)) - (p.y < 0.0 ? 3.0 : 2.4);
	float iris = max(abs(length(p - vec2(0.5, -0.5)) - 11.5) - 2.2, almond(p, 33.0, 18.0));
	return min(min(lid, iris), length(p - vec2(0.5, 0.0)) - 5.2);
}

float closed_eye(vec2 p) {
	vec2 q = p - vec2(0.0, -4.0);
	float lid = q.y > 0.0 ? abs(almond(q, 32.0, 15.0)) - 2.4 : 1e3;
	float d = min(lid, length(vec2(abs(q.x) - 31.5, q.y)) - 2.4);
	for (int i = -2; i <= 2; i++) {
		float a = float(i) * 0.42;
		vec2 way = vec2(sin(a), cos(a));
		vec2 root = vec2(way.x * 34.0, 14.0 - abs(way.x) * 11.0);
		d = min(d, segment(q, root + way * 3.0, root + way * 12.0) - 1.8);
	}
	return d;
}

float skull(vec2 p) {
	// It leans, and the upper teeth are its jagged lower edge.
	p = mat2(vec2(0.985, 0.174), vec2(-0.174, 0.985)) * p;
	float head = length((p - vec2(1.0, -6.0)) * vec2(0.96, 1.04)) - 27.0;
	float jaw = box(p - vec2(-1.0, 16.0), vec2(13.0, 14.0), 5.0);
	float blend = clamp(0.5 + 0.5 * (jaw - head) / 9.0, 0.0, 1.0);
	float bone = mix(jaw, head, blend) - 9.0 * blend * (1.0 - blend);
	float teeth = 22.0 + 8.0 * abs(fract(p.x / 7.4 + 0.2) - 0.5);
	float d = abs(max(bone, (p.y - teeth) * 0.7)) - 2.1;
	d = min(d, length((p - vec2(-10.0, 0.0)) * vec2(1.0, 1.12)) - 5.0);
	d = min(d, length((p - vec2(10.5, -1.0)) * vec2(0.95, 1.08)) - 5.7);
	return min(d, length((p - vec2(0.0, 10.5)) * vec2(1.2, 0.9)) - 2.4);
}

float triangle(vec2 p) {
	vec2 a = vec2(0.0, -29.0);
	vec2 b = vec2(31.0, 24.0);
	vec2 q = vec2(abs(p.x), p.y);
	float d = min(segment(q, a, b), segment(q, vec2(0.0, 24.0), b)) - 2.6;
	d = min(d, segment(p, vec2(0.0, -11.0), vec2(0.0, 6.0)) - mix(3.6, 1.8, clamp((p.y + 11.0) / 17.0, 0.0, 1.0)));
	return min(d, length(p - vec2(0.0, 15.0)) - 3.2);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	// The hand that drew it was not steady.
	vec2 q = p + vec2(0.8 * sin(p.y * 0.12 + 1.0) + 0.35 * sin(p.y * 0.29 + 2.0), 0.8 * sin(p.x * 0.11 + 2.0) + 0.35 * sin(p.x * 0.27));
	float mark = glyph == 0 ? eye(q) : glyph == 1 ? closed_eye(q) : glyph == 2 ? skull(q) : triangle(q);
	mark = min(mark, length(abs(p) - vec2(38.0) * vec2(p.x * p.y > 0.0 ? 1.0 : 3.0, 1.0)) - 2.6);
	vec3 tile = mix(INK, paint, fill(box(p, vec2(46.0), 2.0), aa));
	tile = mix(tile, INK, fill(mark, aa));
	COLOR = vec4(tile, fill(box(p, vec2(51.0), 5.0), aa)) * modulate_color;
}
