shader_type canvas_item;

uniform vec4 ground : source_color = vec4(0.18, 0.43, 0.45, 1.0);
uniform vec4 trim : source_color = vec4(0.64, 0.6, 0.52, 1.0);

const vec2 SIZE = vec2(300.0, 422.0);
const vec3 INK = vec3(0.055, 0.05, 0.05);

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

float line(float d, float half_width, float aa) {
	return 1.0 - smoothstep(half_width - aa, half_width + aa, abs(d));
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);

	float card = box(p, vec2(147.0, 208.0), 8.0);
	float window = box(p - vec2(0.0, -65.0), vec2(138.0, 84.0), 2.0);
	float title = box(p - vec2(0.0, -176.0), vec2(138.0, 23.0), 2.0);
	float text = box(p - vec2(0.0, 111.0), vec2(138.0, 87.0), 2.0);

	vec3 color = ground.rgb * mix(1.05, 0.7, UV.y);
	color *= 0.95 + 0.1 * hash(floor(p * 0.75));

	// Dark plates keep the cream vanilla text readable.
	color = mix(color, INK + ground.rgb * 0.1, 1.0 - smoothstep(-aa, aa, title));
	color = mix(color, INK + ground.rgb * 0.17, 1.0 - smoothstep(-aa, aa, text));

	float hairline = max(line(window - 1.0, 1.0, aa), line(text, 0.8, aa));
	hairline = max(hairline, line(title, 0.8, aa));
	color = mix(color, trim.rgb * 0.8, hairline * 0.85);

	// Diamonds on the lower corners of the text plate.
	vec2 corner = abs(vec2(abs(p.x) - 138.0, p.y - 198.0));
	float diamond = corner.x + corner.y - 6.0;
	color = mix(color, trim.rgb, 1.0 - smoothstep(-aa, aa, diamond));

	color = mix(color, trim.rgb, line(card + 4.0, 1.3, aa));
	color = mix(color, INK, smoothstep(-2.5 - aa, -2.5 + aa, card));

	float alpha = 1.0 - smoothstep(-aa, aa, card);
	alpha *= smoothstep(-aa, aa, window);
	COLOR = vec4(color, alpha) * modulate_color;
}
