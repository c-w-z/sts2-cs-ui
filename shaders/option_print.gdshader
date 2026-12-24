shader_type canvas_item;

#include "table_view.gdshaderinc"

// Prints the middle of a painted picture onto the tile of a verb: ink, a shade of the tile's color, the color itself and
// bare paper. The picture has a painted frame, which stays outside.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);

// Set by vanilla: 0.0 when the option can not be chosen, and brighter while it is hovered.
uniform float s = 1.0;
uniform float v = 1.0;

const float FRAME = 0.09;
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

void fragment() {
	vec4 modulate_color = COLOR;
	float aspect = TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x;
	vec2 part = vec2(min(1.0, 1.0 / aspect), min(1.0, aspect)) * (1.0 - 2.0 * FRAME);
	vec4 source = texture(TEXTURE, (UV - 0.5) * part + 0.5);
	float light = dot(source.rgb, vec3(0.299, 0.587, 0.114));
	float high = max(source.r, max(source.g, source.b));
	float strength = (high - min(source.r, min(source.g, source.b))) / max(high, 0.001);
	float aa = max(fwidth(light), 0.012);

	vec3 tone = mix(INK, flat_color.rgb * 0.55, smoothstep(0.2 - aa, 0.2 + aa, light));
	tone = mix(tone, flat_color.rgb, smoothstep(0.38 - aa, 0.38 + aa, light));
	// Bright and pale is paper, bright and colorful is the color of the tile.
	float bare = light - 0.45 * strength;
	tone = mix(tone, PAPER, smoothstep(0.5 - aa, 0.5 + aa, bare));
	vec3 grey = mix(INK, STONE, 0.5) + 0.35 * dot(tone, vec3(0.299, 0.587, 0.114));
	tone = mix(grey, tone * mix(1.0, v, 0.4), s);
	COLOR = vec4(tone, 1.0) * modulate_color;
}
