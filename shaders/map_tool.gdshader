shader_type canvas_item;

#include "table_view.gdshaderinc"

// A drawing tool on a round piece of paper. Vanilla shows a tool that is idle at half opacity.
uniform float size = 60.0;

const vec3 PAPER = vec3(0.965, 0.94, 0.86);
const vec3 CYAN = vec3(0.47, 0.82, 0.82);
const float RADIUS = 26.0;

varying float opacity;

void vertex() {
	opacity = COLOR.a;
}

void fragment() {
	float shown = smoothstep(0.0, 0.5, opacity);
	float active = smoothstep(0.5, 1.0, opacity);
	vec2 p = (UV - 0.5) * size;
	float aa = max(fwidth(p.x), 0.001) * 0.75;
	float r = length(p);
	vec3 paint = mix(PAPER, CYAN, active) * (1.0 - 0.16 * smoothstep(0.0, RADIUS, p.y));
	paint = mix(paint, BRONZE, 0.8 * line(r - RADIUS + 4.0, 0.7, aa));
	vec2 icon_uv = (UV - 0.5) / 0.66 + 0.5;
	float icon = texture(TEXTURE, icon_uv).a * step(abs(icon_uv.x - 0.5), 0.5) * step(abs(icon_uv.y - 0.5), 0.5);
	paint = mix(paint, INK, icon);
	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.5 * (1.0 - smoothstep(-3.0, 4.0, length(p - vec2(0.5, 3.0)) - RADIUS)));
	over(result, GLOW, active * (1.0 - smoothstep(0.0, 4.0, r - RADIUS)));
	over(result, paint, fill(r - RADIUS, aa));
	COLOR = vec4(result.rgb, result.a * shown);
}
