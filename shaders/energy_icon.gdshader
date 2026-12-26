shader_type canvas_item;

#include "table_view.gdshaderinc"

// The picture of a kind of energy, in its own colors with a pale outline. When nothing is left, only the outline remains,
// in dashes, like the drawings of a Reason that is used up in Cultist Simulator. Matches EnergyFace.
uniform float is_empty = 0.0;

// Position and size of the picture in its atlas. Its neighbors there do not count as parts of it.
uniform vec4 region = vec4(0.0, 0.0, 1.0, 1.0);

const vec3 PALE = vec3(0.985, 0.965, 0.9);
// In shares of the picture.
const float OUTLINE = 0.035;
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
	// The picture is a little smaller than its rectangle, so that the outline has room.
	vec2 at = ((UV - region.xy) / region.zw - 0.5) * (1.0 + 2.4 * OUTLINE) + 0.5;
	float body = solid(TEXTURE, at);
	float most = body;
	float least = body;
	for (int i = 0; i < TAPS; i++) {
		float turn = float(i) * TAU / float(TAPS);
		float near = solid(TEXTURE, at + OUTLINE * vec2(cos(turn), sin(turn)));
		most = max(most, near);
		least = min(least, near);
	}
	most = smoothstep(0.3, 0.7, most);
	vec2 from_middle = at - 0.5;
	float dashes = dash(atan(from_middle.y, from_middle.x) / TAU, DASHES, length(from_middle), fwidth(at.x));
	vec4 full = vec4(PALE, most);
	vec2 inside = step(vec2(0.0), at) * step(at, vec2(1.0));
	vec4 paint = textureLod(TEXTURE, region.xy + at * region.zw, 0.0);
	over(full, paint.rgb, paint.a * inside.x * inside.y);
	vec4 empty = vec4(PALE, most * (1.0 - smoothstep(0.3, 0.7, least)) * dashes);
	COLOR = mix(full, empty, is_empty) * tint;
}
