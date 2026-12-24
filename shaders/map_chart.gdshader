shader_type canvas_item;
render_mode skip_vertex_transform;

#include "table_view.gdshaderinc"

uniform vec2 size = vec2(1220.0, 3140.0);
uniform sampler2D mansus : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 tint : source_color = vec4(0.4, 0.6, 0.7, 1.0);
uniform vec2 view = vec2(1920.0, 1080.0);

const float BORDER = 17.0;
const vec3 IVORY = vec3(0.965, 0.945, 0.865);
const vec3 LINES = vec3(0.09, 0.27, 0.42);

varying vec2 origin;
varying vec2 spot;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	VERTEX = UV * view;
	spot = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	float row = spot.y - view.y * 0.5;
	vec2 at = screen_to_sheet(spot, view) - origin;
	vec2 q = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float middle = at.x - size.x * 0.5;

	vec3 paint = texture(mansus, at / size).rgb;
	// Give each act its own wash without staining the white of the Glory.
	paint += (tint.rgb - vec3(0.6)) * 0.72 * paint * (1.0 - paint);
	float routes = smoothstep(450.0, 720.0, at.y) * (1.0 - smoothstep(400.0, 570.0, abs(middle)));
	paint = mix(paint, vec3(0.18, 0.32, 0.46), 0.25 * routes);

	// Old ink is uneven, and the lamp above the table does not reach the edges.
	paint *= 0.95 + 0.08 * noise(at * vec2(0.5, 0.35));
	paint *= 1.0 - 0.2 * smoothstep(380.0, 610.0, abs(middle));

	// The bare edge of the sheet.
	float frame = box(q, size * 0.5 - BORDER, 1.0) + (noise(at * 0.2 + 5.0) - 0.5) * 1.6;
	vec3 edge = IVORY * (0.9 + 0.06 * noise(at * vec2(0.4, 0.5)));
	paint = mix(paint, edge, smoothstep(-aa, aa, frame));
	paint = mix(paint, LINES, 0.6 * line(frame + 5.0, 0.8, aa));
	float sheet = box(q, size * 0.5 - 1.0, 2.0) + (noise(at * 0.12 + 40.0) - 0.5) * 2.4;
	sheet += 5.0 * smoothstep(0.86, 1.0, noise(at * 0.07 + 20.0));
	paint = mix(paint, vec3(0.5, 0.46, 0.36), 0.6 * smoothstep(-2.0, 0.0, sheet));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-10.0, 20.0, box(q - vec2(5.0, 8.0), size * 0.5, 6.0))));
	over(result, paint, fill(sheet, aa));
	// The sheet bends down at the far edge of the table.
	float bend = clamp((SHEET_EDGE - row) / (SHEET_EDGE - SHEET_TOP), 0.0, 1.0);
	result.rgb *= 1.0 + 0.16 * smoothstep(-22.0, 0.0, SHEET_EDGE - row) - 0.62 * bend * bend;
	result.a *= smoothstep(SHEET_TOP - 0.7, SHEET_TOP + 0.7, row);
	COLOR = result * modulate_color;
}
