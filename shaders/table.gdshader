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

// How much of the dark room is behind the far edge. Without it there is a painting, on which the edge casts a shadow.
uniform float room = 1.0;

// The middle of the second half, which has a chart of its own. Matches TablePan.
const float STATION = 2150.0;

// The middle of the visible part of the table, on its surface.
const vec2 MIDDLE = vec2(0.0, -230.0);

const vec3 ROOM = vec3(0.03, 0.09, 0.1);
const vec3 CLOTH = vec3(0.105, 0.27, 0.27);
const vec3 SMOKE = vec3(0.22, 0.44, 0.43);
const vec3 WOOD = vec3(0.17, 0.165, 0.135);
const vec3 INLAY = vec3(0.55, 0.47, 0.3);
const vec3 MOTE = vec3(0.6, 0.85, 0.84);

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float cloud(vec2 p) {
	return noise(p) * 0.55 + noise(p * 2.1 + 7.0) * 0.3 + noise(p * 4.3 + 3.0) * 0.15;
}

// A star chart inlaid in the cloth: rings, spokes and small stations.
float chart(vec2 q) {
	float radius = length(q);
	float aa = max(fwidth(radius), 0.001);
	float turn = fract(atan(q.x, -q.y) / TAU + 1.0);

	float mark = max(line(radius - 640.0, 1.6, aa), line(radius - 624.0, 0.7, aa));
	mark = max(mark, line(radius - 440.0, 1.0, aa) * step(0.4, fract(turn * 72.0)));
	mark = max(mark, line(radius - 230.0, 1.2, aa));

	float sector = floor(turn * 12.0 + 0.5);
	float spoke_angle = sector / 12.0 * TAU;
	vec2 spoke = vec2(sin(spoke_angle), -cos(spoke_angle));
	float across = abs(dot(q, vec2(-spoke.y, spoke.x)));
	mark = max(mark, line(across, 0.9, aa) * step(230.0, radius) * step(radius, 624.0));

	// Stations alternate between the middle and outer rings.
	float station_radius = mod(sector, 2.0) < 0.5 ? 440.0 : 540.0;
	float station = length(q - spoke * station_radius);
	mark *= smoothstep(15.0 - aa, 15.0 + aa, station);
	mark = max(mark, max(line(station - 15.0, 1.1, aa), 1.0 - smoothstep(4.0 - aa, 4.0 + aa, station)));

	// Two wandering paths, as off-center circles.
	mark = max(mark, 0.7 * line(length(q - vec2(250.0, -120.0)) - 330.0, 0.9, aa) * step(radius, 624.0));
	mark = max(mark, 0.7 * line(length(q - vec2(-280.0, 90.0)) - 300.0, 0.9, aa) * step(radius, 624.0));
	return mark;
}

void fragment() {
	float shown = min(COLOR.a * gain, 1.0);
	// Stage pixels from the center of the screen: x is -960..960, y is -540..540.
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001);
	// On the surface of the table, with y towards the player.
	vec2 q = on_plane(p, 0.0) * vec2(1.0, -1.0) + vec2(0.0, FOCAL);
	float far = FOCAL - on_plane(vec2(0.0, far_edge), 0.0).y;

	// Distance to the table's edge along its surface. Negative means inside.
	vec2 lamp = q - MIDDLE;
	q.x += csui_pan;
	float side = max(left_side - q.x, q.x - right_side);
	float edge = max(side, far - q.y);
	float edge_aa = max(fwidth(edge), 0.001);

	vec3 cloth = CLOTH * (0.9 + 0.14 * noise(q * vec2(0.6, 0.3)));
	cloth = mix(cloth, SMOKE, 0.5 * smoothstep(0.5, 0.85, cloud(q * 0.0035)));
	cloth *= 1.0 - 0.22 * smoothstep(0.55, 0.8, cloud(q * 0.006 + 40.0));
	cloth = mix(cloth, BRONZE, 0.45 * chart(q - MIDDLE - vec2(q.x > STATION * 0.5 ? STATION : 0.0, 0.0)));
	// A lamp hangs over what the player looks at.
	float light = 1.12 - 0.7 * smoothstep(0.1, 1.25, length(lamp / vec2(1250.0, 1000.0)));
	cloth *= light;

	// A raised rim of dark wood between two inlaid lines, then an engraved line further in.
	float rim = smoothstep(-60.0 - edge_aa, -60.0 + edge_aa, edge);
	cloth *= 1.0 - 0.35 * smoothstep(-96.0, -60.0, edge);
	cloth = mix(cloth, WOOD * light * (0.85 + 0.3 * noise(q * vec2(0.02, 0.3))), rim);
	cloth = mix(cloth, INLAY * light, 0.85 * line(edge + 60.0, 2.2, edge_aa));
	cloth = mix(cloth, INLAY * light, 0.7 * line(edge + 5.0, 2.4, edge_aa));
	cloth = mix(cloth, SMOKE * 0.9, 0.3 * line(edge + 112.0, 1.5, edge_aa));
	// Lamplight catches the far lip.
	cloth = mix(cloth, SMOKE, 0.75 * light * line(p.y - far_edge - 1.5, 1.5, aa) * step(side, 0.0));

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
