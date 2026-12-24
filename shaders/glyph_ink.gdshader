shader_type canvas_item;

#include "table_view.gdshaderinc"

// The ink of a glyph, for tiles that something else draws.
uniform sampler2D glyph : hint_default_black, filter_linear;

void fragment() {
	COLOR = vec4(INK, glyph_ink(glyph, UV * 2.0 - 1.0)) * COLOR;
}
