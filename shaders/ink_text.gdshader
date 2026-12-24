shader_type canvas_item;

// Vanilla text is light on dark. This turns it into ink on paper and keeps the color cues:
// cream becomes ink, while gold, green, red and blue become dark versions of themselves.

const vec3 INK = vec3(0.09, 0.12, 0.13);
const vec3 FADED = vec3(0.24, 0.24, 0.22);

varying vec4 text_color;

void vertex() {
	text_color = COLOR;
}

void fragment() {
	vec3 c = text_color.rgb;
	float high = max(c.r, max(c.g, c.b));
	float low = min(c.r, min(c.g, c.b));
	// Pure white means an inline icon, which keeps its own colors.
	if (low < 0.995) {
		float saturation = (high - low) / max(high, 0.001);
		vec3 neutral = mix(FADED, INK, smoothstep(0.5, 0.9, high));
		vec3 hue = pow(c / max(high, 0.001), vec3(1.6)) * 0.55;
		COLOR.rgb = mix(neutral, hue, smoothstep(0.2, 0.4, saturation));
	}
}
