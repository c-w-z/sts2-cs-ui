shader_type canvas_item;

// The picture of a card that the player has not seen: only a shape in the dark, in a little of the color of the card.
// Vanilla blurs the result.
uniform vec4 flat_color : source_color = vec4(0.6, 0.6, 0.55, 1.0);

const vec3 NIGHT = vec3(0.012, 0.03, 0.042);

void fragment() {
	vec4 source = COLOR;
	float light = mix(dot(source.rgb, vec3(0.299, 0.587, 0.114)), max(source.r, max(source.g, source.b)), 0.35);
	COLOR = vec4(mix(NIGHT, mix(vec3(0.16, 0.34, 0.38), flat_color.rgb * 0.55, 0.8), smoothstep(0.15, 0.9, light)), source.a);
}
