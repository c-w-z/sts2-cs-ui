shader_type canvas_item;

#include "table_view.gdshaderinc"

// The window of a verb: a dark panel raised from the table towards the player, with a title line, a pane for text and
// one card slot. On its left side a column with small slots for energy can open. Matches CardSlots.
uniform vec2 size = vec2(640.0, 440.0);
// The middle of the window, in stage pixels.
uniform vec2 center;
uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);
// How much of the column is open, and its slots.
uniform float column = 0.0;
uniform int column_slots = 0;

// 0: the window faces the player, 1: it lies on the table.
uniform float lean = 0.35;
uniform float scale = 1.293;
// The window is narrower without its text.
uniform float half_width = 212.0;

const float PANEL_HEIGHT = 165.0;
const float TITLE_LINE = -125.0;
const vec2 PANE = vec2(100.0, 134.0);
const vec2 SLOT = vec2(83.0, 126.5);
const float COLUMN_WIDTH = 104.0;
// From the left side of the window.
const vec2 PANE_CENTER = vec2(310.0, 15.0);
const vec2 SLOT_CENTER = vec2(102.0, 17.0);
const float COLUMN_MIDDLE = -44.0;
const float COLUMN_HEIGHT = 270.0;
const float ENERGY_PITCH = 126.0;
const vec2 ENERGY_SLOT = vec2(42.0, 59.0);
const vec2 ICON_CENTER = vec2(14.0, -151.0);
const float ICON = 27.0;

float wobble(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	return mix(mix(hash(i + 90.0), hash(i + vec2(91.0, 90.0)), f.x), mix(hash(i + vec2(90.0, 91.0)), hash(i + 91.0), f.x), f.y);
}

// Straightens the window into its own pixels.
vec2 on_window(vec2 at) {
	float row = center.y - HORIZON;
	float x = mix(at.x, at.x * row / (at.y - HORIZON), lean);
	return vec2(x - center.x, (at.y - center.y) / mix(1.0, row / FOCAL, lean)) / scale;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * size + center;
	float aa = max(fwidth(p.x), 0.001) / scale;
	vec2 w = on_window(p);
	vec2 half_size = vec2(half_width, PANEL_HEIGHT);
	// From the left side.
	vec2 l = w + vec2(half_width, 0.0);
	vec4 result = vec4(0.0);

	vec2 grown = vec2(COLUMN_WIDTH * column * 0.5, 0.0);
	// In stage pixels like all shadows, however large the window is and however far it leans.
	cast_shadow(result, box(on_window(from_lamp(p, RAISED)) + grown, half_size + grown, 8.0) * scale, RAISED);

	float panel = box(w + grown, half_size + grown, 7.0);
	float inside = fill(panel, aa);
	over(result, vec3(0.045, 0.095, 0.14), 0.95 * inside);
	over(result, vec3(0.022, 0.04, 0.06), 0.9 * inside * fill(w.y - TITLE_LINE, aa));
	over(result, GLOW, 0.2 * line(panel + 1.0, 0.9, aa));
	float title = line(w.y - TITLE_LINE + 4.0, 0.9, aa) * step(ICON_CENTER.x - 2.0 * grown.x + ICON + 6.0, l.x) * step(w.x, half_width - 14.0);
	over(result, GLOW * vec3(0.6, 0.85, 0.88), 0.85 * title);

	// The text stands on a rough dark pane.
	float pane = box(l - PANE_CENTER, PANE, 4.0) + 7.0 * wobble(w * 0.11) - 3.0;
	over(result, vec3(0.018, 0.026, 0.04), 0.8 * fill(pane, aa * 1.5) * step(PANE_CENTER.x, 2.0 * half_width));

	// The slot is a black hole with a lit edge.
	float slot = box(l - SLOT_CENTER, SLOT, 7.0);
	over(result, GLOW, 0.3 * exp(-max(slot, 0.0) * 0.3) * inside);
	over(result, vec3(0.004, 0.008, 0.012), fill(slot, aa));
	over(result, GLOW, line(slot, 1.3, aa));

	float pitch = min(ENERGY_PITCH, COLUMN_HEIGHT / float(max(column_slots, 1)));
	for (int i = 0; i < column_slots; i++) {
		vec2 at = vec2(COLUMN_MIDDLE, SLOT_CENTER.y + (float(i) - float(column_slots - 1) * 0.5) * pitch);
		float small = box(l - at, ENERGY_SLOT * pitch / ENERGY_PITCH, 5.0);
		over(result, GLOW, 0.3 * exp(-max(small, 0.0) * 0.4) * inside * column);
		over(result, vec3(0.004, 0.008, 0.012), fill(small, aa) * inside * column);
		over(result, GLOW, line(small, 1.2, aa) * inside * column);
	}

	// The verb's tile hangs over the corner.
	vec2 on_tile = vec2(half_width, 0.0) - ICON_CENTER + 2.0 * grown;
	cast_shadow(result, box(on_window(from_lamp(p, FIXED)) + on_tile, vec2(ICON), 2.0) * scale, FIXED);
	vec2 i = w + on_tile;
	float icon = max(abs(i.x), abs(i.y));
	float ray = strokes(i / (ICON - 4.0), false, aa / (ICON - 4.0));
	vec3 tile = mix(flat_color.rgb, INK, max(ray, 1.0 - fill(icon - ICON + 4.0, aa)));
	over(result, tile, fill(icon - ICON, aa));

	COLOR = result * modulate_color;
}
