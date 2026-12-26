shader_type canvas_item;

#include "table_view.gdshaderinc"

// Everything in a control that lies on the table, drawn as one picture. Controls can only be squeezed and sheared, which
// leaves their sides parallel. This moves every point of the picture to where it is in the view of the table, so the far
// side gets shorter. The transform tells where on the table the control lies. Set by TableView.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
// The middle of the thing in the units of its control. There, both ways to draw it agree.
uniform vec2 middle = vec2(0.0);

// From the middle, in stage pixels.
varying vec2 place;
// How far the thing leans per pixel of its height, its row below the horizon, and whether it lies at all.
varying vec3 pose;

void vertex() {
	mat2 basis = mat2(MODEL_MATRIX[0].xy, MODEL_MATRIX[1].xy);
	float flatness = flatness_of(basis);
	place = basis * (VERTEX - middle);
	pose = vec3(basis[1].x / max(basis[1].y, 0.0001), flatness * FOCAL, lies(flatness));
}

void fragment() {
	float closer = 1.0 + place.y / max(pose.y, 1.0);
	float down = place.y / closer;
	vec2 drawn = vec2((place.x + pose.x * pose.y) / closer - pose.x * (pose.y - down), down);
	vec2 moved = (drawn - place) * pose.z / max(abs(dFdx(place.x)), 0.0001);
	vec4 paint = textureLod(screen, SCREEN_UV + moved * SCREEN_PIXEL_SIZE, 0.0);
	// What is in the picture is already as transparent as the control.
	COLOR = vec4(paint.rgb / max(paint.a, 0.001), paint.a);
}
