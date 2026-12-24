shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card for a relic: a flat color print behind the icon, paper for the name below it. Matches RelicCards.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);

const vec2 CARD = vec2(92.0, 134.0);
const float MARGIN = 10.0;
const float PRINT_BOTTOM = 86.0;

const vec3 PAPER = vec3(0.945, 0.92, 0.835);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * (CARD + 2.0 * MARGIN) - MARGIN;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec4 result = vec4(0.0);

	vec2 middle = CARD * 0.5;
	over(result, vec3(0.0), 0.4 * (1.0 - smoothstep(-2.0, 8.0, box(p - middle - vec2(2.0, 3.0), middle, 6.0))));
	float card = box(p - middle, middle, 5.0);
	over(result, INK, fill(card, aa));
	float paper = box(p - middle, middle - 1.6, 4.0);
	over(result, PAPER * mix(1.0, 0.9, smoothstep(PRINT_BOTTOM, CARD.y, p.y)), fill(paper, aa));

	// The print: rays around the icon, darker towards the corners.
	vec2 print_middle = vec2(CARD.x * 0.5, PRINT_BOTTOM * 0.5 + 1.0);
	float print = box(p - print_middle, vec2(CARD.x * 0.5 - 3.6, PRINT_BOTTOM * 0.5 - 3.0), 2.5);
	vec2 q = p - print_middle;
	float r = length(q);
	float sector = abs(fract(atan(q.y, q.x) / TAU * 18.0) - 0.5) * TAU / 18.0 * r;
	vec3 tone = flat_color.rgb * mix(1.08, 0.78, smoothstep(18.0, 62.0, r));
	tone = mix(tone, flat_color.rgb * 0.62, fill(sector - 0.06 * max(r - 26.0, 0.0), aa));
	over(result, tone, fill(max(print, paper), aa));

	COLOR = result * modulate_color;
}
