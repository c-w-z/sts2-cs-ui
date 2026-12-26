shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile behind the icon of an aspect: a flat color in a thick ink border.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// Matches Ground.
uniform int ground = 0;
// A drawing on the tile, for tiles without an icon of the game.
uniform sampler2D glyph : hint_default_black, filter_linear;
uniform bool is_pale = false;

const float HALF = 20.0;
const float COLOR_HALF = 16.6;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * HALF * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec3 paint = ground_print(flat_color.rgb, ground, p / COLOR_HALF, aa / COLOR_HALF);
	vec4 drawing = glyph_print(glyph, is_pale, p / COLOR_HALF);
	paint = mix(paint, drawing.rgb, drawing.a);
	paint = mix(INK, paint, fill(box(p, vec2(COLOR_HALF), 1.5), aa));
	COLOR = vec4(paint, fill(box(p, vec2(HALF - 0.5), 4.0), aa)) * modulate_color;
}
