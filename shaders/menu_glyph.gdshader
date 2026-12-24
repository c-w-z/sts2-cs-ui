shader_type canvas_item;

#include "table_view.gdshaderinc"

// A square button that shows a sign in ink on a round pill of ivory paper. Set by MenuGlyph.
// 0: a page of notes, 1: a dustbin.
uniform int glyph = 0;
// Vanilla animates this: 1.0 at rest and more on hover.
uniform float v = 1.0;

const float SIDE = 100.0;
const vec2 PILL = vec2(44.0, 34.0);
const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);
const vec3 WARNING = vec3(0.6, 0.15, 0.125);

float page(vec2 p, float aa) {
	float sheet = max(box(p, vec2(15.0, 19.0), 1.0), (p.x - p.y - 25.0) * 0.707);
	float mark = line(sheet + 1.4, 1.5, aa);
	vec2 fold = p - vec2(10.5, -14.5);
	mark = max(mark, fill(max(max(-fold.x - 4.0, fold.y - 4.0), (fold.x - fold.y) * 0.707), aa));
	mark = max(mark, line(p.y + 8.0, 1.1, aa) * step(-9.0, p.x) * step(p.x, 3.0));
	float row = floor(p.y / 6.0 + 0.5);
	mark = max(mark, line(p.y - row * 6.0, 1.0, aa) * step(0.0, row) * step(row, 2.0) * step(-9.0, p.x) * step(p.x, row > 1.0 ? 3.0 : 9.0));
	return mark;
}

float bin(vec2 p, float aa) {
	float width = 12.5 - (p.y + 9.0) * 0.12;
	float body = max(abs(p.x) - width, abs(p.y - 5.0) - 14.0);
	float mark = fill(body, aa) * (1.0 - fill(abs(abs(p.x) - 5.5) - 1.1, aa) * fill(abs(p.y - 5.0) - 9.5, aa));
	mark *= 1.0 - fill(abs(p.x) - 1.1, aa) * fill(abs(p.y - 5.0) - 9.5, aa);
	mark = max(mark, fill(box(p + vec2(0.0, 13.5), vec2(16.0, 2.2), 1.0), aa));
	return max(mark, line(box(p + vec2(0.0, 17.0), vec2(5.0, 3.0), 1.5), 1.1, aa));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIDE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float body = box(p, PILL, PILL.y);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 7.0, box(p - vec2(1.0, 4.0), PILL, PILL.y))));
	vec3 paint = mix(PAPER, CYAN, clamp((v - 1.0) * 4.0, 0.0, 0.8));
	paint *= 1.0 - 0.14 * smoothstep(4.0, PILL.y, p.y);
	paint = mix(paint, BRONZE, 0.8 * line(body + 4.0, 0.7, aa));
	paint = glyph == 0 ? mix(paint, INK, page(p, aa)) : mix(paint, WARNING, bin(p, aa));
	over(result, paint, fill(body, aa));
	COLOR = result * modulate_color;
}
