shader_type canvas_item;

// SUITBOUND THEME COLORS
uniform vec4 colour_1 : source_color = vec4(0.04, 0.03, 0.09, 1.0); // Deep Void Purple
uniform vec4 colour_2 : source_color = vec4(0.10, 0.08, 0.20, 1.0); // Charcoal Violet
uniform vec4 colour_3 : source_color = vec4(0.45, 0.05, 0.05, 1.0); // Blood Red

uniform float spin_time = 0.0;
uniform float contrast : hint_range(0.0, 5.0) = 2.0;
uniform float spin_amount : hint_range(0.0, 1.0) = 0.3;
uniform float pixel_filter = 700.0;

#define SPIN_EASE 0.5

void fragment() {
	vec2 resolution = 1.0 / SCREEN_PIXEL_SIZE;
	float pixel_size = length(resolution) / pixel_filter;

	// Pixelate and center UV
	vec2 uv = (floor(FRAGCOORD.xy * (1.0 / pixel_size)) * pixel_size - 0.5 * resolution) / length(resolution) - vec2(0.12, 0.0);
	float uv_len = length(uv);

	// Apply spin
	float speed = (spin_time * SPIN_EASE * 0.2) + 302.2;
	float new_pixel_angle = atan(uv.y, uv.x) + speed - SPIN_EASE * 20.0 * (1.0 * spin_amount * uv_len + (1.0 - 1.0 * spin_amount));
	vec2 mid = (resolution / length(resolution)) / 2.0;
	uv = vec2(uv_len * cos(new_pixel_angle) + mid.x, uv_len * sin(new_pixel_angle) + mid.y) - mid;

	// Paint distortion loop
	uv *= 30.0;
	float t = TIME * 2.0;
	vec2 uv2 = vec2(uv.x + uv.y);

	for (int i = 0; i < 5; i++) {
		uv2 += sin(max(uv.x, uv.y)) + uv;
		uv  += 0.5 * vec2(cos(5.1123314 + 0.353 * uv2.y + t * 0.131121), sin(uv2.x - 0.113 * t));
		uv  -= 1.0 * cos(uv.x + uv.y) - 1.0 * sin(uv.x * 0.711 - uv.y);
	}

	// Blend three colors
	float contrast_mod = (0.25 * contrast + 0.5 * spin_amount + 1.2);
	float paint_res = min(2.0, max(0.0, length(uv) * 0.035 * contrast_mod));
	float c1p = max(0.0, 1.0 - contrast_mod * abs(1.0 - paint_res));
	float c2p = max(0.0, 1.0 - contrast_mod * abs(paint_res));
	float c3p = 1.0 - min(1.0, c1p + c2p);

	COLOR = (0.3 / contrast) * colour_1
		+ (1.0 - 0.3 / contrast)
		* (colour_1 * c1p + colour_2 * c2p + vec4(c3p * colour_3.rgb, c3p * colour_1.a));
}
