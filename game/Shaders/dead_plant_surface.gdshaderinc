uniform vec3 graph_dead_tint = vec3(0.23, 0.135, 0.058);

float graph_dead_leaf_curl(vec3 point, float decay) {
    float edge = pow(min(abs(point.x), 0.8), 1.7);
    float crinkle = 0.31 + 0.12 * sin(point.z * 19.0 + sign(point.x));
    return edge * crinkle * smoothstep(0.04, 0.54, decay);
}

float graph_plant_dryness(vec2 uv, float decay) {
    float blotch = vnoise(uv);
    return smoothstep(0.03, 0.57, decay * (0.75 + 0.50 * blotch));
}

vec3 graph_dead_plant_color(vec3 living, vec2 uv, float dry, bool bark) {
    float weathering = vnoise(uv * 2.7 + vec2(13.2, 8.1));
    vec3 dry_tissue = graph_dead_tint * mix(vec3(0.56, 0.42, 0.32), vec3(1.16, 1.10, 0.98), weathering);
    if (bark) dry_tissue = mix(living * vec3(0.8, 0.76, 0.69), dry_tissue * vec3(0.57, 0.57, 0.68), 0.32);
    return mix(living, dry_tissue, dry);
}
