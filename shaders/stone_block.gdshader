shader_type canvas_item;

#include "table_view.gdshaderinc"

// A verb: a square stone block on a low foot, with a gently sloped border around a black-framed tile, on a dark disc. The rim of the disc shows
// the health of a creature.
// Set by StoneBlock.
uniform vec2 origin;
uniform vec2 size;
// Center x, center depth, half width of the foot and radius of the disc, in table units.
uniform vec4 footprint;
uniform float height = 16.0;

uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);
// Darkens the middle of the tile, where a creature stands.
uniform float occupied = 0.0;
// 1.0 while the block is targeted.
uniform float lit = 0.0;
// 1.0 for a circle on the tile instead of strokes in its corners.
uniform float circled = 0.0;

// Fractions of the maximum health: what is left, where the poison starts, the end of the doom and the trail of the
// last damage. The ring starts at the front and runs clockwise.
uniform vec4 health = vec4(1.0, 1.0, 0.0, 1.0);
uniform vec4 health_color : source_color = vec4(0.9, 0.28, 0.31, 1.0);
// 1.0 while the creature has block.
uniform float guarded = 0.0;

const vec3 POISON = vec3(0.42, 0.85, 0.32);
const vec3 DOOM = vec3(0.66, 0.34, 0.85);
const vec3 TRAIL = vec3(0.95, 0.88, 0.72);
const vec3 GUARD = vec3(0.4, 0.8, 0.95);

// Parts of the half width of the foot.
const float SHOULDER = 0.83;
const float FRAME = 0.77;
const float TILE = 0.65;
const float CORNER = 0.07;
// The part of the height that rises straight up.
const float WALL = 0.62;

// Signed distances to the sides of a quad on the screen, given clockwise from the far left corner.
vec4 sides_of(vec2 at, vec2 a, vec2 b, vec2 c, vec2 d) {
	vec2 ab = normalize(b - a);
	vec2 bc = normalize(c - b);
	vec2 cd = normalize(d - c);
	vec2 da = normalize(a - d);
	return vec4(
		dot(at - a, vec2(ab.y, -ab.x)), dot(at - b, vec2(bc.y, -bc.x)),
		dot(at - c, vec2(cd.y, -cd.x)), dot(at - d, vec2(da.y, -da.x)));
}

// The same for a square that lies this far above the table.
vec4 square_at(vec2 at, vec2 center, float reach, float above) {
	return sides_of(at,
		to_screen(vec3(center + vec2(-reach, reach), above)), to_screen(vec3(center + vec2(reach, reach), above)),
		to_screen(vec3(center + vec2(reach, -reach), above)), to_screen(vec3(center + vec2(-reach, -reach), above)));
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * size + origin;
	float pixel = max(fwidth(p.x), 0.001) * 0.75;
	vec2 center = footprint.xy;
	float foot = footprint.z;
	float radius = footprint.w;
	vec4 result = vec4(0.0);

	// The disc on the cloth.
	vec2 ground = on_plane(p, 0.0) - center;
	float r = length(ground);
	float r_aa = max(fwidth(r), 0.001) * 0.75;
	over(result, GLOW, lit * 0.55 * exp(-max(r - radius, 0.0) * 0.11));
	over(result, INK, 0.4 * fill(r - radius, r_aa));

	float turn = fract(atan(-ground.x, -ground.y) / TAU + 1.0);
	vec3 paint = TRAIL;
	paint = mix(paint, POISON, step(turn, health.x));
	paint = mix(paint, health_color.rgb, step(turn, min(health.x, health.y)));
	paint = mix(paint, DOOM, step(turn, health.z));
	float shown = step(turn, max(max(health.x, health.w), health.z)) * step(0.0001, health.x);
	over(result, INK, 0.45 * shown * line(r - radius, 4.2, r_aa));
	over(result, paint, shown * line(r - radius, 3.4, r_aa));
	over(result, INK, guarded * 0.8 * line(r - radius - 8.0, 3.2, r_aa));
	over(result, GUARD, guarded * line(r - radius - 8.0, 1.9, r_aa));

	float corner = foot * CORNER;
	vec4 outer = square_at(p, center, foot, height * WALL);
	vec4 inner = square_at(p, center, foot * SHOULDER, height);
	float ground_edge = rounded(square_at(p, center, foot, 0.0), corner);
	float edge = rounded(outer, corner);
	float body = min(min(ground_edge, edge), rounded(square_at(p, center, foot, height * WALL * 0.5), corner));

	over(result, INK, 0.55 * (1.0 - smoothstep(-2.0, 11.0, rounded(square_at(p - vec2(-2.0, 3.0), center, foot, 0.0), corner))));
	over(result, INK, 0.45 * fill(body - 1.0, pixel));
	// The foot rises straight up, and only its near side can be seen.
	float below = clamp(-ground_edge / max(edge - ground_edge, 0.001), 0.0, 1.0);
	over(result, rock(0.0, ground) * mix(0.48, 0.72, below), fill(body, pixel));

	vec2 at = (on_plane(p, height * 0.8) - center) * vec2(1.0, -1.0);
	vec4 climb = up_the_slope(outer, inner);
	vec3 border = bevel(climb, at);
	border = mix(border, border * 0.45, 0.8 * dents(at / foot, climb, pixel / foot));
	over(result, border, fill(edge, pixel * 1.4));

	// The top: a narrow dark groove, the black frame and the tile.
	vec2 top = on_plane(p, height) - center;
	float reach = max(abs(top.x), abs(top.y));
	float top_aa = max(fwidth(top.x), fwidth(top.y)) * 0.75;
	vec3 surface = rock(0.3, top) * 0.62;
	surface = mix(surface, INK, fill(box(top, vec2(foot * FRAME), foot * 0.09), top_aa));

	vec2 n = top / (foot * TILE);
	float n_aa = top_aa / (foot * TILE);
	float ray = circled > 0.5 ? line(length(n) - 0.93, 0.045, n_aa) : strokes(n, false, n_aa);
	vec3 tile = flat_color.rgb * (1.0 - occupied * 0.62 * exp(-dot(n, n) * 1.8));
	surface = mix(surface, mix(tile, INK, ray), fill(reach - foot * TILE, top_aa));
	float ledge = rounded(inner, corner * 0.7);
	over(result, surface, fill(ledge, pixel * 1.8));
	over(result, GLOW, lit * line(ledge, 1.8, pixel));

	COLOR = result * modulate_color;
}
