shader_type canvas_item;

#include "table_view.gdshaderinc"
#include "filters.gdshaderinc"

// Prints a two-tone icon in the blue ink of the chart. The rest stays bare, so the disc behind shows.
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);
uniform float strength = 1.0;
// Icons lighter than this are bare paper.
uniform float bare = 0.36;
// For icons that are a light sign on a dark shape: only the sign is printed, without the worn edge of the shape.
uniform bool is_sign = false;
// For icons that are a light shape with a dark sign on it: the shape is printed, and the sign stays bare.
uniform bool is_shape = false;
// The size of the screen, for places that bend with the sheet of the map.
uniform vec2 view = vec2(0.0);

// The sign ends this far from the middle, in widths of the icon.
const float SIGN = 0.235;
const vec3 BLUE_INK = vec3(0.095, 0.15, 0.29);

varying vec2 from_middle;
varying vec2 spot;
varying vec4 shown;

void vertex() {
	from_middle = (VERTEX - middle) / max(middle * 2.0, vec2(1.0));
	VERTEX = mix(middle, VERTEX, inset);
	spot = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	shown = COLOR;
}

void fragment() {
	vec4 icon = COLOR;
	vec2 place = from_middle;
	if (view.x > 0.0) {
		float up = bend_shift(spot, view) / dFdy(spot.y);
		place.y += up * dFdy(place.y);
		icon = texture(TEXTURE, UV + vec2(0.0, up * dFdy(UV.y))) * shown * step(abs(place.y), 0.5);
	}
	float light = dot(icon.rgb, vec3(0.299, 0.587, 0.114)) / max(icon.a, 0.001);
	float soft = clamp(fwidth(light), 0.05, 0.12);
	float is_light = smoothstep(bare - soft, bare + soft, light);
	if (is_filtered()) {
		COLOR = vec4(BLUE_INK, icon.a * strength * (is_shape ? is_light : is_sign ? is_light * step(length(place), SIGN) : 1.0 - is_light));
	} else {
		COLOR = vec4(icon.rgb, icon.a * strength);
	}
}
