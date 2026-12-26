shader_type canvas_item;

#include "table_view.gdshaderinc"

// The round window in the wall behind a monster on show, seen straight from the front. Set by BestiaryTable.
uniform vec2 size = vec2(1920.0, 1080.0);

const vec2 WINDOW = vec2(0.0, 26.0);
const float RADIUS = 392.0;
const vec3 WOOD = vec3(0.112, 0.178, 0.18);
const vec3 GILT = vec3(0.42, 0.345, 0.215);
const vec3 PANE = vec3(0.155, 0.335, 0.325);
const vec3 DUSK = vec3(0.042, 0.115, 0.125);

float ray(float turn, float count, float r) {
	return abs(fract(turn * count + 0.5) - 0.5) / count * TAU * r;
}

void fragment() {
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);

	vec2 q = p - WINDOW;
	float r = length(q);
	float rim = r - RADIUS;
	float turn = atan(q.x, -q.y) / TAU;
	cast_shadow(result, length(from_lamp(q, RAISED)) - RADIUS - 26.0, RAISED);
	vec3 frame = WOOD * mix(1.3, 0.8, smoothstep(0.0, 26.0, rim));
	frame = mix(frame, GILT, max(line(rim - 24.5, 1.2, aa), line(rim - 5.0, 0.8, aa)));
	float stud = length(vec2(ray(turn, 48.0, r), rim - 15.0)) - 2.6;
	frame = mix(frame, GILT, fill(stud, aa));
	over(result, frame, fill(rim - 26.0, aa));

	vec3 glass = mix(PANE, DUSK, smoothstep(0.0, RADIUS, length(q * vec2(0.9, 1.0) - vec2(0.0, 40.0))));
	// Every second pane between the rays is a little brighter.
	float pane = step(0.5, fract(turn * 12.0 + 0.25));
	glass *= 1.0 + 0.1 * (pane - 0.5) * step(150.0, r);
	float lead = max(line(ray(turn, 24.0, r), 1.0, aa) * step(150.0, r) * step(r, 318.0), line(r - 150.0, 1.2, aa));
	lead = max(lead, max(line(r - 318.0, 1.2, aa), line(r - 330.0, 0.7, aa)));
	lead = max(lead, 0.8 * line(abs(r - 362.0) - 14.0 + 30.0 * ray(turn, 24.0, 1.0), 0.8, aa) * step(330.0, r));
	lead = max(lead, line(r - 92.0, 0.8, aa));
	glass = mix(glass, DUSK * 0.62, 0.75 * lead);
	over(result, glass, fill(rim, aa));
	COLOR = result * COLOR;
}
