shader_type canvas_item;

#include "table_view.gdshaderinc"

// The dark band behind the title of an act: a strip of night with a star chart. Vanilla fades it in up to VISIBLE.
const float VISIBLE = 0.25;

varying vec2 at;

void vertex() {
	at = VERTEX;
}

void fragment() {
	float alpha = clamp(COLOR.a / VISIBLE, 0.0, 1.0);
	vec2 size = at / max(UV, vec2(0.0001));
	vec2 p = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float edge = size.y * 0.5 - abs(p.y);
	float far = abs(p.x) / (size.x * 0.5);

	vec3 paint = mix(vec3(0.035, 0.085, 0.105), vec3(0.012, 0.03, 0.04), far);
	float r = length(p);
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float chart = max(line(r - 420.0, 1.2, aa), line(r - 432.0, 0.6, aa));
	chart = max(chart, line(r - 560.0, 0.9, aa) * step(0.4, fract(turn * 96.0)));
	chart = max(chart, line(abs(fract(turn * 36.0) - 0.5) / 36.0 * TAU * r, 0.6, aa) * step(432.0, r) * step(r, 470.0));
	paint = mix(paint, BRONZE, 0.4 * chart);
	float ends = 1.0 - smoothstep(0.55, 0.98, far);
	paint = mix(paint, vec3(0.42, 0.72, 0.74), 0.8 * max(line(edge - 7.0, 1.0, aa), 0.5 * line(edge - 13.0, 0.6, aa)) * ends);
	// A small diamond in the middle of each line.
	float diamond = abs(p.x) + abs(edge - 7.0) - 6.0;
	paint = mix(paint, vec3(0.72, 0.96, 0.98), fill(diamond, aa));
	COLOR = vec4(paint, alpha * 0.9 * (1.0 - smoothstep(0.6, 1.0, far)));
}
