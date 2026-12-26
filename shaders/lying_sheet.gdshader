shader_type canvas_item;

#include "table_view.gdshaderinc"

// Everything on a large sheet that lies on the table, drawn as one picture. Controls can only be squeezed and sheared, so
// their sides stay parallel. That is fine for cards, but on something this large the far side has to be shorter.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform vec2 view = vec2(1920.0, 1080.0);
// The middle of the sheet, from the middle of the screen. There, both ways to draw it agree.
uniform vec2 middle = vec2(0.0);

varying vec2 spot;

void vertex() {
	spot = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 at = spot - view * 0.5;
	vec2 place = on_plane(at, 0.0);
	vec2 origin = on_plane(middle, 0.0);
	float unit = origin.y / FOCAL;
	vec2 offset = vec2(place.x - origin.x, (origin.y - place.y) * (middle.y - HORIZON) / FOCAL) / unit;
	vec2 flat_at = middle + offset + vec2(offset.y * middle.x / (middle.y - HORIZON), 0.0);
	vec4 paint = textureLod(screen, SCREEN_UV + (flat_at - at) / dFdx(spot.x) * SCREEN_PIXEL_SIZE, 0.0);
	paint.rgb /= max(paint.a, 0.001);
	COLOR = paint * modulate_color;
}
