shader_type canvas_item;
render_mode skip_vertex_transform;

#include "table_view.gdshaderinc"
#include "filters.gdshaderinc"

// Lines that another mod draws on the flat map, laid on the sheet and printed in inks that show on it.
uniform vec2 view = vec2(1920.0, 1080.0);
uniform bool keeps_color = false;

const vec3 BLUE_INK = vec3(0.095, 0.15, 0.29);
const vec3 PALE_INK = vec3(0.86, 0.9, 0.86);

varying float row;

void vertex() {
	VERTEX = sheet_to_screen((MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy, view);
	row = VERTEX.y - view.y * 0.5;
}

void fragment() {
	float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));
	vec3 paint = keeps_color || !is_filtered() ? COLOR.rgb : mix(BLUE_INK, PALE_INK, smoothstep(0.12, 0.6, light));
	COLOR = vec4(paint * bend_shade(row), COLOR.a * step(SHEET_TOP, row));
}
