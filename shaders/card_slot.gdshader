shader_type canvas_item;

#include "table_view.gdshaderinc"

// The window of a verb: a dark panel raised from the table towards the player, with a title line, a pane for text and
// one card slot. Matches CardSlots.
uniform vec2 size = vec2(640.0, 440.0);
// The middle of the window, in stage pixels.
uniform vec2 center;
uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);

const float LEAN = 0.35;
const float SCALE = 0.8;

const vec2 PANEL = vec2(260.0, 165.0);
const float TITLE_LINE = -125.0;
const vec2 PANE = vec2(148.0, 134.0);
const vec2 PANE_CENTER = vec2(-98.0, 15.0);
const vec2 SLOT = vec2(83.0, 126.5);
const vec2 SLOT_CENTER = vec2(158.0, 17.0);
const vec2 ICON_CENTER = vec2(-246.0, -151.0);
const float ICON = 27.0;

float wobble(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	return mix(mix(hash(i + 90.0), hash(i + vec2(91.0, 90.0)), f.x), mix(hash(i + vec2(90.0, 91.0)), hash(i + 91.0), f.x), f.y);
}

// Straightens the window into its own pixels.
vec2 on_window(vec2 at) {
	float row = center.y - HORIZON;
	float x = mix(at.x, at.x * row / (at.y - HORIZON), LEAN);
	return vec2(x - center.x, (at.y - center.y) / mix(1.0, row / FOCAL, LEAN)) / SCALE;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size + center;
	float aa = max(fwidth(p.x), 0.001) / SCALE;
	vec2 w = on_window(p);
	vec4 result = vec4(0.0);

	// The shadow falls on the table a little further down.
	vec2 s = on_window(p - vec2(8.0, 16.0));
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-8.0, 12.0, box(s, PANEL, 8.0))));

	float panel = box(w, PANEL, 7.0);
	float inside = fill(panel, aa);
	over(result, vec3(0.045, 0.095, 0.14), 0.95 * inside);
	over(result, vec3(0.022, 0.04, 0.06), 0.9 * inside * fill(w.y - TITLE_LINE, aa));
	over(result, GLOW, 0.2 * line(panel + 1.0, 0.9, aa));
	float title = line(w.y - TITLE_LINE + 4.0, 0.9, aa) * step(ICON_CENTER.x + ICON + 6.0, w.x) * step(w.x, PANEL.x - 14.0);
	over(result, GLOW * vec3(0.6, 0.85, 0.88), 0.85 * title);

	// The text stands on a rough dark pane.
	float pane = box(w - PANE_CENTER, PANE, 4.0) + 7.0 * wobble(w * 0.11) - 3.0;
	over(result, vec3(0.018, 0.026, 0.04), 0.8 * fill(pane, aa * 1.5));

	// The slot is a black hole with a lit edge.
	float slot = box(w - SLOT_CENTER, SLOT, 7.0);
	over(result, GLOW, 0.3 * exp(-max(slot, 0.0) * 0.3) * inside);
	over(result, vec3(0.004, 0.008, 0.012), fill(slot, aa));
	over(result, GLOW, line(slot, 1.3, aa));

	// The verb's tile hangs over the corner.
	vec2 i = w - ICON_CENTER;
	float icon = max(abs(i.x), abs(i.y));
	float sector = (fract(atan(i.y, i.x) / TAU * 16.0) - 0.5) * TAU / 16.0;
	float ray = step(15.0, icon) * fill(abs(sector * length(i)) - 1.3 * clamp((icon - 15.0) / 6.0, 0.0, 1.0), aa);
	vec3 tile = mix(flat_color.rgb, INK, max(ray, 1.0 - fill(icon - ICON + 4.0, aa)));
	over(result, tile, fill(icon - ICON, aa));

	COLOR = result * modulate_color;
}
