shader_type canvas_item;

#include "table_view.gdshaderinc"

// A table that is tipped up towards the player, to show what lies on it: cloth with an inlaid star chart in a raised
// frame. The quad is enlarged to make room for the shadow.

const float MARGIN = 40.0;
const float FRAME = 26.0;

const vec3 CLOTH = vec3(0.105, 0.27, 0.27);
const vec3 SMOKE = vec3(0.22, 0.44, 0.43);
const vec3 WOOD = vec3(0.05, 0.135, 0.15);

varying vec2 at;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float cloud(vec2 p) {
	return noise(p) * 0.55 + noise(p * 2.1 + 7.0) * 0.3 + noise(p * 4.3 + 3.0) * 0.15;
}

float chart(vec2 q, float aa) {
	float r = length(q);
	float turn = atan(q.x, -q.y) / TAU + 0.5;
	float mark = max(line(r - 560.0, 1.4, aa), line(r - 545.0, 0.7, aa));
	mark = max(mark, line(r - 390.0, 1.0, aa) * step(0.4, fract(turn * 72.0)));
	mark = max(mark, line(r - 210.0, 1.1, aa));
	float angle = floor(turn * 12.0 + 0.5) / 12.0 * TAU;
	float across = abs(q.x * cos(angle) + q.y * sin(angle));
	mark = max(mark, line(across, 0.8, aa) * step(210.0, r) * step(r, 545.0));
	mark = max(mark, 0.7 * line(length(q - vec2(420.0, -130.0)) - 330.0, 0.9, aa));
	return max(mark, 0.7 * line(length(q - vec2(-430.0, 110.0)) - 310.0, 0.9, aa));
}

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 q = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float edge = box(q, size * 0.5, 6.0);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.7 * (1.0 - smoothstep(-20.0, 30.0, box(q - vec2(8.0, 12.0), size * 0.5, 10.0))));

	// Flat faces of the frame, lit from above.
	vec2 inside = size * 0.5 - abs(q);
	float light = inside.x < inside.y ? (q.x < 0.0 ? 1.0 : 0.72) : (q.y < 0.0 ? 1.35 : 0.6);
	vec3 frame = WOOD * light * (0.88 + 0.2 * noise(at * (inside.x < inside.y ? vec2(0.5, 0.03) : vec2(0.03, 0.5))));
	frame = mix(frame, SMOKE, 0.5 * line(edge + 3.5, 1.0, aa) * step(q.y, 0.0));

	vec3 cloth = CLOTH * (0.9 + 0.14 * noise(at * vec2(0.6, 0.45)));
	cloth = mix(cloth, SMOKE, 0.4 * smoothstep(0.5, 0.85, cloud(at * 0.0045)));
	cloth *= 1.0 - 0.22 * smoothstep(0.55, 0.8, cloud(at * 0.007 + 40.0));
	cloth = mix(cloth, BRONZE, 0.32 * chart(q, aa));
	cloth *= 1.08 - 0.5 * smoothstep(0.2, 1.3, length(q / size) * 1.9);
	// The frame throws a shadow on the cloth.
	float sunk = box(q - vec2(3.0, 6.0), size * 0.5 - FRAME, 3.0);
	cloth *= 1.0 - 0.55 * smoothstep(-16.0, 0.0, sunk);
	cloth = mix(cloth, SMOKE, 0.4 * line(edge + FRAME + 20.0, 1.0, aa));

	vec3 board = mix(frame, INK, line(edge + FRAME, 2.2, aa));
	board = mix(board, cloth, fill(edge + FRAME + 1.0, aa));
	over(result, INK, fill(edge - 3.0, aa));
	over(result, board, fill(edge, aa));
	COLOR = result * modulate_color;
}
