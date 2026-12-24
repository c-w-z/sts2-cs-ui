shader_type canvas_item;

// Prints a two-tone icon in the blue ink of the chart. The rest stays bare, so the disc behind shows.
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);
uniform float strength = 1.0;
// Icons lighter than this are bare paper.
uniform float bare = 0.36;
// For icons that are a light sign on a dark shape: only the sign is printed, without the worn edge of the shape.
uniform bool is_sign = false;

// The sign ends this far from the middle, in widths of the icon.
const float SIGN = 0.235;
const vec3 BLUE_INK = vec3(0.095, 0.15, 0.29);

varying vec2 from_middle;

void vertex() {
	from_middle = (VERTEX - middle) / max(middle * 2.0, vec2(1.0));
	VERTEX = mix(middle, VERTEX, inset);
}

void fragment() {
	float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114)) / max(COLOR.a, 0.001);
	float soft = clamp(fwidth(light), 0.05, 0.12);
	float is_light = smoothstep(bare - soft, bare + soft, light);
	COLOR = vec4(BLUE_INK, COLOR.a * strength * (is_sign ? is_light * step(length(from_middle), SIGN) : 1.0 - is_light));
}
