shader_type canvas_item;

#include "table_view.gdshaderinc"

// The way from a card to what a controller aims at: beads of light, and a ring around the target. The colors of vanilla
// for enemies and allies are left out. Matches AimLine.
uniform bool is_ring = false;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float aa = max(fwidth(p.x), fwidth(p.y));
	float r = length(p);
	vec4 result = vec4(0.0);
	if (is_ring) {
		float ring = abs(r - 0.7);
		over(result, GLOW, 0.4 * exp(-ring * 16.0) * smoothstep(1.0, 0.86, r));
		over(result, INK, 0.7 * fill(ring - 0.08, aa));
		over(result, GLOW, fill(ring - 0.045, aa));
	} else {
		over(result, GLOW, 0.35 * exp(-max(r - 0.4, 0.0) * 7.0) * smoothstep(1.0, 0.8, r));
		over(result, INK, 0.7 * fill(r - 0.56, aa));
		over(result, GLOW, fill(r - 0.38, aa));
	}
	COLOR = result;
}
