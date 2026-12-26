shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile behind the icon of an aspect: a flat color in a thick ink border.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// Matches Ground.
uniform int ground = 0;
// A drawing on the tile, for tiles without an icon of the game.
uniform sampler2D glyph : hint_default_black, filter_linear;
uniform bool is_pale = false;
// Something that is still locked is faded, with a padlock on its corner.
uniform bool is_locked = false;

const float HALF = 20.0;
const float COLOR_HALF = 16.6;
// Half of the height of the padlock.
const float LOCK = 6.6;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * HALF * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec3 tone = flat_color.rgb;
	if (is_locked) {
		tone = mix(vec3(dot(tone, vec3(0.299, 0.587, 0.114))), tone, 0.22) * 0.72;
	}
	vec3 paint = ground_print(tone, ground, p / COLOR_HALF, aa / COLOR_HALF);
	vec4 drawing = glyph_print(glyph, is_pale, p / COLOR_HALF);
	paint = mix(paint, drawing.rgb, drawing.a);
	if (is_locked) {
		float shape = padlock((p - vec2(9.2, 9.0)) / LOCK, false);
		paint = mix(paint, INK, fill(shape - 0.36, aa / LOCK));
		paint = mix(paint, vec3(0.985, 0.965, 0.9), fill(shape, aa / LOCK));
	}
	paint = mix(INK, paint, fill(box(p, vec2(COLOR_HALF), 1.5), aa));
	COLOR = vec4(paint, fill(box(p, vec2(HALF - 0.5), 4.0), aa)) * modulate_color;
}
