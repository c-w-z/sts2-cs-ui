shader_type canvas_item;

#include "table_view.gdshaderinc"

uniform vec4 flat_color : source_color = vec4(0.08, 0.76, 0.82, 1.0);

const vec3 PRINT_INK = vec3(0.035, 0.05, 0.07);
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

// The middle of the card, from the corner of the portrait. Matches CardPatches.
const vec2 MIDDLE = vec2(132.0, 207.0);

varying vec2 local;

void vertex() {
	local = VERTEX;
	lay_corner(VERTEX, MIDDLE, MODEL_MATRIX);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float cut(float light, float level, float softness) {
	return smoothstep(level - softness, level + softness, light);
}

void fragment() {
	vec4 source = COLOR;
	// Max channel counts saturated paint as light, so bright shapes stand out from the shadows.
	float light = mix(dot(source.rgb, vec3(0.299, 0.587, 0.114)), max(source.r, max(source.g, source.b)), 0.35);
	float aa = max(fwidth(light), 0.015);
	float grain = noise(local * 0.9) * 0.6 + noise(local * 0.23) * 0.4 - 0.5;

	// Black shapes, one flat color with a dry-brushed shade, bare paper for the lights.
	vec3 print = mix(flat_color.rgb * vec3(0.62, 0.6, 0.68), flat_color.rgb, cut(light + grain * 0.12, 0.3, 0.05));
	print *= 1.0 + grain * 0.12;
	print = mix(PRINT_INK, print, cut(light, 0.165, aa));
	print = mix(print, PAPER, cut(light, 0.7, aa));
	COLOR = vec4(print, source.a);
}
