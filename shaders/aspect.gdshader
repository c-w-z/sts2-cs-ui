shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile behind the icon of an aspect: a flat color in a thick ink border. Matches Aspects.Pattern.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// 0: plain, 1: a circle, 2: a few strokes from the corners, 3: many strokes.
uniform int pattern = 0;
// A drawing on the tile, for tiles without an icon of the game.
uniform sampler2D glyph : hint_default_black, filter_linear;
// Fills the inside of the border.
uniform sampler2D picture : hint_default_transparent, filter_linear_mipmap;

const float HALF = 20.0;
const float COLOR_HALF = 16.6;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * HALF * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec3 paint = flat_color.rgb;
	float r = length(p);

	if (pattern == 1) {
		paint = mix(paint * 0.78, paint, fill(r - 15.4, aa));
		paint = mix(paint, INK, line(r - 15.4, 0.8, aa));
	} else if (pattern > 1) {
		paint = mix(paint, INK, strokes(p / COLOR_HALF, pattern == 3, aa / COLOR_HALF));
	}

	paint = mix(paint, INK, glyph_ink(glyph, p / COLOR_HALF));
	vec4 art = texture(picture, p / COLOR_HALF * 0.5 + 0.5);
	paint = mix(paint, art.rgb, art.a);
	paint = mix(INK, paint, fill(box(p, vec2(COLOR_HALF), 1.5), aa));
	COLOR = vec4(paint, fill(box(p, vec2(HALF - 0.5), 4.0), aa)) * modulate_color;
}
