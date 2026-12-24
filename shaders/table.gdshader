shader_type canvas_item;

uniform vec2 size = vec2(3200.0, 1600.0);
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;

const vec3 FELT = vec3(0.062, 0.135, 0.135);
const vec3 SHADE = vec3(0.02, 0.035, 0.045);
const vec3 HAZE = vec3(0.42, 0.5, 0.45);
const vec3 GOLD = vec3(0.79, 0.64, 0.36);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float line(float d, float half_width, float aa) {
	return 1.0 - smoothstep(half_width - aa, half_width + aa, abs(d));
}

void fragment() {
	// Stage pixels from the center of the screen: x is -960..960, y is -540..540.
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001);

	// Upper half: the vanilla scene reduced to the table's palette.
	vec3 scene = texture(screen, SCREEN_UV).rgb;
	float light = dot(scene, vec3(0.299, 0.587, 0.114));
	vec3 color = mix(mix(SHADE, HAZE, light), scene, 0.18) * 0.75;

	// Lower half: felt with a faint inlaid circle, squashed as if seen at an angle.
	vec3 felt = FELT * (0.82 + 0.22 * noise(p * vec2(0.35, 0.9)) + 0.22 * noise(p * 0.012));
	vec2 q = (p - vec2(0.0, 330.0)) * vec2(1.0, 2.6);
	float radius = length(q);
	float ring = max(line(radius - 640.0, 2.0, aa * 2.0), line(radius - 610.0, 0.8, aa * 2.0));
	ring = max(ring, line(radius - 400.0, 1.2, aa * 2.0));
	float spoke = (fract(atan(q.y, q.x) / TAU * 24.0 + 0.5) - 0.5) * TAU / 24.0 * radius;
	ring = max(ring, line(spoke, 1.2, aa * 2.0) * step(610.0, radius) * step(radius, 640.0));
	felt = mix(felt, GOLD, ring * 0.22);

	color = mix(color, felt, smoothstep(20.0, 190.0, p.y));
	color *= 1.0 - 0.55 * smoothstep(0.55, 1.25, length(p / vec2(960.0, 640.0)));
	COLOR = vec4(color, 1.0);
}
