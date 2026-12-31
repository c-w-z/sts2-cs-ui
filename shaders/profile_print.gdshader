shader_type canvas_item;

#include "filters.gdshaderinc"

// Prints the weapon and the number that are engraved into the icon of a profile in ink. The ground stays clear, for the
// tile behind it.
const vec3 INK = vec3(0.012, 0.02, 0.026);

float light_of(sampler2D icon, vec2 at) {
	return dot(textureLod(icon, at, 0.0).rgb, vec3(0.299, 0.587, 0.114));
}

void fragment() {
	// Every icon has another color, so its bare corners tell what is dark.
	float ground = (light_of(TEXTURE, vec2(0.2, 0.22)) + light_of(TEXTURE, vec2(0.8, 0.5)) + light_of(TEXTURE, vec2(0.2, 0.5))) / 3.0;
	float light = light_of(TEXTURE, UV) / max(ground, 0.01);
	float aa = max(fwidth(light), 0.03);
	vec2 inside = step(vec2(0.13), UV) * step(UV, vec2(0.87));
	if (is_filtered()) {
		COLOR = vec4(INK, COLOR.a * (1.0 - smoothstep(0.8 - aa, 0.8 + aa, light)) * inside.x * inside.y);
	}
}
