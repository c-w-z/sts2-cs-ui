shader_type canvas_item;

#include "table_view.gdshaderinc"

// The reliquary stands on the table. Matches TreasureChest.
uniform vec2 origin;
uniform vec2 size;
// Middle (x, depth) and half extent on the table, then heights of body and lid.
uniform vec4 footprint;
uniform vec2 heights;
uniform float open = 0.0;
uniform float lit = 0.0;
uniform sampler2D glyph : hint_default_black, filter_linear;

const vec3 LOCK = vec3(0.71, 0.306, 0.988);
const float FULLY_OPEN = 1.88;
const float WALL = 12.0;
const float LIP = 6.0;
const float CUT = 34.0;
const float LOCK_HALF = 31.0;
const float NOTHING = 1e6;

// Clip against the square sides and the two pairs of planes across the corners.
vec2 hit(vec3 eye, vec3 ray, vec3 extent, out bool face) {
	vec3 a = (-extent - eye) / ray;
	vec3 b = (extent - eye) / ray;
	vec3 enter = min(a, b);
	vec3 leave = max(a, b);
	vec2 diagonal = eye.xx + vec2(eye.y, -eye.y);
	vec2 way = ray.xx + vec2(ray.y, -ray.y);
	float span = extent.x + extent.y - CUT;
	vec2 c = (-span - diagonal) / way;
	vec2 d = (span - diagonal) / way;
	vec2 start = max(enter.xy, min(c, d));
	vec2 end = min(leave.xy, max(c, d));
	float first = max(max(start.x, start.y), enter.z);
	float last = min(min(end.x, end.y), leave.z);
	face = first == enter.z;
	return first < last ? vec2(first, last) : vec2(NOTHING, -NOTHING);
}

float edge(vec2 p, vec2 reach) {
	vec2 q = abs(p) - reach;
	return max(max(q.x, q.y), (q.x + q.y + CUT) * 0.7071);
}

vec3 with_lock(vec3 paint, vec2 at, float px) {
	vec2 n = at / LOCK_HALF;
	float frame = box(at, vec2(LOCK_HALF + 7.0), 5.0);
	paint = mix(paint, GLOW, lit * fill(frame - 4.0, px));
	paint = mix(paint, INK, fill(frame, px));
	vec3 tile = mix(LOCK, INK, line(length(n) - 0.93, 0.045, px / LOCK_HALF));
	// The mip levels of the glyph cannot be chosen by the ray that found it.
	float d = textureLod(glyph, n * 0.5 + 0.5, 0.0).r - 0.5;
	tile = mix(tile, INK, smoothstep(-0.05, 0.05, d));
	return mix(paint, tile, fill(max(abs(at.x), abs(at.y)) - LOCK_HALF, px));
}

// A few places where the stone is chipped, from an edge inwards.
float chips(vec2 q, float inward, float px) {
	float chip = min(abs(q.x + 0.32 * q.y + 61.0), abs(q.x - 0.42 * q.y - 88.0));
	return fill(chip + 0.12 * inward - 1.7, px) * fill(inward - 13.0, px);
}

vec3 sides(vec3 p, vec3 extent, bool lid, float px) {
	vec2 corner = extent.xy - abs(p.xy);
	float seam = min(corner.x, corner.y);
	bool straight = seam < 0.01;
	float light = straight ? 0.22 : (p.x < 0.0 ? 0.8 : 0.05);
	float band = extent.z - abs(p.z);
	vec2 q = vec2(straight ? p.x : p.x * 2.3 + 500.0, -p.z);
	vec3 paint = rock(light + (lid ? 0.12 : 0.0), q);
	// Lamplight on the upper edge, and the corners between the sides.
	paint = mix(paint, rock(1.0, q) * 1.2, 0.5 * fill(extent.z - p.z - 3.2, px));
	paint *= 1.0 - 0.4 * smoothstep(0.35, 1.0, -p.z / extent.z);
	float crease = straight ? abs(max(corner.x, corner.y) - CUT) : seam;
	paint = mix(paint, rock(1.0, q), 0.35 * line(crease - 2.4, 1.0, px));
	paint = mix(paint, INK, 0.6 * fill(min(band, crease) - 1.2, px));
	paint = mix(paint, INK, 0.5 * chips(q, band, px));
	if (lid) {
		return paint;
	}
	paint = carved(paint, abs(q.y) - extent.z + 13.0, 1.1, px);
	if (corner.y < 0.01) {
		// The lock is a verb block that is let into the front.
		float socket = box(q, vec2(50.0), 5.0);
		bool sideways = abs(q.x) > abs(q.y);
		float slope = sideways ? (q.x < 0.0 ? 0.8 : 0.28) : (q.y < 0.0 ? 1.0 : 0.1);
		paint *= 1.0 - 0.5 * (1.0 - smoothstep(0.0, 12.0, socket));
		paint = mix(paint, rock(slope, q + 200.0), fill(socket, px));
		paint = mix(paint, rock(1.0, q) * 1.3, 0.5 * line(socket + 1.8, 1.0, px));
		paint = mix(paint, INK, 0.7 * line(socket, 1.2, px));
		paint = with_lock(paint, q, px);
	}
	return paint;
}

