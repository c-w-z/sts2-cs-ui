shader_type canvas_item;
render_mode skip_vertex_transform;

#include "table_view.gdshaderinc"

// A chart of the way up: woods and water at the bottom, a house of stairs in the middle, and a light at the top.
uniform vec2 size = vec2(1220.0, 3140.0);
// Moves peaks, doors and stars, so that every act has its own chart.
uniform float seed = 0.0;
uniform vec4 tint : source_color = vec4(0.4, 0.6, 0.7, 1.0);

const float BORDER = 17.0;
const float LAMP = 330.0;
const float APEX = 610.0;
const float STEP = 17.0;
const float FLOOR = 204.0;

const vec3 IVORY = vec3(0.965, 0.945, 0.865);
const vec3 LINES = vec3(0.09, 0.27, 0.42);
const vec3 PALE = vec3(0.62, 0.82, 0.86);

uniform vec2 view = vec2(1920.0, 1080.0);

varying vec2 origin;
varying vec2 spot;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

// How far a point is above a row of peaks. Negative is inside.
float peaks(vec2 p, float pitch, float low, float high, float slope, float row) {
	float first = floor(p.x / pitch);
	float top = -1e4;
	for (float i = -2.0; i <= 2.0; i += 1.0) {
		vec2 cell = vec2(first + i + 40.0, row + seed * 7.0);
		float middle = (first + i + 0.2 + 0.6 * hash(cell)) * pitch;
		top = max(top, mix(low, high, hash(cell + 90.0)) - abs(p.x - middle) * slope);
	}
	return -p.y - top;
}

// Small drawings of places nobody visits, as distances to their outlines. The point (0, 0) is the middle of their foot.
float landmark(vec2 p, float kind) {
	if (kind < 1.0) {
		// A boat with one sail.
		float hull = max(length(p - vec2(0.0, -34.0)) - 34.0, -p.y - 13.0);
		float sail = max(max(-p.x + 3.0, p.x * 0.85 - p.y - 62.0 + 2.0 * p.x * 0.4), p.y + 18.0);
		return min(min(hull, sail), box(p - vec2(0.0, -34.0), vec2(1.2, 30.0), 0.0));
	}
	if (kind < 2.0) {
		// Three bare standing stones under a lintel.
		float stones = box(vec2(abs(p.x) - 24.0, p.y + 22.0), vec2(6.0, 22.0), 2.0);
		return min(min(stones, box(p - vec2(0.0, -49.0), vec2(37.0, 5.0), 2.0)), box(p - vec2(0.0, -14.0), vec2(5.0, 14.0), 2.0));
	}
	if (kind < 3.0) {
		// A tent with drooping sides.
		float hang = clamp((p.y + 58.0) / 58.0, 0.0, 1.0);
		float cloth = max((abs(p.x) - 3.0 - 16.0 * hang - 22.0 * hang * hang) * 0.75, max(p.y, -p.y - 58.0));
		float door = max(abs(p.x) - (p.y + 40.0) * 0.28, -p.y - 40.0);
		return min(max(cloth, -door), box(p - vec2(0.0, -62.0), vec2(0.8, 9.0), 0.0));
	}
	if (kind < 4.0) {
		// A round tree.
		float crown = min(length(p - vec2(0.0, -52.0)) - 21.0, min(length(p - vec2(-20.0, -40.0)) - 14.0, length(p - vec2(20.0, -40.0)) - 14.0));
		return min(crown, box(p - vec2(0.0, -12.0), vec2(3.0, 14.0), 0.0));
	}
	// A tower with a pointed roof.
	float tower = box(p - vec2(0.0, -26.0), vec2(12.0, 26.0), 0.0);
	float roof = max(abs(p.x) * 0.92 - (p.y + 88.0) * 0.45, p.y + 52.0);
	float door = min(length(vec2(p.x, max(-p.y - 12.0, 0.0))) - 5.0, 99.0);
	return min(max(tower, -max(door, p.y)), roof);
}

