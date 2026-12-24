shader_type canvas_item;

#include "table_view.gdshaderinc"

// The handle of a slider: a bead of light in a black ring, like the beads around a verb.
uniform float lit = 0.0;

const float SIZE = 64.0;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * SIZE;
	float r = length(p);
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	vec4 result = vec4(0.0);
	over(result, GLOW, (0.3 + 0.45 * lit) * exp(-max(r - 13.0, 0.0) * 0.22) * smoothstep(31.0, 20.0, r));
	over(result, INK, fill(r - 13.5, aa));
	over(result, GLOW, line(r - 12.0, 0.9, aa));
	over(result, GLOW, 0.5 * exp(-max(r - 4.5, 0.0) * 0.55) * fill(r - 12.0, aa));
	over(result, vec3(0.94, 1.0, 1.0), fill(r - 5.0 - 1.2 * lit, aa));
	COLOR = result * modulate_color;
}
