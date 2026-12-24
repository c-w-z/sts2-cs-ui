shader_type canvas_item;

#include "table_view.gdshaderinc"

// The tile behind the icon of an aspect: a flat color in a thick ink border. Matches Aspects.Pattern.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
// 0: plain, 1: a circle, 2: rays from the border.
uniform int pattern = 0;

const float HALF = 20.0;
const float COLOR_HALF = 16.6;
const float RAYS = 20.0;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * HALF * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75;
	vec3 paint = flat_color.rgb;
	float r = length(p);

	if (pattern == 1) {
		paint = mix(paint * 0.78, paint, fill(r - 15.4, aa));
		paint = mix(paint, INK, line(r - 15.4, 0.8, aa));
	} else if (pattern == 2) {
		float turn = (atan(p.y, p.x) / TAU + 0.5) * RAYS;
		float reach = 1.5 + 4.0 * hash(vec2(floor(turn), 5.0));
		float across = abs(fract(turn) - 0.5) * TAU / RAYS * r;
		float ray = fill(across - 0.75, aa) * fill(COLOR_HALF - reach - max(abs(p.x), abs(p.y)), aa);
		paint = mix(paint, INK, ray);
	}

	paint = mix(INK, paint, fill(box(p, vec2(COLOR_HALF), 1.5), aa));
	COLOR = vec4(paint, fill(box(p, vec2(HALF - 0.5), 4.0), aa)) * modulate_color;
}
