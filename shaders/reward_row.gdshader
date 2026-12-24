shader_type canvas_item;

#include "table_view.gdshaderinc"

// A small card that lies on its side: a flat color print for the icon on the left and paper for the text. Set by
// RewardRows. The quad is enlarged to make room for the border and the shadow.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// 0: rings, 1: diagonal bands, 2: a sunburst. The same as on small cards.
uniform int pattern = 0;
uniform vec4 border : source_color = vec4(0.72, 0.96, 0.98, 1.0);

// Vanilla animates this: 0.9 at rest, 1.1 while hovered and 0.7 while pressed.
uniform float v = 0.9;

const float MARGIN = 18.0;
const float PRINT = 104.0;
const float RIM = 2.4;
const float BORDER = 4.0;
const vec3 PAPER = vec3(0.965, 0.945, 0.87);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

vec3 print(vec2 q, float aa) {
	vec3 light = mix(flat_color.rgb, PAPER, 0.3);
	float r = length(q);
	if (pattern == 1) {
		float across = q.x + q.y * 0.7;
		return mix(flat_color.rgb, light, 0.55 * max(fill(abs(across + 14.0) - 14.0, aa), fill(abs(across - 14.0) - 4.0, aa)));
	}
	if (pattern == 2) {
		float ray = abs(fract(atan(q.y, q.x) / TAU * 12.0) - 0.5) * 2.0;
		float soft = aa / max(r, 1.0) * 4.0;
		return mix(flat_color.rgb, light, smoothstep(0.5 - soft, 0.5 + soft, ray));
	}
	vec3 tone = flat_color.rgb * mix(1.0, 0.86, smoothstep(-aa, aa, q.x));
	return mix(tone, light, max(line(r - 37.0, 0.9, aa), line(r - 31.0, 0.5, aa)));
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

	vec3 face = mix(PAPER, print(at - vec2(PRINT, size.y) * 0.5, aa), fill(at.x - PRINT, aa));
	face = mix(face, INK, line(at.x - PRINT, 0.9, aa));
	face *= mix(0.72, 1.0, clamp((v - 0.7) * 5.0, 0.0, 1.0));
	over(result, face, fill(card, aa));
	COLOR = result * modulate_color;
}
