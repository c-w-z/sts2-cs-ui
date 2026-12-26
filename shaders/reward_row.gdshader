shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card that lies on its side: a flat color print for the icon on the left and paper for the text. Set by
// RewardRows. The quad is enlarged to make room for the border and the shadow.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// Matches Ground.
uniform int ground = 4;
uniform vec4 border : source_color = vec4(0.72, 0.96, 0.98, 1.0);

// Vanilla animates this: 0.9 at rest, 1.1 while hovered and 0.7 while pressed.
uniform float v = 0.9;

const float MARGIN = 18.0;
const float PRINT = 104.0;
const float HALF_PRINT = 46.0;
const float RIM = 2.4;
const float BORDER = 4.0;
const vec3 PAPER = vec3(0.965, 0.945, 0.87);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 middle = size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float card = box(at - middle, middle - RIM, 4.0);
	float held = clamp((v - 0.9) * 5.0, 0.0, 1.0);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-3.0, 8.0, box(at - middle - vec2(4.0, 5.0), middle - RIM, 5.0))));
	over(result, border.rgb, held * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 2.0, card)));
	over(result, border.rgb, held * fill(card - RIM - BORDER, aa));
	over(result, INK, fill(card - RIM, aa));

	vec3 face = mix(PAPER, ground_print(flat_color.rgb, ground, (at - vec2(PRINT, size.y) * 0.5) / HALF_PRINT, aa / HALF_PRINT), fill(at.x - PRINT, aa));
	face = mix(face, INK, line(at.x - PRINT, 0.9, aa));
	face *= mix(0.72, 1.0, clamp((v - 0.7) * 5.0, 0.0, 1.0));
	over(result, face, fill(card, aa));
	COLOR = result * modulate_color;
}
