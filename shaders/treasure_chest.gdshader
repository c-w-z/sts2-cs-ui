shader_type canvas_item;

#include "table_view.gdshaderinc"

// A wooden chest with bronze straps that stands on the table. Its lock is the tile of an aspect. Matches TreasureChest.
// The area of the node in stage pixels.
uniform vec2 origin;
uniform vec2 size;
// The middle (x, depth) and half of the extent on the table.
uniform vec4 footprint;
// Of the body and of the lid.
uniform vec2 heights = vec2(100.0, 40.0);
// 0.0 is closed, and 1.0 is as far as the lid goes.
uniform float open = 0.0;
// 1.0 while the chest is hovered.
uniform float lit = 0.0;
uniform sampler2D glyph : hint_default_black, filter_linear;

const vec3 WOOD = vec3(0.27, 0.155, 0.125);
const vec3 LINING = vec3(0.2, 0.09, 0.3);
const vec3 LOCK = vec3(0.71, 0.306, 0.988);
const vec3 STRAP = vec3(0.6, 0.49, 0.3);

const float FULLY_OPEN = 1.88;
const float WALL = 11.0;
const float LID_EDGE = 5.0;
const float STRAP_AT = 0.64;
const float STRAP_HALF = 12.0;
const float LOCK_HALF = 31.0;
const float NOTHING = 1e6;

// Where a ray enters and leaves a box, and through which side.
vec2 hit(vec3 from, vec3 way, vec3 low, vec3 high, out vec3 side) {
	vec3 a = (low - from) / way;
	vec3 b = (high - from) / way;
	vec3 enters = min(a, b);
	vec3 leaves = max(a, b);
	float first = max(max(enters.x, enters.y), enters.z);
	float last = min(min(leaves.x, leaves.y), leaves.z);
	side = step(vec3(first), enters);
	return first < last ? vec2(first, last) : vec2(NOTHING, -NOTHING);
}

// One side of a box: planks, bronze along the edges, and two straps. All lengths are in units of the table.
vec3 boards(vec2 at, vec2 reach, float straps, float px) {
	float grain = hash(floor(vec2(at.x * 0.05, at.y * 0.45) + 60.0));
	vec3 paint = WOOD * (0.9 + 0.2 * grain);
	float planks = max(floor(reach.y / 17.0), 1.0);
	float seam = abs(fract((at.y / reach.y * 0.5 + 0.5) * planks + 0.5) - 0.5) * 2.0 * reach.y / planks;
	paint = mix(paint, INK, 0.75 * fill(seam - 1.0, px));

	float across = abs(abs(at.x) - reach.x * STRAP_AT) - STRAP_HALF;
	float inside = max(abs(at.x) - reach.x, abs(at.y) - reach.y);
	float metal = max(straps * fill(across, px), fill(-7.0 - inside, px));
	float ink = max(straps * line(across, 1.3, px), line(inside + 7.0, 1.0, px) * (1.0 - straps * fill(across, px)));
	paint = mix(paint, STRAP * (0.93 + 0.12 * grain), metal);
	vec2 nail = vec2(abs(abs(at.x) - reach.x * STRAP_AT), abs(abs(at.y) - reach.y + 13.0));
	ink = max(ink, straps * fill(length(nail) - 3.0, px));
	ink = max(ink, fill(-1.8 - inside, px));
	return mix(paint, INK, ink);
}

vec3 with_lock(vec3 paint, vec2 at, float px) {
	vec2 n = at / LOCK_HALF;
	float frame = box(at, vec2(LOCK_HALF + 7.0), 5.0);
	paint = mix(paint, GLOW, lit * fill(frame - 4.0, px));
	paint = mix(paint, INK, fill(frame, px));
	vec3 tile = mix(LOCK, INK, line(length(n) - 0.93, 0.045, px / LOCK_HALF));
	// The mip levels of the glyph can not be chosen by the ray that found it.
	float d = textureLod(glyph, n * 0.5 + 0.5, 0.0).r - 0.5;
	tile = mix(tile, INK, smoothstep(-0.05, 0.05, d));
	return mix(paint, tile, fill(max(abs(at.x), abs(at.y)) - LOCK_HALF, px));
}

