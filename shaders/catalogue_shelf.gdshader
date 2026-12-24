shader_type canvas_item;

#include "table_view.gdshaderinc"

// A dark cabinet around a grid of small cards, with a board below every row. The quad is the grid, enlarged by the
// frame of the cabinet. Set by CollectionShelves.
uniform vec2 pad = vec2(28.0, 24.0);
uniform float pitch = 170.0;
// The height of a card with its border.
uniform float card = 137.0;

const float SHADOW = 18.0;
const float BOARD = 9.0;

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * (pad + SHADOW);
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	// Quads without a height have no place to draw.
	vec2 grid = (at + pad + SHADOW) / max(UV, vec2(0.0001)) - 2.0 * (pad + SHADOW);
	vec2 q = at - grid * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float frame = box(q, grid * 0.5 + pad, 4.0);

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-6.0, SHADOW - 2.0, box(q - vec2(4.0, 7.0), grid * 0.5 + pad, 6.0))));
	vec3 paint = mix(vec3(0.018, 0.035, 0.045), vec3(0.03, 0.062, 0.074), smoothstep(-0.5, 0.5, q.y / max(grid.y, 1.0)));

	// The back of every shelf gets darker towards the board above it.
	float row = mod(at.y, pitch);
	paint *= mix(0.55, 1.0, smoothstep(-20.0, 34.0, row > card + BOARD ? row - pitch : row));
	float inside = fill(abs(q.x) - grid.x * 0.5 - pad.x + 6.0, aa) * step(-pad.y, at.y) * step(at.y, grid.y + pad.y);
	float board = row - card;
	paint = mix(paint, vec3(0.0), 0.6 * inside * smoothstep(BOARD + 12.0, BOARD, board) * step(BOARD, board));
	vec3 wood = mix(vec3(0.13, 0.225, 0.24), vec3(0.075, 0.14, 0.155), smoothstep(1.0, BOARD, board));
	wood += 0.012 * (hash(vec2(floor(at.x * 0.12), floor(at.y))) - 0.5);
	paint = mix(paint, wood, inside * fill(abs(board - BOARD * 0.5) - BOARD * 0.5, aa));
	paint = mix(paint, BRONZE * 0.85, inside * fill(abs(board - 0.8) - 0.8, aa));

	paint = mix(paint, BRONZE * 0.8, line(frame + 1.2, 1.0, aa));
	paint = mix(paint, vec3(0.11, 0.24, 0.27), line(frame + 5.5, 0.6, aa));
	over(result, paint, 0.95 * fill(frame, aa));
	COLOR = result * modulate_color;
}
