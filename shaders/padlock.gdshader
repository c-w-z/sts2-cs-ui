shader_type canvas_item;

#include "table_view.gdshaderinc"

// A padlock in one color inside a line of ink, in the place of a picture of one. Matches Padlock.
uniform vec4 flat_color : source_color = vec4(0.7, 0.8, 0.82, 1.0);
uniform bool is_open = false;
// How much of the picture it takes, for pictures with more on them than a padlock.
uniform float share = 1.0;

// Room for the line.
const float EXTENT = 1.16;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 at = (UV * 2.0 - 1.0) * EXTENT / share;
	float aa = max(fwidth(at.x), fwidth(at.y)) * 0.75;
	float shape = padlock(at, is_open);
	vec4 result = vec4(0.0);
	over(result, INK, fill(shape - 0.13, aa));
	over(result, flat_color.rgb, fill(shape, aa));
	COLOR = result * modulate_color;
}
