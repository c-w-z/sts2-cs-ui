shader_type canvas_item;

#include "table_view.gdshaderinc"

// The ring of light around a visited place, like the one around a verb at work.
uniform vec2 view = vec2(1920.0, 1080.0);

varying vec2 spot;

void vertex() {
	spot = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 200.0;
	p.y += bend_shift(spot, view) * dFdy(p.y) / dFdy(spot.y);
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float r = length(p) - 46.0;
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float arc = 1.7 * smoothstep(0.0, 0.5, turn);
	float light = max(line(r, 0.6 + arc, aa), 0.4 * (1.0 - smoothstep(0.0, 9.0, abs(r))));
	COLOR = vec4(GLOW * bend_shade(spot.y - view.y * 0.5), light) * modulate_color;
}
