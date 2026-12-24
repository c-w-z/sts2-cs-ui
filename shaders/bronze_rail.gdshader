shader_type canvas_item;

#include "table_view.gdshaderinc"

// A thin bronze line along the longer side of the node, for sliders and scrollbars. The ink around it keeps it visible
// on paper.

// Marks along the line, like on a ruler.
uniform float marks = 0.0;
// How far the line reaches over the ends of the node, in pixels.
uniform float reach = 0.0;
uniform vec3 paint = vec3(0.66, 0.55, 0.36);

const float MARGIN = 40.0;

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 p = at - size * 0.5;
	float along = size.x > size.y ? p.x : p.y;
	float across = size.x > size.y ? p.y : p.x;
	float extent = max(size.x, size.y) * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;

	float shape = box(vec2(along, across), vec2(extent + reach, 1.0), 1.0);
	vec2 tip = vec2(abs(along) - extent - reach, across);
	shape = min(shape, abs(tip.x) + abs(tip.y) - 5.0);
	if (marks > 0.5) {
		float gap = 2.0 * extent / marks;
		float nearest = clamp(round((along + extent) / gap), 1.0, marks - 1.0) * gap - extent;
		shape = min(shape, box(vec2(along - nearest, across), vec2(0.7, 5.0), 0.5));
	}
	vec4 result = vec4(0.0);
	over(result, INK, 0.55 * fill(shape - 1.6, aa * 1.6));
	over(result, paint, fill(shape, aa));
	// The size of the node cannot be told at the very edge of the quad.
	result.a *= step(1.5, min(at.x, at.y) + MARGIN);
	COLOR = result * modulate_color;
}
