shader_type canvas_item;

#include "table_view.gdshaderinc"

// The stone tray at the near edge of the table that holds the hand. It leans towards the player like the cards in it.
// Matches HandTray.
uniform vec2 size = vec2(1200.0, 340.0);
// Half the width of the tray at its middle.
uniform float reach = 500.0;

const float MARGIN = 40.0;
const float FRAME = 15.0;
// The row where the tray has its nominal width.
const vec2 MIDDLE = vec2(0.0, 170.0);

void fragment() {
	vec4 modulate_color = COLOR;
	// The tray goes on below the screen, so only its top edge and sides show.
	vec2 p = vec2((UV.x - 0.5) * size.x, UV.y * size.y - MARGIN);
	float aa = max(fwidth(p.x), 0.001);
	vec2 extent = vec2(reach, 400.0);
	vec2 w = on_window(p, MIDDLE);
	vec2 local = vec2(w.x, p.y - extent.y);
	vec4 result = vec4(0.0);

	float block = box(local, extent, 6.0);
	vec2 cast_from = vec2(on_window(p - vec2(0.0, 6.0), MIDDLE).x, p.y - 6.0 - extent.y);
	over(result, vec3(0.0), 0.55 * (1.0 - smoothstep(-6.0, 26.0, box(cast_from, extent, 14.0))));

	vec2 inset = extent - abs(local);
	float facing = inset.y < inset.x ? 1.5 : (w.x < 0.0 ? 1.15 : 0.85);
	vec3 stone = STONE * facing * (0.92 + 0.16 * hash(floor(w * 0.5)));
	stone = mix(stone, STONE * 2.1, 0.6 * line(block + 1.5, 1.5, aa));
	over(result, stone, fill(block, aa));

	float well = box(local, extent - FRAME, 3.0);
	vec3 floor_color = NIGHT * mix(0.75, 0.45, clamp(p.y / 200.0, 0.0, 1.0));
	floor_color = mix(floor_color, BRONZE, 0.35 * line(well + 9.0, 0.9, aa));
	over(result, floor_color, fill(well, aa));
	over(result, INK, line(well, 2.2, aa));

	COLOR = result * modulate_color;
}
