shader_type canvas_item;
render_mode blend_mul;

#include "table_view.gdshaderinc"

// Ink that was spilled in the corners of the table of an ending. It lies on the table and, more faintly, on everything
// that lies there, so the same stain goes on from the cloth to the paper.
uniform vec2 size = vec2(3200.0, 1600.0);
uniform float strength = 0.4;
// The ink begins to the right of this, so that the picture card stays clean.
uniform float left = -10000.0;

// How far a point is inside of a spill: 1 in the middle, 0 at the border.
float spill(vec2 at, vec2 middle, vec2 reach, float turn) {
	vec2 q = at - middle;
	q = vec2(q.x * cos(turn) + q.y * sin(turn), q.y * cos(turn) - q.x * sin(turn));
	return 1.0 - length(q / reach);
}

void fragment() {
	vec2 p = (UV - 0.5) * size;
	// Screens of other shapes see more than the stage. The ink goes on there.
	vec2 near = clamp(p, vec2(-960.0, -540.0), vec2(960.0, 540.0));
	float depth = spill(near, vec2(-900.0, -500.0), vec2(410.0, 340.0), 0.2);
	depth = max(depth, spill(near, vec2(900.0, -330.0), vec2(330.0, 520.0), 0.12));
	depth = max(depth, spill(near, vec2(960.0, 420.0), vec2(280.0, 330.0), 0.3));
	depth = max(depth, 0.75 * spill(near, vec2(470.0, -430.0), vec2(75.0, 230.0), -0.6));
	depth = max(depth, 0.5 * spill(near, vec2(640.0, 330.0), vec2(130.0, 80.0), -0.6));
	depth = max(depth, 0.55 * spill(near, vec2(-800.0, 440.0), vec2(330.0, 210.0), 0.3));
	depth = max(depth, 0.5 * spill(near, vec2(-190.0, 500.0), vec2(300.0, 90.0), 0.0));

	// The border is ragged like lichen: large lobes, and small crumbs along them.
	float lobes = dabbed(p * 0.0075 + 12.0) - 0.5;
	float crumbs = dabbed(p * 0.034 + 70.0) - 0.5;
	float edge = depth - 0.15 + 1.0 * lobes + 0.42 * crumbs;
	float ink = 0.5 * smoothstep(0.0, 0.11, edge) + 0.5 * smoothstep(0.03, 0.3, edge);
	// It dried unevenly.
	ink *= 0.66 + 0.6 * smoothstep(0.3, 0.7, 0.6 * dabbed(p * 0.019 + 33.0) + 0.4 * dabbed(p * 0.06 + 5.0));
	ink = clamp(ink, 0.0, 1.0) * strength * COLOR.a * smoothstep(left, left + 40.0, p.x);
	COLOR = vec4(mix(vec3(1.0), vec3(0.02, 0.04, 0.05), ink), 1.0);
}
