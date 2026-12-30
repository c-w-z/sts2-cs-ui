// The view of the table, shared by everything on it. Matches TableView.
//
// Screen positions are stage pixels from the center of the screen. The table is a plane CAMERA units below the eye. At
// the row HORIZON + CAMERA one unit is one pixel. Points on or above the table are (x, depth, height).
//
// CAMERA / FOCAL is how tall a square on the table looks at that row: 0 is seen from the side, 1 from above.
//
// Godot confuses parameters with uniforms of the same name. A shader that includes this file does not compile if one of its
// uniforms or varyings has the name of a parameter below.

const float HORIZON = -4000.0;
const float CAMERA = 4200.0;
const float FOCAL = 6176.0;

const vec3 STONE = vec3(0.075, 0.27, 0.31);
const vec3 NIGHT = vec3(0.035, 0.085, 0.115);
const vec3 INK = vec3(0.012, 0.02, 0.026);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);
const vec3 GLOW = vec3(0.72, 0.96, 0.98);

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

float soft_noise(vec2 at) {
	vec2 cell = floor(at);
	vec2 f = at - cell;
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(cell), hash(cell + vec2(1.0, 0.0)), f.x),
		mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), f.x), f.y);
}

// Patches with uneven borders, like paint that was dabbed on. Every octave is turned, which hides the grid of the noise.
float dabbed(vec2 at) {
	const mat2 TURN = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	at += 0.9 * vec2(soft_noise(at * 1.7 + 11.0), soft_noise(at * 1.7 + 47.0));
	float sum = 0.5 * soft_noise(at);
	at = TURN * at * 2.1 + 7.0;
	sum += 0.26 * soft_noise(at);
	at = TURN * at * 2.2 + 3.0;
	sum += 0.15 * soft_noise(at);
	at = TURN * at * 2.3 + 5.0;
	return sum + 0.09 * soft_noise(at);
}

// Fine slanted strokes of a dry brush, from 0 to 1. One unit is about one pixel.
float brushed(vec2 at) {
	float bend = 0.16 * soft_noise(at * 0.006);
	vec2 along = vec2(cos(0.55 + bend), -sin(0.55 + bend));
	vec2 stroke = vec2(dot(at, along), dot(at, vec2(-along.y, along.x)));
	return 0.5 * soft_noise(stroke * vec2(0.06, 0.36)) + 0.5 * soft_noise(stroke * vec2(0.16, 0.8) + 31.0);
}

// Painted stone. The light is 1 on sides that face the lamp and 0 on those that do not, which are blue instead of dark.
vec3 rock(float light, vec2 at) {
	vec3 paint = mix(vec3(0.07, 0.175, 0.25), vec3(0.045, 0.4, 0.455), clamp(light, 0.0, 1.0));
	return paint * (0.8 + 0.28 * dabbed(at * 0.045) + 0.16 * brushed(at * 1.3));
}

float line(float d, float thickness, float aa) {
	return 1.0 - smoothstep(thickness - aa, thickness + aa, abs(d));
}

float fill(float d, float aa) {
	return 1.0 - smoothstep(-aa, aa, d);
}

float box(vec2 at, vec2 half_extent, float corner) {
	vec2 q = abs(at) - half_extent + corner;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
}

// A block of stone with a sloped border and round edges. The distances are those to its four sides in the order far,
// right, near, left: from the outer edge, negative inside, and from the inner edge of the border, positive on the border.
float rounded(vec4 sides, float corner) {
	vec2 q = vec2(max(sides.y, sides.w), max(sides.x, sides.z)) + corner;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
}

// Where a point is between the outer edge (0) and the inner edge (1), for every side.
vec4 up_the_slope(vec4 outer, vec4 inner) {
	vec4 from = max(-outer, 0.0);
	return from / max(from + max(inner, 0.0), 0.001);
}

vec3 bevel(vec4 climb, vec2 at) {
	// The sides run into each other instead of meeting in a sharp line.
	vec4 near = exp(-14.0 * climb);
	float light = dot(near, vec4(0.92, 0.3, 0.1, 0.8)) / dot(near, vec4(1.0));
	float up = min(min(climb.x, climb.y), min(climb.z, climb.w));
	return rock(light, at) * (0.86 + 0.18 * smoothstep(0.0, 0.3, up) + 0.34 * smoothstep(0.74, 1.0, up));
}

