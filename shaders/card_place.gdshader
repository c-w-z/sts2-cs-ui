shader_type canvas_item;

#include "table_view.gdshaderinc"

// A place on the table where a card can lie, for any size: a thin pale outline that fades towards one side.

varying vec2 at;

void vertex() {
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 size = at / max(UV, vec2(0.0001));
	float aa = max(fwidth(at.x), 0.001) * 0.75;
	float edge = box(at - size * 0.5, size * 0.5 - 1.5, 3.0);
	vec4 result = vec4(0.0);
	over(result, INK, 0.28 * fill(edge, aa));
	over(result, GLOW * vec3(0.55, 0.8, 0.84), mix(0.75, 0.15, UV.x) * line(edge + 1.0, 0.9, aa));
	COLOR = result * modulate_color;
}
