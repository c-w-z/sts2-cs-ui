shader_type canvas_item;

// The paper fades from ivory to this towards the bottom.
uniform vec4 tint : source_color = vec4(0.96, 0.94, 0.86, 1.0);

const vec2 SIZE = vec2(300.0, 422.0);
const vec3 IVORY = vec3(0.975, 0.955, 0.885);

float box(vec2 p, vec2 half_size, float radius) {
	vec2 q = abs(p) - half_size + radius;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}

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

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float card = box(p, vec2(149.0, 210.0), 11.0);
	// Matches the portrait node placed by CardPatches.
	float window = box(p - vec2(0.0, -118.0), vec2(141.0, 85.0), 5.0);

	vec3 color = mix(IVORY, tint.rgb, smoothstep(-20.0, 190.0, p.y));
	// A darker band at the foot holds the card type.
	color *= 1.0 - 0.13 * smoothstep(162.0 - aa, 162.0 + aa, p.y);
	color *= 0.975 + 0.04 * noise(p * vec2(0.5, 0.7));
	color *= 1.0 - 0.3 * smoothstep(-2.2, 0.0, card);

	float alpha = (1.0 - smoothstep(-aa, aa, card)) * smoothstep(-aa, aa, window);
	COLOR = vec4(color, alpha) * modulate_color;
}
