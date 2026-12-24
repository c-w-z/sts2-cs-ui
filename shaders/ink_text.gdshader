shader_type canvas_item;

// Vanilla text is light on dark. This turns it into ink on paper and keeps the color cues:
// cream becomes ink, while gold, green, red and blue become dark versions of themselves.

uniform vec3 ink : source_color = vec3(0.09, 0.12, 0.13);
uniform vec3 faded : source_color = vec3(0.24, 0.24, 0.22);
// How strong the colors are: higher values keep highlights apart from colored ink.
uniform float depth = 1.6;
uniform float brightness = 0.55;
// 1.0 where inline icons are white shapes, which would not show on paper.
uniform float ink_icons = 0.0;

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
		vec3 neutral = mix(faded, ink, smoothstep(0.5, 0.9, high));
		vec3 hue = pow(c / max(high, 0.001), vec3(depth)) * brightness;
		COLOR.rgb = mix(neutral, hue, smoothstep(0.2, 0.4, saturation));
	} else {
		COLOR.rgb = mix(COLOR.rgb, ink, ink_icons * smoothstep(0.6, 0.85, min(COLOR.r, min(COLOR.g, COLOR.b))));
	}
}
