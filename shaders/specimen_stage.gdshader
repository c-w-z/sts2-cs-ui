shader_type canvas_item;

#include "table_view.gdshaderinc"

// Where a monster is on show: a round window in the wall behind it, a dark floor, and a pedestal below its feet. All of
// it is seen straight from the front, like the wall. Set by BestiaryTable.
uniform vec2 size = vec2(1920.0, 1080.0);
// The middle of the top of the pedestal, from the middle of the screen.
uniform vec2 feet = vec2(0.0, 296.0);
// Half of the width of the pedestal, or 0.0 for monsters that stand on the floor.
uniform float half_width = 0.0;

const float FLOOR = 170.0;
const vec2 WINDOW = vec2(0.0, 26.0);
const float RADIUS = 392.0;
const vec3 WOOD = vec3(0.112, 0.178, 0.18);
const vec3 GILT = vec3(0.42, 0.345, 0.215);
const vec3 PANE = vec3(0.155, 0.335, 0.325);
const vec3 DUSK = vec3(0.042, 0.115, 0.125);

float ray(float turn, float count, float r) {
	return abs(fract(turn * count + 0.5) - 0.5) / count * TAU * r;
}

void main_window(inout vec4 result, vec2 p, float aa) {
	vec2 q = p - WINDOW;
	float r = length(q);
	// A half circle on a short upright part.
	float arch = q.y < 0.0 ? r - RADIUS : abs(q.x) - RADIUS;
	float turn = atan(q.x, -q.y) / TAU;
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(16.0, 60.0, arch)));
	vec3 frame = WOOD * mix(1.3, 0.8, smoothstep(0.0, 26.0, arch));
	frame = mix(frame, GILT, max(line(arch - 24.5, 1.2, aa), line(arch - 5.0, 0.8, aa)));
	float stud = length(vec2(ray(turn, 48.0, r), arch - 15.0)) - 2.6;
	frame = mix(frame, GILT, q.y < 0.0 ? fill(stud, aa) : 0.0);
	over(result, frame, fill(arch - 26.0, aa));

	vec3 glass = mix(PANE, DUSK, smoothstep(0.0, RADIUS, length(q * vec2(0.9, 1.0) - vec2(0.0, 40.0))));
	// Every second pane between the rays is a little brighter.
	float pane = step(0.5, fract(turn * 12.0 + 0.25));
	glass *= 1.0 + 0.1 * (pane - 0.5) * step(150.0, r);
	float lead = max(line(ray(turn, 24.0, r), 1.0, aa) * step(150.0, r) * step(r, 318.0), line(r - 150.0, 1.2, aa));
	lead = max(lead, max(line(r - 318.0, 1.2, aa), line(r - 330.0, 0.7, aa)));
	lead = max(lead, 0.8 * line(abs(r - 362.0) - 14.0 + 30.0 * ray(turn, 24.0, 1.0), 0.8, aa) * step(330.0, r));
	lead = max(lead, line(r - 92.0, 0.8, aa));
	glass = mix(glass, DUSK * 0.62, 0.75 * lead);
	over(result, glass, fill(arch, aa));
}

void pedestal(inout vec4 result, vec2 p, float aa) {
	vec2 q = p - feet;
	const float HEIGHT = 118.0;
	over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(0.0, 1.0, length((q - vec2(0.0, HEIGHT + 2.0)) / vec2(half_width * 1.35, 16.0)))));
	float cap = box(q - vec2(0.0, 9.0), vec2(half_width, 9.0), 2.0);
	float neck = box(q - vec2(0.0, 23.0), vec2(half_width - 9.0, 6.0), 1.0);
	float shaft = box(q - vec2(0.0, 60.0), vec2(half_width - 20.0, 40.0), 0.0);
	float base = min(box(q - vec2(0.0, 100.0), vec2(half_width - 10.0, 5.0), 1.0), box(q - vec2(0.0, 111.0), vec2(half_width, 7.0), 2.0));
	float body = min(min(cap, neck), min(shaft, base));
	vec3 paint = mix(vec3(0.21, 0.32, 0.315), vec3(0.1, 0.165, 0.17), smoothstep(-half_width, half_width, q.x));
	paint *= 0.94 + 0.12 * hash(floor(p * 0.5));
	paint *= mix(0.55, 1.0, smoothstep(0.0, 20.0, q.y - 28.0 + 40.0 * step(q.y, 28.0)));
	float inlay = box(q - vec2(0.0, 62.0), vec2(half_width - 30.0, 26.0), 2.0);
	float mark = max(line(inlay, 0.9, aa), max(line(length(q - vec2(0.0, 62.0)) - 15.0, 0.9, aa), fill(length(q - vec2(0.0, 62.0)) - 3.0, aa)));
	mark = max(mark, line(abs(q.x) - half_width + 36.0 - abs(q.y - 62.0) * 0.6 + 14.0, 0.8, aa) * step(inlay, 0.0));
	paint = mix(paint, vec3(0.6, 0.5, 0.31), 0.85 * mark);
	paint = mix(paint, vec3(0.62, 0.52, 0.33), fill(abs(q.y - 1.2) - 1.2, aa));
	over(result, INK, fill(body - 2.0, aa));
	over(result, paint, fill(body, aa));
}

void fragment() {
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);
	main_window(result, p, aa);

	float down = p.y - FLOOR;
	vec3 ground = vec3(0.05, 0.102, 0.108) * mix(1.5, 0.62, smoothstep(0.0, 300.0, down) + 0.4 * smoothstep(300.0, 900.0, abs(p.x)));
	ground *= 0.95 + 0.1 * hash(floor(p * vec2(0.05, 0.5)));
	ground = mix(ground, vec3(0.016, 0.034, 0.04), line(mod(down, 62.0) - 1.0, 0.9, aa));
	ground = mix(ground, ground * 1.5, 0.35 * exp(-dot(p * vec2(0.0024, 0.0), p * vec2(0.0024, 0.0))));
	over(result, ground, fill(-down, aa));
	// The skirting board.
	float board = abs(down + 13.0) - 13.0;
	vec3 wood = WOOD * mix(1.3, 0.7, smoothstep(-26.0, 0.0, down));
	wood = mix(wood, GILT, line(down + 25.0, 1.0, aa));
	wood = mix(wood, GILT * 0.6, line(down + 7.0, 0.7, aa));
	over(result, wood, fill(board, aa));
	over(result, vec3(0.0), 0.5 * step(0.0, down) * (1.0 - smoothstep(0.0, 16.0, down)));

	if (half_width > 0.0) {
		pedestal(result, p, aa);
	}
	COLOR = result * COLOR;
}
