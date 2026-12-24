shader_type canvas_item;

#include "table_view.gdshaderinc"

// A pill of ivory paper with a bronze line, for a button of any size, or the glow around one. Set by PaperButton.
// The place of the pill in the node, in pixels.
uniform vec4 pill = vec4(0.0, 0.0, 200.0, 60.0);
uniform float glow = 0.0;

// Vanilla animates these on many buttons: v is above 1.0 on hover and below it while pressed.
uniform float v = 1.0;
uniform float s = 1.0;
uniform float h = 1.0;

const float MARGIN = 30.0;
const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);

varying vec2 at;

float shape_of(vec2 p, vec2 half_size) {
	return box(p, half_size, half_size.y);
}

void vertex() {
	VERTEX = pill.xy - MARGIN + UV * (pill.zw + 2.0 * MARGIN);
	at = VERTEX;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 half_size = pill.zw * 0.5;
	vec2 p = at - pill.xy - half_size;
	float aa = max(fwidth(at.x), 0.001) * 0.75;

	if (glow > 0.5) {
		float halo = shape_of(p, half_size);
		float light = 1.0 - smoothstep(0.0, 22.0, halo);
		COLOR = vec4(GLOW, modulate_color.a * max(light * light * 0.8, fill(halo - 4.0, aa)) * smoothstep(-3.0, 0.0, halo));
	} else {
		float wobble = sin(p.x * 0.07) * 0.7 + sin(p.x * 0.19 + 2.0) * 0.4;
		float body = shape_of(p + vec2(0.0, wobble), half_size);
		vec3 paint = mix(PAPER, CYAN, clamp((v - 1.0) * 2.0, 0.0, 0.8));
		paint *= mix(0.72, 1.0, clamp(v, 0.0, 1.0));
		paint = mix(vec3(dot(paint, vec3(0.333))) * 0.75, paint, clamp(s, 0.0, 1.0));
		paint *= 1.0 - 0.16 * smoothstep(half_size.y * 0.1, half_size.y, p.y);
		paint *= 1.0 - 0.2 * smoothstep(-3.0, 0.0, body);
		paint = mix(paint, BRONZE, 0.8 * line(body + 4.5, 0.7, aa));
		vec4 result = vec4(0.0);
		over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 8.0, shape_of(p - vec2(1.0, 5.0), half_size))));
		over(result, paint, fill(body, aa));
		COLOR = result * modulate_color;
	}
}
