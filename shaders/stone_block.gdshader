shader_type canvas_item;

#include "table_view.gdshaderinc"

// A verb: a square stone block with sloped sides and a black-framed tile, on a dark disc. The rim of the disc shows
// the health of a creature, or one bead per point of energy.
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

// Beads on the rim, of which the first are lit. Without beads the rim shows health.
uniform int orbs = 0;
uniform int lit_orbs = 0;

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
const float SHOULDER = 0.84;
const float FRAME = 0.72;
const float TILE = 0.62;

// Signed distance to a convex quad on the screen, given clockwise.
float quad(vec2 at, vec2 a, vec2 b, vec2 c, vec2 d) {
	vec2 ab = normalize(b - a);
	vec2 bc = normalize(c - b);
	vec2 cd = normalize(d - c);
	vec2 da = normalize(a - d);
	float first = max(dot(at - a, vec2(ab.y, -ab.x)), dot(at - b, vec2(bc.y, -bc.x)));
	float second = max(dot(at - c, vec2(cd.y, -cd.x)), dot(at - d, vec2(da.y, -da.x)));
	return max(first, second);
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
	over(result, INK, 0.42 * fill(r - radius, r_aa));
	over(result, INK, 0.75 * line(r - radius, 4.6, r_aa));

	if (orbs > 0) {
		float count = float(orbs);
		float turn = fract(atan(ground.x, ground.y) / TAU + 1.0);
		float arc = step(turn * count, float(lit_orbs)) * step(1.0, float(lit_orbs));
		over(result, GLOW, arc * line(r - radius, 2.2, r_aa));
		float angle = (floor(turn * count) + 0.5) / count * TAU;
		float bead = length(ground - radius * vec2(sin(angle), cos(angle)));
		over(result, INK, fill(bead - 10.5, r_aa));
		vec3 glass = mix(flat_color.rgb, vec3(1.0), 0.75 * smoothstep(7.5, 0.0, bead));
		float is_lit = step(floor(turn * count) + 0.5, float(lit_orbs));
		over(result, mix(BRONZE * 0.4, glass, is_lit), fill(bead - 7.5, r_aa));
	} else {
		float turn = fract(atan(-ground.x, -ground.y) / TAU + 1.0);
		vec3 paint = TRAIL;
		paint = mix(paint, POISON, step(turn, health.x));
		paint = mix(paint, health_color.rgb, step(turn, min(health.x, health.y)));
		paint = mix(paint, DOOM, step(turn, health.z));
		float shown = step(turn, max(max(health.x, health.w), health.z)) * step(0.0001, health.x);
		over(result, paint, shown * line(r - radius, 3.4, r_aa));
		over(result, INK, guarded * 0.8 * line(r - radius - 8.0, 3.2, r_aa));
		over(result, GUARD, guarded * line(r - radius - 8.0, 1.9, r_aa));
	}

	// The block's shadow.
	float shade = box(ground - vec2(5.0, -7.0), vec2(foot), 4.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-4.0, 16.0, shade)));

	// Corners on the screen, clockwise from the far left one: the foot, then the shoulder.
	float top_half = foot * SHOULDER;
	vec2 f0 = to_screen(vec3(center + vec2(-foot, foot), 0.0));
	vec2 f1 = to_screen(vec3(center + vec2(foot, foot), 0.0));
	vec2 f2 = to_screen(vec3(center + vec2(foot, -foot), 0.0));
	vec2 f3 = to_screen(vec3(center + vec2(-foot, -foot), 0.0));
	vec2 t0 = to_screen(vec3(center + vec2(-top_half, top_half), height));
	vec2 t1 = to_screen(vec3(center + vec2(top_half, top_half), height));
	vec2 t2 = to_screen(vec3(center + vec2(top_half, -top_half), height));
	vec2 t3 = to_screen(vec3(center + vec2(-top_half, -top_half), height));

	float grain = 0.93 + 0.14 * hash(floor(ground * 0.5));
	over(result, INK, 0.85 * fill(quad(p, f0, f1, f2, f3) - 1.6, pixel));
	over(result, STONE * 1.55 * grain, fill(quad(p, f0, f1, t1, t0), pixel));
	over(result, STONE * 1.1 * grain, fill(quad(p, f0, t0, t3, f3), pixel));
	over(result, STONE * 0.8 * grain, fill(quad(p, t1, f1, f2, t2), pixel));
	over(result, STONE * 0.62 * grain, fill(quad(p, t3, t2, f2, f3), pixel));

	// The top: a stone ledge with a bright edge, the black frame and the tile.
	vec2 top = on_plane(p, height) - center;
	float reach = max(abs(top.x), abs(top.y));
	float top_aa = max(fwidth(top.x), fwidth(top.y)) * 0.75;
	vec3 surface = STONE * 1.2 * grain;
	surface = mix(surface, STONE * 2.1, 0.75 * line(reach - top_half + 1.2, 1.2, top_aa));
	surface = mix(surface, INK, fill(box(top, vec2(foot * FRAME), 5.0), top_aa));

	vec2 n = top / (foot * TILE);
	float ray_angle = (fract(atan(n.y, n.x) / TAU * 20.0) - 0.5) * TAU / 20.0;
	float n_reach = max(abs(n.x), abs(n.y));
	float n_aa = top_aa / (foot * TILE);
	float ray_width = 0.045 * clamp((n_reach - 0.7) / 0.25, 0.0, 1.0);
	float ray = step(0.7, n_reach) * (1.0 - smoothstep(ray_width - n_aa, ray_width + n_aa, abs(ray_angle) * length(n)));
	vec3 tile = flat_color.rgb * (1.0 - occupied * 0.62 * exp(-dot(n, n) * 1.8));
	surface = mix(surface, mix(tile, INK, ray), fill(reach - foot * TILE, top_aa));
	surface = mix(surface, GLOW, lit * line(reach - top_half + 1.5, 2.6, top_aa));
	over(result, surface, fill(quad(p, t0, t1, t2, t3), pixel));

	COLOR = result * modulate_color;
}
