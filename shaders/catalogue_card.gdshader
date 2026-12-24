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

float padlock(vec2 p, float aa) {
	float body = box(p - vec2(0.0, 8.0), vec2(15.0, 11.5), 2.0);
	float arch = max(abs(length(vec2(p.x, min(p.y + 9.0, 0.0))) - 9.0) - 2.2, p.y + 4.0);
	float hole = min(length(p - vec2(0.0, 6.0)) - 3.0, box(p - vec2(0.0, 10.0), vec2(1.3, 4.5), 0.4));
	return max(fill(body, aa) * (1.0 - fill(hole, aa)), fill(arch, aa));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * (CARD + 2.0 * MARGIN) - MARGIN;
	vec2 q = p - CARD * 0.5;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float card = box(q, CARD * 0.5, 3.5);
	float r = length(q);

	vec4 result = vec4(0.0);
	over(result, border.rgb, border.a * 0.45 * (1.0 - smoothstep(RIM + BORDER, MARGIN - 1.0, card)));
	over(result, border.rgb, border.a * fill(card - RIM - BORDER, aa));
	if (locked > 0.5) {
		over(result, vec3(0.0), 0.7 * (1.0 - smoothstep(-3.0, 7.0, box(q - vec2(5.0, 6.0), CARD * 0.5, 5.0))));
		over(result, INK, fill(card - RIM, aa));
		vec3 paint = vec3(0.055, 0.145, 0.165);
		float turn = atan(q.x, -q.y) / TAU * 16.0;
		float across = abs(fract(turn) - 0.5) * r * TAU / 16.0;
		float mark = max(line(r - 32.0, 1.0, aa), line(r - 28.0, 0.5, aa));
		mark = max(mark, line(across, 0.6, aa) * step(34.5, r) * step(r, mod(floor(turn), 2.0) < 0.5 ? 56.0 : 42.0));
		mark = max(mark, line(card + 7.0, 0.7, aa));
		paint = mix(paint, vec3(0.15, 0.32, 0.35), mark * step(card, -6.0));
		paint = mix(paint, vec3(0.44, 0.63, 0.66), padlock(q, aa));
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
