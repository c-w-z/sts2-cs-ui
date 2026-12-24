shader_type canvas_item;

#include "table_view.gdshaderinc"

// The round emblem of a place on the map. Matches MapEmblems.
uniform vec4 flat_color : source_color = vec4(0.8, 0.8, 0.7, 1.0);
uniform float size = 160.0;
uniform float radius = 30.0;
// 0: plain, 1: rays, 2: a dotted ring, 3: rays of a sun outside of the emblem.
uniform int pattern = 0;
// 0: out of reach, 1: can be reached now, 2: visited.
uniform int state = 0;
uniform float lamp = 0.0;

const vec3 PAPER = vec3(0.985, 0.965, 0.9);
const vec3 SHADE = vec3(0.12, 0.24, 0.36);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float r = length(p);
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float thick = clamp(radius / 14.0, 1.6, 5.0);

	vec3 fill_color = flat_color.rgb;
	if (state == 0) {
		fill_color = mix(fill_color, SHADE, 0.52);
	} else if (state == 2) {
		fill_color = PAPER;
	}
	vec3 rim = state == 2 ? flat_color.rgb : fill_color * 0.8;
	vec3 paint = mix(fill_color, rim, smoothstep(-aa, aa, r - radius + thick * 2.6));
	paint = mix(paint, INK, 0.75 * line(r - radius + thick * 2.6, 0.7, aa));
	if (pattern == 1) {
		float count = 20.0;
		float spoke = abs(fract(turn * count) - 0.5) * TAU / count * r;
		paint = mix(paint, INK, fill(spoke - 0.9, aa) * step(radius - thick * 2.6, r));
	} else if (pattern == 2) {
		float count = 16.0;
		float spoke = abs(fract(turn * count) - 0.5) * TAU / count * r;
		paint = mix(paint, INK, fill(length(vec2(spoke, r - radius + thick * 1.8)) - 1.1, aa));
	}
	paint = mix(paint, INK, smoothstep(-aa, aa, r - radius + thick));

	vec4 result = vec4(0.0);
	// Light spills over the chart around places that can be reached.
	float spill = max(1.0 - max(r - radius, 0.0) / (size * 0.5 - radius), 0.0);
	over(result, GLOW, spill * spill * 0.85 * lamp);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 7.0, length(p - vec2(1.5, 4.0)) - radius)));
	if (pattern == 3) {
		float count = 40.0;
		float long = step(0.5, fract(floor(turn * count) * 0.5 + 0.25));
		float spoke = abs(fract(turn * count) - 0.5) * TAU / count * r;
		float reach = radius * mix(1.16, 1.26, long);
		float ray = fill(spoke - 4.2 * clamp((reach - r) / (reach - radius), 0.0, 1.0), aa) * step(r, reach);
		over(result, mix(INK, fill_color, 0.35), ray);
	}
	over(result, state == 1 ? PAPER : INK, fill(r - radius - (state == 1 ? 3.0 : 0.0), aa));
	over(result, paint, fill(r - radius, aa));
	COLOR = result * modulate_color;
}
