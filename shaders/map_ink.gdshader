shader_type canvas_item;

// Prints the dark parts of a two-tone icon in ink. The light parts stay bare, so the emblem behind shows.
uniform float inset = 1.0;
uniform vec2 middle = vec2(0.0);
uniform float strength = 1.0;
// Icons lighter than this are bare paper.
uniform float bare = 0.36;

const vec3 INK = vec3(0.035, 0.05, 0.07);

void vertex() {
	VERTEX = mix(middle, VERTEX, inset);
}

void fragment() {
	float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114)) / max(COLOR.a, 0.001);
	COLOR = vec4(INK, COLOR.a * strength * (1.0 - smoothstep(bare - 0.05, bare + 0.05, light)));
}
