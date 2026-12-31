shader_type canvas_item;

#include "filters.gdshaderinc"

// Prints an icon on a paper button in two inks: its light parts in one flat color, its dark parts and lines in black.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);
// Light above this gets the flat color.
uniform float dark = 0.45;

const vec3 INK = vec3(0.035, 0.05, 0.07);

void vertex() {
	VERTEX = mix(middle, VERTEX, inset);
}

void fragment() {
	float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));
	float aa = max(fwidth(light), 0.03);
	if (is_filtered()) {
		COLOR.rgb = mix(INK, flat_color.rgb, smoothstep(dark - aa, dark + aa, light));
	}
}
