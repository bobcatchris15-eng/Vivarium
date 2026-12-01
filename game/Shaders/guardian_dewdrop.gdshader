// Guardian surface mode 5: refractive horn/coat dewdrop (transparent pass so modes 0-4 stay opaque).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;

uniform int mode = 5;
uniform vec3 base_color : source_color = vec3(0.88, 0.97, 1.0);
uniform float day_night : hint_range(0.0, 1.0) = 1.0;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
#include "res://Shaders/forest_canopy_radiance.gdshaderinc"

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float scene_depth(vec2 uv, mat4 inv_proj) {
    vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, texture(depth_tex, uv).r, 1.0);
    return -v.z / v.w;
}

void fragment() {
    vec3 n = normalize(NORMAL);
    vec3 v = normalize(VIEW);
    float ndotv = clamp(dot(n, v), 0.0, 1.0);
    float fresnel = 0.0204 + 0.9796 * pow(1.0 - ndotv, 5.0);

    // Snell refraction (IOR 1.0 -> 1.333 water) of the opaque horn/background behind the droplet.
    vec3 refr = refract(-v, n, 1.0 / 1.333);
    float gap = max(scene_depth(SCREEN_UV, INV_PROJECTION_MATRIX) + VERTEX.z, 0.0);
    vec2 refr_uv = clamp(SCREEN_UV + refr.xy * 0.018 * smoothstep(0.0002, 0.012, gap + 0.004), vec2(0.002), vec2(0.998));
    if (scene_depth(refr_uv, INV_PROJECTION_MATRIX) < -VERTEX.z) {
        refr_uv = SCREEN_UV;
    }
    vec3 behind = textureLod(screen_tex, refr_uv, 0.0).rgb;

    // Sky/canopy Fresnel reflection + crisp specular highlight.
    vec3 world_n = normalize((INV_VIEW_MATRIX * vec4(n, 0.0)).xyz);
    vec3 world_v = normalize(CAMERA_POSITION_WORLD - world_pos);
    vec3 refl = reflect(-world_v, world_n);
    vec3 sky_refl = forest_canopy_radiance(refl) * mix(0.35, 1.0, day_night);
    float sun_spot = pow(max(dot(refl, normalize(vec3(-0.34, 0.80, 0.50))), 0.0), 220.0) * mix(0.25, 1.0, day_night);

    ALBEDO = mix(behind * base_color, sky_refl, fresnel * 0.72);
    EMISSION = sky_refl * fresnel * 0.25 + vec3(1.0, 0.97, 0.92) * sun_spot * 0.65;
    ROUGHNESS = 0.03;
    METALLIC = 0.0;
    SPECULAR = 0.95;
    CLEARCOAT = 1.0;
    CLEARCOAT_ROUGHNESS = 0.02;
    ALPHA = mix(0.18, 0.85, fresnel);
}
