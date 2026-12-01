// Dedicated thin/volumetric foliage. CUSTOM0=(seed,variant,age,flex), CUSTOM1=(attachment,length).
shader_type spatial;
render_mode diffuse_burley, cull_disabled;
#include "res://Shaders/surface.gdshaderinc"
#include "res://Shaders/living_leaf_optics.gdshaderinc"
#include "res://Shaders/leaf_direct_light.gdshaderinc"
#include "res://Shaders/dead_plant_surface.gdshaderinc"
#include "res://Shaders/repr_skyvis.gdshaderinc"
uniform sampler2DArray tissue_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tissue_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tissue_physical : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D vein_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D vein_mask : filter_linear_mipmap_anisotropic, repeat_disable;
// ---- Material tuning (linear). Retune here; Godot SPECULAR 0.5 == F0 0.04. ----
const float FOLIAGE_ALBEDO_MAX = 0.55;   // per-channel ceiling for foliage albedo (chlorophyll leaves are ~0.05-0.20 green)
const float LEAF_SPEC_TOP_MIN = 0.25;    // ordinary adaxial specular at cuticle_sheen 0
const float LEAF_SPEC_TOP_MAX = 0.32;    // ordinary adaxial specular at cuticle_sheen 1
const float LEAF_SPEC_WAXY_ADD = 0.13;   // extra specular for waxy species (smoothstep(.40,.80,cuticle_sheen))
const float LEAF_SPEC_BACK = 0.18;       // abaxial specular
const float LEAF_ROUGH_FLOOR = 0.38;     // non-waxy roughness floor
const float LEAF_ROUGH_FLOOR_WAXY = 0.22;// roughness floor for waxy adaxial faces / glossy shapes
const float SHAPE_ROUGH_NEUTRAL = 0.55;  // OrganShape.Roughness default; at this value the shape changes nothing
const float SHAPE_ROUGH_WEIGHT = 0.6;
uniform vec3 leaf_top = vec3(.045,.14,.045);
uniform vec3 leaf_back = vec3(.14,.20,.09);
uniform vec3 top_pigment = vec3(-1.0);
uniform vec3 back_pigment = vec3(-1.0);
uniform float tissue_albedo_mode = 0.0;
uniform float tissue_gain = 1.0;
// Own-pool species: saturation of the texture's own colour around its luminance (1 = as baked).
uniform float tissue_saturation = 1.0;
uniform float leaf_roughness = .45;
uniform float back_roughness = .84;
uniform float leaf_transmission = .28;
uniform float transmission = -1.0;
uniform float cuticle_sheen = .35;
uniform float normal_strength = .45;
// Production lamina curvature, selected after 0x/2x/6x/12x stress captures.
uniform float lamina_curl_strength = 0.38;
uniform float vein_strength = .4;
uniform float wind_strength = 0.0;
uniform float plant_stiffness = 7.;
uniform float tissue_scale = 1.6;
uniform int tissue_layers = 4;
uniform float canopy_occlusion = .55;
// Shoot-level chlorophyll mottling; separate from unrelated UV texture noise.
uniform float leaf_pigment_mottle = 0.0;
uniform bool volumetric = false;
uniform int leaf_variegation = 0;
uniform int leaf_type = 0;
uniform int leaf_pattern = 0;
uniform float review_time = -1.;
uniform vec3 bioluminescence_color = vec3(0.0);
uniform float bioluminescence_strength = 0.0;
uniform float night_factor = 0.0;
uniform int emission_mask_mode = 0;
uniform bool clip_to_hex = false;
uniform float hex_apothem = 6.92820323;
uniform int leaf_class = 0; // 0 = thin herbaceous, 1 = thick succulent
uniform vec3 leaf_thickness_mm = vec3(0.20, 0.80, 0.10); // lamina, midrib, edge
uniform vec4 leaf_roughness_params = vec4(0.35, 0.65, 0.55, 0.25); // front, back, vein, wax
uniform vec3 leaf_transmission_color = vec3(0.45, 0.65, 0.15);
uniform vec3 leaf_curl_params = vec3(16.0, 0.25, 0.20); // edge_deg, cup, droop
uniform float farina_strength = 0.0;
uniform float leaf_turgor = 1.0;
uniform bool has_shoot_card = false;
uniform bool shoot_card_2x2 = false;
uniform sampler2D shoot_albedo_alpha : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D shoot_normal_rough : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D shoot_optics_growth : filter_linear_mipmap_anisotropic;
varying vec4 plant;
varying vec4 blade;
varying float corpse_decay;
varying vec3 position_world;
varying vec3 position_local;
varying vec3 v_obj_pos;

