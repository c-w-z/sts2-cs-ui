shader_type canvas_item;

#include "table_view.gdshaderinc"

void fragment() {
	vec2 p = (UV - 0.5) * 552.0;
	float r = length(p);
	float aa = max(fwidth(p.x), 0.01) * 0.7;
	float angle = atan(p.y, p.x + 0.001);
	float sector = mod(angle + PI / 8.0, PI / 4.0) - PI / 8.0;
	vec2 q = r * vec2(cos(sector), sin(sector));
	vec3 paper = mix(NIGHT, STONE, 0.12 + hash(floor(p)) * 0.05);
	float circles = min(min(abs(r - 253.0), abs(r - 247.0)), min(abs(r - 100.0), abs(r - 94.0)));
	float spoke = abs(q.y) + max(0.0, max(34.0 - r, r - 247.0));
	float tick = abs(sin(angle * 48.0)) * 4.8 + max(0.0, abs(r - 240.0) - 5.5);
	float stud = length(q - vec2(100.0, 0.0));
	float brass = min(min(circles, abs(r - 34.0)), min(tick, spoke));
	vec3 ink = mix(paper, BRONZE, line(brass, 1.1, aa));
	ink = mix(ink, NIGHT, fill(stud - 9.0, aa));
	ink = mix(ink, GLOW, line(stud - 7.5, 1.3, aa) + fill(stud - 3.0, aa));
	COLOR *= vec4(ink, 0.96 * fill(r - 261.0, aa));
}
