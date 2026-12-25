shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card on the table: a flat color print up to the edges above a strip of paper for the name. The print only has
// hard edges and thin lines in the same color, never a gradient. Matches SmallCard.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// 0: rings with stations on a split ground, 1: diagonal bands, 2: a sunburst.
uniform int pattern = 0;
// 1.0 for an empty place, where a card can lie.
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

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * (CARD + 2.0 * MARGIN) - MARGIN;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec2 middle = CARD * 0.5;
	float card = box(p - middle, middle, 4.0);
	vec4 result = vec4(0.0);

	if (empty > 0.5) {
		// As large as a card with its rim.
		over(result, INK, 0.5 * fill(card - RIM, aa));
		over(result, GLOW * vec3(0.55, 0.75, 0.8), 0.6 * line(card - RIM + 0.8, 0.8, aa));
	} else {
		over(result, vec3(0.0), 0.75 * (1.0 - smoothstep(-3.0, 7.0, box(p - middle - vec2(5.0, 6.0), middle, 5.0))));
		over(result, border.rgb, border.a * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 1.0, card)));
		over(result, border.rgb, border.a * fill(card - RIM - BORDER, aa));
		over(result, INK, fill(card - RIM, aa));
		over(result, mix(PAPER, print(p, aa), fill(p.y - PRINT_BOTTOM, aa)), fill(card, aa));
	}
	COLOR = result * modulate_color;
}
