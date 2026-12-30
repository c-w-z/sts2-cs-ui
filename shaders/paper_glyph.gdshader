shader_type canvas_item;

#include "table_view.gdshaderinc"

// A square button that shows a sign in ink on a pill of ivory paper. Set by PaperGlyph.
// 0: an eye, 1: an arrow to the left, 2: an arrow to the right.
uniform int glyph = 0;
// Vanilla sets this while the eye hides the cards.
uniform float pulse_strength = 0.0;
// Vanilla animates this on arrows: 0.9 at rest, 1.2 on hover and 0.7 while pressed.
uniform float v = 0.9;

const float SIDE = 128.0;
const vec2 PILL = vec2(52.0, 34.0);

float sign_of(vec2 p, float aa) {
	if (glyph == 0) {
		// Two arcs that meet in the corners of the eye.
		float lids = max(length(p - vec2(0.0, 19.0)), length(p + vec2(0.0, 19.0))) - 33.0;
		float r = length(p);
		return max(line(lids, 1.8, aa), fill(r - 9.5, aa) * (1.0 - line(r - 6.0, 0.7, aa)));
	}
	vec2 q = glyph == 1 ? vec2(-p.x, p.y) : p;
	float along = abs(q.y);
	return fill(abs(q.x + along * 0.8 - 8.0) - 3.4, aa) * fill(along - 17.0, aa);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIDE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec3 paint = button_paper(max(lit_by(v), pulse_strength * (0.7 + 0.3 * sin(TIME * 4.0))));
	paint *= mix(0.72, 1.0, clamp((v - 0.7) * 5.0, 0.0, 1.0));
	vec4 result = vec4(0.0);
	print_pill(result, paint, p, PILL, aa);
	over(result, INK, sign_of(p, aa));
	COLOR = result * modulate_color;
}