// A dent in the border, across which one runs along a side. It is widest at the inner edge.
float dent(float across, float climb, float aa) {
	float shape = fill(abs(across + 0.05 * climb) - 0.024 * climb, aa);
	return shape * smoothstep(0.28, 0.5, climb) * step(climb, 0.995);
}

// A few dents. One unit is half of the width of the block.
float dents(vec2 at, vec4 climb, float aa) {
	float far = max(dent(at.x - 0.1, climb.x, aa), dent(at.x - 0.52, climb.x, aa)) * step(climb.x, min(climb.y, climb.w));
	float right = dent(at.y - 0.08, climb.y, aa) * step(climb.y, min(climb.x, climb.z));
	float near = dent(at.x + 0.16, climb.z, aa) * step(climb.z, min(climb.y, climb.w));
	return max(far, max(right, near));
}

void over(inout vec4 base, vec3 paint, float alpha) {
	base.a = alpha + base.a * (1.0 - alpha);
	base.rgb = mix(base.rgb, paint, alpha / max(base.a, 0.001));
}

// The one lamp hangs over the upper left of the table, so every shadow falls to the lower right. The higher a thing is
// above what is behind it, the farther its shadow falls and the softer it is. These are the heights of things, in units of
// the table on the table and in pixels in front of it.
const vec2 LAMP = vec2(0.6, 0.8);
// Buttons and handles, which are fixed to something.
const float FIXED = 5.0;
// Cards and sheets that lie on something.
const float LAID = 8.0;
// Windows, and what is held up.
const float RAISED = 12.0;

// The outline of a thing here is the one of its shadow. The y axis has to point towards the player.
vec2 from_lamp(vec2 at, float lift) {
	return at - LAMP * lift;
}

// How dark the shadow is at this distance from its outline.
float shadow(float outline, float lift) {
	return 0.6 * (1.0 - smoothstep(-0.6 * lift, lift, outline));
}

void cast_shadow(inout vec4 base, float outline, float lift) {
	over(base, vec3(0.0), shadow(outline, lift));
}

// Buttons are ivory paper with a bronze line, and turn cyan when they are lit, from 0 to 1.
vec3 button_paper(float amount) {
	return mix(vec3(0.965, 0.94, 0.86), vec3(0.47, 0.82, 0.82), 0.8 * clamp(amount, 0.0, 1.0));
}

// Vanilla brightens its buttons on hover from 1.0 to 1.2 or more. All of them get equally lit here.
float lit_by(float brightness) {
	return clamp((brightness - 1.0) * 5.0, 0.0, 1.0);
}

// A pill of paper with worn edges and its shadow.
void print_pill(inout vec4 base, vec3 paint, vec2 at, vec2 half_extent, float aa) {
	float wobble = sin(at.x * 0.07) * 0.7 + sin(at.x * 0.19 + 2.0) * 0.4;
	float edge = box(at + vec2(0.0, wobble), half_extent, half_extent.y);
	paint *= 1.0 - 0.16 * smoothstep(half_extent.y * 0.1, half_extent.y, at.y);
	paint *= 1.0 - 0.2 * smoothstep(-3.0, 0.0, edge);
	paint = mix(paint, BRONZE, 0.8 * line(edge + 4.5, 0.7, aa));
	cast_shadow(base, box(from_lamp(at, FIXED), half_extent, half_extent.y), FIXED);
	over(base, paint, fill(edge, aa));
}

// The light around a pill. It has to be drawn after the pill, whose shadow would darken it.
float pill_light(vec2 at, vec2 half_extent, float aa) {
	float edge = box(at, half_extent, half_extent.y);
	float light = 1.0 - smoothstep(0.0, 22.0, edge);
	return max(light * light * 0.8, fill(edge - 4.0, aa)) * smoothstep(-3.0, 0.0, edge);
}

// The largest lift whose shadow fits into this margin around a thing.
float lift_within(float margin) {
	return margin / (LAMP.y + 1.0);
}