void vertex() {
	origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xy;
	VERTEX = UV * view;
	spot = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	float row = spot.y - view.y * 0.5;
	vec2 at = screen_to_sheet(spot, view) - origin;
	vec2 q = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float middle = at.x - size.x * 0.5;

	// The sky, from the light at the top down to the night.
	float down = at.y / size.y;
	vec3 light = mix(vec3(0.42, 0.7, 0.72), tint.rgb, 0.22);
	vec3 sea = mix(vec3(0.17, 0.41, 0.52), tint.rgb * 0.6, 0.18);
	vec3 deep = mix(vec3(0.125, 0.26, 0.42), tint.rgb * 0.35, 0.12);
	vec3 paint = mix(light, sea, smoothstep(0.08, 0.42, down));
	paint = mix(paint, deep, smoothstep(0.4, 0.8, down));
	float wash = noise(at * 0.006 + seed) * 0.6 + noise(at * 0.017 + 9.0) * 0.4;
	paint *= 0.9 + 0.2 * wash;

	// Rings and rays around the light.
	vec2 from_lamp = at - vec2(size.x * 0.5, LAMP);
	float radius = length(from_lamp);
	paint = mix(paint, vec3(0.86, 0.93, 0.85), 0.75 * (1.0 - smoothstep(120.0, 560.0, radius)));
	float turn = fract(atan(from_lamp.x, -from_lamp.y) / TAU + 1.0);
	float ray = abs(fract(turn * 48.0) - 0.5) / 48.0 * TAU * radius;
	float sky = line(ray, 0.6, aa) * step(212.0, radius) * step(radius, 262.0 + 70.0 * step(0.5, fract(floor(turn * 48.0) * 0.5 + 0.25)));
	sky = max(sky, line(radius - 204.0, 1.0, aa));
	sky = max(sky, line(radius - 372.0, 0.8, aa) * step(0.35, fract(turn * 120.0)));
	sky = max(sky, line(radius - 520.0, 1.0, aa));
	sky = max(sky, line(radius - 530.0, 0.6, aa));
	sky = max(sky, 0.7 * line(radius - 860.0, 0.9, aa));
	// Small moons on the rings.
	for (float i = 0.0; i < 5.0; i += 1.0) {
		float angle = (hash(vec2(i, seed + 3.0)) * 0.8 + 0.1 - 0.5) * 2.2 + PI * step(2.5, i);
		vec2 moon = from_lamp - 520.0 * vec2(sin(angle), -cos(angle) * sign(2.4 - i));
		float body = length(moon) - 13.0;
		sky *= smoothstep(-aa, aa, body);
		sky = max(sky, line(body, 1.0, aa));
		sky = max(sky, fill(body, aa) * step(moon.x, 0.0) * step(0.5, fract(moon.y / 3.0)));
	}
	paint = mix(paint, LINES, 0.42 * sky);

	// The far mountains behind the house.
	vec2 far = vec2(at.x, at.y - 1500.0);
	float range = peaks(far, 330.0, 200.0, 640.0, 2.6, 1.0);
	float hatch = line(abs(fract(at.x / 13.0) - 0.5) * 13.0, 0.5, aa);
	paint = mix(paint, mix(sea, deep, 0.25) * (0.95 + 0.12 * hatch), 0.8 * fill(range, aa) * step(down, 0.75));
	paint = mix(paint, LINES, 0.55 * line(range, 1.1, aa) * step(down, 0.75));

	// The house. Its walls are stairs.
	float storey = floor((at.y - APEX) / STEP) * STEP;
	float wall = abs(middle) - storey * 0.44;
	float house = fill(wall, aa) * step(APEX, at.y);
	vec3 stone = mix(vec3(0.17, 0.33, 0.49), deep, smoothstep(APEX, 2300.0, at.y));
	stone = mix(stone, tint.rgb * 0.45, 0.14) * (0.94 + 0.12 * wash);
	stone *= 1.0 - 0.16 * line(abs(fract((at.y - APEX) / STEP) - 0.5) * STEP - 8.0, 0.8, aa) * smoothstep(-90.0, 0.0, wall);

	float level = floor((at.y - APEX) / FLOOR);
	float height = FLOOR - fract((at.y - APEX) / FLOOR) * FLOOR;
	float room_width = 122.0;
	float room = floor(middle / room_width + 0.5 * mod(level, 2.0));
	float across = middle - (room + 0.5 - 0.5 * mod(level, 2.0)) * room_width;
	float kind = hash(vec2(room + 50.0, level + 11.0 + seed));
	float inside = step(wall, -46.0) * step(APEX, at.y);
	// Doors, and stairs that lead from one floor to the next.
	float arch = box(vec2(across, height - 32.0), vec2(20.0, 32.0), 0.0);
	arch = min(arch, length(vec2(across, max(height - 64.0, 0.0))) - 20.0);
	float doors = step(0.45, kind);
	float drawn = line(arch, 1.2, aa) * doors * step(2.0, height);
	float dark = fill(arch, aa) * doors * step(0.72, kind);
	float climb = across * sign(0.2 - kind) + 61.0;
	float flight = floor(climb / 12.0) * 12.0 * 1.45;
	float is_flight = step(kind, 0.4);
	drawn = max(drawn, line(height - flight, 1.3, aa) * is_flight * step(height, FLOOR - 16.0));
	drawn = max(drawn, 0.5 * line(abs(fract(climb / 12.0) - 0.5) * 12.0 - 5.6, 0.6, aa) * is_flight * step(height, flight));
	drawn = max(drawn, line(height, 1.4, aa) + line(height - 6.0, 0.7, aa));
	stone = mix(stone, INK, 0.28 * dark * inside);
	stone = mix(stone, PALE, 0.17 * min(drawn, 1.0) * inside);
	paint = mix(paint, stone, house);
	paint = mix(paint, mix(PALE, IVORY, 0.4), 0.5 * line(wall + 2.0, 1.4, aa) * step(APEX, at.y));

	// A shaft of the light falls through the whole house, with a gate on every floor, and lies on the water below.
	float gate = max(length(vec2(middle, max(height - 40.0, 0.0))) - 24.0, middle * sign(middle) - 24.0);
	gate = max(max(gate, height - 64.0), APEX - at.y);
	float shaft = min(abs(middle) - 11.0, gate);
	float falls = smoothstep(APEX - 130.0, APEX + 20.0, at.y);
	vec3 beam = mix(vec3(0.84, 0.95, 0.9), vec3(0.42, 0.68, 0.76), smoothstep(APEX, 2200.0, at.y));
	paint = mix(paint, beam, falls * 0.3 * (1.0 - smoothstep(0.0, 60.0, shaft)));
	paint = mix(paint, beam * (0.94 + 0.1 * wash), falls * fill(shaft, aa));
	paint = mix(paint, INK, 0.45 * falls * line(shaft, 1.0, aa));
	paint = mix(paint, LINES, 0.5 * step(APEX, at.y) * fill(shaft, aa) * line(height, 2.0, aa));

	// Water at the foot of the house.
	float shore = smoothstep(2130.0, 2170.0, at.y);
	paint = mix(paint, deep * 0.92, shore);
	float swell = at.y + 5.0 * sin(at.x * 0.045 + floor(at.y / 26.0) * 2.1) * 1.4;
	float wave = line(abs(fract(swell / 26.0) - 0.5) * 26.0, 0.8, aa) * smoothstep(0.42, 0.6, noise(vec2(at.x * 0.012, floor(swell / 26.0) * 3.1)));
	paint = mix(paint, PALE, 0.24 * wave * shore * (1.0 - smoothstep(2420.0, 2560.0, at.y)));
	float ripple = abs(middle) - (16.0 + 34.0 * smoothstep(2130.0, 2480.0, at.y)) * (0.5 + noise(vec2(seed, floor(swell / 13.0) * 1.7)));
	paint = mix(paint, beam, 0.6 * shore * fill(ripple, aa) * step(0.4, fract(swell / 13.0)) * (1.0 - smoothstep(2300.0, 2520.0, at.y)));

	// Woods, nearer and darker row by row.
	for (float i = 0.0; i < 4.0; i += 1.0) {
		vec2 p = vec2(at.x + i * 57.0, at.y - 2560.0 - i * 165.0);
		// Branches make the outline of a fir ragged.
		float ragged = abs(fract(p.y / 21.0) - 0.5) * 9.0;
		float trees = peaks(p, 104.0 + 12.0 * i, 130.0, 275.0, 3.1, 5.0 + i) + ragged;
		vec3 shade = mix(deep * 0.86, vec3(0.045, 0.1, 0.17), i / 3.2);
		// Mist lies between the rows.
		paint = mix(paint, sea, 0.3 * (1.0 - smoothstep(0.0, 190.0, abs(p.y + 60.0))));
		paint = mix(paint, shade * (1.0 + 0.16 * line(abs(fract(at.y / 7.0) - 0.5) * 7.0, 0.5, aa)), fill(trees, aa));
		paint = mix(paint, PALE, 0.3 * line(trees, 0.9, aa));
	}

	// Places in the margins of the chart, each in its own pale mist.
	for (float i = 0.0; i < 12.0; i += 1.0) {
		float right = mod(i, 2.0);
		vec2 cell = vec2(i + 3.0, seed + 31.0);
		vec2 foot = vec2(mix(118.0, size.x - 118.0, right) + 74.0 * (0.5 - right) * hash(cell), 640.0 + i * 186.0 + 90.0 * hash(cell + 5.0));
		vec2 p = at - foot;
		if (abs(p.x) > 110.0 || abs(p.y + 34.0) > 110.0) {
			continue;
		}
		float is_afloat = step(2130.0, foot.y) * step(foot.y, 2480.0);
		float mist = 1.0 - smoothstep(10.0, 96.0, length((p + vec2(0.0, 32.0)) * vec2(0.9, 1.1)));
		float drawing = landmark(p, is_afloat > 0.5 ? 0.0 : 1.0 + mod(floor(i * 1.5) + seed, 4.0));
		paint = mix(paint, mix(sea, PALE, 0.35), 0.5 * mist);
		paint = mix(paint, LINES * 0.62, 0.8 * fill(drawing, aa));
		paint = mix(paint, PALE, 0.75 * line(drawing + 0.4, 0.9, aa));
	}

	// Clouds gather in the lower corners.
	float side = size.x * 0.5 - abs(middle);
	for (float i = 0.0; i < 3.0; i += 1.0) {
		for (float j = 0.0; j < 3.0; j += 1.0) {
			vec2 cell = vec2(j + i * 4.0, seed + step(0.0, middle) * 20.0);
			vec2 puff = vec2(j * 78.0 - 20.0 * i, size.y - 150.0 + i * 74.0 + j * 46.0 + 24.0 * hash(cell));
			float body = length(vec2(side, at.y) - puff) - 78.0 - 16.0 * hash(cell + 7.0);
			vec3 cloud = mix(IVORY, vec3(0.6, 0.76, 0.78), 0.55 * smoothstep(-70.0, 0.0, body + 0.5 * (at.y - puff.y)));
			cloud = mix(cloud, LINES, 0.3 * max(line(body + 9.0, 0.8, aa), line(body + 17.0, 0.6, aa)) * step(at.y, puff.y + 20.0));
			paint = mix(paint, cloud, fill(body, aa));
			paint = mix(paint, LINES, 0.75 * line(body, 1.2, aa));
		}
	}

	// Old ink is uneven, and the lamp above the table does not reach the edges.
	paint *= 0.95 + 0.08 * noise(at * vec2(0.5, 0.35));
	paint *= 1.0 - 0.2 * smoothstep(380.0, 610.0, abs(middle));

	// The bare edge of the sheet.
	float frame = box(q, size * 0.5 - BORDER, 1.0) + (noise(at * 0.2 + 5.0) - 0.5) * 1.6;
	vec3 edge = IVORY * (0.9 + 0.06 * noise(at * vec2(0.4, 0.5)));
	paint = mix(paint, edge, smoothstep(-aa, aa, frame));
	paint = mix(paint, LINES, 0.6 * line(frame + 5.0, 0.8, aa));
	float sheet = box(q, size * 0.5 - 1.0, 2.0) + (noise(at * 0.12 + 40.0) - 0.5) * 2.4;
	sheet += 5.0 * smoothstep(0.86, 1.0, noise(at * 0.07 + 20.0));
	paint = mix(paint, vec3(0.5, 0.46, 0.36), 0.6 * smoothstep(-2.0, 0.0, sheet));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-10.0, 20.0, box(q - vec2(5.0, 8.0), size * 0.5, 6.0))));
	over(result, paint, fill(sheet, aa));
	// The sheet bends down at the far edge of the table.
	result.rgb *= 1.0 - 0.6 * smoothstep(26.0, 0.0, row - SHEET_EDGE);
	result.a *= step(SHEET_EDGE, row);
	COLOR = result * modulate_color;
}
