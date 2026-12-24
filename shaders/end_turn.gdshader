shader_type canvas_item;

// Driven by NEndTurnButton: 1.5 on hover, 1.0 at rest.
uniform float v = 1.0;

// The node is 512x256 at half scale around a 220x90 button.
const vec2 SIZE = vec2(256.0, 128.0);
const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);

float pill(vec2 p, vec2 half_size) {
	vec2 q = abs(p) - half_size + half_size.y;
	return length(max(q, 0.0)) - half_size.y;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float wobble = sin(p.x * 0.07) * 0.7 + sin(p.x * 0.19 + 2.0) * 0.4;
	float shape = pill(p + vec2(0.0, wobble), vec2(100.0, 29.0));
	float shadow = pill(p - vec2(1.0, 5.0), vec2(101.0, 30.0));

	vec3 color = mix(PAPER, CYAN, clamp((v - 1.0) * 2.0, 0.0, 1.0));
	color *= 1.0 - 0.16 * smoothstep(4.0, 29.0, p.y);
	color *= 1.0 - 0.2 * smoothstep(-3.0, 0.0, shape);

	color = mix(color, BRONZE, 0.8 * (1.0 - smoothstep(0.7 - aa, 0.7 + aa, abs(shape + 4.5))));

	float body = 1.0 - smoothstep(-aa, aa, shape);
	float alpha = max(body, 0.5 * (1.0 - smoothstep(-3.0, 6.0, shadow)));
	COLOR = vec4(color * body, alpha) * modulate_color;
}
