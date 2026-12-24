shader_type canvas_item;

#include "table_view.gdshaderinc"

// A dark slot under a small thing on the bar. It covers a square around a point, whatever the size of the texture is.
uniform vec2 middle = vec2(30.0);
uniform float half_size = 31.0;
// Relics keep their black outline while they lie on the table. RelicCards colors it differently there.
uniform float is_outline = 0.0;

varying vec2 at;
varying float is_slot;
varying float opacity;

void vertex() {
	is_slot = 1.0 - is_outline * step(0.01, COLOR.b);
	VERTEX = mix(VERTEX, middle + sign(VERTEX - middle) * (half_size + 2.0), is_slot);
	at = VERTEX - middle;
	opacity = clamp(COLOR.a * 2.0, 0.0, 1.0);
}

void fragment() {
	if (is_slot > 0.5) {
		float aa = max(fwidth(at.x), 0.001) * 0.75;
		float d = box(at, vec2(half_size), 5.0);
		vec3 paint = mix(vec3(0.01, 0.022, 0.028), vec3(0.2, 0.42, 0.44), 0.75 * line(d + 1.0, 1.0, aa));
		float shade = 0.72 + 0.2 * line(d + 1.0, 1.0, aa);
		COLOR = vec4(paint, fill(d, aa) * shade * opacity);
	}
}
