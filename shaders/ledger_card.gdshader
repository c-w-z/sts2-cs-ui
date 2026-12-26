shader_type canvas_item;

#include "table_view.gdshaderinc"

// A card in the list of a deck, small enough to stand in a line of text: the color of its picture with a sign for its
// type, paper in the color of its rarity, and a strip in the color of its pool. Matches RunJournal.
uniform vec4 print_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
uniform vec4 paper_color : source_color = vec4(0.96, 0.94, 0.86, 1.0);
uniform vec4 foot_color : source_color = vec4(0.66, 0.64, 0.56, 1.0);
// 0: a skill, 1: an attack, 2: a power, 3: anything else.
uniform int type = 0;

const vec2 HALF = vec2(13.0, 18.0);
const vec3 SIGN = vec3(0.985, 0.965, 0.9);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 40.0;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float card = box(p, HALF, 2.0);
	vec4 result = vec4(0.0);
	// It is printed small, and so is its shadow.
	cast_shadow(result, box(from_lamp(p, 0.4 * FIXED), HALF, 2.0), 0.4 * FIXED);
	over(result, INK, fill(card, aa));
	vec3 paint = p.y < 2.0 ? print_color.rgb : paper_color.rgb;
	paint = mix(paint, foot_color.rgb, fill(12.0 - p.y, aa));
	paint = mix(paint, INK, fill(abs(p.y - 2.0) - 0.6, aa));

	vec2 q = p - vec2(0.0, -7.0);
	float mark;
	if (type == 1) {
		mark = min(abs(q.x + q.y), abs(q.x - q.y)) * 0.7071 - 1.3;
		mark = max(mark, max(abs(q.x), abs(q.y)) - 4.6);
	} else if (type == 2) {
		mark = abs(length(q) - 4.0) - 1.3;
	} else if (type == 0) {
		mark = max(max(abs(q.x) - 4.4, -q.y - 4.6), (abs(q.x) + q.y - 5.4) * 0.7071);
	} else {
		mark = (abs(q.x) + abs(q.y) - 4.0) * 0.7071;
	}
	paint = mix(paint, SIGN, fill(mark, aa));
	over(result, paint, fill(card + 1.8, aa));
	COLOR = result * modulate_color;
}
