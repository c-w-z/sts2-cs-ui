// The view of the table, shared by everything on it. Matches TableView.
//
// Screen positions are stage pixels from the center of the screen. The table is a plane CAMERA units below the eye. At
// the row HORIZON + CAMERA one unit is one pixel. Points on or above the table are (x, depth, height).
//
// CAMERA / FOCAL is how tall a square on the table looks at that row: 0 is seen from the side, 1 from above.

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

// Godot confuses parameters with uniforms of the same name, so the parameters below avoid names that shaders use.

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

// What is printed on the flat color of a tile: the ink of a glyph, or for the health a pale one between pale rings, on a
// ground whose right half is a little darker.
vec4 glyph_print(sampler2D shape, bool is_ringed, vec2 n) {
	float drawn = glyph_ink(shape, n);
	if (!is_ringed) {
		return vec4(INK, drawn);
	}
	const vec3 PAPER = vec3(0.985, 0.965, 0.9);
	const float FIRST = 0.753;
	const float APART = 0.247;
	float r = length(n);
	float aa = max(fwidth(n.x), fwidth(n.y)) * 0.75;
	float ring = r < FIRST - APART * 0.5 ? 1.0 : abs(mod(r - FIRST + APART * 0.5, APART) - APART * 0.5);
	vec4 ground = mix(vec4(PAPER, 0.1), vec4(INK, 0.04), smoothstep(-aa, aa, n.x));
	return mix(mix(ground, vec4(PAPER, 0.52), line(ring, 0.026, aa)), vec4(PAPER, 1.0), drawn);
}

// The point (x, depth) seen at a screen position on the plane that lies this far above the table.
vec2 on_plane(vec2 at, float above) {
	float depth = FOCAL * (CAMERA - above) / max(at.y - HORIZON, 1.0);
	return vec2(at.x * depth / FOCAL, depth);
}

vec2 to_screen(vec3 spot) {
	return vec2(spot.x, CAMERA - spot.z) * FOCAL / spot.y + vec2(0.0, HORIZON);
}

// Controls that lie on the table are squeezed and sheared, which leaves their sides parallel. This moves a corner of one
// to where it really is, so that the far side is shorter. The transform tells where on the table the control lies. The
// middle is that of the whole thing, in the same units as the corner.
void lay_corner(inout vec2 corner, vec2 middle, mat4 model) {
	mat2 basis = mat2(model[0].xy, model[1].xy);
	float flatness = basis[1].y / max(length(basis[0]), 0.0001);
	// Things that are held up are not on the table.
	float lying = step(0.01, flatness) * (1.0 - smoothstep(0.77, 0.85, flatness));
	if (lying > 0.0) {
		vec2 drawn = basis * (corner - middle);
		float lean = basis[1].x / basis[1].y;
		float row = flatness * FOCAL;
		float closer = 1.0 / (1.0 - drawn.y / row);
		vec2 place = vec2((lean * (row - drawn.y) + drawn.x) * closer - lean * row, row * (closer - 1.0));
		corner = middle + inverse(basis) * mix(drawn, place, lying);
	}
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
