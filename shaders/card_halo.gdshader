shader_type canvas_item;

// The light around a card that somebody chose. The quad is the card, enlarged to make room for the light.
uniform vec2 size = vec2(100.0, 146.0);
// How much of the halo belongs to the player, and how much to other players, who have a bronze line.
uniform float own = 1.0;
uniform float others = 0.0;

#include "table_view.gdshaderinc"

const float MARGIN = 24.0;
const float BORDER = 7.0;

varying vec2 at;

void vertex() {
	VERTEX += (UV - 0.5) * 2.0 * MARGIN;
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	float aa = max(fwidth(at.x), fwidth(at.y)) * 0.75;
	float card = box(at - size * 0.5, size * 0.5, 5.0);
	vec4 result = vec4(0.0);
	over(result, GLOW * vec3(0.62, 1.0, 1.0), own * 0.8 * (1.0 - smoothstep(BORDER - 2.0, MARGIN - 1.0, card)));
	over(result, INK, others * fill(card - BORDER - 6.0, aa));
	over(result, BRONZE * 1.6, others * fill(card - BORDER - 4.0, aa));
	COLOR = result * modulate_color;
}
