shader_type canvas_item;

#include "table_view.gdshaderinc"

// The sun of the day on the tile of a window: bare paper with thick ink outlines, like the other drawings on tiles.
const float INKED = 0.055;
const float RAYS = 8.0;
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	float r = length(p);
	float disc = r - 0.4;
	// Every ray is a wedge that gets narrower to the outside.
	float across = abs(fract(atan(p.y, p.x) / TAU * RAYS) - 0.5) * TAU / RAYS * r;
	float ray = max(across - 0.17 * (0.98 - r) / 0.44, 0.56 - r);
	float shape = min(disc, ray);
	vec4 result = vec4(0.0);
	over(result, INK, fill(shape - INKED, aa));
	over(result, PAPER, fill(shape, aa));
	over(result, INK, line(r - 0.2, 0.035, aa));
	COLOR = result * modulate_color;
}