// Short strokes that point from the edge of a square tile to its middle. The tile reaches from -1 to 1. Few of them are
// only in the corners, many of them are also next to the corners.
float strokes(vec2 n, bool many, float aa) {
	float turn = (atan(n.y, n.x) / TAU + 0.5) * 24.0;
	float sector = floor(turn);
	float dice = hash(vec2(sector, 5.0));
	float from_corner = abs(mod(sector + 0.5, 6.0) - 3.0);
	if (from_corner > (many ? 2.0 : 1.0)) {
		return 0.0;
	}
	float reach = 0.13 + 0.2 * dice;
	float inward = 1.0 - max(abs(n.x), abs(n.y));
	float across = abs(fract(turn) - 0.5 + 0.35 * (dice - 0.5)) * TAU / 24.0 * length(n);
	return fill(across - mix(0.036, 0.014, clamp(inward / reach, 0.0, 1.0)), aa) * fill(inward - reach, aa);
}

// The ink of a glyph that is stored as a distance field over the colored part of a tile, which reaches from -1 to 1.
float glyph_ink(sampler2D shape, vec2 n) {
	float d = texture(shape, n * 0.5 + 0.5).r - 0.5;
	float aa = max(fwidth(d), 0.001) * 0.75;
	return smoothstep(-aa, aa, d) * step(max(abs(n.x), abs(n.y)), 1.0);
}

vec4 glyph_print(sampler2D shape, bool is_pale, vec2 n) {
	return vec4(is_pale ? vec3(0.985, 0.965, 0.9) : INK, glyph_ink(shape, n));
}

// Dashes along a circle with this radius. The turn goes from 0 to 1 around it.
float dash(float turn, float count, float radius, float aa) {
	float soft = aa * count / (TAU * max(radius, 0.05));
	return smoothstep(-soft, soft, 0.31 - abs(fract(turn * count) - 0.5));
}

// The one padlock of this mod. It reaches from -1 to 1, and its body is a little narrower. Returns a distance.
float padlock(vec2 at, bool is_open) {
	float body = box(at - vec2(0.0, 0.42), vec2(0.72, 0.52), 0.12);
	float hole = min(length(at - vec2(0.0, 0.32)) - 0.15, max(abs(at.y - 0.52) - 0.18, abs(at.x) - 0.02 - 0.12 * at.y));
	float middle = is_open ? -0.5 : -0.36;
	float bow = abs(length(vec2(at.x, min(at.y - middle, 0.0))) - 0.41) - 0.125;
	bow = max(bow, at.y - (is_open && at.x > 0.0 ? middle + 0.08 : 0.0));
	return min(max(body, -hole), bow);
}

const vec3 SEAL = vec3(0.055, 0.145, 0.165);
const vec3 SEAL_LINES = vec3(0.15, 0.32, 0.35);
const vec3 SEAL_LOCK = vec3(0.44, 0.63, 0.66);

// The back of a card that is still locked, around the place of the padlock. One unit is half of its width.
vec3 sealed_print(vec2 n, float aa) {
	float r = length(n);
	float turn = atan(n.x, -n.y) / TAU * 16.0;
	float across = abs(fract(turn) - 0.5) * r * TAU / 16.0;
	float marks = max(line(r - 0.7, max(0.022, aa * 0.7), aa), line(r - 0.61, max(0.011, aa * 0.5), aa));
	marks = max(marks, line(across, max(0.013, aa * 0.5), aa) * step(0.75, r) * step(r, mod(floor(turn), 2.0) < 0.5 ? 1.22 : 0.91));
	return mix(SEAL, SEAL_LINES, marks);
}

// Wooden boards that lead up to the right, with grain and dark gaps.
vec3 boards(vec3 tone, vec2 n, float aa) {
	const float WIDTH = 0.86;
	float along = (n.x - n.y) * 0.7071;
	float across = ((n.x + n.y) * 0.7071 + 0.36) / WIDTH;
	float board = floor(across);
	float gap = (0.5 - abs(across - board - 0.5)) * WIDTH;
	float grain = soft_noise(vec2(along * 1.1 + board * 17.0 + 40.0, across * 19.0 + 60.0));
	vec3 paint = tone * (0.95 + 0.07 * hash(vec2(board + 9.0, 3.0)));
	paint *= 1.0 - 0.09 * smoothstep(0.66, 0.78, grain);
	paint = mix(paint, mix(tone, vec3(1.0), 0.3), 0.7 * line(gap - 0.06, max(0.014, aa * 0.7), aa) * step(0.5, fract(across)));
	return mix(paint, tone * 0.62, line(gap, max(0.016, aa * 0.8), aa));
}

