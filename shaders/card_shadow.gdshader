shader_type canvas_item;

#include "table_view.gdshaderinc"

// The shadow of a card, on a quad around the card. Matches CardPatches.
// Half of the size of the card.
uniform vec2 half_card = vec2(135.0, 210.0);

const float MARGIN = 40.0;
const vec2 SIZE = vec2(300.0, 422.0) + 2.0 * MARGIN;

varying float above;

void vertex() {
	above = min(card_lift(MODEL_MATRIX), lift_within(MARGIN));
	lay_corner(VERTEX, SIZE * 0.5, MODEL_MATRIX);
}

void fragment() {
	COLOR = vec4(vec3(0.0), COLOR.a * shadow(box(from_lamp((UV - 0.5) * SIZE, above), half_card, 10.0), above));
}
