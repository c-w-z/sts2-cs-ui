shader_type canvas_item;

#include "table_view.gdshaderinc"

// The ivory margin around the picture of an event, with a shadow. The picture shows through the hole in the middle.
// Matches EventPage.PrintMargin.
const float BORDER = 13.0;
const float MARGIN = 26.0;
const vec3 IVORY = vec3(0.94, 0.915, 0.84);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 q = at - size * 0.5;
	float aa = max(length(vec2(dFdx(at.x), dFdy(at.x))), 0.001) * 0.75;
	float edge = box(q, size * 0.5, 4.0);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-10.0, 14.0, box(q - vec2(5.0, 8.0), size * 0.5, 6.0))));
	over(result, INK, fill(edge, aa));
	vec3 paper = IVORY * (0.96 + 0.05 * hash(floor(at * 0.7) + 64.0));
	float hole = box(q, size * 0.5 - BORDER, 1.0);
	paper = mix(INK, paper, fill(2.2 - hole, aa));
	over(result, paper, fill(edge + 2.0, aa));
	result.a *= 1.0 - fill(hole, aa);
	COLOR = result * modulate_color;
}
