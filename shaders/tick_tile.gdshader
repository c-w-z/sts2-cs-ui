shader_type canvas_item;

#include "table_view.gdshaderinc"

// A tickbox: the black slot of a verb window while it is empty, and an aspect tile with an ink tick once something lies
// in it. Both images of the box share one material, so the texture tells them apart: white is ticked, gray is empty. Set by Tickboxes.

// Vanilla animates this: above 1.0 on hover and below it while pressed.
uniform float v = 1.0;

const float SIZE = 64.0;
const float HALF = 23.0;
const vec3 CYAN = vec3(0.13, 0.76, 0.82);
const float RAYS = 20.0;

// How far a point is outside of a brush stroke that gets thinner from one end to the other.
float stroke(vec2 p, vec2 from, vec2 to, float first, float last) {
	vec2 way = to - from;
	float along = clamp(dot(p - from, way) / dot(way, way), 0.0, 1.0);
	return length(p - from - way * along) - mix(first, last, along);
}

void fragment() {
	// COLOR already contains the texture.
	float shade = texture(TEXTURE, vec2(0.5)).r;
	vec4 modulate_color = vec4(COLOR.rgb / shade, COLOR.a);
	bool ticked = shade > 0.75;
	vec2 p = (UV - 0.5) * SIZE;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float hover = clamp((v - 1.0) * 5.0, 0.0, 1.0);
	float press = clamp((1.0 - v) * 5.0, 0.0, 1.0);
	float tile = box(p, vec2(HALF), 5.0);
	vec4 result = vec4(0.0);

	over(result, GLOW, (0.18 + 0.6 * hover) * exp(-max(tile, 0.0) * 0.45) * smoothstep(9.0, 5.0, tile));
	over(result, INK, fill(tile, aa));
	if (ticked) {
		float reach = 1.5 + 3.0 * hash(vec2(floor((atan(p.y, p.x) / TAU + 0.5) * RAYS), 5.0));
		float across = abs(fract((atan(p.y, p.x) / TAU + 0.5) * RAYS) - 0.5) * TAU / RAYS * length(p);
		float ray = fill(across - 0.8, aa) * step(HALF - 4.0 - reach, max(abs(p.x), abs(p.y)));
		vec3 paint = mix(CYAN, vec3(0.62, 0.93, 0.94), 0.55 * hover) * (1.0 - 0.3 * press);
		over(result, paint, fill(box(p, vec2(HALF - 3.5), 2.0), aa));
		over(result, INK, ray * fill(box(p, vec2(HALF - 3.5), 2.0), aa));
		float mark = min(stroke(p, vec2(-10.0, 0.5), vec2(-3.5, 9.0), 1.6, 3.0), stroke(p, vec2(-3.5, 9.0), vec2(11.0, -10.0), 3.0, 1.3));
		over(result, INK, fill(mark, aa));
	} else {
		over(result, GLOW, 0.16 * hover * fill(tile + 3.0, aa));
		over(result, GLOW, (0.75 + 0.25 * hover) * (1.0 - 0.4 * press) * line(tile + 1.2, 1.0, aa));
	}
	COLOR = result * modulate_color;
}
