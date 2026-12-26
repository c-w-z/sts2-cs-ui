shader_type canvas_item;

#include "table_view.gdshaderinc"

// The picture of a kind of energy, in its own colors. When nothing is left, only its pale outline remains, in dashes, like the drawings of a Reason that is used up in Cultist Simulator. Matches EnergyFace.
uniform float is_empty = 0.0;

// Position and size of the picture in its atlas. Its neighbors there do not count as parts of it.
uniform vec4 region = vec4(0.0, 0.0, 1.0, 1.0);

const vec3 PALE = vec3(0.985, 0.965, 0.9);
// In shares of the picture.
const float OUTLINE = 0.032;
const float DASHES = 15.0;
const int TAPS = 16;

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

float solid(sampler2D picture, vec2 at) {
	vec2 inside = step(vec2(0.0), at) * step(at, vec2(1.0));
	return textureLod(picture, region.xy + at * region.zw, 0.0).a * inside.x * inside.y;
}

void fragment() {
	vec2 at = (UV - region.xy) / region.zw;
	float body = solid(TEXTURE, at);
	float least = body;
	for (int i = 0; i < TAPS; i++) {
		float turn = float(i) * TAU / float(TAPS);
		least = min(least, solid(TEXTURE, at + OUTLINE * vec2(cos(turn), sin(turn))));
	}
	vec2 from_middle = at - 0.5;
	float dashes = dash(atan(from_middle.y, from_middle.x) / TAU, DASHES, length(from_middle), fwidth(at.x));
	vec4 outline = vec4(PALE, smoothstep(0.3, 0.7, body) * (1.0 - smoothstep(0.3, 0.7, least)) * dashes);
	COLOR = mix(textureLod(TEXTURE, UV, 0.0), outline, is_empty) * tint;
}
