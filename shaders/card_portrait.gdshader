shader_type canvas_item;

uniform vec4 tint : source_color = vec4(0.3, 0.55, 0.57, 1.0);
uniform float strength : hint_range(0.0, 1.0) = 0.72;

const vec3 INK = vec3(0.05, 0.045, 0.05);
const vec3 PAPER = vec3(0.93, 0.87, 0.73);
const float STEPS = 5.0;

void fragment() {
	vec4 source = COLOR;
	float light = smoothstep(0.04, 0.85, dot(source.rgb, vec3(0.299, 0.587, 0.114)));

	// Soft posterize: flat areas like a print, without hard banding.
	float scaled = light * STEPS;
	float band = (floor(scaled) + smoothstep(0.35, 0.65, fract(scaled))) / STEPS;

	vec3 print = mix(INK, tint.rgb, smoothstep(0.0, 0.5, band));
	print = mix(print, PAPER, smoothstep(0.5, 1.0, band));
	COLOR = vec4(mix(source.rgb, print, strength), source.a);
}
