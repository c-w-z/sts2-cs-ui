shader_type canvas_item;

#include "table_view.gdshaderinc"

// A sheet of ivory paper with worn edges and a shadow, for any size. The quad is enlarged to make room for the shadow.
// Different for every sheet, so that the edges differ.
uniform float seed = 0.0;
// 1.0 for an old sheet with stains and larger pieces missing.
uniform float aged = 0.0;

const float MARGIN = 18.0;
const vec3 IVORY = vec3(0.975, 0.96, 0.905);
const vec3 WORN = vec3(0.62, 0.57, 0.45);
const vec3 OLD = vec3(0.925, 0.895, 0.815);
const vec3 STAIN = vec3(0.56, 0.52, 0.42);

varying vec2 at;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = (at + MARGIN) / max(UV, vec2(0.0001)) - 2.0 * MARGIN;
	vec2 q = at - size * 0.5;
	float aa = max(fwidth(at.x), 0.001) * 0.75;

	// Slightly uneven all around, with a few places where a bit of paper is missing.
	vec2 grain = at + 64.0 + vec2(seed * 97.0, seed * 41.0);
	float sheet = box(q, size * 0.5 - 1.0, 2.0);
	sheet += (noise(grain * 0.14) - 0.5) * 2.2;
	sheet += 4.5 * smoothstep(0.86, 1.0, noise(grain * 0.09 + 9.0));
	sheet += aged * (4.0 * (noise(grain * 0.03 + 3.0) - 0.4) + 12.0 * smoothstep(0.74, 0.95, noise(grain * 0.052 + 60.0)));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(-8.0, 10.0, box(q - vec2(4.0, 6.0), size * 0.5, 4.0))));
	vec3 paper = mix(IVORY, OLD, aged) * (0.975 + 0.035 * noise(grain * vec2(0.4, 0.55)));
	if (aged > 0.0) {
		// Stains come in from the border and stay away from the text in the middle.
		float border = smoothstep(150.0, 0.0, -sheet);
		float spot = dabbed(grain * 0.0065) + 0.22 * (dabbed(grain * 0.04) - 0.5);
		paper = mix(paper, STAIN, aged * (0.4 * smoothstep(0.6, 0.76, spot) * border + 0.2 * border * border * border));
	}
	paper = mix(paper, WORN, 0.55 * smoothstep(-1.8, 0.0, sheet));
	over(result, paper, fill(sheet, aa));
	COLOR = result * modulate_color;
}
