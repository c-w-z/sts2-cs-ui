shader_type canvas_item;

#include "table_view.gdshaderinc"

// The table in the dark, around the chart. Vanilla fades it in up to VISIBLE.
const float VISIBLE = 0.7225;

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
	at = VERTEX;
}

void fragment() {
	float alpha = clamp(COLOR.a / VISIBLE, 0.0, 1.0);
	vec2 p = at - (at / max(UV, vec2(0.0001))) * 0.5;
	float aa = max(fwidth(at.x), 0.001);
	float radius = length(p);
	float light = 1.0 - smoothstep(300.0, 1250.0, length(p * vec2(1.0, 1.15)));
	vec3 paint = mix(vec3(0.006, 0.02, 0.025), vec3(0.045, 0.15, 0.155), light);
	paint *= 0.85 + 0.3 * noise(at * 0.005) + 0.1 * noise(at * vec2(0.6, 0.3));
	float turn = atan(p.y, p.x) / TAU + 0.5;
	float chart = max(line(radius - 760.0, 1.4, aa), line(radius - 744.0, 0.7, aa));
	chart = max(chart, line(radius - 872.0, 1.0, aa) * step(0.4, fract(turn * 90.0)));
	paint = mix(paint, BRONZE, 0.22 * chart);
	COLOR = vec4(paint, alpha * 0.96);
}
