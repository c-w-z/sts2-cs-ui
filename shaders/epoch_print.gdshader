shader_type canvas_item;

#include "table_view.gdshaderinc"

// A photographic print, a sealed print or a dark slot in the atlas.
uniform bool hidden = false;
uniform bool sealed = false;
uniform bool focused = false;
uniform bool pulse = false;
uniform vec3 tint : source_color = vec3(0.25, 0.76, 0.78);

void fragment() {
	vec2 p = (UV - 0.5) * vec2(162.0, 100.0);
	float aa = max(fwidth(p.x), 0.001) * 0.65;
	float edge = box(p, vec2(80.0, 49.0), 4.0);
	vec3 ivory = vec3(0.965, 0.94, 0.86);
	vec3 paint = focused ? GLOW : (sealed ? tint : (hidden ? BRONZE : ivory));
	vec4 result = vec4(0.0);
	if (pulse) {
		result = vec4(GLOW, COLOR.a * line(edge + 1.8, 2.0, aa));
	} else {
		if (hidden || sealed) {
			over(result, NIGHT, hidden ? 0.85 : 0.32);
		}
		over(result, INK, 1.0 - fill(edge + 6.0, aa));
		over(result, paint, line(edge + 2.5, hidden && !focused ? 1.1 : 3.0, aa));
		result.a *= COLOR.a;
	}
	COLOR = result;
}
