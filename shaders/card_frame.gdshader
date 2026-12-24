shader_type canvas_item;

// The color of the paper. A pale band runs across it, from the upper left to the lower right.
uniform vec4 tint : source_color = vec4(0.96, 0.94, 0.86, 1.0);
uniform vec4 pale_tint : source_color = vec4(0.975, 0.955, 0.885, 1.0);
// The strip at the foot shows whose card it is.
uniform vec4 foot : source_color = vec4(0.66, 0.64, 0.56, 1.0);
// The type of the card. 0: none, 1: attack, 2: skill, 3: power.
uniform int mark = 0;

const vec2 SIZE = vec2(300.0, 422.0);
const vec3 INK = vec3(0.035, 0.05, 0.07);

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

const float STAMP_SCALE = 1.3;

float stamp(vec2 p) {
	p /= STAMP_SCALE;
	if (mark == 1) { // Sword
		vec2 q = vec2(abs(p.x + p.y), p.y - p.x) * 0.707;
		float blade = max(max(q.x - 3.8, q.y - 6.0), q.x - q.y - 18.0);
		return min(blade, min(box(q - vec2(0, 6), vec2(11, 2.3), 1.0), box(q - vec2(0, 11), vec2(2.4, 6), 1.0)));
	}
	p.x = abs(p.x);
	if (mark == 2) { // Shield
		return max(max(p.x - 12.0, 0.25 * p.x - p.y - 13.0), length(p + vec2(6, 6)) - 20.0);
	}
	p.y = abs(p.y);
	return max(p.x, p.y) + 2.0 * min(p.x, p.y) - 15.0; // Star
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001);
	float card = box(p, vec2(135.0, 210.0), 10.0);
	// Matches the portrait node placed by CardPatches.
	float window = box(p - vec2(0.0, -103.0), vec2(129.0, 101.0), 4.0);

	// From the lower left corner of the text to its upper right one.
	float slant = dot(p - vec2(0.0, 104.0), vec2(0.62, -0.78)) / 165.0;
	float pale = 1.0 - smoothstep(0.05, 0.8, abs(slant - 0.08));
	vec3 color = mix(tint.rgb, pale_tint.rgb, 0.12 + 0.6 * pale);
	color *= 1.0 - 0.08 * smoothstep(0.3, 1.0, slant);
	// The color gathers at the edges.
	color = mix(color, tint.rgb * tint.rgb, 0.45 * exp(min(card, 0.0) / 9.0));
	// Raise the center of the strip clear of the merchant's price tag.
	float strip = p.y - 178.0;
	if (mark != 0) {
		strip = max(strip, 27.0 - length(p - vec2(0, 188)));
	}
	color = mix(color, foot.rgb, smoothstep(-aa, aa, strip));
	if (mark != 0 && strip > 0.0 && abs(p.x) < 25.0) {
		vec3 print_color = dot(foot.rgb, vec3(0.299, 0.587, 0.114)) < 0.45 ? vec3(1.0, 0.97, 0.88) : INK;
		color = mix(color, print_color, 1.0 - smoothstep(-aa, aa, stamp(p - vec2(0, 185)) * STAMP_SCALE));
	}
	color = mix(color, INK, 0.75 * (1.0 - smoothstep(1.0 - aa, 1.0 + aa, abs(strip))));
	color *= 0.975 + 0.04 * noise(p * vec2(0.5, 0.7));
	color *= 1.0 - 0.3 * smoothstep(-2.2, 0.0, card);

	float alpha = (1.0 - smoothstep(-aa, aa, card)) * smoothstep(-aa, aa, window);
	COLOR = vec4(color, alpha) * modulate_color;
}
