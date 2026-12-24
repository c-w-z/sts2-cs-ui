shader_type canvas_item;

#include "table_view.gdshaderinc"

uniform vec4 paint : source_color;
uniform float radius;
uniform float extent;
uniform vec2 view;
varying vec2 spot;

void vertex() {
	spot = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * extent;
	p.y += bend_shift(spot, view) * dFdy(p.y) / dFdy(spot.y);
	float aa = max(fwidth(p.x), 0.001) * 0.65;
	float grain = hash(floor(p * 0.5)) - 0.5;
	float rim = abs(length(p) - radius) - 4.0;
	vec2 q = p - vec2(0.7071, -0.7071) * radius + vec2(0, 13);
	float head = length(q + vec2(0, 13)) - 10.0;
	float neck = max(abs(q.x) - 6.0 - 0.03 * q.y * q.y, abs(q.y - 2.0) - 10.0);
	float base = box(q - vec2(0, 14), vec2(16, 4), 3.0);
	float piece = min(min(head, neck), base);
	float edge = min(piece, rim) + grain * 0.85;
	vec3 ink = vec3(0.095, 0.15, 0.29);
	vec3 color = mix(ink, paint.rgb, fill(edge, aa));
	color = mix(color, ink, fill(abs(piece + 1.0) - 1.0, aa));
	float row = spot.y - view.y * 0.5;
	color *= mix(0.53, 1.0, smoothstep(SHEET_TOP, SHEET_EDGE, row));
	COLOR *= vec4(color, fill(edge - 2.5, aa) * step(SHEET_TOP, row));
}
