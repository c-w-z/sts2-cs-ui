shader_type canvas_item;

#include "table_view.gdshaderinc"

// The wall of a library that faces the player: dark paper with a printed lattice and, for the card library, a bookcase
// in front of it that holds the cards. Everything moves with the content of the page. Set by CatalogueWall.
uniform vec2 size = vec2(1920.0, 1080.0);
// How far the page is scrolled, in pixels.
uniform float moved = 0.0;
// 0.0 for a wall without a bookcase, or the distance of its shelves.
uniform float pitch = 0.0;
// The upper edge of the first shelf and the end of the bookcase, in the page.
uniform float first = 0.0;
uniform float end = 0.0;
// The middle of the two posts.
uniform vec2 posts = vec2(0.0);

const vec3 WALL = vec3(0.045, 0.112, 0.118);
const vec3 WOOD = vec3(0.112, 0.178, 0.18);
const vec3 GILT = vec3(0.42, 0.345, 0.215);
const float BOARD = 15.0;
const float POST = 24.0;
const float BOOK = 34.0;

float star(vec2 p, float points, float inner, float outer) {
	float part = TAU / points;
	float turn = abs(mod(atan(p.x, -p.y) + part * 0.5, part) - part * 0.5);
	vec2 q = length(p) * vec2(cos(turn), sin(turn)) - vec2(outer, 0.0);
	vec2 edge = inner * vec2(cos(part * 0.5), sin(part * 0.5)) - vec2(outer, 0.0);
	return dot(q, normalize(vec2(edge.y, -edge.x)));
}

// An ogee lattice with a sun or a moon in every field.
vec3 paper(vec2 p, float aa) {
	const vec2 CELL = vec2(152.0, 212.0);
	vec2 wave = p / CELL * TAU;
	float field = cos(wave.x) + cos(wave.y);
	float slope = length(vec2(sin(wave.x) / CELL.x, sin(wave.y) / CELL.y)) * TAU;
	float edge = abs(field) / max(slope, 0.004);
	float mark = max(line(edge - 5.0, 0.8, aa), 0.6 * line(edge, 0.6, aa));

	vec2 a = floor(p / CELL + 0.5);
	vec2 b = floor(p / CELL);
	vec2 in_a = p - a * CELL;
	vec2 in_b = p - (b + 0.5) * CELL;
	bool is_sun = length(in_a / CELL) < length(in_b / CELL);
	vec2 q = is_sun ? in_a : in_b;
	float r = length(q);
	if (is_sun) {
		mark = max(mark, max(line(r - 9.0, 1.0, aa), fill(max(star(q, 16.0, 13.0, 27.0), 14.0 - r), aa)));
	} else {
		mark = max(mark, fill(max(r - 17.0, 14.5 - length(q - vec2(6.0, -3.0))), aa));
		mark = max(mark, fill(star(q - vec2(7.0, -3.0), 4.0, 1.8, 7.0), aa));
	}
	mark = max(mark, fill(length(vec2(q.x, abs(q.y) - 52.0)) - 2.2, aa));
	mark = max(mark, fill(star(vec2(q.x, abs(q.y) - 68.0), 4.0, 1.6, 7.0), aa));
	vec3 paint = WALL * (0.93 + 0.14 * hash(floor(p * 0.5)));
	return mix(paint, vec3(0.135, 0.225, 0.215), 0.8 * mark);
}

// Dim spines behind the cards.
vec3 books(vec2 p, float row, float aa) {
	vec3 back = vec3(0.012, 0.028, 0.035);
	float at = p.x / BOOK;
	float index = floor(at);
	float shelf_seed = floor((p.y - row) / pitch + 0.5) * 31.0;
	// The edge between two books is shifted, so that they have different widths.
	float left = index + 0.42 * (hash(vec2(index, shelf_seed)) - 0.5);
	float right = index + 1.0 + 0.42 * (hash(vec2(index + 1.0, shelf_seed)) - 0.5);
	if (at < left) {
		index -= 1.0;
		right = left;
		left = index + 0.42 * (hash(vec2(index, shelf_seed)) - 0.5);
	} else if (at > right) {
		index += 1.0;
		left = right;
		right = index + 1.0 + 0.42 * (hash(vec2(index + 1.0, shelf_seed)) - 0.5);
	}
	float dice = hash(vec2(index + 3.0, shelf_seed + 7.0));
	if (dice < 0.09) {
		return back;
	}
	float x = (at - 0.5 * (left + right)) * BOOK;
	float half_width = 0.5 * (right - left) * BOOK - 0.8;
	float height = mix(214.0, 292.0, fract(dice * 17.0));
	// From the board upwards.
	float up = pitch - row;
	float body = max(abs(x) - half_width, up - height);
	vec3 color = 0.5 + 0.5 * cos(TAU * (floor(fract(dice * 53.0) * 6.0) / 6.0 + vec3(0.02, 0.36, 0.62)));
	color = mix(vec3(0.11, 0.165, 0.175), color * 0.3, 0.5);
	color *= 1.0 - 0.45 * pow(abs(x) / half_width, 3.0);
	float band = min(abs(up - height + 26.0) - 1.4, abs(up - 34.0) - 1.4);
	if (fract(dice * 91.0) > 0.45) {
		band = min(band, abs(abs(up - height + 72.0) - 20.0) - 0.8);
	}
	color = mix(color, GILT * 0.5, fill(band, aa));
	color *= mix(0.55, 1.0, smoothstep(0.0, 120.0, up));
	return mix(back, color, fill(body, aa));
}

