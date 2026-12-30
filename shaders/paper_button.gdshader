shader_type canvas_item;

#include "table_view.gdshaderinc"

// A pill of ivory paper with a bronze line, for a button of any size, or the glow around one. Set by PaperButton.
// The place of the pill in the node, in pixels.
uniform vec4 pill = vec4(0.0, 0.0, 200.0, 60.0);
uniform float glow = 0.0;

// Vanilla animates these on many buttons: v is above 1.0 on hover and below it while pressed.
uniform float v = 1.0;
uniform float s = 1.0;
uniform float h = 1.0;
// The pill of what is open stays lit, whatever vanilla does with v.
uniform float chosen = 0.0;

const float MARGIN = 30.0;

varying vec2 place;

void vertex() {
	VERTEX = pill.xy - MARGIN + UV * (pill.zw + 2.0 * MARGIN);
	place = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 half_size = pill.zw * 0.5;
	vec2 p = place - pill.xy - half_size;
	float aa = max(fwidth(place.x), 0.001) * 0.75;

	if (glow > 0.5) {
		COLOR = vec4(GLOW, modulate_color.a * pill_light(p, half_size, aa));
	} else {
		vec3 paint = button_paper(max(lit_by(v), chosen));
		paint *= mix(0.72, 1.0, clamp(v, 0.0, 1.0));
		paint = mix(vec3(dot(paint, vec3(0.333))) * 0.75, paint, clamp(s, 0.0, 1.0));
		vec4 result = vec4(0.0);
		print_pill(result, paint, p, half_size, aa);
		COLOR = result * modulate_color;
	}
}
