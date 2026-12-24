shader_type canvas_item;

uniform vec4 flat_color : source_color = vec4(0.95, 0.35, 0.38, 1.0);

const vec3 FACE = vec3(0.83, 0.9, 0.91);
const vec3 RIM = vec3(0.5, 0.63, 0.66);
const vec3 EDGE = vec3(0.07, 0.15, 0.17);

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 p = (UV - 0.5) * 64.0;
	float aa = max(fwidth(p.x), 0.001);
	float radius = length(p);

	// A pale counter: dark edge, bevelled rim, a thin ring in the character's color.
	float light = dot(p / max(radius, 0.001), vec2(-0.5, -0.86));
	vec3 color = mix(FACE, RIM * (1.0 + 0.35 * light), smoothstep(23.5 - aa, 23.5 + aa, radius));
	color = mix(color, flat_color.rgb * 0.85, 1.0 - smoothstep(1.3 - aa, 1.3 + aa, abs(radius - 22.0)));
	color = mix(color, EDGE, smoothstep(27.5 - aa, 27.5 + aa, radius));
	COLOR = vec4(color, 1.0 - smoothstep(29.5 - aa, 29.5 + aa, radius)) * modulate_color;
}
