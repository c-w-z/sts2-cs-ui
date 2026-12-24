shader_type canvas_item;

// Prints the dark parts of a black and white picture in one ink.
uniform vec4 ink : source_color = vec4(0.5, 0.74, 0.74, 1.0);

void fragment() {
	COLOR = vec4(ink.rgb, ink.a * (1.0 - texture(TEXTURE, UV).r) * COLOR.a);
}
