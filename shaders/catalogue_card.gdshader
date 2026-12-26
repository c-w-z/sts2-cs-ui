shader_type canvas_item;

#include "table_view.gdshaderinc"

// The small cards of a collection that show no face: an empty place for a thing that was not found yet, and the back
// of a card that is still locked. Drawn on a quad like that of small_card.gdshader.
uniform float locked = 0.0;
uniform vec4 border : source_color = vec4(0.0);

const vec2 CARD = vec2(92.0, 134.0);
const float MARGIN = 16.0;
const float RIM = 2.4;
const float BORDER = 5.0;
// Half of the height of the padlock.
const float LOCK = 20.0;

varying float above;

void vertex() {
	above = min(card_lift(MODEL_MATRIX), lift_within(MARGIN));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * (CARD + 2.0 * MARGIN) - MARGIN;
	vec2 q = p - CARD * 0.5;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float card = box(q, CARD * 0.5, 3.5);

	vec4 result = vec4(0.0);
	over(result, border.rgb, border.a * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 1.0, card)));
	over(result, border.rgb, border.a * fill(card - RIM - BORDER, aa));
	if (locked > 0.5) {
		cast_shadow(result, box(from_lamp(q, above), CARD * 0.5 + RIM, 5.0), above);
		over(result, INK, fill(card - RIM, aa));
		vec2 n = q / (CARD.x * 0.5);
		vec3 paint = sealed_print(n, aa / (CARD.x * 0.5));
		paint = mix(paint, SEAL_LINES, line(card + 7.0, 0.7, aa));
		paint = mix(paint, SEAL_LOCK, fill(padlock(q / LOCK, false), aa / LOCK));
		over(result, paint, fill(card, aa));
	} else {
		over(result, vec3(0.004, 0.012, 0.016), fill(card, aa));
		over(result, vec3(0.13, 0.27, 0.3), line(card + 0.6, 0.9, aa));
		vec2 mark = q - vec2(0.0, 46.0);
		// Where the name would be.
		over(result, vec3(0.13, 0.27, 0.3), 0.7 * line(mark.y + 24.0, 0.5, aa) * fill(abs(q.x) - 34.0, aa));
		over(result, vec3(0.2, 0.38, 0.41), 0.8 * fill(length(vec2(abs(abs(mark.x) - 7.0) - 7.0, mark.y)) - 1.7, aa));
	}
	COLOR = result * modulate_color;
}
