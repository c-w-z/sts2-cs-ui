shader_type canvas_item;

#include "table_view.gdshaderinc"

// The painting behind the main menu, printed on a sheet that lies on the table. It reads the painting from the screen,
// so it keeps moving and can be any other painting. Set by MenuTable.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;

// Stage pixels, like all positions here.
uniform vec2 origin;
uniform vec2 size;

// The sheet on the table: its middle, half of its size and how far it is turned.
const vec2 MIDDLE = vec2(604.0, -205.0);
const vec2 HALF_SIZE = vec2(286.0, 672.0);
const float TURN = 0.022;
const float RIM = 17.0;

// The part of the painting that is printed: the point in the middle and its scale.
const vec2 SUBJECT = vec2(628.0, 24.0);
// The table is seen at an angle, which the print does not show.
const vec2 ZOOM = vec2(1.0, 0.75);
// The top of the tower, in the painting.
const vec2 TOP = vec2(628.0, -440.0);

const vec3 IVORY = vec3(0.965, 0.945, 0.87);
const vec3 WORN = vec3(0.62, 0.57, 0.45);

const vec3 DEEP = vec3(0.075, 0.115, 0.21);
const vec3 NAVY = vec3(0.13, 0.215, 0.36);
const vec3 STEEL = vec3(0.17, 0.36, 0.45);
const vec3 TEAL = vec3(0.3, 0.58, 0.61);
const vec3 ICE = vec3(0.68, 0.87, 0.82);
const vec3 ROSE = vec3(0.93, 0.52, 0.62);

varying vec2 stage;

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float step_at(float light, float level) {
	return smoothstep(level - 0.012, level + 0.012, light);
}

vec3 print(vec3 paint, vec2 at, float aa) {
	float light = mix(dot(paint, vec3(0.299, 0.587, 0.114)), max(paint.r, max(paint.g, paint.b)), 0.4);
	// Between two tones the lighter one is engraved in lines.
	float cut = light + (abs(fract(at.y / 5.0) - 0.5) - 0.25) * 0.09 + (noise(at * 0.35) - 0.5) * 0.02;
	vec3 tone = mix(DEEP, NAVY, step_at(cut, 0.2));
	tone = mix(tone, STEEL, step_at(cut, 0.285));
	tone = mix(tone, TEAL, step_at(cut, 0.42));
	tone = mix(tone, ICE, step_at(cut, 0.62));
	tone = mix(tone, IVORY, step_at(cut, 0.86));
	return tone;
}

void vertex() {
	stage = origin + UV * size;
}

void fragment() {
	vec4 modulate_color = COLOR;
	vec2 q = on_plane(stage, 0.0) * vec2(1.0, -1.0) + vec2(0.0, FOCAL) - MIDDLE;
	q = mat2(vec2(cos(TURN), -sin(TURN)), vec2(sin(TURN), cos(TURN))) * q;
	float aa = max(fwidth(q.x), 0.001) * 0.75;

	float sheet = box(q, HALF_SIZE, 2.0);
	sheet += (noise(q * 0.14 + 90.0) - 0.5) * 2.4 + 5.0 * smoothstep(0.86, 1.0, noise(q * 0.07 + 60.0));
	float picture = box(q, HALF_SIZE - RIM, 1.0);

	vec2 spot = SUBJECT + q * ZOOM;
	vec2 uv = SCREEN_UV + (spot - stage) * SCREEN_PIXEL_SIZE / max(vec2(abs(dFdx(stage.x)), abs(dFdy(stage.y))), vec2(0.0001));
	vec3 paint = textureLod(screen, uv, 0.0).rgb;
	vec3 tone = print(paint, q, aa);

	// The glory above the tower.
	vec2 ray = spot - TOP;
	float r = length(ray);
	float turn = atan(ray.x, ray.y) / TAU * 48.0;
	float mark = max(line(r - 330.0, 0.8, aa), line(r - 340.0, 1.4, aa));
	mark = max(mark, line(r - 560.0, 0.9, aa));
	mark = max(mark, line(abs(fract(turn) - 0.5) * r * TAU / 48.0, 0.7, aa) * step(300.0, r) * step(r, 330.0));
	mark = max(mark, line(length(ray - vec2(-0.79, 0.61) * 560.0) - 9.0, 1.0, aa));
	float shown = step(0.24, dot(paint, vec3(0.333))) * step(paint.r, 0.75);
	tone = mix(tone, mix(TEAL, ICE, 0.5), mark * 0.45 * shown);

	// Lit windows are the only other ink.
	float lit = smoothstep(0.42, 0.52, paint.r - paint.b) * (1.0 - smoothstep(0.42, 0.5, paint.g)) * smoothstep(-250.0, -150.0, spot.y);
	tone = mix(tone, ROSE, lit);

	vec3 paper = IVORY * (0.96 + 0.05 * noise(q * vec2(0.4, 0.55)));
	paper = mix(paper, WORN, 0.6 * smoothstep(-2.0, 0.0, sheet));
	paper = mix(paper, NAVY, 0.75 * line(picture - 4.5, 0.8, aa));
	vec3 color = mix(paper, tone, fill(picture, aa));
	// The same lamp hangs over the table.
	color *= 1.02 - 0.34 * smoothstep(300.0, 1050.0, length(stage - vec2(180.0, -140.0)));

	vec4 result = vec4(0.0);
	over(result, vec3(0.0), 0.6 * (1.0 - smoothstep(-12.0, 16.0, box(q - vec2(7.0, 10.0), HALF_SIZE, 6.0))));
	over(result, color, fill(sheet, aa));
	COLOR = result * modulate_color;
}