// What is under the drawing on a tile or a small card, which reaches from -1 to 1. Verbs and aspects are printed with ink,
// small cards in tones of their own color. Matches Ground.
vec3 ground_print(vec3 tone, int which, vec2 n, float aa) {
	const vec3 PALE = vec3(0.985, 0.965, 0.9);
	float r = length(n);
	if (which == 0) {
		return tone;
	}
	if (which == 1) {
		return mix(tone, INK, line(r - 0.93, 0.045, aa));
	}
	if (which < 4) {
		return mix(tone, INK, strokes(n, which == 3, aa));
	}
	if (which == 12) {
		return sealed_print(n, aa);
	}
	vec3 light = mix(tone, vec3(0.965, 0.945, 0.87), 0.3);
	if (which == 5) {
		float across = n.x + n.y * 0.7;
		return mix(tone, light, 0.53 * max(fill(abs(across + 0.39) - 0.33, aa), fill(abs(across - 0.17) - 0.087, aa)));
	}
	if (which == 6) {
		float ray = abs(fract(atan(n.y, n.x) / TAU * 12.0) - 0.5) * 2.0;
		float soft = aa / max(r, 0.02) * 4.0;
		return mix(tone, light, smoothstep(0.5 - soft, 0.5 + soft, ray));
	}
	if (which == 7) {
		return boards(tone, n, aa);
	}
	float right = smoothstep(-aa, aa, n.x);
	if (which == 8) {
		float ring = r < 0.63 ? 1.0 : abs(mod(r - 0.63, 0.247) - 0.1235);
		return mix(mix(mix(tone, PALE, 0.1), mix(tone, INK, 0.04), right), PALE, 0.52 * line(ring, 0.026, aa));
	}
	// The first ring runs through two small circles. Four marks point outwards at its lower right, or on the other version,
	// which is turned upside down, at its upper left. The two versions for what is used up have dashes and no marks.
	const float RING = 0.76;
	const vec4 DEGREES = vec4(5.0, 30.0, 51.0, 75.0);
	const vec4 REACH = vec4(0.045, 0.1, 0.1, 0.045);
	bool used_up = which > 9;
	vec2 q = which == 9 || which == 11 ? -n : n;
	float thin = max(0.019, aa * 0.8);
	float station = min(length(q - vec2(0.56, -0.51)) - 0.075, length(q - vec2(-0.56, 0.51)) - 0.1);
	if (used_up) {
		float turn = atan(q.y, q.x) / TAU;
		vec2 at_station = q - (q.x > 0.0 ? vec2(0.56, -0.51) : vec2(-0.56, 0.51));
		float round_it = atan(at_station.y, at_station.x) / TAU;
		float dashes = line(r - RING, thin, aa) * dash(turn, 18.0, r, aa) * smoothstep(-aa, aa, station);
		dashes = max(dashes, line(station, thin, aa) * dash(round_it, 4.0, 0.09, aa));
		dashes = max(dashes, line(r - 1.04, thin, aa) * dash(turn, 24.0, r, aa));
		dashes = max(dashes, line(r - 1.28, thin, aa) * dash(turn, 30.0, r, aa));
		return mix(tone * mix(1.0, 0.86, right), light, dashes);
	}
	float marks = 1.0;
	for (int i = 0; i < 4; i++) {
		vec2 way = vec2(cos(radians(DEGREES[i])), sin(radians(DEGREES[i])));
		float out_by = dot(q, way) - RING - REACH[i] * 0.5;
		marks = min(marks, max(abs(dot(q, vec2(-way.y, way.x))) - thin, abs(out_by) - REACH[i] * 0.5));
	}
	float rings = max(line(r - RING, thin, aa), fill(marks, aa)) * smoothstep(-aa, aa, station);
	rings = max(rings, line(station, thin, aa));
	rings = max(rings, max(line(r - 1.04, thin, aa), line(r - 1.28, thin, aa)));
	return mix(tone * mix(1.0, 0.86, right), light, rings);
}

// The point (x, depth) seen at a screen position on the plane that lies this far above the table.
vec2 on_plane(vec2 at, float above) {
	float depth = FOCAL * (CAMERA - above) / max(at.y - HORIZON, 1.0);
	return vec2(at.x * depth / FOCAL, depth);
}