// The lid from above or below: a sunken panel with an eclipse that is carved into it.
vec3 seal(vec2 q, vec2 reach, bool inside, float px) {
	float rim = -edge(q, reach);
	vec2 bevel = reach - abs(q);
	float top = inside ? q.y : -q.y;
	float slope = bevel.x < bevel.y ? (q.x < 0.0 ? 0.85 : 0.3) : (top > 0.0 ? 1.0 : 0.12);
	vec2 at = vec2(q.x, -top);
	vec3 paint = rock(slope, at);
	paint = mix(paint, rock(1.0, at) * 1.3, 0.5 * line(rim - 3.0, 1.2, px));
	paint = mix(paint, INK, 0.5 * chips(at, rim, px));
	// The panel lies deeper, so the near edges of the border throw a shadow on it.
	vec3 panel = inside ? mix(NIGHT * 0.8, rock(0.3, at), 0.3) : rock(0.52, at + 90.0) * 0.86;
	panel *= 1.0 - 0.45 * (1.0 - smoothstep(16.0, 34.0, rim + 5.0 * dabbed(at * 0.05)));
	paint = mix(panel, paint, fill(rim - 16.0, px));
	paint = mix(paint, INK, max(0.6 * fill(rim - 1.4, px), 0.8 * line(rim - 16.0, 1.4, px)));
	paint = mix(paint, rock(1.0, at) * 1.2, 0.4 * line(rim - 13.4, 1.0, px));

	float r = length(q);
	paint = carved(paint, r - 52.0, 1.5, px);
	float rays = min(abs(q.x), abs(q.y)) + r * 0.17 - 8.4;
	paint = mix(paint, INK, 0.85 * fill(r - 41.0, px));
	paint = mix(paint, mix(rock(0.9, at) * 1.25, GLOW, inside ? 1.0 : lit), fill(rays, px) * fill(r - 41.0, px));
	paint = mix(paint, INK, fill(r - 5.0, px));
	float spoke = max(abs(q.y), max(62.0 - abs(q.x), abs(q.x) - 112.0));
	paint = mix(paint, INK, 0.55 * fill(spoke - 1.4, px));
	return paint;
}

vec4 look(vec2 p) {
	vec3 from = vec3(-footprint.xy, CAMERA);
	vec3 way = vec3(p.x, FOCAL, HORIZON - p.y);
	way.x = abs(way.x) < 0.01 ? 0.01 : way.x;
	vec2 reach = footprint.zw;
	float px = footprint.y / FOCAL * 0.7;
	vec4 result = vec4(0.0);
	bool face;
	vec3 extent = vec3(reach, heights.x * 0.5);
	vec3 eye = from - vec3(0.0, 0.0, extent.z);
	vec2 body = hit(eye, way, extent, face);
	if (body.x < NOTHING) {
		vec3 at = eye + way * body.x;
		vec3 paint;
		if (face) {
			vec2 inner = reach - WALL;
			float rim = edge(at.xy, inner);
			vec2 room = hit(eye, way, vec3(inner, extent.z), face);
			vec3 back = eye + way * room.y;
			float up = clamp(0.5 + back.z / heights.x, 0.0, 1.0);
			vec3 lining = NIGHT * 0.4 + STONE * (0.53 - up * 0.48);
			float joint = inner.x - abs(back.x) - CUT;
			lining *= mix(0.55, 1.0, smoothstep(-px, px, joint));
			lining = mix(lining, INK, 0.8 * line(joint, 1.25, px));
			lining = mix(lining, STONE, 0.7 * line(back.z - 38.0, 1.2, px));
			paint = mix(lining, rock(at.y > 0.0 ? 0.95 : 0.7, at.xy), fill(-rim, px));
			paint = mix(paint, rock(1.0, at.xy) * 1.3, 0.5 * line(rim - 2.6, 1.1, px));
			paint = mix(paint, INK, max(line(rim, 1.6, px), fill(-edge(at.xy, reach) - 2.0, px)));
		} else {
			paint = sides(at, extent, false, px);
		}
		result = vec4(paint, 1.0);
	}

	// Turn the ray into the frame of the lid about the far edge of the body.
	float turn = open * FULLY_OPEN;
	vec3 along = vec3(0.0, -cos(turn), sin(turn));
	vec3 thick = vec3(0.0, sin(turn), cos(turn));
	vec3 hinge = vec3(0.0, reach.y, heights.x);
	vec3 half_lid = vec3(reach + vec2(LIP, LIP * 0.5), heights.y * 0.5);
	vec3 lid_from = vec3(from.x, dot(from - hinge, along), dot(from - hinge, thick));
	lid_from.yz -= half_lid.yz;
	vec3 lid_way = vec3(way.x, dot(way, along), dot(way, thick));
	vec2 lid = hit(lid_from, lid_way, half_lid, face);
	if (lid.x < body.x) {
		vec3 at = lid_from + lid_way * lid.x;
		vec3 paint;
		if (face) {
			paint = seal(at.xy, half_lid.xy, at.z < 0.0, px);
		} else {
			paint = sides(at, half_lid, true, px);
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
	over(result, vec3(0.0), 0.68 * (1.0 - smoothstep(-14.0, 34.0, edge(ground - vec2(12.0, -14.0), footprint.zw))));
	over(result, GLOW, lit * 0.6 * exp(-max(edge(ground, footprint.zw + LIP), 0.0) * 0.075));

	// Nine rays smooth the silhouette where the faces hide each other.
	vec4 chest = vec4(0.0);
	for (int i = 0; i < 9; i++) {
		vec4 ray = look(p + pixel * vec2(float(i % 3) - 1.0, float(i / 3) - 1.0));
		chest += vec4(ray.rgb * ray.a, ray.a);
	}
	over(result, chest.rgb / max(chest.a, 0.001), chest.a / 9.0);
	COLOR = result * modulate_color;
}
