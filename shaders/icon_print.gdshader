shader_type canvas_item;

#include "filters.gdshaderinc"

// Prints a painted icon in flat tones on a card of one color: ink, a shade and a tint of the card's color, and bare paper.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);

// Shrinks the icon around a point, to leave room for the border of the tile behind it.
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);

// Set by vanilla on relics.
uniform float pulse = 0.0;
uniform float is_used = 0.0;

const vec3 INK = vec3(0.035, 0.05, 0.07);
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

void vertex() {
	VERTEX = mix(middle, VERTEX, inset);
}

void fragment() {
	vec4 source = COLOR;
	float light = mix(dot(source.rgb, vec3(0.299, 0.587, 0.114)), max(source.r, max(source.g, source.b)), 0.35);
	float aa = max(fwidth(light), 0.012);
	vec3 tone = mix(INK, flat_color.rgb * 0.5, smoothstep(0.2 - aa, 0.2 + aa, light));
	tone = mix(tone, mix(flat_color.rgb, PAPER, 0.4), smoothstep(0.42 - aa, 0.42 + aa, light));
	tone = mix(tone, PAPER, smoothstep(0.74 - aa, 0.74 + aa, light));
	if (!is_filtered()) {
		tone = source.rgb;
	}
	tone = mix(tone, vec3(1.0), pulse * (0.25 + 0.25 * sin(TIME * 5.0)));
	tone = mix(tone, mix(INK, flat_color.rgb, 0.45), is_used * 0.65);
	COLOR = vec4(tone, source.a);
}
