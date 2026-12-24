shader_type canvas_item;

uniform vec4 flat_color : source_color = vec4(0.08, 0.76, 0.82, 1.0);

// Matches the portrait node size set in CardPatches.
const vec2 SIZE = vec2(294.0, 155.0);
const vec3 INK = vec3(0.03, 0.05, 0.065);
const vec3 PAPER = vec3(0.98, 0.96, 0.88);

varying vec2 local;

void vertex() {
	local = VERTEX;
}

float cut(float light, float level, float aa) {
	return smoothstep(level - aa, level + aa, light);
}

void fragment() {
	vec4 source = COLOR;
	// Max channel counts saturated paint as light, so bright shapes stand out from the shadows.
	float light = mix(dot(source.rgb, vec3(0.299, 0.587, 0.114)), max(source.r, max(source.g, source.b)), 0.35);

	float aa = max(fwidth(light), 0.012);

	// Diagonal hatching breaks up the edges between tones.
	float hatch = abs(fract((local.x + local.y) / 5.5) - 0.5) * 2.0 - 0.5;
	float hatched = light + hatch * 0.13;

	// Screen print: ink, a shaded flat, the flat color, bare paper.
	vec3 print = mix(INK, flat_color.rgb * vec3(0.5, 0.48, 0.56), cut(light, 0.2, aa));
	print = mix(print, flat_color.rgb, cut(hatched, 0.36, aa + 0.02));
	print = mix(print, PAPER, cut(light, 0.76, aa));

	// Round the two top corners with the card.
	vec2 q = vec2(abs(local.x - SIZE.x * 0.5) - SIZE.x * 0.5 + 7.0, 7.0 - local.y);
	float corner = length(max(q, 0.0)) - 7.0;
	COLOR = vec4(print, source.a * (1.0 - smoothstep(-0.5, 0.5, corner)));
}