vec2 to_screen(vec3 spot) {
	return vec2(spot.x, CAMERA - spot.z) * FOCAL / spot.y + vec2(0.0, HORIZON);
}

float flatness_of(mat2 basis) {
	return basis[1].y / max(length(basis[0]), 0.0001);
}

// Whether a control that is squeezed this much lies on the table. Things that are held up do not. Matches TableView.
float lies(float flatness) {
	return step(0.01, flatness) * (1.0 - smoothstep(0.77, 0.85, flatness));
}

// The lift of a card in its own units. Cards are drawn at many sizes, but all of them are as thick.
float card_lift(mat4 model) {
	mat2 basis = mat2(model[0].xy, model[1].xy);
	float flatness = flatness_of(basis);
	return mix(RAISED, LAID * flatness * FOCAL / CAMERA, lies(flatness)) / max(length(basis[0]), 0.0001);
}

// The sheet of the long map lies flat on the table. Vanilla scrolls it on a screen of the size view, and these functions
// move positions between that screen and the real one. Matches MapTable.
// The table is moved to the left by csui_pan units.
global uniform float csui_pan;

const float SHEET_UNIT = 0.85;
const float SHEET_NEAR = 5713.0;
const float SHEET_EDGE = -516.0;

// At the far edge of the table the sheet bends down with this radius. The bend hides the rest above the row SHEET_TOP.
const float SHEET_BEND = 240.0;
const float SHEET_TOP = -545.0;
const float SHEET_BENT = FOCAL * CAMERA / (SHEET_EDGE - HORIZON);

vec2 sheet_to_screen(vec2 at, vec2 view) {
	vec3 place = vec3((at.x - view.x * 0.5) * SHEET_UNIT - csui_pan, SHEET_NEAR + (view.y - at.y) * SHEET_UNIT, 0.0);
	float past = place.y - SHEET_BENT;
	if (past > 0.0) {
		float last = atan((SHEET_TOP - HORIZON) / FOCAL);
		float turn = min(past / SHEET_BEND, last);
		place.yz = vec2(SHEET_BENT + SHEET_BEND * sin(turn), SHEET_BEND * (cos(turn) - 1.0));
		// What is out of sight goes on upwards, where it is cut off.
		return to_screen(place) + view * 0.5 - vec2(0.0, max(past - last * SHEET_BEND, 0.0) * 0.5);
	}
	return to_screen(place) + view * 0.5;
}

vec2 screen_to_sheet(vec2 at, vec2 view) {
	vec2 place = on_plane(at - view * 0.5, 0.0);
	float row = max(at.y - view.y * 0.5, SHEET_TOP);
	if (row < SHEET_EDGE) {
		float slope = (row - HORIZON) / FOCAL;
		float side = (CAMERA + SHEET_BEND - slope * SHEET_BENT) / SHEET_BEND;
		float turn = atan(slope) - acos(min(side / sqrt(1.0 + slope * slope), 1.0));
		place.x = (at.x - view.x * 0.5) * (SHEET_BENT + SHEET_BEND * sin(turn)) / FOCAL;
		place.y = SHEET_BENT + SHEET_BEND * turn;
	}
	return vec2((place.x + csui_pan) / SHEET_UNIT + view.x * 0.5, view.y - (place.y - SHEET_NEAR) / SHEET_UNIT);
}

// How dark everything on the sheet gets towards the edge where it bends down. It begins long before the bend, because a
// change within these few rows would look like a line across the sheet.
float bend_shade(float row) {
	float far = clamp((SHEET_EDGE + 130.0 - row) / (SHEET_EDGE + 130.0 - SHEET_TOP), 0.0, 1.0);
	return 1.0 - 0.5 * far * far;
}

// For small pictures that lie on the sheet as if it was flat. Returns how far above a screen position the part of the
// picture is that the bend moves there.
float bend_shift(vec2 at, vec2 view) {
	float row = at.y - view.y * 0.5;
	if (row >= SHEET_EDGE) {
		return 0.0;
	}
	float depth = SHEET_NEAR + (view.y - screen_to_sheet(at, view).y) * SHEET_UNIT;
	return HORIZON + CAMERA * FOCAL / depth - row;
}
