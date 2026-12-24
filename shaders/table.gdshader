shader_type canvas_item;

uniform vec2 size = vec2(3200.0, 1600.0);

const vec3 ROOM = vec3(0.028, 0.05, 0.055);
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

// A star chart inlaid in the cloth: rings, spokes and small stations, seen at the table's angle.
float chart(vec2 p) {
	vec2 q = (p - vec2(0.0, 40.0)) * vec2(1.0, 1.7);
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

	// The table is seen at an angle: narrower at the far edge. Negative means inside.
	float half_width = mix(800.0, 960.0, (p.y + 540.0) / 1080.0);
	float edge = max(abs(p.x) - half_width, -486.0 - p.y);

	vec3 room = ROOM * (0.7 + 0.8 * noise(p * vec2(0.004, 0.05)));

	vec3 cloth = CLOTH * (0.9 + 0.14 * noise(p * 0.6));
	cloth = mix(cloth, SMOKE, 0.5 * smoothstep(0.5, 0.85, cloud(p * vec2(0.0035, 0.005))));
	cloth *= 1.0 - 0.22 * smoothstep(0.55, 0.8, cloud(p * 0.006 + 40.0));
	float light = 1.0 - 0.62 * smoothstep(0.15, 1.2, length((p - vec2(0.0, 20.0)) / vec2(1000.0, 640.0)));
	cloth = mix(cloth, BRONZE, 0.42 * chart(p));
	cloth *= light;

	// Raised rim, then an engraved line further in.
	cloth *= mix(1.0, 0.62, smoothstep(-34.0 - aa, -34.0 + aa, edge));
	cloth = mix(cloth, SMOKE * 0.8, 0.6 * line(edge + 35.0, 1.2, aa));
	cloth *= 1.0 - 0.45 * line(edge + 70.0, 2.0, aa);
	cloth = mix(cloth, SMOKE * 0.9, 0.35 * line(edge + 66.0, 0.9, aa));

	// Dust in the lamplight.
	vec2 cell = floor(p / 46.0);
	vec2 offset = vec2(hash(cell), hash(cell + 19.0)) * 36.0 + 5.0;
	float mote = length(p - cell * 46.0 - offset);
	float chance = step(0.86, hash(cell + 71.0));
	cloth += MOTE * chance * 0.4 * light * (1.0 - smoothstep(0.5, 2.2, mote));

	// The table drops a shadow into the room.
	room *= smoothstep(0.0, 46.0, edge) * 0.7 + 0.3;
	COLOR = vec4(mix(cloth, room, smoothstep(-aa, aa, edge)), 1.0);
}
