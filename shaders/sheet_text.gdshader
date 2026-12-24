shader_type canvas_item;
render_mode skip_vertex_transform;

#include "table_view.gdshaderinc"

// Text that is printed on the sheet of the map.
uniform vec2 view = vec2(1920.0, 1080.0);

varying float row;

void vertex() {
	VERTEX = sheet_to_screen((MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy, view);
	row = VERTEX.y - view.y * 0.5;
}

void fragment() {
	COLOR.a *= step(SHEET_EDGE, row);
}