vec4 look(vec2 p) {
	vec3 from = vec3(-footprint.xy, CAMERA);
	vec3 way = vec3(p.x, FOCAL, HORIZON - p.y);
	way.x = abs(way.x) < 0.01 ? 0.01 : way.x;
	vec2 reach = footprint.zw;
	float px = footprint.y / FOCAL * 0.6;
	vec4 result = vec4(0.0);

	vec3 side;
	vec2 body = hit(from, way, vec3(-reach, 0.0), vec3(reach, heights.x), side);
	if (body.x < NOTHING) {
		vec3 at = from + way * body.x;
		vec3 paint;
		if (side.z > 0.5) {
			// The rim, and the lining behind it.
			vec2 inner = reach - WALL;
			float rim = max(abs(at.x) - inner.x, abs(at.y) - inner.y);
			vec3 unused;
			vec2 room = hit(from, way, vec3(-inner, WALL), vec3(inner, heights.x + 1.0), unused);
			vec3 end = from + way * room.y;
			float up = clamp(end.z / heights.x, 0.0, 1.0);
			float corner = min(inner.x - abs(end.x), inner.y - abs(end.y));
			vec3 inside = LINING * (0.25 + 0.85 * up * up);
			inside = mix(inside, INK, 0.6 * line(end.z - WALL, 1.5, px) + 0.35 * fill(max(corner, 0.0) - 1.5, px) * step(up, 0.98));
			paint = mix(inside, STRAP * 1.15, fill(-rim, px));
			paint = mix(paint, INK, max(line(rim, 1.6, px), line(rim - WALL, 1.8, px)));
		} else if (side.y > 0.5) {
			paint = boards(vec2(at.x, heights.x * 0.5 - at.z), vec2(reach.x, heights.x * 0.5), 1.0, px) * 0.95;
			paint = with_lock(paint, vec2(at.x, heights.x * 0.5 - at.z), px);
		} else {
			paint = boards(vec2(at.y, heights.x * 0.5 - at.z), vec2(reach.y, heights.x * 0.5), 0.0, px) * 0.62;
		}
		result = vec4(paint, 1.0);
	}

	// The lid turns around the far edge of the body: y runs from there towards the player, and z is its thickness.
	float turn = open * FULLY_OPEN;
	vec3 along = vec3(0.0, -cos(turn), sin(turn));
	vec3 thick = vec3(0.0, sin(turn), cos(turn));
	vec3 hinge = vec3(0.0, reach.y, heights.x);
	vec3 lid_from = vec3(from.x, dot(from - hinge, along), dot(from - hinge, thick));
	vec3 lid_way = vec3(way.x, dot(way, along), dot(way, thick));
	vec3 low = vec3(-reach.x - LID_EDGE, 0.0, 0.0);
	vec3 high = vec3(reach.x + LID_EDGE, reach.y * 2.0 + LID_EDGE, heights.y);
	vec2 lid = hit(lid_from, lid_way, low, high, side);
	if (lid.x < body.x) {
		vec3 at = lid_from + lid_way * lid.x;
		vec2 middle = (high.yz + low.yz) * 0.5;
		vec2 half_lid = (high.yz - low.yz) * 0.5;
		vec3 paint;
		if (side.z > 0.5) {
			vec2 q = vec2(at.x, at.y - middle.x);
			if (at.z > middle.y) {
				paint = boards(q, vec2(high.x, half_lid.x), 1.0, px) * 1.32;
			} else {
				// Below the lid is the same lining, in a frame of wood.
				float frame = box(q, vec2(high.x, half_lid.x) - WALL - LID_EDGE, 2.0);
				paint = mix(STRAP * 0.8, LINING * 1.15, fill(frame, px));
				paint = mix(paint, INK, max(line(frame, 1.8, px), fill(-1.8 + WALL + LID_EDGE - frame, px)));
				float r = length(q);
				float star = max(line(r - 44.0, 1.2, px), line(r - 38.0, 0.7, px));
				star = max(star, fill(min(abs(q.x), abs(q.y)) * 3.2 + r * 0.55 - 14.0, px));
				paint = mix(paint, STRAP, 0.8 * star);
			}
		} else if (side.y > 0.5) {
			paint = boards(vec2(at.x, middle.y - at.z), vec2(high.x, half_lid.y), 1.0, px) * 1.02;
			// The hasp that the lock holds.
			float hasp = box(vec2(at.x, middle.y - at.z), vec2(17.0, half_lid.y + 4.0), 3.0);
			paint = mix(paint, STRAP * 1.15, fill(hasp, px));
			paint = mix(paint, INK, line(hasp, 1.5, px));
		} else {
			paint = boards(vec2(at.y - middle.x, middle.y - at.z), vec2(half_lid.x, half_lid.y), 0.0, px) * 0.7;
		}
		result = vec4(paint, 1.0);
	}
	return result;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = origin + UV * size;
	vec2 pixel = vec2(dFdx(p.x), dFdy(p.y)) / 3.0;
	vec4 result = vec4(0.0);

	vec2 ground = on_plane(p, 0.0) - footprint.xy;
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-14.0, 34.0, box(ground - vec2(12.0, -14.0), footprint.zw, 10.0))));
	over(result, GLOW, lit * 0.6 * exp(-max(box(ground, footprint.zw + LID_EDGE, 6.0), 0.0) * 0.075));

	// The sides hide each other, so there is no distance to smooth the outline with. Nine rays do it.
	vec4 chest = vec4(0.0);
	for (int i = 0; i < 9; i++) {
		vec4 ray = look(p + pixel * vec2(float(i % 3) - 1.0, float(i / 3) - 1.0));
		chest += vec4(ray.rgb * ray.a, ray.a);
	}
	over(result, chest.rgb / max(chest.a, 0.001), chest.a / 9.0);
	COLOR = result * modulate_color;
}