vec3 post(vec2 q, vec3 paint, float aa) {
	float x = abs(q.x);
	vec3 wood = WOOD * mix(1.12, 0.62, smoothstep(-POST, POST, q.x));
	float y = mod(q.y, 188.0) - 94.0;
	float panel = box(vec2(q.x, y), vec2(POST - 8.0, 84.0), 3.0);
	float mark = max(line(panel, 0.8, aa), line(abs(q.x) + abs(y) * 0.45 - 12.0, 0.8, aa));
	mark = max(mark, max(fill(star(vec2(q.x, y), 8.0, 2.2, 7.0), aa), fill(length(vec2(q.x, abs(y) - 50.0)) - 2.4, aa)));
	mark = max(mark, line(length(vec2(q.x, abs(y) - 50.0)) - 6.5, 0.7, aa));
	wood = mix(wood, GILT, 0.8 * mark);
	wood = mix(wood, GILT * 0.8, line(x - POST + 1.5, 0.9, aa));
	return mix(paint, wood, fill(x - POST, aa));
}

void fragment() {
	vec2 screen = UV * size;
	vec2 p = vec2(screen.x, screen.y - moved);
	float aa = max(fwidth(screen.x), 0.001) * 0.75;
	vec3 paint = paper(p - vec2(size.x * 0.5, 0.0), aa);

	if (pitch > 0.0) {
		float left = p.x - posts.x;
		float right = p.x - posts.y;
		float top = first - pitch;
		float inside = max(max(-left, right), max(top - p.y, p.y - end));
		// The shadow of the bookcase on the wall.
		vec2 s = from_lamp(p, RAISED);
		paint *= 1.0 - shadow(max(max(posts.x - s.x, s.x - posts.y) - POST, max(top - s.y, s.y - end)), RAISED);
		if (inside < 1.0) {
			float row = mod(p.y - first, pitch);
			vec3 shelf = books(p, row, aa);
			// Shade below a board, and beside the posts.
			shelf *= mix(0.3, 1.0, smoothstep(BOARD, BOARD + 60.0, row));
			shelf *= mix(0.45, 1.0, smoothstep(POST, POST + 34.0, min(left, -right)));
			vec3 wood = WOOD * mix(1.35, 0.8, smoothstep(2.0, BOARD, row));
			wood *= 0.95 + 0.1 * hash(vec2(floor(p.x * 0.08), floor(row)));
			wood = mix(wood, GILT, fill(abs(row - 1.0) - 1.0, aa));
			wood = mix(wood, GILT * 0.55, line(row - BOARD + 2.5, 0.6, aa));
			shelf = mix(shelf, wood, fill(row - BOARD, aa));
			paint = mix(paint, shelf, fill(inside, aa));
		}
		if (max(top - p.y, p.y - end) < 0.0) {
			paint = post(vec2(left, p.y), paint, aa);
			paint = post(vec2(right, p.y), paint, aa);
		}
		// The crown and the foot, a little wider than the posts.
		float half_width = 0.5 * (posts.y - posts.x);
		float across = abs(p.x - 0.5 * (posts.x + posts.y)) - half_width - POST;
		float crown = max(across - 12.0, abs(p.y - top + 9.0) - 13.0);
		float foot = max(across - 8.0, abs(p.y - end - 20.0) - 24.0);
		float trim = min(crown, foot);
		vec3 wood = WOOD * mix(1.3, 0.75, smoothstep(-13.0, 13.0, foot < crown ? (p.y - end - 20.0) * 0.55 : p.y - top + 9.0));
		float mark = max(line(trim + 1.2, 0.9, aa), line(trim + 6.0, 0.6, aa));
		float seal = length(vec2(abs(p.x - 0.5 * (posts.x + posts.y)) - 0.0, p.y - top + 9.0));
		wood = mix(wood, GILT, 0.9 * mark);
		wood = mix(wood, GILT, fill(star(vec2(p.x - 0.5 * (posts.x + posts.y), p.y - top + 9.0), 8.0, 3.0, 10.0), aa) * step(seal, 12.0));
		paint = mix(paint, wood, fill(trim, aa));
	}

	// The lamp of the reader stays where the reader is.
	vec2 away = (screen - vec2(0.54, 0.45) * size) / size;
	paint *= mix(1.12, 0.6, smoothstep(0.1, 0.75, length(away)));
	COLOR = vec4(paint, 1.0) * COLOR;
}
