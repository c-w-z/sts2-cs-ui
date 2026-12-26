shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card on the table: a flat color print up to the edges above a strip of paper for the name. The print only has
// hard edges and thin lines in the same color, never a gradient. Matches SmallCard.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// 0: rings with stations on a split ground, 1: diagonal bands, 2: a sunburst.
uniform int pattern = 0;
// 1.0 for an empty place for a potion: a shallow pocket in the cloth with the outline of a bottle.
uniform float empty = 0.0;
// Around cards that are picked up, like the highlight of the cards in the hand.
uniform vec4 border : source_color = vec4(0.0);

const vec2 CARD = vec2(92.0, 134.0);
const float MARGIN = 16.0;
const float RIM = 2.4;
const float BORDER = 5.0;
const float PRINT_BOTTOM = 86.0;

const vec3 PAPER = vec3(0.965, 0.945, 0.87);

vec3 print(vec2 p, float aa) {
	vec3 light = mix(flat_color.rgb, PAPER, 0.3);
	vec2 q = p - vec2(CARD.x * 0.5, PRINT_BOTTOM * 0.5);
	if (pattern == 1) {
		float across = p.x + p.y * 0.7;
		float band = max(fill(abs(across - 58.0) - 15.0, aa), fill(abs(across - 84.0) - 4.0, aa));
		return mix(flat_color.rgb, mix(flat_color.rgb, PAPER, 0.16), band);
	}
	if (pattern == 2) {
		float r = length(q);
		float ray = abs(fract(atan(q.y, q.x) / TAU * 12.0) - 0.5) * 2.0;
		return mix(flat_color.rgb, light, smoothstep(0.5 - aa / max(r, 1.0) * 4.0, 0.5 + aa / max(r, 1.0) * 4.0, ray));
	}
	vec3 tone = flat_color.rgb * mix(1.0, 0.86, smoothstep(-aa, aa, q.x));
	float r = length(q);
	vec2 first = vec2(0.78, -0.62) * 38.0;
	vec2 second = vec2(-0.86, 0.51) * 38.0;
	float station = min(length(q - first), length(q - second));
	float rings = max(line(r - 38.0, 0.9, aa), line(r - 32.0, 0.5, aa)) * smoothstep(3.6 - aa, 3.6 + aa, station);
	return mix(tone, light, max(rings, line(station - 3.6, 0.9, aa)));
}

float flask(vec2 q) {
	float belly = length(q) - 25.0;
	float neck = box(q - vec2(0.0, -32.0), vec2(7.5, 13.0), 1.5);
	float lip = box(q - vec2(0.0, -45.0), vec2(12.0, 4.0), 2.5);
	// The neck runs into the belly.
	float k = clamp(0.5 + 0.5 * (belly - neck) / 7.0, 0.0, 1.0);
	return min(mix(belly, neck, k) - 7.0 * k * (1.0 - k), lip);
}

void vertex() {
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
		float shade = 1.0 - smoothstep(0.0, 17.0, -box(p - middle - vec2(4.0, 9.0), middle + RIM, 9.0));
		over(result, INK, 0.75 * shade * fill(pocket, aa));
		float bottle = flask(p - middle - vec2(0.0, 9.0));
		over(result, INK, 0.6 * fill(bottle, aa));
		// Only the near edge of the dent catches the light.
		float near_edge = fill(flask(p - middle - vec2(1.0, 11.2)), aa * 1.5) * (1.0 - fill(bottle, aa));
		over(result, STONE * 1.5, 0.6 * near_edge * fill(pocket, aa));
	} else {
		over(result, vec3(0.0), 0.75 * (1.0 - smoothstep(-3.0, 7.0, box(p - middle - vec2(5.0, 6.0), middle, 5.0))));
		over(result, border.rgb, border.a * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 1.0, card)));
		over(result, border.rgb, border.a * fill(card - RIM - BORDER, aa));
		over(result, INK, fill(card - RIM, aa));
		over(result, mix(PAPER, print(p, aa), fill(p.y - PRINT_BOTTOM, aa)), fill(card, aa));
	}
	COLOR = result * modulate_color;
}
