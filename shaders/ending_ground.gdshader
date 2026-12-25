shader_type canvas_item;

#include "table_view.gdshaderinc"

// The table straight from above, without its edges: lit suede. The ending of a run lies on it, and
// ending_ink stains both.
uniform vec2 size = vec2(3200.0, 1600.0);

const vec3 CLOTH = vec3(0.137, 0.298, 0.314);
const vec3 WORN = vec3(0.184, 0.376, 0.39);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size;
	vec3 paint = CLOTH * (0.9 + 0.2 * brushed(p * 1.15));
	paint = mix(paint, WORN, 0.4 * smoothstep(0.42, 0.8, dabbed(p * 0.0036 + 20.0)));

	vec2 from_middle = p / vec2(960.0, 540.0);
	paint *= 1.0 - 0.22 * smoothstep(0.35, 1.2, dot(from_middle * from_middle, vec2(0.5)));
	COLOR = vec4(paint, 1.0) * modulate_color;
}
