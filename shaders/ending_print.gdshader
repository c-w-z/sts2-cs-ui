shader_type canvas_item;

#include "table_view.gdshaderinc"

// The picture card of an ending, like a black tarot card: a broad black border, then a thin pale frame around a picture that
// was painted by hand, with a strip for the name below it. A sun or a covered moon stands over the hills, behind the
// character. The quad is enlarged to make
// room for the shadow.
uniform bool won = false;
uniform float foot = 72.0;

const float MARGIN = 24.0;
const float EDGE = 44.0;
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
	float tree = abs(fract(x / 9.0) - 0.5) * 2.0;
	return peak + 16.0 * (soft_noise(vec2(x * 0.05 + 200.0, seed)) - 0.5) + 6.0 * tree * soft_noise(vec2(x * 0.09 + 90.0, seed));
}

vec3 picture(vec2 spot, vec2 extent, float aa) {
	// Lines that were drawn by hand are never quite straight.
	vec2 p = spot + 3.2 * vec2(soft_noise(spot * 0.035) - 0.5, soft_noise(spot * 0.035 + 40.0) - 0.5);
	float wash = dabbed(spot * 0.011 + 8.0);
	float brush = brushed(spot * 0.8);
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
	float shade = 0.7 + 0.42 * wash + 0.2 * brush;
	// Yellow gets warmer in the shade, not greener.
	tone *= won ? pow(vec3(shade), vec3(0.25, 0.8, 1.3)) : vec3(shade);
	tone = mix(tone, disc * (won ? 0.92 + 0.1 * brush : 1.0), fill(r - orb, aa));
	tone = mix(tone, PAPER, line(r - orb, 2.6, aa));
	// The rest of the moon, or the ring in the sun.
	if (won) {
		tone = mix(tone, vec3(0.93, 0.80, 0.36), line(r - orb * 0.86, 1.4, aa));
	} else {
		tone = mix(tone, PAPER, fill(r - orb, aa) * (1.0 - fill(length(q - vec2(-orb * 0.16, orb * 0.07)) - orb, aa)));
	}

	float from_base = extent.y - p.y;
	float far_edge = from_base - extent.y * 0.27 - ridge(p.x, 150.0, 5.0);
	// Hills are lighter along the ridge, with an ink outline of uneven width.
	float slope = 0.86 + 0.95 * exp(far_edge * 0.022) * (0.55 + 0.6 * brush);
	tone = mix(tone, far * slope, fill(far_edge, aa));
	tone = mix(tone, INK, 0.85 * line(far_edge, 0.6 + 2.6 * soft_noise(spot * 0.03), aa));
	tone = mix(tone, mix(far, pale, 0.35), line(far_edge + 9.0, 0.8, aa));
	float near_edge = from_base - extent.y * 0.19 - ridge(p.x + 60.0, 105.0, 11.0) * 0.8;
	slope = 0.86 + 1.1 * exp(near_edge * 0.026) * (0.5 + 0.7 * brush);
	tone = mix(tone, near * slope, fill(near_edge, aa));
	tone = mix(tone, INK, 0.9 * line(near_edge, 0.8 + 3.0 * soft_noise(spot * 0.03 + 9.0), aa));
	float hatch = line(abs(fract((p.x + from_base * 0.35) / 12.0) - 0.5) * 12.0, 0.7, aa);
	tone = mix(tone, far, 0.5 * hatch * fill(near_edge + 14.0, aa));
	// The ground is an arc, like the edge of a globe.
	float globe = extent.x * 1.5;
	float land = length(p - vec2(extent.x * 0.5, extent.y * 0.85 + globe)) - globe;
	tone = mix(tone, ground * (0.7 + 1.1 * wash * brush + 0.25 * brush), fill(land, aa));
	// Grass, in tufts.
	for (float row = 0.0; row < 3.0; row += 1.0) {
		float cell = floor(p.x / 7.0);
		float dice = hash(vec2(cell + 60.0, row + 21.0));
		float tuft = smoothstep(0.5, 0.72, soft_noise(vec2(cell * 0.17, row * 5.0 + 3.0)));
		float tall = (9.0 + 22.0 * dice) * tuft;
		float up = land + 10.0 + row * 34.0 + 10.0 * dice;
		float lean = (dice - 0.5) * 9.0 * up / max(tall, 1.0);
		float blade = abs((fract(p.x / 7.0) - 0.5) * 7.0 - lean * 0.4) - 1.3 * (1.0 - up / max(tall, 1.0));
		tone = mix(tone, mix(far, pale, 0.3), 0.75 * fill(blade, aa) * step(0.0, up) * step(up, tall));
	}
	// The dark closes in from the frame, with ragged borders.
	vec2 rim = min(spot, extent - spot);
	float closing = min(rim.x, rim.y * 0.8) - 78.0 * dabbed(spot * 0.017 + 25.0) + 14.0;
	tone = mix(tone, INK, 0.72 * (1.0 - smoothstep(-16.0, 10.0, closing)) + 0.2 * (1.0 - smoothstep(0.0, 90.0, closing)));
	return tone;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float card = box(at - size * 0.5, size * 0.5, 1.5);

	vec4 result = vec4(0.0);
	// It lies flat, so its shadow is narrow and has an edge.
	over(result, STONE * 0.3, 0.6 * fill(box(at - size * 0.5 - vec2(13.0, 13.0), size * 0.5, 1.5), 0.8));
	over(result, INK * 0.4, fill(card, aa));
	vec2 extent = size - vec2(2.0 * EDGE, 2.0 * EDGE + foot);
	vec2 p = at - EDGE;
	vec2 whole = size * 0.5 - EDGE;
	float frame = box(at - size * 0.5, whole, 6.0);
	over(result, picture(p, extent, aa), fill(max(frame, p.y - extent.y), aa));
	float lines = max(line(frame, 1.5, aa), line(p.y - extent.y, 1.3, aa) * fill(frame, aa));
	over(result, PAPER, lines);
	COLOR = result * modulate_color;
}
