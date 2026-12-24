shader_type canvas_item;

#include "table_view.gdshaderinc"

// Things that belong to the player and stay on the table: the stack of the deck and the rolled map. Matches TableThing.
uniform int kind = 0;
// The area of the node in stage pixels.
uniform vec2 origin;
uniform vec2 size;
// The middle (x, depth) and half of the extent on the table.
uniform vec4 footprint;
uniform float height = 24.0;
uniform float lit = 0.0;

const vec3 IVORY = vec3(0.955, 0.93, 0.85);
const vec3 BACK = vec3(0.09, 0.3, 0.36);
const vec3 RIBBON = vec3(0.86, 0.33, 0.35);

float height_at(vec2 p, float depth) {
	return CAMERA - (p.y - HORIZON) * depth / FOCAL;
}

void stack(inout vec4 result, vec2 p) {
	vec2 at = on_plane(p, height) - footprint.xy;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float top = box(at, footprint.zw, 5.0);

	// The edges of the cards, in front and on the side that faces the middle of the screen.
	float near = footprint.y - footprint.w;
	float x = p.x * near / FOCAL - footprint.x;
	float up = height_at(p, near);
	float front = max(abs(x) - footprint.z, abs(up - height * 0.5) - height * 0.5);
	float edge = footprint.x - sign(footprint.x) * footprint.z;
	float depth = FOCAL * edge / (abs(p.x) < 1.0 ? 1.0 : p.x);
	float side_up = height_at(p, depth);
	float side = max(abs(depth - footprint.y) - footprint.w, abs(side_up - height * 0.5) - height * 0.5);
	float layers = 0.72 + 0.28 * smoothstep(0.25, 0.5, abs(fract(up / 3.4) - 0.5) * 2.0);
	float side_layers = 0.72 + 0.28 * smoothstep(0.25, 0.5, abs(fract(side_up / 3.4) - 0.5) * 2.0);
	over(result, GLOW, lit * fill(min(front, min(side, top)) - 5.0, aa));
	over(result, INK, fill(min(front, min(side, top)) - 2.0, aa));
	over(result, IVORY * 0.5 * side_layers, fill(side, aa));
	over(result, IVORY * 0.78 * layers, fill(front, aa));

	// The back of the top card.
	vec2 half_print = footprint.zw - 6.0;
	over(result, IVORY, fill(top, aa));
	float print = box(at, half_print, 2.0);
	vec3 paint = mix(BACK, INK, strokes(at / half_print, true, aa / half_print.x));
	float r = length(at);
	paint = mix(paint, IVORY, max(line(r - 27.0, 1.3, aa), line(r - 22.0, 0.7, aa)));
	float lid = abs(length(vec2(at.x, abs(at.y) + 8.0)) - 17.0) - 1.1;
	paint = mix(paint, IVORY, fill(lid, aa) * step(r, 16.5));
	paint = mix(paint, IVORY, fill(r - 4.2, aa));
	over(result, paint, fill(print, aa));
}

void roll(inout vec4 result, vec2 p) {
	float radius = height * 0.5;
	float x = p.x * footprint.y / FOCAL - footprint.x;
	float aa = max(fwidth(x), 0.001) * 0.75;
	float reach = radius * 1.16;
	float t = (height_at(p, footprint.y) - radius) / reach;
	float body = max(abs(x) - footprint.z, (abs(t) - 1.0) * reach);
	// The end that faces the middle of the screen shows how the paper is wound.
	float toward = -sign(footprint.x);
	vec2 cap = vec2((x - toward * footprint.z) / 0.42, t * reach);
	float end = length(cap) - reach;
	float shape = min(body, end * 0.6);
	over(result, GLOW, lit * fill(shape - 5.0, aa));
	over(result, INK, fill(shape - 2.0, aa));
	float shade = 0.5 + 0.5 * smoothstep(-1.0, 0.45, t) - 0.12 * smoothstep(0.6, 1.0, t);
	vec3 paper = IVORY * shade * (0.95 + 0.07 * hash(floor(vec2(x, t * 30.0))));
	// The chart shows where the paper ends.
	paper = mix(paper, vec3(0.16, 0.36, 0.5) * shade, fill(abs(t + 0.35 + 0.04 * sin(x * 0.12)) - 0.1, aa / reach));
	paper = mix(paper, RIBBON * shade, fill(abs(x) - 8.0, aa));
	paper = mix(paper, INK, 0.7 * line(abs(x) - 8.0, 0.8, aa));
	over(result, paper, fill(body, aa));
	float turns = length(cap) / 4.2 - atan(cap.y, cap.x) / TAU;
	vec3 wound = mix(IVORY * 0.72, INK, 0.75 * smoothstep(0.3, 0.42, abs(fract(turns) - 0.5)));
	over(result, wound, fill(end * 0.6, aa));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = origin + UV * size;
	vec4 result = vec4(0.0);
	vec2 ground = on_plane(p, 0.0) - footprint.xy;
	over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(-8.0, 22.0, box(ground - vec2(9.0, -8.0), footprint.zw, 8.0))));
	if (kind == 0) {
		stack(result, p);
	} else {
		roll(result, p);
	}
	COLOR = result * modulate_color;
}