vec3 turn(vec3 p, vec3 axis, float angle) {
    return p*cos(angle) + cross(axis,p)*sin(angle) + axis*dot(axis,p)*(1.-cos(angle));
}
void vertex() {
    bool has_custom = (abs(INSTANCE_CUSTOM.x) + abs(INSTANCE_CUSTOM.y) + abs(INSTANCE_CUSTOM.z) + abs(INSTANCE_CUSTOM.w)) > 1e-4;
    plant = has_custom ? INSTANCE_CUSTOM : vec4(1.0, 1.0, 0.0, 0.35);
    corpse_decay = max(0.0, -plant.x);
    if (plant.x < 0.0) plant.x = fract(plant.w * 17.31);
    blade = CUSTOM0;
    // Review captures freeze review_time; live play uses the real clock.
    float clock = review_time >= 0.0 ? review_time : TIME;
    float inst_maturity = (has_custom && plant.z > 0.005) ? clamp(plant.z, 0.0, 1.0) : 1.0;
    float inst_turgor = has_custom ? clamp(plant.y, 0.0, 1.0) * leaf_turgor : leaf_turgor;
    bool is_shoot_card = has_shoot_card && UV2.y > 0.5 && UV2.x >= 2.9 && UV2.x < 4.0;
    if (is_shoot_card) {
        float card_maturity = plant.z > 0.005 ? clamp(plant.z, 0.0, 1.0) : 1.0;
        VERTEX *= mix(0.38, 1.0, card_maturity);
    }
    v_obj_pos = VERTEX;
    position_local = VERTEX;
    float blade_len = max(length(MODEL_MATRIX[2].xyz), 0.01);
    float basis_y_scale = max(length(MODEL_MATRIX[1].xyz), 0.002);
    if (UV2.y > 0.5 && !volumetric && leaf_class == 0 && !is_shoot_card) {
        vec2 unfurl_yz = leaf_unfurl_and_turgor_offset(UV, blade_len, inst_maturity, inst_turgor, leaf_curl_params);
        VERTEX.y += (unfurl_yz.x * blade_len) / basis_y_scale;
        VERTEX.z += unfurl_yz.y;
    }
    if (corpse_decay > 0.0 && UV2.y > 0.5) VERTEX.y += graph_dead_leaf_curl(VERTEX, corpse_decay);
    // Blade UV.x runs root→tip, so it is the natural bend/tip weight.
    float tip = clamp(UV.x, 0.0, 1.0);
    tip = tip * tip * (3.0 - 2.0 * tip);
    float leaf_len = clamp(CUSTOM1.w, 0.01, 0.5);
    float amp = clamp(leaf_len * 0.045, 0.0006, 0.0026);
    float flex_gain = mix(1.35, 0.85, inst_turgor) * clamp(3.5 / max(plant_stiffness, 0.5), 0.35, 2.2);
    float wind_gain = mix(0.50, 1.20, clamp(wind_strength, 0.0, 1.0)) * flex_gain;
    if (corpse_decay > 0.0) wind_gain *= 0.18;
    vec3 wp0 = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float phase = plant.w * 6.2831853 + blade.x * 2.4 + wp0.x * 0.9 + wp0.z * 0.7;
    // Slow primary air current (1.5–3 mm at the tip) plus a tiny normal flutter.
    // Displacement scales with tip weight, so the petiole stays anchored.
    VERTEX.x += sin(clock * 0.62 + phase) * amp * wind_gain * tip;
    VERTEX.z += cos(clock * 0.51 + phase * 1.13) * amp * 0.78 * wind_gain * tip;
    VERTEX += NORMAL * sin(clock * 2.70 + phase * 2.9) * 0.00055 * wind_gain * tip;
    position_world = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;

}
vec3 detail_normal(vec3 base, vec2 uv, vec3 detail) {
    return cotangent_normal(base, position_world, uv, detail);
}
void fragment() {
    vec2 frag_duv_dx = dFdx(UV);
    vec2 frag_duv_dy = dFdy(UV);
    vec3 frag_pw_dx = dFdx(position_world);
    vec3 frag_pw_dy = dFdy(position_world);
    if (clip_to_hex) {
        float d = max(abs(position_world.z), 0.8660254037844386 * abs(position_world.x) + 0.5 * abs(position_world.z)) - hex_apothem;
        if (d > 0.001) {
            discard;
        }
    }
    tissue_phase_mask = UV2.y > 0.5 ? 1.0 : 0.0;
    tissue_nonleaf_mask = (UV2.y < 0.5 && COLOR.a > 0.5) ? 1.0 : 0.0;
    // Invert backface normal so undersides do not render dark or inverted.
    if (!FRONT_FACING) {
        NORMAL = -NORMAL;
    }
    vec3 wn = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
    bool is_shoot_card = has_shoot_card && UV2.y > 0.5 && UV2.x >= 2.9 && UV2.x < 4.0;
    bool back = !FRONT_FACING && !volumetric;
    float side = back ? 1.0 : 0.0;
    float topf = 1.0 - side;
    float actual_trans = transmission >= 0.0 ? transmission : leaf_transmission;
    float ground_contact = smoothstep(0.0, 0.14, max(v_obj_pos.y, 0.0));
    float is_pilot_crown = step(1.6, v_obj_pos.y);
    float norm_h = mix(
        clamp(v_obj_pos.y, 0.0, 1.0),
        clamp((v_obj_pos.y - 4.2) / 13.5, 0.0, 1.0),
        is_pilot_crown
    );
    float radial_shell = clamp(length(v_obj_pos.xz) / 4.8, 0.0, 1.0);
    float pilot_interior_ao = mix(0.38, 1.0, 0.52 * norm_h + 0.48 * radial_shell)
        * (0.76 + 0.24 * smoothstep(-0.25, 0.65, wn.y));
    float inst_depth = 1.0 - canopy_occlusion * (1.0 - norm_h);
    float canopy_depth = mix(inst_depth, pilot_interior_ao, is_pilot_crown);
    vec3 through = vec3(0.0);
    float anatomy_diag = 0.0;
    if (is_shoot_card) {
        vec2 sc_duv_dx = frag_duv_dx * (shoot_card_2x2 ? 0.5 : 1.0);
        vec2 sc_duv_dy = frag_duv_dy * (shoot_card_2x2 ? 0.5 : 1.0);
        vec2 q_uv0 = shoot_card_quadrant_uv(UV, plant.w, shoot_card_2x2);
        vec4 sc_optics = textureGrad(shoot_optics_growth, q_uv0, sc_duv_dx, sc_duv_dy);
        float sc_clock = review_time >= 0.0 ? review_time : TIME;
        vec2 sc_uv = shoot_card_flutter_uv(UV, sc_optics.a, sc_clock, wind_strength, plant.w);
        vec2 q_uv = shoot_card_quadrant_uv(sc_uv, plant.w, shoot_card_2x2);
        sc_optics = textureGrad(shoot_optics_growth, q_uv, sc_duv_dx, sc_duv_dy);
        vec4 sc_alb = textureGrad(shoot_albedo_alpha, q_uv, sc_duv_dx, sc_duv_dy);
        vec4 sc_nrm = textureGrad(shoot_normal_rough, q_uv, sc_duv_dx, sc_duv_dy);
        float juv_edge = 0.0;
        float mat_val = plant.z;
        float cut_a = shoot_card_growth_alpha(sc_alb.a, sc_optics.r, mat_val, sc_uv, juv_edge);
        if (cut_a < 0.42) {
            discard;
        }
        float is_painted_stem = smoothstep(0.86, 0.92, sc_optics.b);
        float leaf_only = 1.0 - is_painted_stem;
        tissue_phase_mask *= leaf_only;

        vec3 sc_color = mix(sc_alb.rgb, sc_alb.rgb * vec3(1.18, 1.32, 0.85), juv_edge * 0.55 * leaf_only);
        float card_shift = (plant.x - 0.5) * 0.14;
        sc_color *= mix(vec3(1.0), vec3(1.0 + card_shift, 1.0 - card_shift * 0.20, 1.0 - card_shift * 0.60), leaf_only);
        vec3 actual_top = top_pigment.r >= 0.0 ? top_pigment : leaf_top;
        vec3 actual_back = back_pigment.r >= 0.0 ? back_pigment : leaf_back;
        vec3 back_ratio = clamp(actual_back / max(actual_top, vec3(0.008)), vec3(0.75), vec3(1.85));
        vec3 sc_under = leaf_abaxial_tint(sc_color * mix(vec3(1.0), back_ratio, 0.55), 1.0);
        sc_color = mix(sc_color, sc_under, side * leaf_only);
        // Subtle crevice tint only; primary cavity darkening belongs in AO.
        sc_color *= mix(0.82, 1.0, sc_optics.g);
        sc_color *= mix(vec3(0.84, 0.81, 0.76), vec3(1.0), ground_contact);
        float own_tissue = step(0.5, tissue_albedo_mode);
        sc_color = mix(vec3(dot(sc_color, vec3(0.333))) * vec3(1.25, 1.05, 0.55), sc_color, mix(0.3, 0.78, own_tissue) + mix(0.7, 0.22, own_tissue) * smoothstep(0.0, 0.45, plant.y));

        vec3 bent_n = finite_surface_normal(vec3(sc_nrm.rg * 2.0 - 1.0, max(sc_nrm.b * 2.0 - 1.0, 0.15)), vec3(0.0, 0.0, 1.0));
        vec3 mapped = detail_normal(wn, sc_uv, bent_n);
        NORMAL = finite_surface_normal((VIEW_MATRIX * vec4(mapped, 0.0)).xyz, vec3(0.0, 0.0, 1.0));
        float sc_det = frag_duv_dx.x * frag_duv_dy.y - frag_duv_dy.x * frag_duv_dx.y;
        vec3 sc_fiber_w = (frag_pw_dx * frag_duv_dy.y - frag_pw_dy * frag_duv_dx.y) / (abs(sc_det) > 1e-7 ? sc_det : 1.0);
        vec3 sc_fiber_v = (VIEW_MATRIX * vec4(sc_fiber_w, 0.0)).xyz;
        float sc_fiber_len = length(sc_fiber_v);
        tissue_fiber_view = sc_fiber_len > 1e-5 ? sc_fiber_v / sc_fiber_len : vec3(1.0, 0.0, 0.0);
        tissue_fiber_mask = (sc_fiber_len > 1e-5 && abs(sc_det) > 1e-7) ? 0.45 * leaf_only * topf : 0.0;

        float waxiness = smoothstep(0.15, 0.72, cuticle_sheen) * leaf_only;
        float wax_top = waxiness * topf;
        float species_front_r = mix(leaf_roughness, leaf_roughness_params.x, 0.65);
        float target_r = mix(species_front_r, max(back_roughness, leaf_roughness_params.y), side);
        float sc_rough = mix(clamp(sc_nrm.a, 0.16, 0.94), target_r, 0.55);
        sc_rough = mix(sc_rough, clamp(leaf_roughness_params.w, 0.16, 0.32), wax_top * 0.72);
        if (farina_strength > 0.001) {
            float micro_f = leaf_micro_fade(CAMERA_POSITION_WORLD, position_world);
            float far_dust = clamp(farina_strength * leaf_only, 0.0, 0.95);
            float luma_sc = dot(sc_color, vec3(0.2126, 0.7152, 0.0722));
            vec3 cool_sage = vec3(clamp(luma_sc * 1.25 + 0.09, 0.08, 0.38)) * vec3(0.92, 0.99, 1.06);
            sc_color = mix(sc_color, cool_sage, far_dust * 0.42 * mix(0.85, 1.0, micro_f));
            sc_rough = mix(sc_rough, clamp(0.84 + 0.08 * farina_strength, 0.82, 0.94), far_dust * 0.85);
            wax_top *= (1.0 - far_dust);
        }
        sc_rough = mix(sc_rough, 0.82, is_painted_stem);
        float rough_floor_sc = mix(0.36, 0.18, wax_top);
        ROUGHNESS = clamp(sc_rough, mix(rough_floor_sc, 0.80, is_painted_stem), 0.96);
        ALBEDO = min(sc_color, vec3(FOLIAGE_ALBEDO_MAX));

        tissue_wax_off = 1.0 - wax_top;
        float spec_top = mix(LEAF_SPEC_TOP_MIN, LEAF_SPEC_TOP_MAX, cuticle_sheen) + LEAF_SPEC_WAXY_ADD * wax_top;
        float leaf_spec = volumetric ? 0.30 : mix(LEAF_SPEC_BACK, spec_top, topf * (1.0 - farina_strength * 0.65));
        SPECULAR = mix(leaf_spec, 0.16, is_painted_stem);
        float velvet_rim = smoothstep(0.10, 0.55, farina_strength) * 0.38;
        RIM = max(mix(0.18, 0.48, cuticle_sheen) * (1.0 - farina_strength * 0.45), velvet_rim) * leaf_only;
        tissue_rim = RIM;
        tissue_is_thick = float(leaf_class == 1);
        tissue_trans_tint_set = 1.0;
        tissue_trans_tint = clamp(leaf_transmission_color * 1.85, vec3(0.08), vec3(1.6));

        float sc_thick = clamp(sc_optics.b, 0.0, 1.0);
        tissue_tau = mix(0.18, 1.85, sc_thick);
        through = leaf_through(ALBEDO, actual_trans * leaf_only, sc_thick, mix(0.30, 1.50, sc_thick), side);

        AO = clamp(mix(0.46, 1.0, sc_optics.g) * mix(0.64, 1.0, ground_contact) * canopy_depth, 0.24, 1.0);
        AO_LIGHT_AFFECT = mix(0.55, 0.78, is_pilot_crown);
    } else {
    float cam_dist = length(CAMERA_POSITION_WORLD - position_world);
    float micro_fade = leaf_micro_fade(CAMERA_POSITION_WORLD, position_world);
    float seed = fract(blade.x+plant.w*.618);
    float tl = float(max(tissue_layers,1));
    float layer = mod(blade.y+floor(plant.w*4.),tl);
    vec2 tissue_uv = UV*vec2(tissue_scale,tissue_scale*.7)+vec2(seed*3.13,seed*7.31);
    float blend = .12 + .18*(.5+.5*sin(UV.x*3.14159+seed*6.28));
    float second = mod(layer+1.,tl);
    // Sampled early: the baked physical channels (thickness/striation) steer the
    // structural venation before the pigment is composed.
    vec4 physical = mix(texture(tissue_physical,vec3(tissue_uv,layer)),
        texture(tissue_physical,vec3(tissue_uv,second)),blend);
    vec3 photograph = mix(texture(tissue_color,vec3(tissue_uv,layer)).rgb,
        texture(tissue_color,vec3(tissue_uv,second)).rgb,blend);
    // Masters are normalized offline: luminance carries pigment variation, not height.
    photograph *= 2.; // Offline masters use a linear .5 neutral reference.
    vec3 actual_top = top_pigment.r >= 0.0 ? top_pigment : leaf_top;
    vec3 actual_back = back_pigment.r >= 0.0 ? back_pigment : leaf_back;
    vec3 pigment = mix(actual_top, actual_back, side);
    pigment = leaf_abaxial_tint(pigment, side);
    // Photo variation plus stable organ-specific pigment clouding: avoid paint-flat laminae.
    vec3 color = pigment*mix(vec3(1.),photograph,.92);
    if (tissue_albedo_mode > 0.5) {
        // Own-pool species: the baked texture IS the albedo (linear). Underside = same tissue
        // scaled by the species back/top pigment ratio, pulled toward its own luminance.
        vec3 own = photograph * .5 * tissue_gain;
        own = max(mix(vec3(dot(own, vec3(.2126,.7152,.0722))), own, tissue_saturation), vec3(0.0));
        vec3 ratio = clamp(actual_back / max(actual_top, vec3(.004)), vec3(.6), vec3(1.8));
        vec3 under = own * mix(vec3(1.), ratio, .6);
        under = mix(under, vec3(dot(under, vec3(.2126,.7152,.0722))), .25);
        color = mix(own, under, side);
    }
    // High-frequency epidermal variation is only resolved close to camera; fade
    // it to its neutral value instead of paying for subpixel noise everywhere.
    if (micro_fade > 0.01) {
        float meso = leaf_mesophyll_pattern(UV, seed);
        color *= mix(1.0, mix(0.95, 1.05, clamp((meso - 0.94) / 0.12, 0.0, 1.0)), micro_fade);
    }
    // Stable organ and plant identity shift chlorophyll against warmer pigments.
    // CUSTOM0 carries a fixed per-leaf pseudo-age, not simulation age; the tip shift is subtle.
    float pigment_age = clamp(blade.z, 0.0, 1.0);
    // Own-pool species carry their identity in the texture: keep only a little per-leaf drift.
    float own_tissue = step(.5, tissue_albedo_mode);
    float pigment_shift = ((seed - .5) * .18 + (pigment_age - .5) * .12) * mix(1.0, .35, own_tissue);
    color *= vec3(1.0 + pigment_shift, 1.0 - pigment_shift * .22,
                  1.0 - pigment_shift * .65);
    float tip_age = smoothstep(.72, 1.0, UV.x) * pigment_age * .10;
    color *= mix(vec3(1.0), vec3(1.0, .95, .70), tip_age); // tips pale/dry by losing blue+green, never gaining
    // Two spectral bands covary spatially, as they do under varying chlorophyll
    // density. Coherent over the blade, seed-stable, no screen-space flicker.
    if (leaf_pigment_mottle > 0.001 && micro_fade > 0.01) {
        float chlorophyll = vnoise(UV * vec2(7.1, 10.8) +
            vec2(seed * 16.31, seed * 25.77));
        float mottle = (chlorophyll - .5) * leaf_pigment_mottle * micro_fade;
        color *= clamp(vec3(1.0 - .42*mottle,
                            1.0 + .32*mottle,
                            1.0 - .58*mottle), vec3(.10), vec3(2.30));
    }
    color *= mix(1.0,.94,smoothstep(.36,.50,abs(UV.y-.5)));
    vec4 anatomy = texture(vein_mask,UV);
    // Structural vascular architecture. The baked mask only carries a uniform
    // fine reticulum, so the midrib and arched pinnate secondaries are rebuilt
    // from the blade's own UV frame and stay readable at any leaf size.
    float along = clamp(UV.x, 0.0, 1.0);
    float across = UV.y - 0.5;
    float abs_across = abs(across) * 2.0;
    // Thick/succulent laminae, grasses, needles, and peltate pads suppress pinnate arching.
    bool is_peltate = (leaf_pattern == 8);
    bool suppress_pinnate = volumetric || leaf_class == 1 || leaf_type == 1 || leaf_type == 4 || leaf_type == 5 || leaf_pattern == 7 || is_peltate;
    float striation = smoothstep(0.55, 0.95, physical.b);
    float pinnate = suppress_pinnate ? 0.0 : (1.0 - striation * 0.7);
    // Tapering primary midrib, widest at the petiole.
    float midrib_halfw = mix(0.042, 0.008, pow(along, 0.75));
    float midrib = is_peltate ? 0.0 : (1.0 - smoothstep(0.0, midrib_halfw, abs_across));
    float midrib_profile = is_peltate ? 0.0 : cos(clamp(across / max(midrib_halfw, 0.001), -1.0, 1.0) * 1.5707963);
    // Pinnate secondaries leave the midrib and arch forward toward the margin.
    float sec_coord = along * 7.5 - pow(abs_across, 1.35) * 1.65 + seed * 1.7;
    float sec_dist = abs(fract(sec_coord) - 0.5);
    // Widen the band by the local pixel footprint so distant arches fade instead of moiring.
    float sec_aa = max(fwidth(sec_coord), 0.0);
    float sec_vein = (1.0 - smoothstep(0.02, 0.085 + sec_aa, sec_dist)) * smoothstep(0.02, 0.14, abs_across) * (1.0 - smoothstep(0.78, 0.98, abs_across)) * (1.0 - smoothstep(0.88, 0.99, along)) * pinnate;
    if (is_peltate) {
        vec2 pd = UV - vec2(0.5);
        float prad = length(pd) * 2.0;
        float pang = atan(pd.y, pd.x);
        float pr = pow(0.5 + 0.5 * cos(pang * 11.0 + 0.14 * sin(prad * 6.0)), 8.0) * smoothstep(0.06, 0.22, prad) * (1.0 - smoothstep(0.76, 0.98, prad));
        sec_vein = pr * 0.78;
    } else if (leaf_type == 5) {
        sec_vein = pow(0.5 + 0.5 * cos(abs_across * 16.0 * 3.14159265), 4.0) * 0.30 * (1.0 - smoothstep(0.82, 0.99, abs_across));
    }
    // Inter-vein bullate pillows: the mesophyll domes between successive arches.
    float bullate = sin(fract(sec_coord) * 3.14159265) * smoothstep(0.04, 0.22, abs_across) * (1.0 - smoothstep(0.75, 0.96, abs_across)) * pinnate;
    float struct_vein = clamp(max(midrib, sec_vein * 0.72), 0.0, 1.0);
    color *= 1.+(blade.z-.5)*.08+(plant.x-.5)*.05;
    // Basal petiole collar: the lamina is inserted into the stalk, so its first
    // centimetres sit in the petiole's shadow.
    color *= mix(0.74, 1.0, smoothstep(0.0, 0.09, along));
    // The thinner margin dries and reddens slightly ahead of the lamina.
    color = mix(color, color * vec3(1.0, 0.92, 0.74), smoothstep(0.78, 0.98, abs_across) * 0.28);
    // Inter-vein mesophyll is richer and slightly deeper green than the raised vascular bundles,
    // making the primary midrib and arched pinnate secondaries read clearly at close range.
    color *= mix(1.0, 0.92 + 0.10 * bullate, (1.0 - struct_vein) * 0.55);
    // Pale yellow-green/amber vascular bundle tone; the abaxial rib is paler still.
    color = mix(color, color * vec3(0.96, 0.97, 0.90) + vec3(0.010, 0.012, 0.006), struct_vein * (0.35 + 0.15 * side));
    color = mix(color, color * vec3(0.98, 1.0, 0.95) + vec3(0.004, 0.005, 0.002), anatomy.r * vein_strength * 0.40);
    // actual_back already supplies the species' abaxial pigment; apply only a restrained
    // underside matte shift instead of double-brightening the back face.
    color *= mix(vec3(1.0), vec3(0.94, 0.96, 0.92), side);
    // Pale midrib/veins and young-leaf freshness; lift only genuinely crushed blacks.
    color = mix(color, color*vec3(.98,1.0,.93)+vec3(.003,.004,.001), anatomy.r*topf*.05);
    color *= mix(1.04, 1., smoothstep(.010,.045,dot(color,vec3(.2126,.7152,.0722))));
    // Top-surface variegation (1, 2) was painted over shared pools; an own-pool texture already carries
    // its markings. Underside (3) and crystal (5) recipes are not in the texture, so they stay.
    if (own_tissue > .5 && leaf_variegation <= 2) {}
    else if (leaf_variegation == 1) color = mix(color, vec3(dot(color,vec3(.33)))*vec3(1.45,1.60,1.30)+.015, anatomy.r*topf*.6);
    else if (leaf_variegation == 2) color = mix(color, vec3(.30,.34,.32), smoothstep(.45,.65,texture(tissue_physical,vec3(tissue_uv*.5,layer)).b)*(1.-anatomy.r)*topf*.55);
    else if (leaf_variegation == 3) color = mix(color, vec3(.20,.025,.07)*(.8+.4*photograph.g), side*.85);
    if (volumetric) color = mix(color,srgb_to_linear(COLOR.rgb),smoothstep(.64,.99,UV.x)*.72);
    float window_tip = 0.0;
    if (leaf_variegation == 5) {
        // Vitreous window-tip succulent (glassfinger): smooth turgid epidermis without grainy
        // cellular/styrofoam noise, transitioning cleanly into a translucent cyan window tip.
        color = mix(pigment, color, 0.28);
        float ridge = 1.0 - smoothstep(0.04, 0.44, abs(across));
        float cell_soft = 0.5;
        if (micro_fade > 0.01 && cam_dist < 4.0) {
            float cellA = vnoise(vec2(along * 4.5, UV.y * 4.0) + seed * 23.7);
            cell_soft = mix(0.5, smoothstep(0.22, 0.82, cellA), micro_fade);
        }
        float reach = smoothstep(0.36, 0.90, along);
        window_tip = reach * (0.45 + 0.55 * ridge);
        float frost = (0.50 + 0.50 * cell_soft) * window_tip;
        vec3 azure = vec3(0.014, 0.055, 0.185);
        vec3 azureClear = vec3(0.028, 0.155, 0.380);
        color = mix(color, mix(azure, azureClear, cell_soft), clamp(frost, 0.0, 1.0) * 0.78);
        float flush = smoothstep(0.86, 1.0, along);
        color = mix(color, vec3(0.36, 0.040, 0.052), flush * 0.58);
    }
    vec3 micro = unpack_normal(mix(texture(tissue_normal,vec3(tissue_uv,layer)).rgb,texture(tissue_normal,vec3(tissue_uv,second)).rgb,blend));
    vec3 veins = unpack_normal(texture(vein_normal,UV).rgb);
    // Add slopes, retaining both tissue relief and structural veins.
    // Physically directional blade curl: midrib-to-margin roll and longitudinal
    // pitch, coherent across each blade. Exaggeration is intentional at >1.
    float transverse = UV.y - .5;
    float edge_roll = sign(transverse) * smoothstep(.07,.46,abs(transverse));
    float leaf_span = smoothstep(.03,.23,UV.x) * (1.0 - smoothstep(.87,.99,UV.x));
    float individual_roll = mix(-1.,1.,step(.5,fract(seed*13.71)));
    vec2 lamina_slope = vec2(
        cos(UV.x * 3.14159265) * .34 * leaf_span,
        edge_roll * sin(UV.x*3.14159265) * leaf_span * individual_roll * .85);
    // Analytical relief of the vascular hierarchy itself.
    // Adaxial: a narrow channeled rib with convex bullate mesophyll cushions
    // between the secondaries. Abaxial: rib and veins stand proud as a keel.
    float rib_polarity = mix(-0.60, 1.0, side);
    float sec_polarity = mix(1.0, -1.0, side);
    float sec_arc_d = cos(fract(sec_coord) * 3.14159265) * sec_polarity;
    float midrib_d = -sin(clamp(across / max(midrib_halfw, 0.001), -1.0, 1.0) * 1.5707963);
    vec2 struct_slope = vec2(
        midrib_profile * rib_polarity * 0.055 + sec_arc_d * pinnate * 0.10,
        midrib_d * rib_polarity * 0.085 + sec_arc_d * pinnate * (0.20 + 0.06 * bullate));
    float micro_smooth = leaf_variegation == 5 ? 0.14 * (1.0 - window_tip * 0.85) : 1.0;
    float struct_scale = leaf_variegation == 5 ? 0.10 : mix(0.70, 1.15, clamp(vein_strength, 0.0, 1.0));
    vec3 slopes = normalize(vec3(
        micro.xy*normal_strength*micro_smooth + veins.xy*vein_strength*mix(-0.32, 1.05, side)*micro_smooth
        + lamina_curl_strength * lamina_slope
        + struct_slope * struct_scale, 1.));
    vec3 mapped=detail_normal(wn,UV,slopes);
    NORMAL=finite_surface_normal((VIEW_MATRIX*vec4(mapped,0.)).xyz, vec3(0.0,0.0,1.0));
    // Reconstruct plant-fiber orientation from true mesh UV derivatives,
    // not from the camera plane; rotate into the custom light's view frame.
    float det = frag_duv_dx.x * frag_duv_dy.y - frag_duv_dy.x * frag_duv_dx.y;
    vec3 fiber_world = (frag_pw_dx * frag_duv_dy.y - frag_pw_dy * frag_duv_dx.y) /
        (abs(det) > 1e-7 ? det : 1.0);
    vec3 fiber_view = (VIEW_MATRIX * vec4(fiber_world, 0.0)).xyz;
    float fiber_len = length(fiber_view);
    tissue_fiber_view = fiber_len > 1e-5 ? fiber_view / fiber_len : vec3(1.0, 0.0, 0.0);
    tissue_fiber_mask = fiber_len > 1e-5 && abs(det) > 1e-7 ? (1.0 - side) : 0.0;
    color *= mix(vec3(0.84, 0.81, 0.76), vec3(1.0), ground_contact);
    color *= mix(.93,1.07,fract(seed*5.3+plant.x*2.1))*vec3(1.,1.,mix(.95,1.03,fract(seed*3.7)));
    ALBEDO=mix(vec3(dot(color,vec3(.333)))*vec3(1.25,1.05,.55),color,mix(.3, .78, own_tissue)+mix(.7, .22, own_tissue)*smoothstep(0.,.45,plant.y));
    ALBEDO=min(ALBEDO, vec3(FOLIAGE_ALBEDO_MAX));
    // Shape roughness rides in COLOR.a (PlantCompiler.ShapeRoughAlpha): a = .55 + .44*r; a>=.995 means unset.
    float shape_set = (UV2.y > 0.5 && COLOR.a >= 0.55 && COLOR.a < 0.995) ? 1.0 : 0.0;
    float shape_rough = clamp((COLOR.a - 0.55) / 0.44, 0.0, 1.0);
    float shape_gloss = shape_set * smoothstep(0.35, 0.20, shape_rough);
    float waxiness = max(smoothstep(0.15, 0.72, cuticle_sheen), shape_gloss);
    float wax_top = waxiness * topf;
    // Species-specific cuticular gloss on adaxial face; rougher, paler abaxial face; raised rough vascular ribs.
    float wax = cuticle_sheen * topf;
    float base_front_r = mix(leaf_roughness, leaf_roughness_params.x, 0.5);
    ROUGHNESS=mix(base_front_r - wax * 0.08, back_roughness + 0.08, side) + (physical.r - 0.5) * 0.12 * micro_smooth - anatomy.r * 0.02;
    ROUGHNESS = mix(ROUGHNESS, leaf_roughness_params.z, struct_vein * 0.55);
    ROUGHNESS += shape_set * (shape_rough - SHAPE_ROUGH_NEUTRAL) * SHAPE_ROUGH_WEIGHT;
    float eff_farina = farina_strength * (1.0 - window_tip * 0.90);
    if (eff_farina > 0.001) {
        leaf_farina(UV, along, abs_across, eff_farina, seed, micro_fade, ALBEDO, ROUGHNESS, wax_top);
    }
    if (window_tip > 0.01) {
        ROUGHNESS = mix(ROUGHNESS, 0.19, window_tip * 0.78);
        wax_top = max(wax_top, window_tip * 0.85);
    }
    tissue_wax_off = 1.0 - wax_top;
    float rough_floor = mix(LEAF_ROUGH_FLOOR, mix(LEAF_ROUGH_FLOOR_WAXY, leaf_roughness_params.w, 0.45), wax_top);
    rough_floor = mix(rough_floor, 0.78, clamp(eff_farina * 0.92, 0.0, 0.88));
    if (window_tip > 0.01) {
        rough_floor = mix(rough_floor, 0.18, window_tip * 0.80);
    }
    ROUGHNESS=clamp(ROUGHNESS, rough_floor, 0.96);
    // Filter unresolved normal detail into the specular lobe instead of allowing
    // subpixel veins/folds to flash white as the camera or blade moves.
    vec3 normal_dx = dFdx(NORMAL), normal_dy = dFdy(NORMAL);
    float normal_variance = dot(normal_dx, normal_dx) + dot(normal_dy, normal_dy);
    if (!(normal_variance >= 0.0 && normal_variance < 1e12)) normal_variance = 0.0;
    ROUGHNESS = clamp(sqrt(ROUGHNESS * ROUGHNESS + min(2.0 * normal_variance, .22)), rough_floor, 1.0);
    float spec_top = mix(LEAF_SPEC_TOP_MIN, LEAF_SPEC_TOP_MAX, cuticle_sheen) + LEAF_SPEC_WAXY_ADD * wax_top;
    spec_top = mix(spec_top, 0.45, shape_gloss * (1.0 - eff_farina * 0.8));
    float vol_spec = mix(mix(0.30, 0.08, clamp(eff_farina * 1.20, 0.0, 0.90)), 0.44, window_tip);
    SPECULAR=volumetric ? vol_spec : mix(LEAF_SPEC_BACK, spec_top, topf * (1.0 - eff_farina * 0.55));
    // Structural veins and midrib are physically thicker than the thin laminar margin.
    float edge_band = max(smoothstep(0.72, 0.98, abs_across), smoothstep(0.80, 0.99, along));
    float local_mm = mix(mix(leaf_thickness_mm.x, leaf_thickness_mm.y, struct_vein), leaf_thickness_mm.z, edge_band * (1.0 - midrib * 0.7));
    float vein_thickness = clamp(max(anatomy.g * 0.75 + anatomy.r * 0.25, struct_vein * 0.88), 0.0, 1.0);
    RIM = mix(0.18, 0.48, cuticle_sheen) * (1.0 - farina_strength * 0.45);
    tissue_rim = RIM;
    tissue_is_thick = float(leaf_class == 1);
    tissue_trans_tint_set = 1.0;
    tissue_trans_tint = clamp(leaf_transmission_color * 1.85, vec3(0.08), vec3(1.6));
    float base_tau = leaf_class == 1
        ? clamp(local_mm * 0.28 * mix(1.0, 0.35, edge_band) + anatomy.r * 0.35, 0.25, 3.2)
        : clamp(local_mm * 1.85 + mix(0.25, 0.95, physical.b) + anatomy.r * 0.85, 0.15, 3.0);
    float tau = leaf_vein_tau(base_tau, vein_thickness, side);
    tissue_tau = tau;
    float frag_turgor = clamp(plant.y * leaf_turgor, 0.0, 1.0);
    through = leaf_class == 1
        ? leaf_through_thick(ALBEDO, actual_trans, local_mm, edge_band, frag_turgor, leaf_transmission_color)
        : leaf_through(ALBEDO, actual_trans, vein_thickness,
            clamp(local_mm * 3.5 + mix(0.35, 0.85, physical.b), 0.35, 1.6), side) * mix(.65, 1., physical.g);
    // Direct transmission is owned by light() (leaf_direct_light.gdshaderinc);
    // built-in BACKLIGHT/SSS_TRANSMITTANCE_* would duplicate it, so none are written.
    float basal_ao = mix(0.76, 1.0, smoothstep(0.0, 0.22, along));
    float furrow_ao = 1.0 - 0.14 * (1.0 - bullate) * pinnate * (1.0 - struct_vein);
    float ao = basal_ao * furrow_ao * mix(0.64, 1.0, ground_contact);
    AO = clamp(ao * canopy_depth, 0.16, 1.0);
    AO_LIGHT_AFFECT = mix(0.55, 0.78, is_pilot_crown);
    anatomy_diag = anatomy.r;
    }
    float repr_ao = 1.0;
    if (repr_skyvis_strength > 0.0) { // L1 cached occlusion (default off)
        repr_ao = repr_sky_ao(position_world, wn, UV2.y >= .5);
        AO *= repr_ao;
        AO_LIGHT_AFFECT = min(AO_LIGHT_AFFECT, REPR_SKYVIS_LIGHT_AFFECT);
    }
    if (!is_shoot_card && UV2.y < .5 && COLOR.a > .5) {
        ALBEDO=srgb_to_linear(COLOR.rgb);
        NORMAL=finite_surface_normal((VIEW_MATRIX*vec4(wn,0.)).xyz, vec3(0.0,0.0,1.0));
        ROUGHNESS=.72;
        SPECULAR=.20;
        tissue_rim=0.0;
    }
    if (UV2.x < -3.5) ALBEDO = srgb_to_linear(COLOR.rgb); // Quillsedge longitudinal pigment gradient.
    ALBEDO *= mix(1.0, mix(0.52, 1.06, canopy_depth), is_pilot_crown);
    float marked_nodule = step(1.30, UV2.x) * (1.0 - step(1.50, UV2.x)) * step(0.5, UV2.y);
    float gill_mask = step(0.5, UV2.x) * (1.0 - step(1.5, UV2.x));
    float seed_head_mask = step(1.30, UV2.x) * (1.0 - step(1.50, UV2.x));
    float center_stripe = (1.0 - smoothstep(0.16, 0.25, abs(UV.y - 0.5))) * step(0.5, UV2.y);
    float edge_distance = min(min(UV.x, 1.0 - UV.x), 0.5 - abs(UV.y - 0.5));
    float edge_strip = (1.0 - smoothstep(0.025, 0.075, edge_distance)) * step(0.5, UV2.y);
    float night_mask = 0.0;
    if (emission_mask_mode == 1) night_mask = 1.0;
    else if (emission_mask_mode == 2) night_mask = marked_nodule;
    else if (emission_mask_mode == 3) night_mask = gill_mask * float(FRONT_FACING);
    else if (emission_mask_mode == 4) night_mask = seed_head_mask;
    else if (emission_mask_mode == 5) night_mask = center_stripe;
    else if (emission_mask_mode == 6) night_mask = edge_strip;
    // 10: everything except the ground colony mat (UV2.x = -1), so only upright structures glow.
    else if (emission_mask_mode == 10) night_mask = 1.0 - step(UV2.x, -0.5) * step(-1.5, UV2.x);
    else night_mask = smoothstep(0.45, 0.60, UV2.y);
    EMISSION = bioluminescence_color * bioluminescence_strength * night_factor * night_mask;
    if (corpse_decay > 0.0) {
        vec2 dry_uv = UV * 5.0;
        float dry = graph_plant_dryness(dry_uv, corpse_decay);
        ALBEDO = graph_dead_plant_color(ALBEDO, dry_uv, dry, false);
        ROUGHNESS = mix(ROUGHNESS, 0.86, dry);
        SPECULAR = mix(SPECULAR, 0.12, dry);
        through *= 1.0 - dry;
        tissue_phase_mask *= 1.0 - dry;
        tissue_fiber_mask *= 1.0 - dry;
        tissue_rim *= 1.0 - dry;
        tissue_wax_off = mix(tissue_wax_off, 1.0, dry);
        EMISSION *= 1.0 - dry;
    }
    // Emission-only instrument readouts; never used in the production mode.
    if (tissue_material_diagnostic != 0) {
        vec3 world_normal = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
        vec3 display = tissue_material_diagnostic == 1 ? ALBEDO :
            tissue_material_diagnostic == 2 ? world_normal * .5 + .5 :
            tissue_material_diagnostic == 3 ? vec3(ROUGHNESS) :
            tissue_material_diagnostic == 4 ? through :
            vec3(anatomy_diag);
        ALBEDO = vec3(0.0);
        BACKLIGHT = vec3(0.0);
        SPECULAR = 0.0;
        EMISSION = display;
    }
    ALBEDO = clamp(ALBEDO, vec3(0.0), vec3(FOLIAGE_ALBEDO_MAX));
    if (repr_skyvis_strength > 0.0) EMISSION += repr_sky_bounce(ALBEDO, wn, repr_ao, UV2.y >= .5); // L1b bounce (default off)
    if (tissue_light_diagnostic == 5) {
        SSS_STRENGTH = 0.0;
        SSS_TRANSMITTANCE_COLOR = vec4(0.0);
        SSS_TRANSMITTANCE_DEPTH = 0.1;
        SSS_TRANSMITTANCE_BOOST = 0.0;
        BACKLIGHT = vec3(0.0);
    }
}
