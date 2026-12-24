shader_type canvas_item;
render_mode skip_vertex_transform, blend_premul_alpha;

#include "table_view.gdshaderinc"

// The drawings of one player on the sheet of the map.
uniform vec2 size = vec2(1920.0, 3240.0);
uniform vec2 view = vec2(1920.0, 1080.0);

varying vec2 origin;
varying vec2 spot;

void vertex() {
	origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	VERTEX = UV * view;
	spot = VERTEX;
}

void fragment() {
	vec2 at = (screen_to_sheet(spot, view) - origin) / size;
	float inside = step(0.0, min(at.x, at.y)) * step(max(at.x, at.y), 1.0) * step(SHEET_EDGE, spot.y - view.y * 0.5);
	COLOR = textureGrad(TEXTURE, at, dFdx(at), dFdy(at)) * COLOR * inside;
}
