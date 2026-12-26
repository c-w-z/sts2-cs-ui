shader_type canvas_item;

#include "table_view.gdshaderinc"

// The ink of a glyph, for tiles that something else draws.
uniform sampler2D glyph : hint_default_black, filter_linear;
uniform bool is_ringed = false;
// The part of the drawing that is seen, for places that are not square.
uniform vec2 seen = vec2(1.0);

void fragment() {
	COLOR = glyph_print(glyph, is_ringed, (UV * 2.0 - 1.0) * seen) * COLOR;
}
