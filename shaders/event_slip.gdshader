shader_type canvas_item;

#include "table_view.gdshaderinc"

// A strip of ivory paper that a choice is written on, for a control of any size, or the light around one. The quad is
// enlarged to make room for the shadow and the light.
uniform float seed = 0.0;
// 1.0 draws only light around the strip, in this color.
uniform float glow = 0.0;
uniform vec3 light : source_color = vec3(0.72, 0.96, 0.98);
// The middle of the padlock on a strip that cannot be chosen, measured from the right edge, or from the left edge where
// lock_side is -1.0.
uniform float lock_inset = 46.0;
uniform float lock_side = 1.0;

// Vanilla animates these: v goes from rest_v to hover_v, and s is low on choices that are locked.
uniform float rest_v = 0.9;
uniform float hover_v = 1.2;
uniform float v = 0.9;
uniform float s = 1.0;
uniform float h = 1.0;

const float MARGIN = 34.0;
const vec3 IVORY = vec3(0.975, 0.96, 0.905);
const vec3 CYAN = vec3(0.62, 0.9, 0.9);
const vec3 WORN = vec3(0.62, 0.57, 0.45);
const vec3 ASH = vec3(0.63, 0.65, 0.6);

varying vec2 at;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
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

	vec2 grain = at + 64.0 + vec2(seed * 97.0, seed * 41.0);
	float sheet = box(q, size * 0.5 - 1.0, 5.0);
	sheet += (noise(grain * 0.14) - 0.5) * 1.8;
	sheet += 3.5 * smoothstep(0.88, 1.0, noise(grain * 0.09 + 9.0));

	if (glow > 0.5) {
		float far = 1.0 - smoothstep(0.0, 26.0, sheet);
		COLOR = vec4(light, modulate_color.a * max(far * far * 0.8, fill(sheet - 3.5, aa)));
	} else {
		float locked = 1.0 - smoothstep(0.3, 0.6, s);
		vec4 result = vec4(0.0);
		over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-8.0, 9.0, box(q - vec2(3.0, 5.0), size * 0.5, 5.0))));
		vec3 paper = IVORY * (0.965 + 0.045 * noise(grain * vec2(0.4, 0.55)));
		paper = mix(paper, CYAN * (0.97 + 0.04 * noise(grain * vec2(0.4, 0.55))), clamp((v - rest_v) / (hover_v - rest_v), 0.0, 1.0));
		paper = mix(paper, ASH, locked);
		paper = mix(paper, BRONZE, 0.75 * line(box(q, size * 0.5 - 7.0, 3.0), 0.8, aa) * (1.0 - 0.6 * locked));
		paper = mix(paper, WORN, 0.5 * smoothstep(-1.8, 0.0, sheet) * (1.0 - locked));

		vec2 lock = q - vec2(lock_side * (size.x * 0.5 - lock_inset), 4.0);
		float padlock = box(lock, vec2(13.0, 10.0), 2.5);
		float bow = max(abs(box(lock + vec2(0.0, 11.0), vec2(7.5, 10.0), 7.5)) - 2.0, lock.y + 8.0);
		float keyhole = min(length(lock + vec2(0.0, 2.0)) - 2.8, box(lock - vec2(0.0, 3.0), vec2(1.2, 3.5), 0.5));
		padlock = min(max(padlock, -keyhole), bow);
		paper = mix(paper, INK, 0.75 * locked * fill(padlock, aa));
		over(result, paper, fill(sheet, aa));
		COLOR = result * modulate_color;
	}
}
