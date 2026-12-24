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
			float radius = length(p);
			float rim = min(abs(radius - 32.0), abs(radius - 35.0));
			float angle = atan(p.y, p.x);
			float ray = abs(sin(12.0 * angle)) * radius / 12.0;
			float wheel = max(line(rim, 0.65, aa), line(ray, 0.8, aa) * fill(abs(radius - 27.0) - 3.0, aa));
			over(result, NIGHT, hidden ? 0.85 : 0.32);
			over(result, paint, wheel * (hidden ? 0.42 : 0.85));
			over(result, INK, fill(radius - 20.0, aa));
			over(result, paint, fill(radius - 17.0, aa));
			// An open eye for an obtainable story; a keyhole for an unknown one.
			if (sealed) {
				float eye = length(vec2(p.x, abs(p.y) + 8.0)) - 15.0;
				over(result, INK, max(line(eye, 1.8, aa), fill(radius - 4.8, aa)));
				over(result, ivory, fill(length(p + vec2(2.0)) - 1.6, aa));
			} else {
				float key = min(length(p + vec2(0.0, 4.0)) - 5.6, max(abs(p.y - 5.0) - 5.0, abs(p.x) - 2.0 - p.y * 0.24));
				over(result, INK, fill(key, aa));
			}
		}
		over(result, INK, 1.0 - fill(edge + 6.0, aa));
		over(result, paint, line(edge + 2.5, hidden && !focused ? 1.1 : 3.0, aa));
		result.a *= COLOR.a;
	}
	COLOR = result;
}
