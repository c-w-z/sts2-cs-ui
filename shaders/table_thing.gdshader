shader_type canvas_item;

#include "table_view.gdshaderinc"

// Things that belong to the player and stay on the table: the stack of the deck and the rolled map. Matches TableThing.
uniform int kind = 0;
// The area of the node in stage pixels.
uniform vec2 origin;
uniform vec2 size;
// The middle (x, depth) and half of the extent on the table.
uniform vec4 footprint;
uniform float height = 24.0;
// How much deeper the right end of the roll lies than the left one, as a part of its length.
uniform float skew = 0.0;
uniform float lit = 0.0;

const vec3 IVORY = vec3(0.955, 0.93, 0.85);
const vec3 BACK = vec3(0.09, 0.3, 0.36);
const vec3 RIBBON = vec3(0.63, 0.22, 0.23);

float height_at(vec2 p, float depth) {
	return CAMERA - (p.y - HORIZON) * depth / FOCAL;
}

void stack(inout vec4 result, vec2 p) {
	vec2 at = on_plane(p, height) - footprint.xy;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float top = box(at, footprint.zw, 5.0);

	// The edges of the cards, in front and on the side that faces the middle of the screen.
	float near = footprint.y - footprint.w;
	float x = p.x * near / FOCAL - footprint.x;
	float up = height_at(p, near);
	float front = max(abs(x) - footprint.z, abs(up - height * 0.5) - height * 0.5);
	float edge = footprint.x - sign(footprint.x) * footprint.z;
	float depth = FOCAL * edge / (abs(p.x) < 1.0 ? 1.0 : p.x);
	float side_up = height_at(p, depth);
	float side = max(abs(depth - footprint.y) - footprint.w, abs(side_up - height * 0.5) - height * 0.5);
	float layers = 0.72 + 0.28 * smoothstep(0.25, 0.5, abs(fract(up / 3.4) - 0.5) * 2.0);
	float side_layers = 0.72 + 0.28 * smoothstep(0.25, 0.5, abs(fract(side_up / 3.4) - 0.5) * 2.0);
	over(result, GLOW, lit * fill(min(front, min(side, top)) - 5.0, aa));
	over(result, INK, fill(min(front, min(side, top)) - 2.0, aa));
	over(result, IVORY * 0.5 * side_layers, fill(side, aa));
	over(result, IVORY * 0.78 * layers, fill(front, aa));

	// The back of the top card.
	vec2 half_print = footprint.zw - 6.0;
	over(result, IVORY, fill(top, aa));
	float print = box(at, half_print, 2.0);
	vec3 paint = mix(BACK, INK, strokes(at / half_print, true, aa / half_print.x));
	float r = length(at);
	paint = mix(paint, IVORY, max(line(r - 27.0, 1.3, aa), line(r - 22.0, 0.7, aa)));
	float lid = abs(length(vec2(at.x, abs(at.y) + 8.0)) - 17.0) - 1.1;
	paint = mix(paint, IVORY, fill(lid, aa) * step(r, 16.5));
	paint = mix(paint, IVORY, fill(r - 4.2, aa));
	over(result, paint, fill(print, aa));
}

vec3 chart(vec2 q, float aa) {
	float shore = q.y - 11.0 + 2.4 * sin(0.14 * q.x) + 1.2 * sin(q.x * 0.4);
	vec3 paper = mix(IVORY, vec3(0.55, 0.75, 0.77), fill(shore, aa));
	vec2 pole = q - vec2(-41.0, 1.0);
	float mark = max(line(shore, 0.82, aa), line(length(pole) - 8.0, 0.8, aa));
	mark = max(mark, line(pole.x - 0.25 * pole.y, 0.7, aa));
	float peaks = min(abs(q.x - 43.0) * 0.93 - 10.0, abs(q.x - 56.0) - 7.0);
	mark = max(mark, fill(peaks + q.y, aa));
	return mix(paper, vec3(0.1, 0.16, 0.29), 0.73 * mark);
}

