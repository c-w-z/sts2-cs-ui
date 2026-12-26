shader_type canvas_item;

// Cuts the picture of a card with an ancient face out along the border, and draws the glass on its edge. Vanilla does
// this to the group that the picture is in, with a material that has the same parameters: canvas_group_mask_blur.gdshader.
uniform sampler2D mask_texture : repeat_disable;
uniform vec4 mask_region;
uniform vec2 mask_offset;
uniform sampler2D glass_mask : repeat_disable, filter_linear;
uniform vec4 glass_rect = vec4(0.01517, 0.01019, 0.98751, 0.98814);
uniform float glass_add = 0.15;
uniform vec4 glass_corner_color : source_color = vec4(1.0);
uniform float glass_corner_weight = 0.2;

const vec2 SIZE = vec2(598.0, 842.0);

varying vec2 at;

void vertex() {
	at = VERTEX / SIZE;
}

void fragment() {
	vec2 atlas = vec2(textureSize(mask_texture, 0));
	vec2 offset = mask_offset / atlas;
	vec2 corner = mask_region.xy / atlas;
	vec2 extent = mask_region.zw / atlas + offset;
	COLOR.a *= texture(mask_texture, clamp(at * extent + corner - offset, corner, corner + extent)).a;

	vec4 glass = texture(glass_mask, (at - glass_rect.xy) / glass_rect.zw);
	float lit = glass.g * glass_corner_weight;
	vec3 paint = mix(COLOR.rgb + glass_add, glass_corner_color.rgb, lit) * glass.a;
	COLOR.rgb = mix(COLOR.rgb, paint, mix(glass.a, glass_corner_color.a, lit) * glass.a);
}
