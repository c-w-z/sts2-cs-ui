shader_type canvas_item;

#include "table_view.gdshaderinc"
#include "filters.gdshaderinc"

// Prints the middle of a painted picture onto the tile of a verb: ink, a shade of the tile's color, the color itself and
// bare paper. The picture has a painted frame, which stays outside. Where it is empty the tile shows.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);

// 0.0 when the option can not be chosen.
uniform float s = 1.0;

const float FRAME = 0.09;
const int TAPS = 4;
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

// In the fragment function COLOR has the picture in it already.
varying vec4 tint;

void vertex() {
	tint = COLOR;
}

vec3 print(vec3 source) {
	if (!is_filtered()) {
		return source;
	}
	float light = dot(source, vec3(0.299, 0.587, 0.114));
	float high = max(source.r, max(source.g, source.b));
	float strength = (high - min(source.r, min(source.g, source.b))) / max(high, 0.001);
	vec3 tone = mix(INK, flat_color.rgb * 0.55, step(0.2, light));
	tone = mix(tone, flat_color.rgb, step(0.38, light));
	// Bright and pale is paper, bright and colorful is the color of the tile.
	return mix(tone, PAPER, step(0.5, light - 0.45 * strength));
}

void fragment() {
	float aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
	vec2 part = vec2(min(1.0, 1.0 / aspect), min(1.0, aspect)) * (1.0 - 2.0 * FRAME);
	vec2 at = (UV - 0.5) * part + 0.5;
	// Pictures of mods often have no mipmaps, so several places in every pixel of the screen are printed.
	vec2 right = dFdx(at);
	vec2 down = dFdy(at);
	vec4 sum = vec4(0.0);
	for (int i = 0; i < TAPS * TAPS; i++) {
		vec2 step_to = (vec2(float(i % TAPS), float(i / TAPS)) + 0.5) / float(TAPS) - 0.5;
		vec4 source = textureLod(TEXTURE, at + right * step_to.x + down * step_to.y, 0.0);
		sum += vec4(print(source.rgb) * source.a, source.a);
	}
	vec3 tone = sum.rgb / max(sum.a, 0.001);
	vec3 grey = mix(INK, STONE, 0.5) + 0.35 * dot(tone, vec3(0.299, 0.587, 0.114));
	tone = mix(grey, tone, s);
	COLOR = vec4(tone, sum.a / float(TAPS * TAPS)) * tint;
}
