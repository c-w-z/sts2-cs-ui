shader_type canvas_item;

uniform vec2 size = vec2(3200.0, 1600.0);

// Creatures are drawn from the side with their feet at FEET, so the table is seen from just above their heads.
// All in stage pixels from the center of the screen.
const float HORIZON = -300.0;
const float FAR_EDGE = 14.0;
const float FEET = 200.0;
const float FOCAL = 1400.0;
const float HALF_WIDTH = 1290.0;

const vec3 ROOM = vec3(0.03, 0.09, 0.1);
const vec3 CLOTH = vec3(0.105, 0.27, 0.27);
const vec3 SMOKE = vec3(0.22, 0.44, 0.43);
const vec3 MOTE = vec3(0.6, 0.85, 0.84);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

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

float line(float d, float half_width, float aa) {
	return 1.0 - smoothstep(half_width - aa, half_width + aa, abs(d));
}

// The point of the table seen at a screen position. At the feet line, one unit is one pixel across.
vec2 on_table(vec2 p) {
	float drop = max(p.y - HORIZON, 1.0);
	return vec2(p.x, -FOCAL) * (FEET - HORIZON) / drop + vec2(0.0, FOCAL);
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
	// Stage pixels from the center of the screen: x is -960..960, y is -540..540.
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001);
	vec2 q = on_table(p);
	float far = on_table(vec2(0.0, FAR_EDGE)).y;

	// Distance to the table's edge along its surface. Negative means inside.
	float side = abs(q.x) - HALF_WIDTH;
	float edge = max(side, far - q.y);
	float edge_aa = max(fwidth(edge), 0.001);

	vec3 cloth = CLOTH * (0.9 + 0.14 * noise(q * vec2(0.6, 0.3)));
	cloth = mix(cloth, SMOKE, 0.5 * smoothstep(0.5, 0.85, cloud(q * 0.0035)));
	cloth *= 1.0 - 0.22 * smoothstep(0.55, 0.8, cloud(q * 0.006 + 40.0));
	cloth = mix(cloth, BRONZE, 0.5 * chart((q - vec2(0.0, -20.0)) * 0.95));
	// A lamp hangs over the middle of the table.
	float light = 1.12 - 0.75 * smoothstep(0.1, 1.25, length(q / vec2(1250.0, 900.0)));
	cloth *= light;

	// Raised rim, then an engraved line further in.
	cloth *= mix(1.0, 0.6, smoothstep(-60.0 - edge_aa, -60.0 + edge_aa, edge));
	cloth = mix(cloth, SMOKE * 0.8, 0.6 * line(edge + 62.0, 2.0, edge_aa));
	cloth = mix(cloth, SMOKE * 0.9, 0.3 * line(edge + 112.0, 1.5, edge_aa));
	// Lamplight catches the far lip.
	cloth = mix(cloth, SMOKE, 0.75 * light * line(p.y - FAR_EDGE - 1.5, 1.5, aa) * step(side, 0.0));

	// The room behind keeps a hint of the place the fight happens in.
	float dim = 0.42 + 0.5 * smoothstep(0.15, 1.1, length((p - vec2(0.0, -60.0)) / vec2(1050.0, 560.0)));
	dim = mix(dim, 0.95, smoothstep(-120.0, FAR_EDGE, p.y) * 0.7);

	float table = smoothstep(FAR_EDGE - aa, FAR_EDGE + aa, p.y) * (1.0 - smoothstep(-edge_aa, edge_aa, side));
	vec3 color = mix(ROOM, cloth, table);
	float alpha = mix(dim, 1.0, table);
	// Below the horizon there is no room to see past the table's sides, only its shadow.
	alpha = max(alpha, smoothstep(FAR_EDGE - aa, FAR_EDGE + aa, p.y));

	// Dust in the lamplight.
	vec2 cell = floor(p / 46.0);
	vec2 offset = vec2(hash(cell), hash(cell + 19.0)) * 36.0 + 5.0;
	float mote = length(p - cell * 46.0 - offset);
	float chance = step(0.86, hash(cell + 71.0));
	color += MOTE * chance * 0.3 * (1.0 - smoothstep(0.5, 2.2, mote)) * (1.0 - smoothstep(300.0, 900.0, length(p)));

	COLOR = vec4(color, alpha);
}
