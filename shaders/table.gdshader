shader_type canvas_item;

#include "table_view.gdshaderinc"

uniform vec2 size = vec2(3200.0, 1600.0);

// The row of the table's far edge, below the bar that most screens have at the top.
uniform float far_edge = -448.0;

// For parents that never become opaque.
uniform float gain = 1.0;

// The sides of the table show in the upper corners of a 16:9 screen. The table of a run has a second half on its right,
// and room for small cards on its left.
uniform float left_side = -1020.0;
uniform float right_side = 1020.0;
uniform bool two_halves = false;
global uniform float csui_extension;

// How much of the dark room is behind the far edge. Without it there is a painting, on which the edge casts a shadow.
uniform float room = 1.0;

// The middle of the visible part of the table, on its surface.
const vec2 MIDDLE = vec2(0.0, -230.0);

// How high the wood around the cloth is.
const float RIM = 20.0;

const vec3 ROOM = vec3(0.012, 0.03, 0.037);
const vec3 CLOTH = vec3(0.122, 0.262, 0.274);
const vec3 SMOKE = vec3(0.2, 0.41, 0.42);
const vec3 WOOD = vec3(0.105, 0.185, 0.198);
const vec3 LIP = vec3(0.3, 0.52, 0.53);
const vec3 MOTE = vec3(0.6, 0.85, 0.84);

// Fine marks of long use: short bent scratches, one in some of the cells of a grid.
float scratches(vec2 q, float aa) {
	vec2 cell = floor(q / 230.0);
	vec2 at = q - (cell + 0.25 + 0.5 * vec2(hash(cell + 3.0), hash(cell + 17.0))) * 230.0;
	float turn = 0.5 + 1.3 * hash(cell + 29.0);
	vec2 along = vec2(cos(turn), sin(turn));
	float way = dot(at, along);
	float reach = 24.0 + 46.0 * hash(cell + 41.0);
	float off = dot(at, vec2(-along.y, along.x)) + way * way * 0.004 * (hash(cell + 53.0) - 0.5);
	return step(0.62, hash(cell + 67.0)) * line(off, 0.8, aa) * (1.0 - smoothstep(0.3, 1.0, abs(way) / reach));
}

// The distance to the edge of the table along its surface. Negative means inside.
float to_edge(vec2 q, float far, float extra) {
	return max(max(left_side - extra * 0.5 - q.x, q.x - right_side - extra * 1.5), far - q.y);
}

void fragment() {
	float shown = min(COLOR.a * gain, 1.0);
	// Stage pixels from the center of the screen: x is -960..960, y is -540..540.
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001);
	// On the surface of the table, with y towards the player.
	vec2 q = on_plane(p, 0.0) * vec2(1.0, -1.0) + vec2(0.0, FOCAL);
	float far = FOCAL - on_plane(vec2(0.0, far_edge), 0.0).y;

	vec2 lamp = q - MIDDLE;
	q.x += csui_pan;
	float extra = two_halves ? csui_extension : 0.0;
	float side = max(left_side - extra * 0.5 - q.x, q.x - right_side - extra * 1.5);
	float edge = to_edge(q, far, extra);
	float edge_aa = max(fwidth(edge), 0.001);

	// Old suede: strokes in one direction, worn patches that catch the light, and darker ones.
	vec3 cloth = CLOTH * (0.9 + 0.2 * brushed(q));
	float worn = dabbed(q * 0.0042);
	cloth = mix(cloth, SMOKE, 0.26 * smoothstep(0.46, 0.8, worn) + 0.05 * smoothstep(0.6, 0.64, worn + 0.06 * brushed(q * 0.5)));
	cloth *= 1.0 - 0.18 * smoothstep(0.46, 0.8, dabbed(q * 0.0031 + 40.0));
	cloth = mix(cloth, INK, 0.3 * scratches(q, max(fwidth(q.x), 0.001)));
	cloth = mix(cloth, SMOKE, 0.22 * scratches(q + 610.0, max(fwidth(q.x), 0.001)));
	// A lamp hangs over what the player looks at.
	float light = 1.12 - 0.7 * smoothstep(0.1, 1.25, length(lamp / vec2(1250.0, 1250.0)));
	cloth *= light;

	// A rim of dark wood with a soft bevel, and its shadow on the cloth.
	float rim = smoothstep(-60.0 - edge_aa, -60.0 + edge_aa, edge);
	cloth *= 1.0 - 0.2 * smoothstep(-104.0, -60.0, edge);
	cloth *= 1.0 - shadow(-60.0 - to_edge(from_lamp(q, RIM), far, extra), RIM);
	float along = q.y - far < abs(side) ? q.x : q.y;
	vec2 board = vec2(along * 0.012, edge * 0.22);
	vec3 wood = WOOD * light * (0.72 + 0.4 * soft_noise(board) + 0.3 * soft_noise(board * vec2(3.0, 2.6) + 9.0));
	wood = mix(wood, SMOKE * light, 0.2 * (1.0 - smoothstep(0.0, 9.0, edge + 60.0)));
	cloth = mix(cloth, wood, rim);
	cloth = mix(cloth, INK, 0.75 * line(edge + 61.0, 1.8, edge_aa));
	// Lamplight catches the round lip, behind which the table ends.
	cloth = mix(cloth, LIP * (0.45 + 0.65 * light), 0.85 * smoothstep(-13.0, -4.0, edge));

	// The room behind keeps a hint of the place the fight happens in.
	float dim = 0.42 + 0.5 * smoothstep(0.15, 1.1, length((p - vec2(0.0, -60.0)) / vec2(1050.0, 560.0)));
	dim = mix(dim, 0.95, smoothstep(far_edge - 134.0, far_edge, p.y) * 0.7);

	float table = smoothstep(far_edge - aa, far_edge + aa, p.y) * (1.0 - smoothstep(-edge_aa, edge_aa, side));
	vec3 color = mix(ROOM, cloth, table);
	float alpha = mix(mix(0.5 * smoothstep(far_edge - 46.0, far_edge, p.y), dim, room), 1.0, table);
	// Past the table's sides there is little more than its shadow.
	alpha = max(alpha, 0.92 * smoothstep(far_edge - aa, far_edge + aa, p.y));

	// Dust in the lamplight.
	vec2 cell = floor(p / 46.0);
	vec2 offset = vec2(hash(cell), hash(cell + 19.0)) * 36.0 + 5.0;
	float mote = length(p - cell * 46.0 - offset);
	float chance = step(0.86, hash(cell + 71.0));
	color += MOTE * chance * max(table, room) * 0.3 * (1.0 - smoothstep(0.5, 2.2, mote)) * (1.0 - smoothstep(300.0, 900.0, length(p)));

	COLOR = vec4(color, alpha * shown);
}
