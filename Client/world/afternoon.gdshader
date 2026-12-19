shader_type sky;

// Work in linear light. Keep the photographed cloud structure, with a wider warm horizon.
uniform sampler2D winter : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_dir;
uniform float brightness = 1.0;
uniform sampler2D cirrus : filter_linear_mipmap, repeat_enable;

void sky() {
    vec3 ray = EYEDIR;
    float up = max(ray.y, 0.0);
    float alignment = clamp(dot(ray, sun_dir), 0.0, 1.0);
    vec2 uv = vec2(0.5 + atan(ray.x, -ray.z) / TAU, acos(clamp(ray.y, -1., 1.)) / PI);
    vec3 photo = textureLod(winter, uv, 0.0).rgb;
    float low = exp(-up * 6.8);
    vec3 sky = mix(vec3(0.085, 0.225, 0.51), vec3(0.40, 0.65, 1.0), exp(-up * 2.9));
    vec3 horizon = mix(vec3(1.16, 1.16, 1.21), vec3(2.3, 1.24, 0.65), pow(alignment, 3.0));
    sky = mix(sky, horizon, low);
    // Thin broken strips at high altitude. Fade the projection well before the horizon.
    vec2 p = (ray.xz / (0.20 + up)) * vec2(0.060, 0.074);
    float veil = textureLod(cirrus, p, 4.1).g * 0.61
        + textureLod(cirrus, p * 2.14 + vec2(0.18, 0.54), 2.7).r * 0.39;
    float wisp = smoothstep(0.502, 0.665, veil) * smoothstep(0.025, 0.17, up);
    sky = mix(sky, vec3(1.5, 1.36, 1.28), 0.21 * wisp);
    sky = mix(sky, min(photo * 1.72, vec3(2.3)), 0.24);
    float distance_to_sun = length(sun_dir - ray);
    vec3 glow = vec3(1.0, 0.60, 0.29) * (0.19 * pow(alignment, 6.0)
        + 0.74 * exp(-distance_to_sun * 10.0) + 0.061 / (0.025 + distance_to_sun) * pow(alignment, 12.0));
    sky += glow + vec3(11.0, 8.3, 5.2) * (1.0 - smoothstep(0.007, 0.009, distance_to_sun));
    COLOR = brightness * mix(vec3(0.29, 0.32, 0.39), sky, smoothstep(-0.21, -0.01, ray.y));
}
