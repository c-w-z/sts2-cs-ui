shader_type canvas_item;

// The shield that holds the amount of block: a flat, two-tone print with an ink outline.
const vec3 INK = vec3(0.03, 0.05, 0.065);
const vec3 BRIGHT = vec3(0.3, 0.72, 0.86);
const vec3 DIM = vec3(0.16, 0.5, 0.65);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0;
	float aa = max(fwidth(p.x), 0.001);
	float foot = 0.86 - 0.62 * pow(abs(p.x) / 0.74, 2.2);
	float shield = max(max(abs(p.x) - 0.74, -p.y - 0.78), (p.y - foot) * 0.75);
	vec3 color = p.x < 0.0 ? BRIGHT : DIM;
	color = mix(color, INK, smoothstep(-0.13 - aa, -0.13 + aa, shield));
	COLOR = vec4(color, 1.0 - smoothstep(-aa, aa, shield)) * modulate_color;
}
