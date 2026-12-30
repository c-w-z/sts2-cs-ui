shader_type canvas_item;

#include "table_view.gdshaderinc"

// Driven by NEndTurnButton: 1.5 on hover, 1.0 at rest.
uniform float v = 1.0;

// The node is 512x256 at half scale around a 220x90 button.
const vec2 SIZE = vec2(256.0, 128.0);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);
	print_pill(result, button_paper(lit_by(v)), p, vec2(100.0, 29.0), aa);
	COLOR = result * modulate_color;
}
