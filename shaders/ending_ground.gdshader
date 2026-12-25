shader_type canvas_item;

#include "table_view.gdshaderinc"

// The table straight from above, without its edges: lit suede with dark stains that creep in from the corners. The ending
// of a run lies on it.
uniform vec2 size = vec2(3200.0, 1600.0);

const vec3 CLOTH = vec3(0.137, 0.298, 0.314);
const vec3 WORN = vec3(0.184, 0.376, 0.39);
const vec3 STAIN = vec3(0.045, 0.115, 0.127);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size;
	vec3 paint = CLOTH * (0.9 + 0.2 * brushed(p * 1.15));
	paint = mix(paint, WORN, 0.4 * smoothstep(0.42, 0.8, dabbed(p * 0.0036 + 20.0)));

	// A few large stains with ragged borders in the corners, and their splashes.
	vec2 from_middle = p / vec2(960.0, 540.0);
	float corner = dot(from_middle * from_middle, vec2(0.5));
	float cloud = dabbed(p * 0.0019 + 12.0) - 0.5;
	float ragged = 0.26 * (dabbed(p * 0.014) - 0.5) + 0.1 * (dabbed(p * 0.06 + 70.0) - 0.5);
	float depth = corner + 1.7 * cloud - 0.64;
	float stain = 0.55 * smoothstep(-0.02, 0.12, depth + ragged) + 0.45 * smoothstep(0.1, 0.32, depth + 1.6 * ragged);
	float splash = smoothstep(0.0, 0.04, dabbed(p * 0.021 + 33.0) - 0.8) * smoothstep(-0.4, 0.0, depth);
	paint = mix(paint, STAIN, 0.86 * max(stain, 0.6 * splash));
	paint *= 1.0 - 0.22 * smoothstep(0.35, 1.2, corner);
	COLOR = vec4(paint, 1.0) * modulate_color;
}
