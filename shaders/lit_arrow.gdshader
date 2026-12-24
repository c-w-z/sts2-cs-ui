shader_type canvas_item;

#include "table_view.gdshaderinc"

// Three thin chevrons that point from a card to what it becomes, with a star station at the start.
const vec2 SIZE = vec2(200.0, 64.0);

float chevron(vec2 p, float aa) {
	float along = abs(p.y);
	return fill(abs(p.x + along * 0.75 - 9.0) - 2.2, aa) * fill(along - 21.0, aa);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);
	for (int i = 0; i < 3; i++) {
		vec2 q = p - vec2(float(i - 1) * 34.0 + 4.0, 0.0);
		over(result, INK, 0.7 * chevron(q - vec2(2.0, 3.0), aa));
		over(result, GLOW * vec3(0.6, 0.85, 0.88), (0.45 + 0.27 * float(i)) * chevron(q, aa));
	}
	for (int side = -1; side < 2; side += 2) {
		vec2 q = p - vec2(float(side) * 76.0, 0.0);
		over(result, BRONZE, fill(abs(q.x) + abs(q.y) - 6.0, aa));
		over(result, BRONZE, 0.8 * line(q.y, 0.8, aa) * step(float(side) * q.x, 22.0) * step(9.0, float(side) * q.x));
	}
	COLOR = result * modulate_color;
}
