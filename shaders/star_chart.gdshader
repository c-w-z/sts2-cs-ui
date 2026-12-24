shader_type canvas_item;

#include "table_view.gdshaderinc"

// A chart of the night that faces the player: wheels of thin bronze lines in front of a few stars. Both follow the
// timeline when it is dragged, the stars more slowly.
uniform vec2 size = vec2(1920.0, 1080.0);
// How far the timeline is moved, in pixels.
uniform float moved = 0.0;
// The line that the eras stand on, from the top of the screen.
uniform float base = 857.0;

const vec3 SKY = vec3(0.135, 0.082, 0.098);
const vec3 DEEP = vec3(0.055, 0.036, 0.052);
const float PITCH = 1900.0;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

// Rings and twelve spokes with small stations.
float wheel(vec2 q, float aa) {
	float r = length(q);
	float turn = fract(atan(q.x, -q.y) / TAU + 1.0);
	float mark = max(line(r - 760.0, 1.5, aa), line(r - 742.0, 0.7, aa));
	mark = max(mark, line(r - 520.0, 0.9, aa) * step(0.45, fract(turn * 90.0)));
	mark = max(mark, line(r - 280.0, 1.1, aa));
	mark = max(mark, line(r - 1010.0, 0.9, aa) * step(0.45, fract(turn * 150.0)));
	float sector = floor(turn * 12.0 + 0.5);
	float angle = sector / 12.0 * TAU;
	vec2 spoke = vec2(sin(angle), -cos(angle));
	mark = max(mark, line(dot(q, vec2(-spoke.y, spoke.x)), 0.9, aa) * step(280.0, r) * step(r, 1010.0));
	float place = length(q - spoke * (mod(sector, 2.0) < 0.5 ? 520.0 : 640.0));
	mark *= smoothstep(13.0 - aa, 13.0 + aa, place);
	return max(mark, max(line(place - 13.0, 1.0, aa), fill(place - 3.5, aa)));
}

vec3 stars(vec2 q, float cell_size, float seed) {
	vec2 cell = floor(q / cell_size);
	float dice = hash(cell + seed);
	vec2 at = (vec2(hash(cell + seed + 17.0), hash(cell + seed + 43.0)) * 0.8 + 0.1) * cell_size;
	float d = length(q - cell * cell_size - at);
	float bright = step(0.62, dice);
	vec3 paint = mix(vec3(1.0, 0.85, 0.62), vec3(0.72, 0.82, 1.0), hash(cell + seed + 71.0));
	float radius = 0.9 + 1.3 * fract(dice * 37.0);
	return paint * bright * (fill(d - radius, 0.8) * 0.75 + 0.22 * exp(-d / 5.0));
}

void fragment() {
	vec2 p = UV * size;
	float aa = max(fwidth(p.x), 0.001);
	float y = p.y - base;
	vec2 from_middle = (p - size * 0.5) / size;

	vec3 color = mix(SKY, DEEP, smoothstep(0.15, 0.85, length(from_middle)));
	color *= 0.9 + 0.2 * noise(p * vec2(0.9, 0.35));
	vec2 far = vec2(p.x - size.x * 0.5 - moved * 0.25, p.y);
	color += stars(far + 9000.0, 118.0, 5.0) * 0.8;
	color += stars(far + 7000.0, 61.0, 90.0) * 0.28;

	float x = p.x - size.x * 0.5 - moved * 0.5;
	vec2 q = vec2(mod(x + PITCH * 0.5, PITCH) - PITCH * 0.5, y);
	color = mix(color, BRONZE, 0.46 * wheel(q, aa));

	// The ground below the eras is darker, so that their names stay readable.
	color *= 1.0 - 0.35 * smoothstep(0.0, 120.0, y);
	COLOR = vec4(color, 1.0) * COLOR;
}
