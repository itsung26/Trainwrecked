shader_type canvas_item;

uniform sampler2D falloff_curve : repeat_disable;

float sample_falloff_curve(float x) {
	return texture(falloff_curve, vec2(x, 0.5)).r;
}

float sample_falloff_function(vec2 uv_centered) {
	float distance_to_center = distance(uv_centered, vec2(0.0, 0.0));
	return sample_falloff_curve(distance_to_center);
}

void fragment() {
	vec2 UV_CENTERED = UV - vec2(0.5, 0.5);
	
	vec3 color = vec3(0.0);
	float alpha = sample_falloff_function(UV_CENTERED);
	COLOR = vec4(vec3(color), alpha);
}
