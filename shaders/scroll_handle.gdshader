shader_type canvas_item;

#include "table_view.gdshaderinc"

// The handle of a scrollbar: a small upright slip of ivory paper with a bronze line and three ink lines for the grip.

// Half the size of the slip, in pixels from the middle of the node.
uniform vec2 slip = vec2(12.0, 32.0);
uniform float lit = 0.0;

const float MARGIN = 16.0;
const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 p = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float body = box(p + vec2(0.5 * sin(p.y * 0.17), 0.0), slip, slip.x);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 7.0, box(p - vec2(1.0, 4.0), slip, slip.x))));
	over(result, GLOW, 0.8 * lit * exp(-max(body, 0.0) * 0.4) * smoothstep(12.0, 6.0, body));
	vec3 paint = mix(PAPER, CYAN, 0.55 * lit);
	paint *= 1.0 - 0.25 * smoothstep(-3.0, 0.0, body);
	paint = mix(paint, BRONZE, 0.8 * line(body + 3.5, 0.6, aa));
	float grip = min(abs(p.y), min(abs(p.y - 6.0), abs(p.y + 6.0)));
	paint = mix(paint, INK, 0.8 * fill(max(grip - 0.8, abs(p.x) - slip.x * 0.42), aa));
	over(result, paint, fill(body, aa));
	// The size of the node cannot be told at the very edge of the quad.
	result.a *= step(1.5, min(at.x, at.y) + MARGIN);
	COLOR = result * modulate_color;
}
