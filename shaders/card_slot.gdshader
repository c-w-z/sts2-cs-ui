shader_type canvas_item;

#include "table_view.gdshaderinc"

// The window of a verb: a dark panel parallel to the table, with a title line and one card slot.
// Matches CardSlots.
uniform vec2 size = vec2(320.0, 400.0);
// The middle of the window, in stage pixels.
uniform vec2 center;
uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);

const float SCALE = 1.2;
const vec2 PANEL = vec2(103.0, 160.0);
const vec2 SLOT = vec2(83.0, 126.5);
const vec2 SLOT_CENTER = vec2(0.0, 18.0);
const vec2 ICON_CENTER = vec2(-94.0, -148.0);
const float ICON = 21.0;

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size + center;
	float aa = max(fwidth(p.x), 0.001) / SCALE;
	vec2 w = on_window(p, center) / SCALE;
	vec4 result = vec4(0.0);

	// The shadow falls on the table a little further down.
	vec2 s = on_window(p - vec2(8.0, 16.0), center) / SCALE;
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-8.0, 12.0, box(s, PANEL, 8.0))));

	float panel = box(w, PANEL, 7.0);
	over(result, mix(NIGHT * 1.9, NIGHT * 0.9, w.y / PANEL.y * 0.5 + 0.5), 0.95 * fill(panel, aa));
	over(result, vec3(0.0), 0.4 * fill(panel, aa) * (1.0 - smoothstep(-PANEL.y + 37.0, -PANEL.y + 39.0, w.y)));
	over(result, GLOW, 0.22 * line(panel + 1.0, 0.9, aa));
	float title = line(w.y + PANEL.y - 38.0, 0.9, aa) * step(-62.0, w.x) * step(w.x, PANEL.x - 12.0);
	over(result, GLOW * vec3(0.75, 0.9, 0.92), 0.8 * title);

	// The slot is a black hole with a lit edge.
	float slot = box(w - SLOT_CENTER, SLOT, 7.0);
	over(result, GLOW, 0.35 * exp(-max(slot, 0.0) * 0.3) * fill(panel, aa));
	over(result, vec3(0.004, 0.008, 0.012), fill(slot, aa));
	over(result, GLOW, line(slot, 1.3, aa));

	// The verb's tile hangs over the corner.
	vec2 i = w - ICON_CENTER;
	float icon = max(abs(i.x), abs(i.y));
	float sector = (fract(atan(i.y, i.x) / TAU * 16.0) - 0.5) * TAU / 16.0;
	float ray = step(13.0, icon) * fill(abs(sector * length(i)) - 1.1 * clamp((icon - 13.0) / 4.0, 0.0, 1.0), aa);
	vec3 tile = mix(flat_color.rgb, INK, max(ray, 1.0 - fill(icon - ICON + 3.5, aa)));
	over(result, tile, fill(icon - ICON, aa));

	COLOR = result * modulate_color;
}
