shader_type canvas_item;

#include "filters.gdshaderinc"

// Prints the logo of the game in flat inks: ivory letters with one shade, cyan, and black lines. The shape stays.
const vec3 INK = vec3(0.035, 0.05, 0.07);
const vec3 IVORY = vec3(0.985, 0.955, 0.86);
const vec3 SAND = vec3(0.86, 0.75, 0.5);
const vec3 CYAN = vec3(0.2, 0.8, 0.86);

void fragment() {
	vec4 source = COLOR;
	vec3 paint = source.rgb / max(source.a, 0.001);
	float light = max(paint.r, max(paint.g, paint.b));
	float aa = max(fwidth(light), 0.03);
	bool is_warm = paint.r > paint.b;
	vec3 tone = CYAN;
	if (is_warm) {
		tone = mix(SAND, IVORY, smoothstep(0.66, 0.72, paint.g));
	} else {
		// The heart of the flame.
		tone = mix(CYAN, IVORY, smoothstep(0.62, 0.72, min(paint.r, paint.g)));
	}
	if (is_filtered()) {
		COLOR = vec4(mix(INK, tone, smoothstep(0.45 - aa, 0.45 + aa, light)) * source.a, source.a);
	}
}
