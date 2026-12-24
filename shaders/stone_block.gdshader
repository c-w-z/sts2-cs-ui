shader_type canvas_item;

#include "table_view.gdshaderinc"

// A verb: a square stone block on the table with a flat colored tile on top and a ring of light around it.
// Set by StoneBlock.
uniform vec2 origin;
uniform vec2 size;
// Center x, center depth, half width and half depth, in table units.
uniform vec4 footprint;
uniform float height = 34.0;

uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);
// Darkens the middle of the tile, where a creature stands.
uniform float occupied = 0.0;
// 1.0 while the block is targeted.
uniform float lit = 0.0;
// Beads on the ring, of which the first are lit. No beads means no ring until the block is targeted.
uniform int orbs = 0;
uniform int lit_orbs = 0;

const float RING = 1.45;
const float FRAME = 13.0;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = UV * size + origin;
	float pixel = max(fwidth(p.x), 0.001);
	vec2 center = footprint.xy;
	vec2 extent = footprint.zw;
	vec4 result = vec4(0.0);

	// On the cloth: a dark disc, the block's shadow and the ring.
	vec2 ground = on_plane(p, 0.0) - center;
	vec2 polar = ground / extent;
	float r = length(polar);
	float r_aa = max(fwidth(r), 0.0001);
	// Neighbors stand close together, so a disc without a ring would only dirty their tiles.
	over(result, INK, 0.36 * fill(r - RING, r_aa) * (orbs > 0 ? 1.0 : lit * 0.6));
	float shade = box(ground - vec2(8.0, -10.0), extent, 8.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-6.0, 26.0, shade)));

	float count = float(max(orbs, 1));
	float turn = fract(atan(polar.x, polar.y) / TAU + 1.0);
	float arc = orbs > 0 ? step(turn * count, float(lit_orbs)) * step(1.0, float(lit_orbs)) : lit;
	float ring = abs(r - RING) / r_aa;
	over(result, GLOW, arc * 0.3 * exp(-ring * 0.2));
	over(result, GLOW, arc * (1.0 - smoothstep(0.9, 1.9, ring)));

	if (orbs > 0) {
		float index = floor(turn * count);
		float angle = (index + 0.5) / count * TAU;
		vec2 spot = center + RING * extent * vec2(sin(angle), cos(angle));
		float bead = length(p - to_screen(vec3(spot, 5.0)));
		over(result, INK, fill(bead - 10.0, pixel));
		vec3 glass = mix(flat_color.rgb, vec3(1.0), 0.75 * smoothstep(7.0, 0.0, bead));
		over(result, mix(BRONZE * 0.4, glass, step(index + 0.5, float(lit_orbs))), fill(bead - 7.0, pixel));
	}

	vec2 top = on_plane(p, height) - center;
	vec2 inset = extent - abs(top);
	float rim = min(inset.x, inset.y);
	float top_aa = max(fwidth(rim), 0.001);
	over(result, GLOW, lit * 0.7 * exp(-max(-rim, 0.0) * 0.07));

	// The side that faces the middle of the table.
	float wall_x = center.x - sign(center.x) * extent.x;
	if (wall_x * center.x > 0.0 && wall_x * p.x > 0.0) {
		float depth = wall_x * FOCAL / p.x;
		vec2 wall = vec2(depth - center.y, CAMERA - (p.y - HORIZON) * depth / FOCAL - height * 0.5);
		float d = max(abs(wall.x) - extent.y, abs(wall.y) - height * 0.5);
		over(result, STONE * 0.42, fill(d, max(fwidth(d), 0.001)));
	}

	// The front.
	float front_scale = (center.y - extent.y) / FOCAL;
	vec2 front = vec2(p.x * front_scale - center.x, CAMERA - (p.y - HORIZON) * front_scale - height * 0.5);
	float front_aa = pixel * front_scale;
	float front_d = max(abs(front.x) - extent.x, abs(front.y) - height * 0.5);
	vec3 stone = STONE * mix(0.5, 0.78, front.y / height + 0.5) * (0.92 + 0.16 * hash(floor(front * 0.6)));
	stone = mix(stone, STONE * 1.5, 0.7 * line(front.y - height * 0.5 + 1.2, 1.2, front_aa));
	over(result, stone, fill(front_d, front_aa));

	// The top: a beveled stone frame, lit from the far side, around the tile.
	float facing = inset.y < inset.x ? (top.y > 0.0 ? 1.5 : 0.85) : (top.x < 0.0 ? 1.2 : 0.95);
	vec3 surface = STONE * facing * (0.92 + 0.16 * hash(floor(top * 0.6)));
	float tile = FRAME - rim;
	vec2 n = top / (extent - FRAME);
	float reach = max(abs(n.x), abs(n.y));
	float ray_angle = (fract(atan(n.y, n.x) / TAU * 20.0) - 0.5) * TAU / 20.0;
	float ray_width = 0.03 * clamp((reach - 0.72) / 0.2, 0.0, 1.0);
	float ray = step(0.72, reach) * (1.0 - smoothstep(ray_width - r_aa, ray_width + r_aa, abs(ray_angle) * length(n)));
	vec3 icon = flat_color.rgb * (1.0 - occupied * 0.6 * exp(-dot(n, n) * 2.2));
	icon = mix(icon, INK, max(ray, 1.0 - fill(tile + 4.5, top_aa)));
	surface = mix(surface, icon, fill(tile, top_aa));
	surface = mix(surface, GLOW, lit * line(rim - 2.0, 2.0, top_aa));
	over(result, surface, fill(-rim, top_aa));

	COLOR = result * modulate_color;
}
