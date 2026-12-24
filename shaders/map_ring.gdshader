shader_type canvas_item;

#include "table_view.gdshaderinc"

// The ring of light around a visited place, like the one around a verb at work.
void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 200.0;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float r = length(p) - 46.0;
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float arc = 1.7 * smoothstep(0.0, 0.5, turn);
	float light = max(line(r, 0.6 + arc, aa), 0.4 * (1.0 - smoothstep(0.0, 9.0, abs(r))));
	COLOR = vec4(GLOW, light) * modulate_color;
}
