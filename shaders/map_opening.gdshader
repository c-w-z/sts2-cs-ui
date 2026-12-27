shader_type canvas_item;

#include "table_view.gdshaderinc"

// The whole map, drawn as one picture and seen through a hole of white light that opens in the table, like the way into
// the Mansus. Behind the light the map is pink at first. Only the sheet shows, so the table around it stays. Set by
// MapOpening.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform vec2 view = vec2(1920.0, 1080.0);
// Where the hole opens, in pixels, and its half height. It is less wide than high.
uniform vec2 middle = vec2(960.0, 540.0);
uniform float reach = 0.0;
// How pink the map is, from 0 to 1.
uniform float veil = 0.0;
// How close the map behind the hole is.
uniform float zoom = 1.0;

const float SLIMNESS = 0.8;
const vec3 WHITE = vec3(0.97, 0.98, 1.0);
const vec3 PALE_BLUE = vec3(0.72, 0.87, 0.9);
const vec3 PINK = vec3(0.86, 0.6, 0.85);
const vec3 VIOLET = vec3(0.6, 0.5, 0.78);

void fragment() {
	vec2 spot = SCREEN_UV * view;
	vec2 from = (spot - middle) / vec2(SLIMNESS, 1.0);
	float far = length(from);
	vec2 way = from / max(far, 0.001);

	// The outline is a smooth oval that sways a little. Its smoke drifts outwards, but slower than the hole grows.
	float sway = soft_noise(spot * 0.008 + 40.0) - 0.5;
	vec2 drifting = from - way * reach * 0.25;
	float smoke = 0.55 * (soft_noise(drifting * 0.022 + 90.0) - 0.5) + 0.45 * (dabbed(drifting * 0.07 + 20.0) - 0.5);
	float wide = clamp(reach * 0.45, 1.0, 150.0);
	float inward = reach - far + wide * 0.4 * sway;

	vec4 map = textureLod(screen, (middle + (spot - middle) / zoom) / view, 0.0);
	// The sheet itself keeps its size, so nothing gets over the far edge of the table.
	float sheet = min(map.a, textureLod(screen, SCREEN_UV, 0.0).a);
	vec3 paint = map.rgb / max(map.a, 0.001);
	// The map shines through the pink a little, and the pink stays longest next to the light.
	float near = 1.0 - smoothstep(wide, wide * 3.5, inward);
	vec3 pink = mix(VIOLET, PINK, smoothstep(0.1, 0.7, dot(paint, vec3(0.299, 0.587, 0.114))));
	paint = mix(paint, pink, clamp(max(veil, 0.75 * near), 0.0, 1.0) * 0.9);
	// The light turns from white to a pale blue while it spreads, and lets more of the map through.
	float spread = smoothstep(200.0, 750.0, reach);
	float rim = 1.0 - smoothstep(wide * 0.7, wide * 1.5, inward + wide * 0.2 * smoke);
	paint = mix(paint, mix(WHITE, PALE_BLUE, spread), rim * mix(0.96, 0.78, spread));

	// Thin smoke outside, dense light inside. What is in the picture is already as transparent as the map.
	float dense = smoothstep(0.0, wide * 0.7, inward + wide * 0.55 * smoke);
	COLOR = vec4(paint, sheet * dense);
}
