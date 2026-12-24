shader_type canvas_item;

#include "table_view.gdshaderinc"

// The dark bar at the edge of the table, with a notched lip towards the table.
// Vanilla takes the color out of the bar in one game mode.
uniform float s = 1.0;

const float LIP = 65.0;
const float END = 78.0;
const vec3 BODY = vec3(0.088, 0.15, 0.156);

varying vec2 at;

float notch(float x, float place, float half_width, float depth) {
	return depth * (1.0 - smoothstep(half_width - 9.0, half_width, abs(x - place)));
}

void vertex() {
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	// The bar is centered on the screen.
	float x = at.x - 1280.0;
	float aa = max(fwidth(at.y), 0.001) * 0.75;
	float cut = 0.0;
	for (float i = 0.0; i < 9.0; i += 1.0) {
		vec2 cell = vec2(i + 2.0, 17.0);
		cut = max(cut, notch(x, (i - 4.0 + 0.7 * (hash(cell) - 0.5)) * 236.0, 13.0 + 6.0 * hash(cell + 3.0), 8.0));
	}

	vec3 paint = BODY * (0.93 + 0.1 * smoothstep(0.0, LIP, at.y));
	// Engraved rows of a language that nobody reads.
	vec2 plate = floor(vec2(x / 118.0, 0.0));
	float engraved = step(0.45, hash(plate + 60.0)) * step(8.0, at.y) * step(at.y, LIP - 7.0);
	paint *= 1.0 - 0.13 * engraved * step(0.5, fract(at.y / 9.0));
	paint = mix(paint, vec3(0.045, 0.085, 0.09), smoothstep(LIP - aa, LIP + aa, at.y));
	paint = mix(paint, vec3(0.2, 0.34, 0.35), 0.55 * line(at.y - LIP, 0.8, aa));
	float rim = at.y - END + cut;
	paint = mix(paint, vec3(0.3, 0.5, 0.5), 0.6 * line(rim + 1.0, 1.0, aa));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-2.0, 18.0, rim)));
	over(result, mix(vec3(dot(paint, vec3(0.333))), paint, s), fill(rim, aa));
	COLOR = result * modulate_color;
}
