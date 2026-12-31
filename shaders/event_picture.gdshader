shader_type canvas_item;

#include "filters.gdshaderinc"

// The painting of an event as a print: deep shadows are teal ink instead of black, and the grain of the paper shows.
const vec3 SHADOW = vec3(0.03, 0.105, 0.125);

varying vec4 tint;

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

void vertex() {
	tint = COLOR;
}

void fragment() {
	vec3 paint = texture(TEXTURE, UV).rgb;
	if (is_filtered()) {
		float light = dot(paint, vec3(0.3, 0.59, 0.11));
		paint = mix(vec3(light), paint, 1.12);
		paint = SHADOW * (1.0 - smoothstep(0.0, 0.3, light)) + paint * 1.08;
		paint *= 0.97 + 0.06 * hash(floor(UV / TEXTURE_PIXEL_SIZE * 0.8));
	}
	COLOR = vec4(paint, 1.0) * tint;
}
