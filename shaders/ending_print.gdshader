shader_type canvas_item;

#include "table_view.gdshaderinc"

// The picture card of an ending, like a black tarot card: a thin pale frame around a large flat print, with a strip for
// the name below it. A sun or a covered moon stands over the hills, behind the character. The quad is enlarged to make
// room for the shadow.
uniform bool won = false;
uniform float foot = 72.0;

const float MARGIN = 24.0;
const float EDGE = 26.0;
const vec3 PAPER = vec3(0.965, 0.945, 0.87);

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

// The skyline of a row of steep hills with a fringe of trees.
float ridge(float x, float pitch, float seed) {
	float cell = floor(x / pitch);
	float peak = 0.0;
	for (float i = -1.0; i <= 1.0; i += 1.0) {
		float middle = (cell + i + 0.3 + 0.4 * hash(vec2(cell + i + 40.0, seed))) * pitch;
		float tall = pitch * (0.55 + 0.75 * hash(vec2(cell + i + 90.0, seed + 3.0)));
		peak = max(peak, tall - abs(x - middle) * 1.5);
	}
	float tree = abs(fract(x / 13.0) - 0.5) * 2.0;
	return peak + 9.0 * tree * (0.5 + hash(vec2(floor(x / 13.0) + 200.0, seed)));
}

vec3 picture(vec2 p, vec2 extent, float aa) {
	vec3 sky = won ? vec3(0.886, 0.76, 0.11) : vec3(0.165, 0.30, 0.47);
	vec3 pale = won ? vec3(0.965, 0.90, 0.52) : vec3(0.27, 0.45, 0.60);
	vec3 far = won ? vec3(0.80, 0.50, 0.13) : vec3(0.115, 0.205, 0.36);
	vec3 near = won ? vec3(0.50, 0.24, 0.12) : vec3(0.075, 0.135, 0.255);
	vec3 ground = won ? vec3(0.20, 0.10, 0.09) : vec3(0.035, 0.07, 0.135);
	vec3 disc = won ? PAPER : vec3(0.035, 0.07, 0.135);

	vec2 q = p - vec2(extent.x * 0.5, extent.y * 0.36);
	float r = length(q);
	float turn = atan(q.y, q.x) / TAU + 0.5;
	float orb = extent.x * 0.27;

	float ray = abs(fract(turn * 18.0) - 0.5) * 2.0;
	float ray_aa = aa * 6.0 / max(r, 1.0) + 0.001;
	vec3 tone = mix(sky, pale, smoothstep(0.5 - ray_aa, 0.5 + ray_aa, ray) * (won ? 1.0 : 0.28));
	// Rings with stations, as on the cards.
	float outer = orb * 1.55;
	vec2 first = vec2(0.78, -0.62) * outer;
	vec2 second = vec2(-0.93, -0.37) * outer;
	float station = min(length(q - first), length(q - second));
	float rings = max(line(r - outer, 1.6, aa), line(r - outer * 1.36, 0.9, aa)) * smoothstep(9.0 - aa, 9.0 + aa, station);
	tone = mix(tone, won ? vec3(0.66, 0.42, 0.10) : pale, max(rings, line(station - 9.0, 1.6, aa)));

	// Short strokes around the orb, long and short in turn.
	float stroke = abs(fract(turn * 72.0) - 0.5) * r * TAU / 72.0;
	float reach = orb + mix(16.0, 30.0, step(0.5, fract(turn * 36.0)));
	tone = mix(tone, PAPER, fill(stroke - 1.3, aa) * step(orb + 7.0, r) * fill(r - reach, aa));
	tone = mix(tone, disc, fill(r - orb, aa));
	tone = mix(tone, PAPER, line(r - orb, 2.6, aa));
	// The rest of the moon, or the ring in the sun.
	if (won) {
		tone = mix(tone, vec3(0.93, 0.80, 0.36), line(r - orb * 0.86, 1.4, aa));
	} else {
		tone = mix(tone, PAPER, fill(r - orb, aa) * (1.0 - fill(length(q - vec2(-orb * 0.16, orb * 0.07)) - orb, aa)));
	}

	float from_base = extent.y - p.y;
	float far_edge = from_base - extent.y * 0.27 - ridge(p.x, 150.0, 5.0);
	tone = mix(tone, far, fill(far_edge, aa));
	tone = mix(tone, mix(far, pale, 0.35), line(far_edge + 9.0, 0.8, aa));
	float near_edge = from_base - extent.y * 0.19 - ridge(p.x + 60.0, 105.0, 11.0) * 0.8;
	tone = mix(tone, near, fill(near_edge, aa));
	float hatch = line(abs(fract((p.x + from_base * 0.35) / 12.0) - 0.5) * 12.0, 0.7, aa);
	tone = mix(tone, far, 0.5 * hatch * fill(near_edge + 14.0, aa));
	// The ground is an arc, like the edge of a globe.
	float globe = extent.x * 1.5;
	float land = length(p - vec2(extent.x * 0.5, extent.y * 0.85 + globe)) - globe;
	tone = mix(tone, ground, fill(land, aa));
	tone = mix(tone, far, line(land + 7.0, 1.1, aa));
	return tone;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float card = box(at - size * 0.5, size * 0.5, 7.0);

	vec4 result = vec4(0.0);
	// It lies flat, so its shadow is narrow and has an edge.
	over(result, STONE * 0.16, 0.62 * fill(box(at - size * 0.5 - vec2(9.0, 11.0), size * 0.5, 7.0), 2.0));
	over(result, INK, fill(card, aa));
	vec2 extent = size - vec2(2.0 * EDGE, 2.0 * EDGE + foot);
	vec2 p = at - EDGE;
	vec2 whole = size * 0.5 - EDGE;
	float frame = box(at - size * 0.5, whole, 6.0);
	over(result, picture(p, extent, aa), fill(max(frame, p.y - extent.y), aa));
	float lines = max(line(frame, 1.5, aa), line(p.y - extent.y, 1.3, aa) * fill(frame, aa));
	over(result, PAPER, lines);
	COLOR = result * modulate_color;
}
