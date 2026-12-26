shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card on the table: a flat color print up to the edges above a strip of paper for the name. The print only has
// hard edges in tones of the same color, never a gradient. Matches SmallCard.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// Matches Ground.
uniform int ground = 4;
// 1.0 for an empty place for a potion: a shallow pocket in the cloth with the outline of a bottle.
uniform float empty = 0.0;
// Around cards that are picked up, like the highlight of the cards in the hand.
uniform vec4 border : source_color = vec4(0.0);

const vec2 CARD = vec2(92.0, 134.0);
const float MARGIN = 16.0;
const float RIM = 2.4;
const float BORDER = 5.0;
const float PRINT_BOTTOM = 86.0;
const float HALF_PRINT = 46.0;

const vec3 PAPER = vec3(0.965, 0.945, 0.87);

float flask(vec2 q) {
	float belly = length(q) - 25.0;
	float neck = box(q - vec2(0.0, -32.0), vec2(7.5, 13.0), 1.5);
	float lip = box(q - vec2(0.0, -45.0), vec2(12.0, 4.0), 2.5);
	// The neck runs into the belly.
	float k = clamp(0.5 + 0.5 * (belly - neck) / 7.0, 0.0, 1.0);
	return min(mix(belly, neck, k) - 7.0 * k * (1.0 - k), lip);
}

varying float above;

void vertex() {
	above = min(card_lift(MODEL_MATRIX), lift_within(MARGIN));
	lay_corner(VERTEX, CARD * 0.5 + MARGIN, MODEL_MATRIX);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * (CARD + 2.0 * MARGIN) - MARGIN;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec2 middle = CARD * 0.5;
	float card = box(p - middle, middle, 4.0);
	vec4 result = vec4(0.0);

	if (empty > 0.5) {
		// As large as a card with its rim. The far and the left wall are in the shade, the near edge catches the light.
		float pocket = box(p - middle, middle + RIM, 9.0);
		over(result, STONE * 1.75, 0.5 * line(box(p - middle - vec2(0.7, 1.6), middle + RIM, 9.0), 1.1, aa));
		vec3 felt = NIGHT * (0.72 + 0.4 * brushed(p * 1.4));
		over(result, felt, 0.86 * fill(pocket, aa));
		float shade = 1.0 - smoothstep(0.0, 17.0, -box(from_lamp(p - middle, 11.0), middle + RIM, 9.0));
		over(result, INK, 0.75 * shade * fill(pocket, aa));
		float bottle = flask(p - middle - vec2(0.0, 9.0));
		over(result, INK, 0.6 * fill(bottle, aa));
		// Only the near edge of the dent catches the light.
		float near_edge = fill(flask(p - middle - vec2(1.0, 11.2)), aa * 1.5) * (1.0 - fill(bottle, aa));
		over(result, STONE * 1.5, 0.6 * near_edge * fill(pocket, aa));
	} else {
		cast_shadow(result, box(from_lamp(p - middle, above), middle + RIM, 5.0), above);
		over(result, border.rgb, border.a * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 1.0, card)));
		over(result, border.rgb, border.a * fill(card - RIM - BORDER, aa));
		over(result, INK, fill(card - RIM, aa));
		over(result, mix(PAPER, ground_print(flat_color.rgb, ground, (p - vec2(CARD.x, PRINT_BOTTOM) * 0.5) / HALF_PRINT, aa / HALF_PRINT), fill(p.y - PRINT_BOTTOM, aa)), fill(card, aa));
	}
	COLOR = result * modulate_color;
}
