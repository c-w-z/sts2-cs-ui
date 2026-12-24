shader_type canvas_item;
render_mode skip_vertex_transform;

#include "table_view.gdshaderinc"

// A piece of a straight line between two places. Its modulate is the color of the line, and the dark brown that vanilla
// gives to traveled paths becomes light.
uniform vec2 view = vec2(1920.0, 1080.0);

const float WIDTH = 12.0;
const vec3 LIT = vec3(1.0, 0.98, 0.89);

varying float row;

void vertex() {
	VERTEX = sheet_to_screen((MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy, view);
	row = VERTEX.y - view.y * 0.5;
}

void fragment() {
	// The whole map fades in from transparent black.
	vec3 paint = COLOR.rgb / max(COLOR.a, 0.001);
	float lit = 1.0 - smoothstep(0.2, 0.3, max(paint.r, max(paint.g, paint.b)));
	paint = mix(paint, LIT, lit);
	float d = abs(UV.y - 0.5) * WIDTH;
	float aa = max(fwidth(d), 0.001) * 0.75;
	float half_width = mix(1.2, 2.0, lit);
	vec4 result = vec4(0.0);
	over(result, INK, 0.72 * fill(d - half_width - 1.5, aa));
	over(result, paint, fill(d - half_width, aa));
	COLOR = vec4(result.rgb, result.a * COLOR.a * step(SHEET_EDGE, row));
}
