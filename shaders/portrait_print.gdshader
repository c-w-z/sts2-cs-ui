shader_type canvas_item;

#include "filters.gdshaderinc"

// A painted portrait as a flat print in the upper half of a small card: ink, two shades of the card's color and bare
// paper. The quad is the print area, and the portrait fills it.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);
uniform vec2 size = vec2(100.0, 93.0);
// The part of a tall portrait that stays visible: 0 is its top, 1 its bottom.
uniform float focus = 0.3;
// 0.0 shows the plain print of the card behind it.
uniform float cover = 1.0;

// Vanilla animates these. The card shows its state in another way.
uniform float h = 1.0;
uniform float s = 1.0;
uniform float v = 1.0;

const vec3 INK = vec3(0.035, 0.05, 0.07);
const vec3 PAPER = vec3(0.985, 0.965, 0.9);

void vertex() {
	vec2 portrait = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 share = size / portrait;
	share /= max(share.x, share.y);
	UV = UV * share + (1.0 - share) * vec2(0.5, focus);
}

void fragment() {
	vec4 source = texture(TEXTURE, UV);
	float light = mix(dot(source.rgb, vec3(0.299, 0.587, 0.114)), max(source.r, max(source.g, source.b)), 0.25);
	float aa = max(fwidth(light), 0.012);
	vec3 tone = mix(INK, flat_color.rgb * 0.45, smoothstep(0.17 - aa, 0.17 + aa, light));
	tone = mix(tone, flat_color.rgb, smoothstep(0.36 - aa, 0.36 + aa, light));
	tone = mix(tone, PAPER, smoothstep(0.66 - aa, 0.66 + aa, light));
	COLOR = vec4(mix(INK, is_filtered() ? tone : source.rgb, source.a), cover);
}
