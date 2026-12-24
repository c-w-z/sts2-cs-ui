shader_type canvas_item;

#include "table_view.gdshaderinc"

// The window of a verb for a control of any size: a title bar with a lit line, a body with a faint engraved star chart,
// and a darker foot. Set by VerbWindow. The quad is enlarged to make room for the shadow.
uniform float title = 64.0;
uniform float foot = 0.0;
// The title line starts here, next to the tile in the corner.
uniform float line_start = 20.0;
// Matches VerbWindow.Kind. 0: a window, 1: only a title bar, which fills the control and has a diamond at both ends of
// its line, 2: only the star chart.
uniform int kind = 0;

const float MARGIN = 26.0;
const float LINE_GAP = 9.0;
const float RIM = 14.0;

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

float ticks(vec2 q, float r, float count, float inner, float outer, float aa) {
	float turn = abs(fract(atan(q.y, q.x) / TAU * count) - 0.5) * TAU / count * r;
	return line(turn, 0.6, aa) * step(inner, r) * step(r, outer);
}

float chart(vec2 q, float radius, float aa) {
	float r = length(q);
	float ink = max(line(r - radius, 1.1, aa), line(r - radius * 0.93, 0.6, aa));
	ink = max(ink, ticks(q, r, 60.0, radius * 0.93, radius, aa));
	ink = max(ink, line(r - radius * 0.62, 0.8, aa));
	ink = max(ink, ticks(q, r, 12.0, radius * 0.62, radius * 0.7, aa));
	ink = max(ink, line(r - radius * 0.24, 0.8, aa));
	for (int i = 0; i < 3; i++) {
		float turn = TAU * (float(i) / 3.0 + 0.08);
		vec2 station = q - vec2(cos(turn), sin(turn)) * radius * 0.62;
		ink = max(ink * smoothstep(-aa, aa, length(station) - radius * 0.11), line(length(station) - radius * 0.11, 0.9, aa));
	}
	return ink;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 middle = size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	if (kind == 2) {
		COLOR = vec4(BRONZE, 0.3 * chart(at - middle, min(middle.x, middle.y), aa)) * modulate_color;
	} else {
		float bar = kind == 1 ? size.y : title;
		vec4 result = vec4(0.0);
		over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-10.0, 16.0, box(at - middle - vec2(5.0, 9.0), middle, 8.0))));

		float panel = box(at - middle, middle, 5.0);
		float inside = fill(panel, aa);
		over(result, vec3(0.045, 0.095, 0.14), 0.95 * inside);
		vec2 body = vec2(size.x * 0.5, mix(bar, size.y - foot, 0.5));
		float height = size.y - foot - bar;
		if (height > 40.0) {
			float lines = chart(at - body, min(size.x, height) * 0.46, aa);
			over(result, BRONZE, 0.17 * lines * inside);
		}
		float bars = max(fill(at.y - bar, aa), fill(size.y - foot - at.y, aa));
		over(result, vec3(0.018, 0.034, 0.05), 0.93 * inside * bars);
		over(result, GLOW, 0.3 * line(panel + 1.2, 1.0, aa));

		float y = at.y - bar + LINE_GAP;
		float left = line_start;
		float right = size.x - RIM;
		vec3 lit = GLOW * vec3(0.6, 0.85, 0.88);
		float title_line = line(y, 0.9, aa) * step(left, at.x) * step(at.x, right);
		if (kind == 1) {
			float diamond = min(abs(at.x - left), abs(at.x - right)) + abs(y);
			title_line = max(title_line * step(9.0, diamond), fill(diamond - 5.0, aa));
		}
		over(result, lit, 0.85 * title_line);
		COLOR = result * modulate_color;
	}
}
