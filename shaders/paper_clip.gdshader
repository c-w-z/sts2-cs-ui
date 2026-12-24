shader_type canvas_item;

#include "table_view.gdshaderinc"

// A steel paper clip: one bent wire that makes a long loop and a shorter one inside it.
const vec2 SIZE = vec2(22.0, 46.0);
const float WIRE = 1.35;

// The distance to the middle of a wire bent into a loop with round ends.
float loop(vec2 p, float half_width, float top, float bottom) {
	p.y -= clamp(p.y, top + half_width, bottom - half_width);
	return abs(length(p) - half_width);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;

	float wire = loop(p, 7.0, -21.0, 17.0);
	// The outer loop is open on the left, where the wire ends.
	wire = p.x < 0.0 && p.y > 0.0 && p.y < 11.0 ? 9.0 : wire;
	wire = min(wire, loop(p - vec2(1.2, 0.0), 3.9, -12.0, 13.0));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.3 * fill(wire - WIRE - 1.2, 1.2));
	over(result, vec3(0.36, 0.39, 0.42), fill(wire - WIRE, aa));
	over(result, vec3(0.86, 0.89, 0.91), fill(wire - WIRE * 0.45, aa));
	COLOR = result * modulate_color;
}
