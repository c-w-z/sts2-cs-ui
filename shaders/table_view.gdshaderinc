// The view of the table, shared by everything on it. Matches TableView.
//
// Screen positions are stage pixels from the center of the screen. The table is a plane CAMERA units below the eye. At
// the feet line of the creatures one unit is one pixel. Points on or above the table are (x, depth, height).
//
// CAMERA / FOCAL is how tall a square on the table looks at the feet line: 0 is seen from the side, 1 from above.

const float HORIZON = -2600.0;
const float CAMERA = 2800.0;
const float FOCAL = 4118.0;

const vec3 STONE = vec3(0.075, 0.27, 0.31);
const vec3 NIGHT = vec3(0.035, 0.085, 0.115);
const vec3 INK = vec3(0.012, 0.02, 0.026);
const vec3 BRONZE = vec3(0.66, 0.55, 0.36);
const vec3 GLOW = vec3(0.72, 0.96, 0.98);

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(p)) * uvec2(1597334673u, 3812015801u);
	return float((q.x ^ q.y) * 1597334673u) / 4294967295.0;
}

// Godot confuses parameters with uniforms of the same name, so the parameters below avoid names that shaders use.

float line(float d, float thickness, float aa) {
	return 1.0 - smoothstep(thickness - aa, thickness + aa, abs(d));
}

float fill(float d, float aa) {
	return 1.0 - smoothstep(-aa, aa, d);
}

float box(vec2 at, vec2 half_extent, float corner) {
	vec2 q = abs(at) - half_extent + corner;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - corner;
}

void over(inout vec4 base, vec3 paint, float alpha) {
	base.a = alpha + base.a * (1.0 - alpha);
	base.rgb = mix(base.rgb, paint, alpha / max(base.a, 0.001));
}

// The point (x, depth) seen at a screen position on the plane that lies this far above the table.
vec2 on_plane(vec2 at, float above) {
	float depth = FOCAL * (CAMERA - above) / max(at.y - HORIZON, 1.0);
	return vec2(at.x * depth / FOCAL, depth);
}

vec2 to_screen(vec3 spot) {
	return vec2(spot.x, CAMERA - spot.z) * FOCAL / spot.y + vec2(0.0, HORIZON);
}

// Straightens something flat that lies around a screen position into its own pixels.
vec2 on_window(vec2 at, vec2 middle) {
	float row = middle.y - HORIZON;
	return vec2(at.x * row / (at.y - HORIZON) - middle.x, (at.y - middle.y) * FOCAL / row);
}
