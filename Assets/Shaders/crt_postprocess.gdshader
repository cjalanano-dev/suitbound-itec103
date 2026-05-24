shader_type canvas_item;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;

uniform vec2 distortion_fac = vec2(1.03, 1.04);
uniform vec2 scale_fac = vec2(1.01, 1.01);
uniform float feather_fac : hint_range(0.0, 1.0) = 0.02;
uniform float noise_fac : hint_range(0.0, 1.0) = 0.12;
uniform float crt_intensity : hint_range(0.0, 1.0) = 0.45;
uniform float scanline_intensity : hint_range(0.0, 1.0) = 0.18;

float random(vec2 uv) {
	return fract(sin(dot(uv.xy, vec2(12.9898, 78.233))) * 43758.5453123);
}

void fragment() {
	vec2 tc = SCREEN_UV;

	// recenter and scale
	tc = tc * 2.0 - vec2(1.0);
	tc *= scale_fac;

	// barrel distortion
	tc += (tc.yx * tc.yx) * tc * (distortion_fac - vec2(1.0));

	// vignette mask
	float mask = (1.0 - smoothstep(1.0 - feather_fac, 1.0, abs(tc.x)))
			   * (1.0 - smoothstep(1.0 - feather_fac, 1.0, abs(tc.y)));

	// return to 0-1 UV space
	tc = (tc + vec2(1.0)) / 2.0;

	// clip corners outside the curved screen — no return allowed in Godot fragment,
	// so we branch with if/else instead
	if (tc.x < 0.0 || tc.x > 1.0 || tc.y < 0.0 || tc.y > 1.0) {
		COLOR = vec4(0.0, 0.0, 0.0, 1.0);
	} else {
		// chromatic aberration
		float bleed = crt_intensity * 0.003;
		vec4 color = texture(screen_texture, tc);
		color.r = texture(screen_texture, tc + vec2(bleed, 0.0)).r;
		color.b = texture(screen_texture, tc - vec2(bleed, 0.0)).b;

		// noise / tape static
		float noise = random(tc + mod(TIME, 10.0));
		color.rgb -= vec3(noise * noise_fac);

		// scanlines
		float scanlines = sin(tc.y * 800.0 * 3.14159) * 0.04 * scanline_intensity;
		color.rgb -= vec3(scanlines);

		COLOR = vec4(color.rgb * mask, 1.0);
	}
}
