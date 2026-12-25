shader_type canvas_item;

#include "table_view.gdshaderinc"

// A very old sheet that lies flat on the table: pieces were torn off along its sides, and the upper layer of the paper
// has come off next to them. The quad is enlarged to make room for the shadow.
const float MARGIN = 18.0;
const vec3 PAPER = vec3(0.935, 0.91, 0.835);
const vec3 BARE = vec3(0.855, 0.79, 0.695);
const vec3 WORN = vec3(0.60, 0.53, 0.43);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

// A line of straight pieces between random heights, from 0 to 1. Paper tears in such a line.
float jagged(float along, float pitch, float seed) {
	float cell = floor(along / pitch);
	return mix(hash(vec2(cell + 200.0, seed)), hash(vec2(cell + 201.0, seed)), along / pitch - cell);
}

// How much is torn off a side at this place. Every piece ends at a step on one of its sides.
float torn(float along, float seed) {
	float slow = along + 9.0 * jagged(along, 31.0, seed + 5.0);
	float cell = floor(slow / 104.0);
	float part = slow / 104.0 - cell;
	float dice = hash(vec2(cell + 300.0, seed + 1.0));
	float piece = dice > 0.42 ? (dice - 0.3) * (hash(vec2(cell + 300.0, seed + 2.0)) > 0.5 ? part : 1.0 - part) : 0.0;
	// A crack here and there.
	float crack = smoothstep(2.4, 0.0, abs(part - 0.5) * 104.0) * step(0.72, hash(vec2(cell + 300.0, seed + 3.0)));
	return 25.0 * piece + 3.5 * jagged(along, 23.0, seed) + 1.3 * jagged(along, 5.0, seed + 7.0) + 8.0 * crack;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	float aa = max(fwidth(at.x), 0.001) * 0.75;

	// Left, right, above and below. The long sides above and below are better preserved.
	vec4 inside = vec4(at.x, size.x - at.x, at.y, size.y - at.y);
	vec4 gone = vec4(torn(at.y, 11.0), torn(at.y, 23.0), 0.5 * torn(at.x, 37.0), 0.5 * torn(at.x, 41.0));
	vec4 left_over = inside - gone;
	float sheet = -min(min(left_over.x, left_over.y), min(left_over.z, left_over.w));
	// The corners are the first to go.
	vec2 corner = vec2(min(inside.x, inside.y), min(inside.z, inside.w));
	float cut = 15.0 + 12.0 * jagged(corner.x - corner.y + 40.0, 11.0, inside.x < inside.y ? 3.0 : 8.0);
	sheet = max(sheet, (cut - corner.x - corner.y) * 0.707);

	vec4 result = vec4(0.0);
	over(result, STONE * 0.16, 0.6 * (1.0 - smoothstep(-1.0, 6.0, box(at - size * 0.5 - vec2(4.0, 5.0), size * 0.5 - 5.0, 4.0))));
	vec3 paper = PAPER * (0.975 + 0.018 * soft_noise(at * vec2(0.03, 0.5)) + 0.02 * soft_noise(at * 0.5));
	paper = mix(paper, BARE, 0.35 * smoothstep(0.45, 0.8, dabbed(at * 0.006 + 5.0)));
	// Where the upper layer is gone the paper is browner, with a border that one can see.
	float bare = 13.0 + 30.0 * dabbed(at * 0.013 + 50.0) * smoothstep(0.0, 1.0, 1.25 - min(corner.x, 90.0) / 90.0);
	float layer = -sheet - bare;
	float brown = 0.62 * (1.0 - smoothstep(-1.2, 1.2, layer)) + 0.38 * (1.0 - smoothstep(0.0, 55.0, layer)) * step(0.0, layer);
	paper = mix(paper, BARE * (0.92 + 0.16 * dabbed(at * 0.03)), brown);
	paper = mix(paper, PAPER * 1.03, 0.25 * line(layer - 1.6, 0.9, 1.0));
	paper = mix(paper, WORN, 0.6 * smoothstep(-2.6, 0.0, sheet));
	over(result, paper, fill(sheet, aa));
	COLOR = result * modulate_color;
}
