shader_type canvas_item;
render_mode skip_vertex_transform, blend_premul_alpha;

#include "table_view.gdshaderinc"

// The drawings of one player on the sheet of the map. The thin lines of vanilla become broad strokes with a pale rim, so
// that every ink is visible on both the dark and the white parts of the chart.
uniform vec2 size = vec2(1920.0, 3240.0);
uniform vec2 view = vec2(1920.0, 1080.0);

const vec3 RIM = vec3(0.985, 0.965, 0.9);
// In pixels of the sheet.
const float INK_REACH = 2.6;
const float RIM_REACH = 6.0;

varying vec2 origin;
varying vec2 spot;
varying vec4 shown;

void vertex() {
	origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	VERTEX = UV * view;
	spot = VERTEX;
	// In fragment(), COLOR already contains the texture at the wrong place.
	shown = COLOR;
}

void fragment() {
	vec2 at = (screen_to_sheet(spot, view) - origin) / size;
	float inside = step(0.0, min(at.x, at.y)) * step(max(at.x, at.y), 1.0) * step(SHEET_TOP, spot.y - view.y * 0.5);
	vec2 across = dFdx(at);
	vec2 along = dFdy(at);
	vec4 ink = textureGrad(TEXTURE, at, across, along);
	float rim = ink.a;
	for (int i = 0; i < 8; i++) {
		float angle = float(i) / 8.0 * TAU;
		vec2 way = vec2(cos(angle), sin(angle)) / size;
		vec4 near = textureGrad(TEXTURE, at + way * INK_REACH, across, along);
		ink = near.a > ink.a ? near : ink;
		rim = max(rim, max(near.a, textureGrad(TEXTURE, at + way * RIM_REACH, across, along).a));
	}
	COLOR = (ink + vec4(RIM, 1.0) * rim * (1.0 - ink.a)) * shown * inside;
	COLOR.rgb *= bend_shade(spot.y - view.y * 0.5);
}
