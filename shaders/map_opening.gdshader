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
// Where the camera looks at, and how close it is. The hole is a part of the table, so it gets closer too.
uniform vec3 camera = vec3(0.0, 0.0, 1.0);

const float SLIMNESS = 0.8;
const vec3 WHITE = vec3(0.97, 0.98, 1.0);
const vec3 PINK = vec3(0.86, 0.6, 0.85);
const vec3 VIOLET = vec3(0.6, 0.5, 0.78);

void fragment() {
	vec2 spot = camera.xy + (SCREEN_UV * view - camera.xy) / camera.z;
	vec2 from = (spot - middle) / vec2(SLIMNESS, 1.0);
	float far = length(from);
	vec2 way = from / max(far, 0.001);

	// Large waves make the outline uneven, and short threads that point outwards make it woolly.
	float wave = dabbed(spot * 0.011 + 40.0) - 0.5;
	float threads = soft_noise(way * 60.0 + 90.0 + far * 0.03) - 0.5;
	threads += soft_noise(way * 150.0 + 170.0 + far * 0.05) - 0.5;
	float wide = min(reach * 0.34, 120.0);
	float inward = reach - far + wide * (1.1 * wave + 0.16 * threads);

	vec4 map = textureLod(screen, SCREEN_UV, 0.0);
	vec3 paint = map.rgb / max(map.a, 0.001);
	// The map shines through the pink a little, and the pink stays longest next to the light.
	float near = 1.0 - smoothstep(wide, wide * 4.0, inward);
	vec3 pink = mix(VIOLET, PINK, smoothstep(0.1, 0.7, dot(paint, vec3(0.299, 0.587, 0.114))));
	paint = mix(paint, pink, clamp(max(veil, 0.75 * near), 0.0, 1.0) * 0.9);
	float rim = 1.0 - smoothstep(wide * 0.5, wide * 1.15, inward + wide * 0.12 * threads);
	paint = mix(paint, WHITE, rim);
	paint = mix(VIOLET, paint, smoothstep(0.0, wide * 0.32, inward));

	// What is in the picture is already as transparent as the map.
	COLOR = vec4(paint, map.a * smoothstep(0.0, wide * 0.42, inward));
}