// In the paper's frame the axis runs along x. Find the nearest point on the
// sightline to that axis, then walk back to the surface of the cylinder.
vec4 winding(vec3 at, vec3 ray, float aa, float toward) {
	float radius = height * 0.5;
	ray /= length(ray.yz);
	vec3 closest = at - ray * dot(at.yz, ray.yz);
	float across = length(closest.yz);
	float run = sqrt(max(radius * radius - across * across, 0.0));
	vec3 point = closest - ray * run;
	vec2 normal = point.yz / radius;
	float angle = atan(normal.y, -normal.x);
	float trim = abs(point.x) - footprint.z + 0.78 * sin(5.0 * angle);
	float body = max(trim, across - radius);
	vec2 cap = vec2(0.0);
	float edge_dist = 1e6;
	if (toward * ray.x < -0.0001) {
		float end = (toward * footprint.z - at.x) / ray.x;
		cap = at.yz + ray.yz * end;
		float r = length(cap);
		// The same length on the cut end subtends fewer pixels across than along the ellipse.
		float slope = dot(cap, ray.yz) / max(r, 0.01);
		// This is too short next to the ends of the ellipse, which do not reach beyond the cylinder.
		edge_dist = max((r - radius) * abs(ray.x) / length(vec2(slope, ray.x)), across - radius);
	}
	float shape = min(body, edge_dist);
	vec4 result = vec4(0.0);
	over(result, GLOW, lit * fill(shape - 5.0, aa));
	over(result, INK, fill(shape - 1.7, aa));
	if (shape > aa) {
		return result;
	}
	float shade = 0.39 + 0.66 * max(0.0, dot(normal, vec2(-0.39, 0.92)));
	float loose = 1.0 - smoothstep(64.0, 93.0, abs(point.x));
	float seam = angle * radius - loose * 3.0 + 1.6 * sin(point.x * 0.07);
	vec3 paper = chart(vec2(point.x, -seam), aa);
	paper = mix(paper, IVORY * 0.75, fill(4.0 - seam, aa));
	paper *= 1.0 - loose * 0.44 * fill(abs(seam + 2.0) - 3.5, 3.0);
	paper = mix(paper, IVORY, fill(abs(seam - 2.6) - 1.8, aa));
	paper = mix(paper, INK, line(seam, 0.99, aa));
	float ribbon = abs(abs(point.x + 0.8 * normal.y) - 95.0) - 3.8;
	paper = mix(paper, RIBBON, fill(ribbon, aa));
	paper = mix(paper, INK, line(ribbon, 0.8, aa));
	over(result, paper * shade, fill(body, aa));
	if (edge_dist < aa) {
		float r = length(cap);
		float turn = r / 8.6 - atan(cap.y, cap.x) / TAU;
		float gap = abs(fract(turn) - 0.5) * 8.6;
		float wound = max(fill(gap - 1.48, 1.4), fill(r - 8.0, 1.9));
		vec3 edge = mix(IVORY * 0.85, INK, wound);
		edge = mix(edge, INK, fill(radius - r - 1.9, 1.5));
		edge = mix(INK, edge, smoothstep(0.02, 0.17, abs(ray.x)));
		over(result, edge, fill(edge_dist, aa));
	}
	return result;
}

void roll(inout vec4 result, vec2 p, vec2 ground) {
	vec2 axis = normalize(vec2(1.0, skew));
	mat2 local = mat2(vec2(axis.x, -axis.y), axis.yx);
	vec2 foot = local * ground;
	float contact = box(foot - vec2(3.0, -7.0), vec2(footprint.z, 14.0), 9.0);
	over(result, INK, 0.87 * fill(contact - 3.0, 15.0));
	vec2 pixel = vec2(dFdx(p.x), dFdy(p.y)) / 3.0;
	float unit = footprint.y / FOCAL;
	// It is drawn as if it lay in the middle of the screen. From the side, the view would turn the ribbons and the ends
	// upright although the roll is slanted, which looks like a mistake.
	float middle = footprint.x / unit;
	float center = axis.y * footprint.y;
	float toward = abs(center) > footprint.z ? -sign(center) : 0.0;
	vec4 roll_color = vec4(0.0);
	for (int i = 0; i < 9; i++) {
		vec2 sample_at = p + pixel * vec2(float(i % 3) - 1.0, float(i / 3) - 1.0);
		vec3 ray = vec3(local * vec2(sample_at.x - middle, FOCAL), HORIZON - sample_at.y);
		vec3 at = vec3(local * vec2(sample_at.x * unit - footprint.x, 0.0), height_at(sample_at, footprint.y) - height * 0.5);
		vec4 ink = winding(at, ray, unit * 0.58, toward);
		roll_color += vec4(ink.rgb * ink.a, ink.a);
	}
	over(result, roll_color.rgb / max(roll_color.a, 0.001), roll_color.a / 9.0);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = origin + UV * size;
	vec4 result = vec4(0.0);
	vec2 ground = on_plane(p, 0.0) - footprint.xy;
	if (kind == 0) {
		over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(-8.0, 22.0, box(ground - vec2(9.0, -8.0), footprint.zw, 8.0))));
		stack(result, p);
	} else {
		roll(result, p, ground);
	}
	COLOR = result * modulate_color;
}
