shader_type canvas_item;

#include "table_view.gdshaderinc"

// An ink arrow that points to the left. With a disc it is a round paper button, like the small one next to the clock.
uniform float disc = 0.0;

// Vanilla animates this: above 1.0 on hover and below it while pressed.
uniform float v = 1.0;

const float SIZE = 64.0;
const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);

float segment(vec2 p, vec2 from, vec2 to) {
	vec2 way = to - from;
	return length(p - from - way * clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec4 result = vec4(0.0);
	float reach = 1.0;
	if (disc > 0.5) {
		float r = length(p) - 20.0;
		float hover = clamp((v - 1.0) * 2.0, 0.0, 1.0);
		over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 7.0, length(p - vec2(0.0, 4.0)) - 20.0)));
		over(result, GLOW, hover * exp(-max(r, 0.0) * 0.3) * smoothstep(11.0, 5.0, r));
		vec3 paint = mix(PAPER, CYAN, 0.8 * hover) * mix(0.72, 1.0, smoothstep(0.7, 0.9, v));
		paint *= 1.0 - 0.2 * smoothstep(-3.0, 0.0, r);
		paint = mix(paint, BRONZE, 0.8 * line(r + 3.6, 0.7, aa));
		over(result, paint, fill(r, aa));
	} else {
		reach = 2.2;
	}
	vec2 tip = vec2(-5.0, 0.0) * reach;
	vec2 tail = vec2(3.5, 8.0) * reach;
	float arrow = segment(vec2(p.x, abs(p.y)), tip, tail);
	over(result, INK, fill(arrow - 1.7 * reach, aa));
	COLOR = result * modulate_color;
}
