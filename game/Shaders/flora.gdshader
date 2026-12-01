// Flora instances: baked vertex colours per species, multiplied by the per-instance MultiMesh colour (colonial
// moss/lichen cell tint; white = unchanged for ordinary species) before reaching COLOR here.
// INSTANCE_CUSTOM = (tint variation, health, wobble, seed).
// surface_mode picks the micro-detail: 0 moss (photo-scanned moss, CC0 ambientCG, tinted to the species),
// 1 lichen (lobed, crusty procedural relief), 2 vascular plants (veined, waxy leaves with translucency),
// 3 fungi (matte flesh, gills, growth zones), 4 slime mold (glossy streaming protoplasm).
// Sway and poke wobble are purely cosmetic.
shader_type spatial;
render_mode diffuse_burley, cull_disabled;

#include "res://Shaders/surface.gdshaderinc"
#include "res://Shaders/bark_fissure.gdshaderinc"
#include "res://Shaders/moss_aggregate.gdshaderinc"
#include "res://Shaders/living_leaf_optics.gdshaderinc"
#include "res://Shaders/leaf_direct_light.gdshaderinc"
#include "res://Shaders/dead_plant_surface.gdshaderinc"
#include "res://Shaders/repr_skyvis.gdshaderinc"

// ---- Material tuning (linear). Retune here; Godot SPECULAR 0.5 == F0 0.04. ----
const float FOLIAGE_ALBEDO_MAX = 0.55;   // vascular foliage / flowers ceiling (chlorophyll leaves are ~0.05-0.20 green)
const float BARK_ALBEDO_MAX = 0.45;      // bark / wood / lichen / moss ceiling
const float FUNGUS_ALBEDO_MAX = 0.75;    // pale fungi can be bright; keep below the old 0.98
const float BARK_GAIN = 1.0;             // was 1.38
const float HEARTWOOD_GAIN = 1.0;        // was 1.65
const float LEAF_SPEC_BACK = 0.18;
const float LEAF_SPEC_TOP_MIN = 0.25;
const float LEAF_SPEC_TOP_MAX = 0.32;
const float LEAF_SPEC_WAXY_ADD = 0.13;   // added for waxy species (smoothstep(.40,.80,cuticle_sheen))
const float LEAF_ROUGH_FLOOR = 0.38;     // non-waxy foliage roughness floor
const float LEAF_ROUGH_FLOOR_WAXY = 0.22;
const float STEM_SPEC = 0.22;
const float FLOWER_SPEC = 0.28;
const float FRUIT_SPEC = 0.50;
const float BARK_SPEC_MAX = 0.22;        // smooth bark; rougher bark fades to BARK_SPEC_MIN
const float BARK_SPEC_MIN = 0.12;
const float MOSS_LICHEN_SPEC = 0.10;
const float SHAPE_ROUGH_NEUTRAL = 0.55;  // OrganShape.Roughness default; at this value the shape changes nothing
const float SHAPE_ROUGH_WEIGHT = 0.6;

uniform float sway = 0.0;
uniform float stiffness = 1.0;
uniform bool dry_fungal_cuticle = false;
uniform int surface_mode = 2;
uniform bool dewbonnet_gills = false;
uniform sampler2D dewbonnet_gill_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float ghost_membrane = 0.0; // Species-specific thin fungal membrane lighting, never dewbonnet
uniform bool deform_leaf_tips = false;
uniform float review_time = -1.0;
uniform vec3 bioluminescence_color = vec3(0.0);
uniform float bioluminescence_strength = 0.0;
uniform float night_factor = 0.0;
uniform int emission_mask_mode = 0; // 0 foliage organs, 1 exposed body surface
uniform vec3 pampas_plume_color = vec3(0.82, 0.73, 0.54);
uniform vec3 leaf_top = vec3(0.07, 0.16, 0.055);
uniform vec3 leaf_back = vec3(0.14, 0.19, 0.09);
uniform int leaf_type = 0;
uniform int stem_family = 0;
uniform float vein_strength = 0.5;
uniform float cuticle_sheen = 0.3;
// Normal-only lamina roll: stress-tested separately from silhouettes.
uniform float lamina_curl_strength = 0.38;
uniform float leaf_transmission = 0.25;
uniform float canopy_occlusion = 0.52;
uniform int leaf_pattern = 0;
uniform bool pitcher_tissue = false;
// 0 none, 1 pale veins, 2 silver-patterned, 3 red-purple underside (+ flushed margins).
uniform int leaf_variegation = 0;
uniform bool single_leaf_sheets = false;
uniform sampler2D leaf_scan_col : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D leaf_scan_nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D leaf_scan_rgh : hint_roughness_r, filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec4 leaf_scan_rect = vec4(0.0);
uniform bool leaf_scan_swap = false;
uniform vec3 leaf_scan_gain = vec3(1.0);
uniform float leaf_scan_blend = 0.0;
uniform float leaf_scan_normal = 0.0;
uniform float bark_repeats_per_metre = 2.2;
uniform float bark_weathering = 0.3;
uniform vec3 bark_tint = vec3(0.7, 0.67, 0.61);
uniform float colony_relief = 0.4;
uniform float u_moss_aggregate = 0.75;
uniform float u_bark_fissures = 0.65;
uniform float u_living_stem = 0.80;
uniform sampler2D moss_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss_nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss_rgh : hint_roughness_r, filter_linear_mipmap_anisotropic, repeat_enable;

uniform sampler2D bark_col : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bark_nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bark_rgh : hint_roughness_r, filter_linear_mipmap_anisotropic, repeat_enable;

uniform vec3 top_pigment = vec3(-1.0);
uniform vec3 back_pigment = vec3(-1.0);
uniform float transmission = -1.0;
uniform int leaf_class = 0; // 0 = thin herbaceous, 1 = thick succulent
uniform vec3 leaf_thickness_mm = vec3(0.20, 0.80, 0.10);
uniform vec4 leaf_roughness_params = vec4(0.35, 0.65, 0.55, 0.25);
uniform vec3 leaf_transmission_color = vec3(0.45, 0.65, 0.15);
uniform float farina_strength = 0.0;
uniform float leaf_turgor = 1.0;
uniform bool has_shoot_card = false;
uniform bool shoot_card_2x2 = false;
uniform sampler2D shoot_albedo_alpha : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D shoot_normal_rough : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D shoot_optics_growth : filter_linear_mipmap_anisotropic;
uniform bool has_inflorescence_card = false;
uniform bool inflor_2x2 = false;
uniform sampler2D inflor_albedo_alpha : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D inflor_normal_rough : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D inflor_optics_growth : filter_linear_mipmap_anisotropic;
uniform bool prismatic_plume = false;
uniform int fungal_material_mode = 0; // 1=rain_jelly, 2=glass_antlers, 3=carrion_bell/reekhorn, 4=duskpuff, 5=dewbonnet
uniform int moss_material_mode = 0;   // 1=wet glossy film, 2=silky/velvet grazing sheen, 3=frosted/dewy cushion
uniform bool sundew_mucilage = false;
uniform bool velvet_flower = false;
uniform bool abaxial_sori = false;
uniform bool shoot_card_vertex_tint = false;

// Derivative frame follows each branch/leaf's authored UVs, including curved attachments.
vec3 surface_normal(vec3 base, vec3 p, vec2 uv, vec3 detail) {
    return cotangent_normal(base, p, uv, detail);
}

varying vec4 inst;
varying float corpse_decay;
varying vec3 world_pos;
varying vec3 obj_pos;

void vertex() {
    bool has_custom = (abs(INSTANCE_CUSTOM.x) + abs(INSTANCE_CUSTOM.y) + abs(INSTANCE_CUSTOM.z) + abs(INSTANCE_CUSTOM.w)) > 1e-4;
    inst = has_custom ? INSTANCE_CUSTOM : vec4(0.5, 1.0, 0.0, 0.35);
    corpse_decay = max(-inst.x, max(0.0, -10.0 - UV2.y));
    if (inst.x < 0.0) inst.x = fract(inst.w * 17.31);
    // Review captures freeze review_time; live play follows the real clock.
    float clock = review_time >= 0.0 ? review_time : TIME;
    bool is_shoot_card = has_shoot_card && UV2.y > 0.5 && UV2.x >= 2.9 && UV2.x < 4.0;
    bool is_inflor_card = has_inflorescence_card && UV2.y > 0.5 && UV2.x >= 4.0;
    if (is_shoot_card || is_inflor_card) {
        float card_maturity = inst.z > 0.005 ? clamp(inst.z, 0.0, 1.0) : 1.0;
        VERTEX *= mix(0.38, 1.0, card_maturity);
    }
    if (corpse_decay > 0.0 && UV2.y > 0.5 && !is_inflor_card) VERTEX.y += graph_dead_leaf_curl(VERTEX, corpse_decay);
    obj_pos = VERTEX;

    if (surface_mode == 4) {
        vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        float phase = clock * 1.8 - wp.x * 18.0 - wp.z * 11.0;
        // Micrometre-scale streaming thickness, never translation of the colony.
        VERTEX += NORMAL * (0.00018 * sin(phase));
    }

    if (surface_mode == 2) {
        // Micro-breeze for living foliage. Phase comes from world position plus the
        // per-instance seed; weight is tip-based for blades and height-based for stems,
        // so the base stays planted and only the free tissue drifts.
        float is_leaf = step(0.5, UV2.y);
        float tip = mix(clamp(VERTEX.y * 4.0, 0.0, 1.0), clamp(UV.x, 0.0, 1.0), is_leaf);
        tip = tip * tip * (3.0 - 2.0 * tip);
        vec3 wp0 = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        float phase = wp0.x * 1.10 + wp0.z * 0.80 + inst.w * 6.2831853 + inst.x * 2.1;
        float amp = 0.0019 * mix(0.50, 1.20, clamp(sway, 0.0, 1.0));
        if (corpse_decay > 0.0) amp *= 0.18;
        VERTEX.x += sin(clock * 0.61 + phase) * amp * tip;
        VERTEX.z += cos(clock * 0.49 + phase * 1.17) * amp * 0.80 * tip;
        // Tiny normal flutter only on blades, never on woody stems.
        VERTEX += NORMAL * sin(clock * 2.55 + phase * 2.7) * 0.00055 * tip * is_leaf;
    }

    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float lum(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

void fragment() {
    vec2 frag_duv_dx = dFdx(UV);
    vec2 frag_duv_dy = dFdy(UV);
    vec3 frag_pw_dx = dFdx(world_pos);
    vec3 frag_pw_dy = dFdy(world_pos);
    bool is_shoot_card = has_shoot_card && UV2.y > 0.5 && UV2.x >= 2.9 && UV2.x < 4.0;
    bool is_inflor_card = has_inflorescence_card && UV2.y > 0.5 && UV2.x >= 4.0;
    tissue_fiber_view = vec3(1.0, 0.0, 0.0);
    tissue_fiber_mask = 0.0;
    tissue_phase_mask = surface_mode == 4 ? 0.65 :
        (is_shoot_card || is_inflor_card || (surface_mode == 2 && UV2.y > .5 && (UV2.x < 1.2 || UV2.x >= 4.0)) ? 1.0 : 0.0);
    tissue_nonleaf_mask = !is_shoot_card && !is_inflor_card && surface_mode == 2 && ((UV2.x > 1.5 && UV2.y <= 0.5) || ((UV2.y >= 0.0 || corpse_decay > 0.0) && UV2.y < .5 && UV2.x < .5)) ? 1.0 : 0.0;
    // Shared light() uses optical thickness directly; slime is thin living plasmodium.
    tissue_tau = surface_mode == 4 ? 0.4 : 0.0;
    tissue_rim = 0.0;
    tissue_is_thick = float(surface_mode == 2 && leaf_class == 1);
    tissue_trans_tint_set = surface_mode == 2 ? 1.0 : 0.0;
    tissue_trans_tint = clamp(leaf_transmission_color * 1.85, vec3(0.08), vec3(1.6));
    // Double-sided normal handling: invert backface normal so undersides do not render dark or inverted.
    if (!FRONT_FACING) {
        NORMAL = -NORMAL;
    }
    // Resolvable detail distance: high-frequency epidermal noise is faded out beyond ~5 m.
    float cam_dist = length(CAMERA_POSITION_WORLD - world_pos);
    float micro_fade = leaf_micro_fade(CAMERA_POSITION_WORLD, world_pos);
    vec3 c = srgb_to_linear(COLOR.rgb) * (1.0 + (inst.x - 0.5) * 0.14);
    vec3 wn = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
    vec3 n = wn;
    float rough = 0.75;
    float sc_cavity_ao = 1.0;
    float sc_leaf_only = 1.0;
    float sc_wax_top = 0.0;
    float sc_spec = 0.25;
    float sc_rim = 0.18;
    float sc_rough_floor = LEAF_ROUGH_FLOOR;
    float in_stem_mask = 0.0;
    float moss_ao_extra = 1.0;
    float fungi_cap_mask = 0.0;
    float fungi_gleba_cap = 0.0;
    float fungi_rim = 0.0;
    float fungi_gill = 0.0;
    // Shape roughness rides in COLOR.a (PlantCompiler.ShapeRoughAlpha): a = .55 + .44*r; a>=.995 means unset.
    float shape_set = (!is_shoot_card && !is_inflor_card && surface_mode == 2 && UV2.y > 0.5 && COLOR.a >= 0.55 && COLOR.a < 0.995) ? 1.0 : 0.0;
    float fruit_shape_set = (surface_mode == 2 && UV2.y <= 0.5 && UV2.x > 0.5 && UV2.x < 1.2 && COLOR.a >= 0.55 && COLOR.a < 0.995) ? 1.0 : 0.0;
    float shape_rough = clamp((COLOR.a - 0.55) / 0.44, 0.0, 1.0);
    float shape_gloss = (shape_set + fruit_shape_set) * smoothstep(0.35, 0.20, shape_rough);
    float waxiness = smoothstep(0.15, 0.72, cuticle_sheen);
    if (leaf_pattern == 3) waxiness = max(waxiness, 0.7);
    else if (leaf_pattern == 4) waxiness = max(waxiness, 0.5);
    else if (leaf_pattern == 7) waxiness = 0.0;
    waxiness = max(waxiness, shape_gloss);
    float leaf_floor = LEAF_ROUGH_FLOOR;
    if (surface_mode == 0) {
        // moss: scanned moss detail projected from above, recoloured to the species
        bool is_moss_organ = UV2.y > 0.5;
        bool is_colony_mat = is_moss_organ && UV2.x < -0.5 && UV2.x > -1.5;
        float rimd = is_moss_organ ? length(obj_pos.xz) : 0.0;
        vec3 tn;
        vec4 m = sample_untiled(moss_col, moss_nrm, moss_rgh, world_pos.xz / 0.35 + inst.w * 13.0, tn);
        float avg = max(lum(textureLod(moss_col, vec2(0.5), 10.0).rgb), 0.02);
        // keep the scan's natural greens and browns, steered toward the species colour
        c = mix(c * (0.65 + 0.35 * m.rgb / avg), m.rgb * lum(c) / avg, 0.34);
        n = normalize(wn + vec3(tn.x, 0.0, -tn.y) * colony_relief);
        vec3 porous, porous_n;
        float porous_occ;
        float agg_maturity = is_colony_mat ? (1.0 - smoothstep(.55, 1.04, rimd)) : 1.0;
        moss_aggregate(c, wn, CAMERA_POSITION_WORLD - world_pos,
            world_pos.xz, agg_maturity,
            u_moss_aggregate, porous, porous_n, porous_occ);
        c = porous * mix(0.84, 1.0, porous_occ);
        n = normalize(mix(n, porous_n, .58 * clamp(u_moss_aggregate, 0.0, 1.0)));
        rough = clamp(m.a, 0.76, 0.98);
        if (is_colony_mat) {
            // Soft cushion rim feathering into soil (opaque hashed alpha, no dark poker-chip cut).
            float rim_noise = (vnoise(world_pos.xz * 26.0 + inst.w * 11.0) - 0.5) * 0.20;
            float cushion_feather = smoothstep(1.06, 0.70, rimd + rim_noise);
            if (cushion_feather < 0.04) discard;
            ALPHA = cushion_feather;
            ALPHA_HASH_SCALE = 1.0;
            c *= mix(0.76, 1.0, smoothstep(1.05, 0.55, rimd));
        } else if (is_moss_organ) {
            c *= mix(0.90, 1.06, smoothstep(0.0, 0.85, UV.x));
        }
        if (moss_material_mode == 1) {
            // Wet glossy film (bogglass_moss / slickmantle)
            float wet_base = smoothstep(0.0, 0.04, max(obj_pos.y, 0.0));
            c *= mix(0.78, 0.94, wet_base);
            rough = clamp(mix(0.24, 0.36, m.a), 0.24, 0.36);
            moss_ao_extra = mix(0.78, 1.0, porous_occ);
        } else if (moss_material_mode == 2) {
            // Silky / velvet grazing-angle sheen + deep cushion cavity AO (silkgleam_moss / velvetweave_moss)
            float moss_ndv = clamp(dot(n, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
            float moss_grazing = pow(1.0 - moss_ndv, 2.4);
            c *= 0.88 + 0.28 * moss_grazing;
            rough = clamp(mix(0.84, 0.96, m.a), 0.82, 0.97);
            moss_ao_extra = mix(0.58, 1.0, porous_occ);
        } else if (moss_material_mode == 3) {
            // Frosted / dewy cushion sheen (non-emissive micro-dew specular & hyaline grazing lift)
            float moss_ndv = clamp(dot(n, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
            float dew_spark = smoothstep(0.82, 0.96, vnoise(world_pos.xz * 85.0 + inst.w * 19.0)) * micro_fade;
            c *= 0.92 + 0.20 * pow(1.0 - moss_ndv, 2.2);
            rough = clamp(mix(0.72, 0.18, dew_spark), 0.18, 0.92);
            moss_ao_extra = mix(0.78, 1.0, porous_occ);
        } else {
            moss_ao_extra = mix(0.80, 1.0, porous_occ);
        }
    } else if (surface_mode == 1) {
        // lichen: lobed rosettes with raised rims and powdery centres
        vec2 p = obj_pos.xz * 9.0 + inst.w * 17.0;
        float lobes = mix(vnoise(p), vnoise(p * 1.87 + 4.3), 0.35);
        float rim = smoothstep(0.42, 0.55, lobes) - smoothstep(0.55, 0.7, lobes);
        c *= 0.84 + 0.18 * lobes + 0.07 * rim;
        c = mix(c, vec3(lum(c)) * 1.1, smoothstep(0.66, 0.84, vnoise(p * 2.6 + 7.1)) * 0.22);
        float e = 0.02;
        float dx = fbm(p + vec2(e, 0.0)) - lobes, dz = fbm(p + vec2(0.0, e)) - lobes;
        n = normalize(wn - vec3(dx, 0.0, dz) / e * colony_relief * 0.055);
        rough = 0.95;
    } else if (surface_mode == 4) {
        float stream = 0.5 + 0.5 * sin(UV.x * 42.0 - (review_time >= 0.0 ? review_time : 0.0) * 1.8 + world_pos.z * 18.0);
        float vein = pow(0.5 + 0.5 * sin(UV.y * 29.0 + stream * 1.8), 6.0);
        c = mix(c, srgb_to_linear(vec3(0.88, 0.64, 0.07)), 0.55);
        c *= 0.88 + 0.12 * stream + 0.10 * vein;
        rough = 0.12;
    } else if (surface_mode == 3) {
        // fungi: matte, faintly translucent flesh; radial gill lines on undersides (UV2.x = 1) and fine
        // concentric growth zones on caps and shelves (UV.x runs from centre to rim)
        float warp = (vnoise(obj_pos.xz * 17.0 + inst.w * 9.0) - 0.5) * 0.12;
        float gills = !dewbonnet_gills && UV2.x > 0.5 ? 0.90 + 0.10 * smoothstep(0.35, 0.65, fract((UV.x + warp) * 31.0)) : 1.0;
        float zones = 0.94 + 0.09 * vnoise(vec2(UV.x * 8.0, UV.y * 5.0) + inst.w * 19.0);
        float flesh = vnoise(obj_pos.xz * 29.0 + inst.w * 11.0);
        c *= gills * zones * (0.88 + 0.16 * flesh);
        // Organ split: near-vertical authored surfaces are stipe tissue, near-horizontal
        // ones are pileus. The gill marking (UV2.x >= 0.5) keeps the underside out of both.
        float gill_face = step(0.5, UV2.x) * (1.0 - step(1.5, UV2.x));
        fungi_gill = gill_face;
        float stipe = (1.0 - gill_face) * smoothstep(0.62, 0.18, abs(wn.y));
        float pileus = (1.0 - gill_face) * (1.0 - stipe);
        fungi_cap_mask = pileus;
        fungi_gleba_cap = step(0.5, UV2.y) * (1.0 - gill_face);
        float cap_top = smoothstep(0.42, 0.76, wn.y) * (1.0 - gill_face);
        if (ghost_membrane <= 0.5 && fungal_material_mode != 1 && fungal_material_mode != 2) {
            c *= mix(vec3(1.0), vec3(0.76, 0.71, 0.62), cap_top * 0.82);
        }
        c *= 1.0 - cap_top * 0.10 * smoothstep(0.70, 1.0, UV.y);
        n = normalize(wn + vec3(dFdx(flesh), 0.0, dFdy(flesh)) * colony_relief * 0.35);
        if (dewbonnet_gills && UV2.x > 0.5 && UV2.x < 1.5) {
            vec2 gill_uv = vec2(UV.x, UV.y / 16.0);
            vec3 relief = texture(dewbonnet_gill_normal, gill_uv).rgb * 2.0 - 1.0;
            float relief_mask = smoothstep(0.025, 0.12, gill_uv.y)
                * (1.0 - smoothstep(0.96, 1.0, gill_uv.y));
            relief = normalize(mix(vec3(0.0, 0.0, 1.0), relief, relief_mask));
            n = surface_normal(wn, world_pos, gill_uv, relief);
        }
        rough = UV2.x > 0.5 ? 0.93 : mix(0.80, 0.95, flesh);
        float rim = smoothstep(0.62, 1.0, UV.y);
        fungi_rim = rim;
        if (pileus > 0.001) {
            // Pileus cuticle: fine radial striation, a hygrophanous wet umbo and a thin,
            // translucent striate margin. Cap tissue is damp radially-fibred flesh, not plastic.
            float striate = 0.5 + 0.5 * sin(UV.y * 64.0 + vnoise(world_pos.xz * 18.0) * 2.5);
            float striate_vis = mix(0.5, striate, micro_fade);
            float umbo = 1.0 - smoothstep(0.0, 0.42, UV.y);
            c *= mix(1.0, 0.90 + 0.14 * striate_vis, (0.35 + 0.65 * rim) * pileus);
            // The wet umbo holds deeper, richer pigment; the margin is thin and lit through.
            c = mix(c, c * vec3(0.84, 0.90, 0.82), pileus * umbo * 0.35);
            c = mix(c, c * vec3(0.98, 1.0, 0.94) + vec3(0.008, 0.010, 0.005), pileus * rim * 0.42);
            rough = clamp(rough - pileus * (0.06 + 0.10 * rim), 0.55, 0.95);
            // Viscid cuticular micro-relief: only resolved close to the camera.
            if (micro_fade > 0.01) {
                float e = 0.15;
                float cg = vnoise(vec2(UV.y * 34.0, UV.x * 11.0) + inst.w * 21.0);
                float cgx = vnoise(vec2((UV.y + e) * 34.0, UV.x * 11.0) + inst.w * 21.0);
                float cgy = vnoise(vec2(UV.y * 34.0, (UV.x + e) * 11.0) + inst.w * 21.0);
                vec2 cuticle_slope = vec2(cgx - cg, cgy - cg) * (0.55 * micro_fade * pileus);
                n = surface_normal(n, world_pos, UV, normalize(vec3(cuticle_slope, 1.0)));
            }
        }
        if (stipe > 0.001) {
            // Stipe: long silky parallel fibres, a bruised veil ring and a dark
            // mycelial foot so the stem grows out of the litter instead of sitting on it.
            float fib = sin(UV.y * 90.0 + vnoise(vec2(UV.x * 9.0, inst.w * 7.0)) * 2.0);
            float fib_vis = mix(0.5, 0.5 + 0.5 * fib, micro_fade);
            c *= mix(1.0, 0.90 + 0.13 * fib_vis, stipe);
            float ring = 1.0 - smoothstep(0.025, 0.075, abs(UV.x - 0.55));
            c = mix(c, c * vec3(1.10, 0.92, 0.78), stipe * ring * 0.55);
            float basal_stain = 1.0 - smoothstep(0.02, 0.18, UV.x);
            float stain_amt = (ghost_membrane > 0.5 || fungal_material_mode == 2) ? 0.14 : 0.30;
            c = mix(c, c * vec3(0.68, 0.63, 0.54), stipe * basal_stain * stain_amt);
            rough = clamp(rough + stipe * ring * 0.04, 0.60, 0.96);
            if (micro_fade > 0.01) {
                float f0 = vnoise(vec2(UV.y * 26.0, UV.x * 9.0) + inst.w * 13.0);
                float f1 = vnoise(vec2((UV.y + 0.2) * 26.0, UV.x * 9.0) + inst.w * 13.0);
                vec2 fib_slope = vec2(f1 - f0, 0.0) * (0.50 * micro_fade * stipe);
                n = surface_normal(n, world_pos, UV, normalize(vec3(fib_slope, 1.0)));
            }
        }
        // velvety bloom: fine fibrous speckle and a soft grazing-angle sheen instead of a plastic highlight
        float fuzz = vnoise(obj_pos.xy * 140.0 + obj_pos.zy * 97.0 + inst.w * 5.0);
        c *= 0.9 + 0.14 * fuzz;
        float ndv = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
        c *= 0.94 + 0.06 * pow(1.0 - ndv, 2.0);
        if (fungal_material_mode == 1) {
            // Gelatinous wet SSS (rain_jelly)
            float edge_thin = smoothstep(0.35, 0.98, UV.y);
            c = mix(c, max(c * vec3(1.22, 1.02, 1.18), vec3(0.08, 0.03, 0.09)), 0.35 * edge_thin);
            rough = mix(0.16, 0.28, flesh);
        } else if (fungal_material_mode == 2) {
            // Vitreous translucent SSS (glass_antlers)
            vec3 ice_tint = vec3(max(lum(c), 0.14)) * vec3(0.84, 0.94, 1.02);
            c = mix(c, ice_tint, 0.38 + 0.24 * smoothstep(0.55, 1.0, UV.x));
            rough = mix(0.10, 0.22, flesh);
        } else if (fungal_material_mode == 3) {
            // Slimy wet gleba cap (UV2.y > 0.5) vs matte fibrous veil/stipe (carrion_bell / reekhorn)
            if (fungi_gleba_cap > 0.5 && micro_fade > 0.01) {
                float gp = vnoise(obj_pos.xz * 48.0 + obj_pos.y * 42.0 + inst.w * 5.0);
                float gpx = vnoise((obj_pos.xz + vec2(0.004, 0.0)) * 48.0 + obj_pos.y * 42.0 + inst.w * 5.0);
                float gpz = vnoise((obj_pos.xz + vec2(0.0, 0.004)) * 48.0 + obj_pos.y * 42.0 + inst.w * 5.0);
                n = finite_surface_normal(n + vec3(gpx - gp, 0.0, gpz - gp) * 1.4 * micro_fade, wn);
                c *= 0.88 + 0.24 * gp;
            }
            rough = mix(mix(0.76, 0.90, flesh), mix(0.22, 0.34, flesh), fungi_gleba_cap);
        } else if (fungal_material_mode == 4) {
            // Velvety dusty papery peridium with granular relief and dark apical ostiole (duskpuff)
            float wart = vnoise(obj_pos.xz * 75.0 + obj_pos.y * 75.0 + inst.w * 13.0);
            float papery = vnoise(obj_pos.xz * 22.0 + obj_pos.y * 18.0 + inst.w * 5.0);
            if (micro_fade > 0.01) {
                float wx = vnoise((obj_pos.xz + vec2(0.003, 0.0)) * 75.0 + obj_pos.y * 75.0 + inst.w * 13.0);
                float wz = vnoise((obj_pos.xz + vec2(0.0, 0.003)) * 75.0 + obj_pos.y * 75.0 + inst.w * 13.0);
                n = finite_surface_normal(n + vec3(wx - wart, 0.0, wz - wart) * 3.8 * micro_fade, wn);
            }
            vec3 base_taupe = mix(vec3(0.24, 0.21, 0.17), vec3(0.37, 0.33, 0.28), clamp(smoothstep(0.15, 0.80, UV.x) * 0.70 + papery * 0.30, 0.0, 1.0));
            c = mix(base_taupe, clamp(c, base_taupe * 0.85, vec3(0.42)), 0.30) * (0.90 + 0.18 * wart);
            float ostiole = smoothstep(0.88, 0.98, UV.x);
            c *= mix(1.0, 0.24, ostiole);
            c *= mix(0.68, 1.0, smoothstep(0.0, 0.18, UV.x));
            float dust_fresnel = pow(1.0 - ndv, 2.2);
            c = mix(c, vec3(0.38, 0.35, 0.30), dust_fresnel * 0.28);
            rough = mix(0.78, 0.88, wart);
        } else if (fungal_material_mode == 5) {
            // Dewy viscid hygrophanous cap (dewbonnet)
            float hyg_margin = smoothstep(0.55, 1.0, UV.y);
            c = mix(c, c * vec3(1.18, 1.15, 1.08) + vec3(0.015, 0.012, 0.008), pileus * hyg_margin * 0.45);
            rough = mix(rough, mix(0.16, 0.30, flesh), pileus * 0.85);
        }
        if (ghost_membrane > 0.5) {
            // Unlike Dewbonnet's damp flesh, spectral tissue is a very thin
            // light-scattering membrane. Lighten caps toward translucent pearl-ash so they
            // harmonize with pale stems.
            float cap = (1.0 - step(0.5, UV2.x)) * step(0.5, UV2.y);
            float cap_rim = cap * smoothstep(0.35, 0.98, UV.y);
            vec3 pearl = max(c * 1.55, vec3(0.17, 0.22, 0.25));
            vec3 cold = vec3(0.68, 0.85, 0.95) * max(lum(pearl), 0.14);
            c = mix(c, mix(pearl, cold, 0.38 + 0.40 * cap_rim), 0.55 * cap + 0.30 * cap_rim);
            rough = mix(rough, 0.34, cap * 0.72);
            rough = mix(rough, 0.68, step(0.5, UV2.x) * 0.38);
        }
    } else {
        // vascular plants normally use leaf veins; woody meshes mark trunk/branch vertices with UV2.x=2 so
        // bark stays matte, opaque-looking and longitudinally rough instead of acquiring leaf venation.
        if (is_shoot_card) {
            vec2 sc_duv_dx = frag_duv_dx * (shoot_card_2x2 ? 0.5 : 1.0);
            vec2 sc_duv_dy = frag_duv_dy * (shoot_card_2x2 ? 0.5 : 1.0);
            vec2 q_uv0 = shoot_card_quadrant_uv(UV, inst.w, shoot_card_2x2);
            vec4 sc_optics = textureGrad(shoot_optics_growth, q_uv0, sc_duv_dx, sc_duv_dy);
            float sc_clock = review_time >= 0.0 ? review_time : TIME;
            vec2 sc_uv = shoot_card_flutter_uv(UV, sc_optics.a, sc_clock, sway, inst.w);
            vec2 q_uv = shoot_card_quadrant_uv(sc_uv, inst.w, shoot_card_2x2);
            sc_optics = textureGrad(shoot_optics_growth, q_uv, sc_duv_dx, sc_duv_dy);
            vec4 sc_alb = textureGrad(shoot_albedo_alpha, q_uv, sc_duv_dx, sc_duv_dy);
            vec4 sc_nrm = textureGrad(shoot_normal_rough, q_uv, sc_duv_dx, sc_duv_dy);
            float juv_edge = 0.0;
            float mat_val = inst.z;
            float cut_a = shoot_card_growth_alpha(sc_alb.a, sc_optics.r, mat_val, sc_uv, juv_edge);
            if (cut_a < 0.42) {
                discard;
            }
            float is_painted_stem = smoothstep(0.86, 0.92, sc_optics.b);
            float leaf_only = 1.0 - is_painted_stem;
            sc_leaf_only = leaf_only;
            tissue_phase_mask *= leaf_only;

            sc_cavity_ao = mix(0.38, 1.0, sc_optics.g);
            float sc_side = !FRONT_FACING ? 1.0 : 0.0;
            float sc_topf = 1.0 - sc_side;
            vec3 sc_leaf_col = mix(sc_alb.rgb, sc_alb.rgb * vec3(1.18, 1.32, 0.85), juv_edge * 0.55 * leaf_only);
            float card_shift = (inst.x - 0.5) * 0.14;
            sc_leaf_col *= mix(vec3(1.0), vec3(1.0 + card_shift, 1.0 - card_shift * 0.20, 1.0 - card_shift * 0.60), leaf_only);
            vec3 actual_top = top_pigment.r >= 0.0 ? top_pigment : leaf_top;
            vec3 actual_back = back_pigment.r >= 0.0 ? back_pigment : leaf_back;
            vec3 back_ratio = clamp(actual_back / max(actual_top, vec3(0.008)), vec3(0.75), vec3(1.85));
            vec3 sc_under = leaf_abaxial_tint(sc_leaf_col * mix(vec3(1.0), back_ratio, 0.55), 1.0);
            sc_leaf_col = mix(sc_leaf_col, sc_under, sc_side * leaf_only);
            if (shoot_card_vertex_tint) {
                vec3 vc_lin = srgb_to_linear(COLOR.rgb);
                float margin_grad = smoothstep(0.35, 0.96, max(abs(sc_uv.y - 0.5) * 2.0, smoothstep(0.55, 1.0, sc_uv.x)));
                vec3 target_tint = clamp(vc_lin / max(actual_top, vec3(0.02)), vec3(0.45), vec3(2.4));
                sc_leaf_col = mix(sc_leaf_col, sc_leaf_col * target_tint, (0.38 + 0.52 * margin_grad) * leaf_only);
            }
            if (abaxial_sori && sc_side > 0.5) {
                float sori_u = sc_uv.x;
                float sori_v = abs(sc_uv.y - 0.5) * 2.0;
                float sori_band = smoothstep(0.20, 0.30, sori_u) * (1.0 - smoothstep(0.86, 0.94, sori_u))
                    * smoothstep(0.08, 0.16, sori_v) * (1.0 - smoothstep(0.72, 0.84, sori_v));
                float chevron = abs(fract(sori_u * 16.0 - sori_v * 3.8) - 0.5);
                float sori_stripe = (1.0 - smoothstep(0.10, 0.22, chevron)) * sori_band * leaf_only;
                sc_leaf_col = mix(sc_leaf_col, vec3(0.28, 0.11, 0.04), sori_stripe * 0.72);
            }
            c = sc_leaf_col * mix(0.82, 1.0, sc_optics.g);

            vec3 bent_n = finite_surface_normal(vec3(sc_nrm.rg * 2.0 - 1.0, max(sc_nrm.b * 2.0 - 1.0, 0.15)), vec3(0.0, 0.0, 1.0));
            n = surface_normal(wn, world_pos, sc_uv, bent_n);

            float sc_waxiness = smoothstep(0.15, 0.72, cuticle_sheen) * leaf_only;
            sc_wax_top = sc_waxiness * sc_topf;
            float species_front_r = leaf_roughness_params.x;
            float sc_back_r = leaf_roughness_params.y;
            float target_r = mix(species_front_r, sc_back_r, sc_side);
            rough = mix(clamp(sc_nrm.a, 0.16, 0.94), target_r, 0.55);
            rough = mix(rough, clamp(leaf_roughness_params.w, 0.16, 0.32), sc_wax_top * 0.72);
            if (farina_strength > 0.001) {
                float far_dust = clamp(farina_strength * leaf_only, 0.0, 0.95);
                float luma_sc = lum(c);
                vec3 cool_sage = vec3(clamp(luma_sc * 1.25 + 0.09, 0.08, 0.38)) * vec3(0.92, 0.99, 1.06);
                c = mix(c, cool_sage, far_dust * 0.42 * mix(0.85, 1.0, micro_fade));
                rough = mix(rough, clamp(0.84 + 0.08 * farina_strength, 0.82, 0.94), far_dust * 0.85);
                sc_wax_top *= (1.0 - far_dust);
            }
            rough = mix(rough, 0.82, is_painted_stem);
            sc_rough_floor = mix(mix(0.36, 0.18, sc_wax_top), 0.80, is_painted_stem);
            rough = clamp(rough, sc_rough_floor, 0.96);

            float spec_top = mix(LEAF_SPEC_TOP_MIN, LEAF_SPEC_TOP_MAX, cuticle_sheen) + LEAF_SPEC_WAXY_ADD * sc_wax_top;
            float leaf_spec_sc = mix(LEAF_SPEC_BACK, spec_top, sc_topf * (1.0 - farina_strength * 0.65));
            sc_spec = mix(leaf_spec_sc, 0.16, is_painted_stem);
            float velvet_rim = smoothstep(0.10, 0.55, farina_strength) * 0.38;
            sc_rim = max(mix(0.18, 0.48, cuticle_sheen) * (1.0 - farina_strength * 0.45), velvet_rim) * leaf_only;

            float sc_thick = clamp(sc_optics.b, 0.0, 1.0);
            tissue_tau = mix(0.18, 1.85, sc_thick);
        } else if (is_inflor_card) {
            vec2 in_duv_dx = frag_duv_dx * (inflor_2x2 ? 0.5 : 1.0);
            vec2 in_duv_dy = frag_duv_dy * (inflor_2x2 ? 0.5 : 1.0);
            vec2 iq_uv0 = shoot_card_quadrant_uv(UV, inst.w, inflor_2x2);
            vec4 in_optics = textureGrad(inflor_optics_growth, iq_uv0, in_duv_dx, in_duv_dy);
            float in_clock = review_time >= 0.0 ? review_time : TIME;
            vec2 in_uv = shoot_card_flutter_uv(UV, in_optics.a, in_clock, sway, inst.w);
            vec2 iq_uv = shoot_card_quadrant_uv(in_uv, inst.w, inflor_2x2);
            in_optics = textureGrad(inflor_optics_growth, iq_uv, in_duv_dx, in_duv_dy);
            vec4 in_alb = textureGrad(inflor_albedo_alpha, iq_uv, in_duv_dx, in_duv_dy);
            vec4 in_nrm = textureGrad(inflor_normal_rough, iq_uv, in_duv_dx, in_duv_dy);
            float in_juv = 0.0;
            float in_cut_a = shoot_card_growth_alpha(in_alb.a, in_optics.r, inst.z, in_uv, in_juv);
            if (in_cut_a < 0.38) {
                discard;
            }
            in_stem_mask = smoothstep(0.86, 0.92, in_optics.b);
            sc_cavity_ao = mix(0.55, 1.0, in_optics.g);
            vec3 vc_tint = mix(vec3(1.0), clamp(c * 1.45, vec3(0.45), vec3(1.35)), 0.36);
            c = in_alb.rgb * vc_tint * mix(0.86, 1.0, in_optics.g);
            if (prismatic_plume) {
                float ndv_plume = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
                c = mix(c, c.gbr, pow(1.0 - ndv_plume, 2.0) * 0.55);
            }
            vec3 in_bent_n = finite_surface_normal(vec3(in_nrm.rg * 2.0 - 1.0, max(in_nrm.b * 2.0 - 1.0, 0.15)), vec3(0.0, 0.0, 1.0));
            n = surface_normal(wn, world_pos, in_uv, in_bent_n);
            rough = mix(clamp(in_nrm.a, 0.38, 0.94), 0.84, in_stem_mask);
            tissue_phase_mask = 0.85 * (1.0 - in_stem_mask);
            tissue_tau = 0.35;
            tissue_trans_tint_set = 1.0;
            tissue_trans_tint = clamp(c * 2.2 + vec3(0.10), vec3(0.10), vec3(1.3));
        } else if (UV2.x > 3.5 && UV2.y <= 0.5) {
            // Smooth dark cuticle on recurved thorns.
            c = vec3(0.012, 0.014, 0.016);
            rough = 0.18;
        } else if (UV2.x > 1.5) {
            // Isotropic physical mapping: UV.x is distance along trunk in metres; UV.y is 0..1 around circumference.
            vec2 buv = vec2(UV.y, UV.x * bark_repeats_per_metre + inst.w * 3.0);
            vec3 bark = texture(bark_col, buv).rgb;
            // Scanned species bark stays recognisable; exposure, old cracks and moss add restrained history.
            float exposure = fbm(obj_pos.xz * 1.4 + UV.x * 0.12 + inst.w * 9.0);
            c = bark * bark_tint * BARK_GAIN;
            c *= mix(1.0 - bark_weathering * 0.26, 1.0 + bark_weathering * 0.09, exposure);
            vec3 bn = unpack_normal(texture(bark_nrm, buv).rgb);
            float raw_rgh = texture(bark_rgh, buv).r;
            vec3 cork, cork_normal;
            float cork_ao, cork_groove;
            bark_fissure_pbr(c, bn, raw_rgh, buv, u_bark_fissures, bark_weathering, exposure,
                cork, cork_normal, rough, cork_ao, cork_groove);
            c = cork * max(cork_ao, 0.44);
            if (UV2.x > 2.5) {
                // Decayed Heartwood / Callus / Hollow Log Interior:
                // Modulate texture luminance/detail with vertex color (srgb_to_linear(COLOR.rgb) * 1.65),
                // preserving dark rot gradients, warm amber callus tones, and deep cavity AO.
                c = c * srgb_to_linear(COLOR.rgb) * HEARTWOOD_GAIN;
                rough = clamp(rough, 0.84, 0.98);
            }
            n = stem_surface_normal(wn, world_pos, buv, cork_normal);
        } else if (pitcher_tissue && UV2.y < -1.5 && UV2.y > -3.5) {
            // Trap walls and hoods carry ochre/green/brown living tissue, distinct from the flower.
            // Original procedural pigment follows organ UVs; it is stable while the plant sways.
            float around = UV.y * 6.2831853;
            vec2 p = vec2(cos(around), sin(around)) * 2.6 + vec2(UV.x * 2.4, inst.w * 3.0);
            float warp = fbm(p * 1.3 + vec2(UV.x * 3.0, 2.1));
            float swirl = sin(around * 3.0 + UV.x * 18.0 + warp * 5.0
                + 1.6 * sin(around * 2.0 - UV.x * 9.0));
            float patch = clamp(0.45 + 0.24 * swirl + 0.30 * (fbm(p * 3.0) - 0.5), 0.0, 1.0);
            vec3 yellow = srgb_to_linear(vec3(0.72, 0.69, 0.30));
            vec3 green = srgb_to_linear(vec3(0.34, 0.48, 0.17));
            vec3 brown = srgb_to_linear(vec3(0.42, 0.27, 0.12));
            vec3 mottled = mix(yellow, green, smoothstep(0.26, 0.55, patch));
            mottled = mix(mottled, brown, smoothstep(0.56, 0.72, patch));
            c = mix(c, mottled, 0.65);
            if (UV2.y < -2.5) c *= 0.40 + UV.x * 0.25;
            c *= 0.94 + 0.08 * vnoise(p * 5.0);
            rough = mix(0.60, 0.78, vnoise(p * 7.0));
        } else if (pitcher_tissue && UV2.y < -3.5) {
            rough = 0.19;
        } else if (UV2.y > 0.5 && ((UV2.x > 1.20 && UV2.x < 1.50) || UV2.x >= 4.0)) {
            // Authored organs keep their own pigment and geometric normals. Do not
            // sample foliage textures or apply leaf veins before shading petals.
            // Authored pampas rachillae use a dedicated organ marker so scanned leaf palettes cannot turn
            // their pale, dry plume tissue green. Glowbriar nodules retain their own mint vertex pigment.
            if (UV2.x > 1.20 && UV2.x < 1.26) {
                c = srgb_to_linear(pampas_plume_color);
                rough = 0.88;
            } else if (UV2.x >= 1.26 && UV2.x < 1.30) {
                // Prismatic plume (plumegrass). The tuft's place in the spectral ladder is baked
                // into the filament pigment, so each step of the ladder is its own colour; the
                // view angle then rotates that pigment the way a thin film does, and each step
                // glints differently as the plant turns.
                c = srgb_to_linear(COLOR.rgb);
                float ndv = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
                float shift = pow(1.0 - ndv, 2.2);
                c = mix(c, c.gbr, shift * 0.62);
                rough = 0.66;
            } else if ((UV2.x > 1.30 && UV2.x < 1.50) || UV2.x >= 4.0) {
                vec3 raw_organ = srgb_to_linear(COLOR.rgb);
                // Compress near-white floral pigments into realistic petal reflectance (max ~0.46 linear)
                c = raw_organ / (1.0 + raw_organ * 1.05) * 0.86;
                float floret_cell = vnoise(obj_pos.xz * 26.0 + obj_pos.y * 19.0 + inst.w * 7.0);
                float floret_ao = (0.70 + 0.30 * smoothstep(-0.45, 0.75, wn.y)) * (0.85 + 0.22 * floret_cell);
                c *= mix(vec3(0.74, 0.72, 0.64), vec3(1.04, 1.02, 0.98), floret_ao);
                // Subtle longitudinal petal venation and throat-to-margin luminosity gradient
                float petal_vein = 0.5 + 0.5 * sin(UV.x * 31.4159265 + floret_cell * 2.2);
                float petal_throat = smoothstep(0.05, 0.48, UV.y);
                float petal_rim = smoothstep(0.68, 0.98, UV.y);
                c *= mix(0.76, 1.04, petal_throat) * (0.96 + 0.06 * petal_vein);
                c = mix(c, c * vec3(1.04, 1.03, 0.98) + vec3(0.008), petal_rim * 0.32);
                if (prismatic_plume) {
                    float ndv_fb = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
                    c = mix(c, c.gbr, pow(1.0 - ndv_fb, 2.0) * 0.55);
                }
                tissue_phase_mask = 0.85;
                tissue_tau = 0.36;
                tissue_trans_tint_set = 1.0;
                tissue_trans_tint = clamp(c * 2.2 + vec3(0.08), vec3(0.08), vec3(1.2));
                rough = mix(0.58, 0.42, UV.y);
            }
        } else if (UV2.y > 0.5) {
            float along = UV.x, across = UV.y - 0.5;
            float face = (!FRONT_FACING || (UV2.x > 0.5 && UV2.x < 1.5)) ? 1.0 : 0.0;
            vec3 actual_leaf_top = top_pigment.r >= 0.0 ? top_pigment : leaf_top;
            vec3 actual_leaf_back = back_pigment.r >= 0.0 ? back_pigment : leaf_back;
            vec3 pigment = mix(actual_leaf_top, actual_leaf_back, face);
            // Abaxial mesophyll is paler and less waxy than the adaxial face.
            pigment = leaf_abaxial_tint(pigment, face);
            float basal = smoothstep(0.0, 0.12, along);
            float cells = 0.5;
            float micro = 0.5;
            if (micro_fade > 0.01) {
                cells = mix(0.5, vnoise(vec2(along * 24.0, across * 31.0) + inst.w * 13.0), micro_fade);
                micro = mix(0.5, vnoise(vec2(along * 91.0, across * 105.0) + inst.w * 27.0), micro_fade);
            }
            // 1) Primary midrib, narrowing from the petiole toward the apex.
            float mid_width = mix(0.023, 0.006, smoothstep(0.05, 0.95, along));
            float mid = (1.0 - smoothstep(mid_width * 0.5, mid_width + fwidth(across) * 0.8, abs(across))) * basal;
            // 2) Pinnate secondaries: they leave the midrib and arch forward toward the margin.
            bool suppress_pinnate_f = (leaf_type == 1 || leaf_type == 4 || leaf_type == 5 || leaf_pattern == 7 || leaf_pattern == 8);
            float pairs = mix(6.5, 10.0, float(leaf_type == 2));
            float sec_phase = along * pairs - (0.45 + 0.95 * abs(across)) * abs(across);
            float sec_line = abs(fract(sec_phase) - 0.5);
            float sec = 1.0 - smoothstep(0.032, 0.042 + fwidth(sec_phase) * 0.9, sec_line);
            sec *= smoothstep(0.52, 0.27, abs(across)) * basal * (suppress_pinnate_f ? 0.0 : 1.0);
            if (leaf_pattern == 8) {
                vec2 pd_f = UV - vec2(0.5);
                float prad_f = length(pd_f) * 2.0;
                float pang_f = atan(pd_f.y, pd_f.x);
                sec = pow(0.5 + 0.5 * cos(pang_f * 11.0 + 0.14 * sin(prad_f * 6.0)), 8.0) * smoothstep(0.06, 0.22, prad_f) * (1.0 - smoothstep(0.76, 0.98, prad_f)) * 0.78;
                mid = 0.0;
            }
            // 3) Tertiary reticulum: sub-millimetre, so it is only evaluated close to camera.
            float tert = 0.0;
            if (cam_dist < 3.0) {
                vec2 rp = vec2(along * 48.0, across * 66.0) + inst.w * 9.0;
                float warp = vnoise(rp * 0.31 + 3.7);
                vec2 rq = rp + vec2(warp, 1.0 - warp) * 2.2;
                float tl = min(abs(fract(rq.x) - 0.5), abs(fract(rq.y) - 0.5));
                tert = (1.0 - smoothstep(0.02, 0.055 + fwidth(rq.x) + fwidth(rq.y), tl))
                    * 0.34 * basal * (1.0 - smoothstep(2.2, 3.0, cam_dist));
            }
            float venation = (mid * 0.62 + sec * 0.30 + tert) * vein_strength;
            float vein_mask = clamp(mid * 0.90 + sec * 0.55 + tert * 0.40, 0.0, 1.0) * basal;
            float edge_band = max(smoothstep(0.72, 0.98, abs(across) * 2.0), smoothstep(0.80, 0.99, along));
            float local_mm = mix(mix(leaf_thickness_mm.x, leaf_thickness_mm.y, vein_mask), leaf_thickness_mm.z, edge_band * (1.0 - mid * 0.7));
            float base_tau = leaf_class == 1
                ? clamp(local_mm * 0.28 * mix(1.0, 0.35, edge_band), 0.25, 3.2)
                : clamp(local_mm * 2.1, 0.20, 3.0);
            // Vascular tissue is optically thicker: veins attenuate transmission and read
            // dark in silhouette while the thin mesophyll between them glows.
            tissue_tau = leaf_vein_tau(base_tau, vein_mask, face);
            float edge = smoothstep(0.36, 0.50, abs(across));
            float age = smoothstep(0.73, 1.0, along) * (0.25 + 0.75 * vnoise(vec2(inst.w * 9.0, along * 5.0)));
            c = leaf_pigment(c, pigment,
                fract(inst.w * 7.31 + UV2.x * .37 + inst.x * 3.7),
                inst.w * 11.13 + UV2.x * 5.27);
            float leaf_age = fract(inst.w * 7.31 + floor(along * 0.0) + UV2.x * 0.37 + inst.x * 3.7);
            // Preserve developmental change without a cumulative fluorescent green boost.
            c = mix(c * vec3(.96,1.01,1.00),
                    c * vec3(1.06,.98,.88),smoothstep(.25,.95,leaf_age));
            c *= leaf_mesophyll_pattern(vec2(along,across+.5),inst.w*13.7);
            c *= (0.94 + 0.09 * cells + 0.023 * micro + 0.04 * venation) * (1.0 - edge * .07);
            c = mix(c, c * vec3(1.0, 0.96, 0.76), age * (leaf_type == 5 ? 0.05 : 0.08));
            // Distal blade pigment shift, not a baked-in directional light highlight.
            if (leaf_type == 5) c *= mix(.97,1.04,smoothstep(.15,.85,along));
            float stripe = 0.5;
            if (leaf_pattern == 0) c = mix(c, c * vec3(1.0, 1.0, 0.95), clamp(mid * 0.7 + sec * 0.3, 0.0, 1.0) * (1.0 - face) * 0.20);
            // Each tissue family carries a different visible pigment pattern. Keep
            // the markings broad enough to survive the game's normal camera distance.
            if (leaf_pattern == 3) {
                // Ivy-like leaves: lustrous cuticle and conspicuous pale vein fans.
                float pale_vein = clamp(mid * 0.58 + sec * 0.42, 0.0, 1.0);
                c = mix(c, c * vec3(1.0, 1.0, 0.95), pale_vein * (1.0 - face) * 0.22);
                c *= 0.94 + 0.12 * cells;
            } else if (leaf_pattern == 4) {
                // Succulents: wax bloom with sparse, irregular light flecks.
                float fleck = smoothstep(0.76, 0.91, micro) * smoothstep(0.11, 0.38, along);
                c = mix(c, c * vec3(1.08, 1.07, 1.04), fleck * 0.28 + face * 0.12);
                c *= 0.93 + 0.11 * cells;
            } else if (leaf_pattern == 5) {
                // Needles and reeds carry fine parallel longitudinal striations.
                stripe = 0.5 + 0.5 * cos(across * 55.0 + cells * 2.5);
                c *= 0.90 + 0.16 * stripe;
            } else if (leaf_pattern == 9) {
                // Deepquill: longitudinal striations with chambered internal septa banding.
                stripe = 0.5 + 0.5 * cos(across * 55.0 + cells * 2.5);
                float septa = smoothstep(0.84, 0.98, abs(sin(along * 28.0)));
                c *= (0.90 + 0.14 * stripe) * (1.0 - 0.24 * septa);
                tissue_tau = mix(tissue_tau, max(tissue_tau * 1.45, 1.4), septa * 0.75);
            } else if (leaf_pattern == 6) {
                // Fern pinnules: fine branching veins and light transmitted edges.
                c *= 0.90 + 0.14 * cells + 0.10 * sec;
                c = mix(c, c * vec3(0.97, 1.0, 0.92), edge * 0.22);
            } else if (leaf_pattern == 7) {
                // Glaucous farina (mooncoin): the blade wears a dry, dusty silver bloom rather
                // than a wet cuticle. It reads matte, and the bloom lifts the tissue towards a
                // cool dust instead of towards a specular highlight.
                float dust = smoothstep(0.30, 0.78, cells * 0.6 + micro * 0.4);
                c = mix(c, c * vec3(1.04, 1.05, 1.06), dust * 0.42);
                c *= 0.95 + 0.07 * micro;
            }
            // Every broad/strap blade: pale raised midrib and secondary veins on the upper face, fresher
            // saturated young leaves, and a lift so shaded foliage still reads as leaf rather than silhouette.
            float midrib = 1.0 - smoothstep(0.010, 0.034 + fwidth(across), abs(across));
            float top_face = 1.0 - face;
            c = mix(c, c * vec3(0.98, 1.0, 0.94) + vec3(.002, .003, .001), midrib * top_face * (vein_strength * 0.25));
            c = mix(c, c * vec3(0.99, 1.0, 0.97), sec * top_face * (leaf_pattern == 5 ? .04 : (vein_strength * 0.18)));
            float young = smoothstep(0.6, 0.95, leaf_age);
            c = mix(c, c * vec3(.97,1.0,.95),young * .3);
            c *= mix(1.02, 1.0, smoothstep(0.015, 0.07, lum(c)));
            if (leaf_variegation == 1) {
                float pv = clamp(midrib * 0.9 + sec * 0.75, 0.0, 1.0);
                c = mix(c, vec3(lum(c)) * vec3(1.45, 1.60, 1.30) + vec3(0.015, 0.02, 0.015), pv * top_face * 0.65);
            } else if (leaf_variegation == 2) {
                float sv = smoothstep(0.42, 0.62, vnoise(vec2(along * 6.0, across * 8.0) + inst.w * 5.0));
                sv *= smoothstep(0.44, 0.22, abs(across)) * (1.0 - midrib) * (1.0 - sec * 0.7);
                c = mix(c, vec3(0.30, 0.34, 0.32), sv * top_face * 0.62);
            } else if (leaf_variegation == 3) {
                c = mix(c, vec3(0.20, 0.025, 0.07) * (0.8 + 0.4 * cells), face * 0.85);
                c = mix(c, c * vec3(1.9, 0.6, 0.85), edge * top_face * 0.45);
            } else if (leaf_variegation == 4) {
                // White clover's chevron: a pale band across the upper face pointing at the leaflet
                // apex. Drawn from the blade's own coordinates, so it stays a clean band at any
                // leaf size instead of breaking into the generic vein lattice. It is a paler green
                // tissue band, not a white stripe, so it keeps the blade's own shading.
                float chevron_axis = 0.34 + 0.30 * abs(across);
                float chevron = 1.0 - smoothstep(0.025, 0.100, abs(along - chevron_axis));
                chevron *= 1.0 - midrib * 0.30;
                vec3 pale = mix(c, vec3(lum(c)) * vec3(1.30, 1.36, 1.15) + vec3(0.010, 0.014, 0.008), 0.8);
                c = mix(c, pale, chevron * top_face * 0.72);
            } else if (leaf_variegation == 5) {
                // Azure crystal frost (glassfinger): the distal blade grows a saturated blue
                // crystalline veneer over the dorsal flanks, densest towards the tip and
                // strongest along the ridge, with the red tip flush burning through it.
                float crystal_ridge = 1.0 - smoothstep(0.03, 0.42, abs(across));
                float cellA = vnoise(vec2(along * 20.0, across * 16.0) + inst.w * 23.7);
                float cellB = vnoise(vec2(along * 47.0, across * 38.0) + inst.w * 51.3);
                float vesicle = smoothstep(0.54, 0.86, cellA * 0.68 + cellB * 0.32);
                float crystal_reach = smoothstep(0.42, 0.92, along);
                float frost = (0.30 + 0.70 * vesicle) * crystal_reach * (0.34 + 0.66 * crystal_ridge);
                vec3 azure = vec3(0.004, 0.026, 0.22);
                vec3 azureHot = vec3(0.012, 0.145, 0.90);
                c = mix(c, mix(azure, azureHot, vesicle), clamp(frost, 0.0, 1.0) * 0.90);
                float crystal_flush = smoothstep(0.84, 1.0, along);
                c = mix(c, vec3(0.42, 0.030, 0.050), crystal_flush * 0.72);
            }
            float ridge = venation * (leaf_type == 1 || leaf_type == 4 ? 0.11 : 0.32);
            if (leaf_pattern == 3) ridge = venation * 0.50;
            else if (leaf_pattern == 4) ridge = venation * 0.06;
            else if (leaf_pattern == 5) ridge = venation * 0.08 + (stripe - 0.5) * 0.10;
            else if (leaf_pattern == 6) ridge = venation * 0.24 + sec * 0.10;
            else if (leaf_pattern == 7) ridge = venation * 0.05;
            // Two-sided vascular relief: adaxial veins are gently channeled, abaxial
            // veins stand proud of the mesophyll, and only the top keeps a midrib groove.
            ridge *= mix(-0.55, 1.10, face);
            ridge -= midrib * 0.10 * (1.0 - face);
            vec2 uv_slope = leaf_uv_gradient(ridge, UV);
            float longitudinal = smoothstep(.03,.24,along) *
                (1.0 - smoothstep(.86,.99,along));
            float transverse = sign(across) * smoothstep(.06,.44,abs(across));
            float curl_identity = fract(inst.w * 15.71 + inst.x * 3.1);
            float roll_sign = curl_identity < .5 ? -1.0 : 1.0;
            vec2 lamina_curve = vec2(
                cos(along * 3.14159265) * .32 * longitudinal,
                transverse * sin(along * 3.14159265) *
                longitudinal * roll_sign * (leaf_pattern == 5 ? .52 : .79));
            vec3 leaf_n = normalize(vec3(
                -uv_slope * .055 + lamina_curl_strength * lamina_curve, 1.0));
            n = surface_normal(wn, world_pos, UV, leaf_n);
            float family_rough = leaf_type == 1 ? 0.78 : leaf_type == 2 ? 0.74 : leaf_type == 3 ? 0.52 : leaf_type == 4 ? 0.46 : leaf_type == 5 ? 0.68 : 0.61;
            rough = clamp(family_rough - 0.10 - cuticle_sheen * 0.20 * top_face + (cells - 0.5) * 0.12 + face * 0.18, 0.22, 0.95);
            if (leaf_pattern == 3) rough = clamp(rough - 0.18 * top_face, 0.24, 0.85);
            else if (leaf_pattern == 4) rough = clamp(rough - 0.08 + (cells - 0.5) * 0.08, 0.32, 0.85);
            else if (leaf_pattern == 5) rough = clamp(rough - 0.04, 0.32, 0.92);
            else if (leaf_pattern == 7) rough = clamp(rough + 0.22, 0.50, 0.95);
            if (leaf_scan_blend > 0.0) {
                vec2 atlas_axis = leaf_scan_swap ? vec2(UV.y, UV.x) : UV;
                vec2 scan_uv = leaf_scan_rect.xy + atlas_axis * leaf_scan_rect.zw;
                vec3 scan_col = texture(leaf_scan_col, scan_uv).rgb * leaf_scan_gain;
                // The back has its own tissue pigment; carry over photographed
                // fine variation without painting a green top onto the underside.
                float scan_value = clamp(lum(scan_col) / 0.12, 0.65, 1.35);
                vec3 scanned = mix(scan_col, actual_leaf_back * scan_value, face);
                c = mix(c, scanned, leaf_scan_blend);
                if (leaf_pattern == 4)
                    c = mix(c, srgb_to_linear(COLOR.rgb), smoothstep(0.68, 0.96, along) * 0.72);
                vec3 scan_n = unpack_normal(texture(leaf_scan_nrm, scan_uv).rgb);
                n = surface_normal(wn, world_pos, scan_uv,
                    normalize(vec3(scan_n.xy * leaf_scan_normal, scan_n.z)));
                rough = clamp(mix(rough, texture(leaf_scan_rgh, scan_uv).r,
                    leaf_scan_blend * 0.8) + face * 0.12, 0.28, 0.98);
            }
            // Blend per-species PROSPECT/cuticle roughness targets with procedural vein roughness
            float target_r = mix(leaf_roughness_params.x, leaf_roughness_params.y, face);
            rough = mix(rough, target_r, 0.45);
            rough = mix(rough, leaf_roughness_params.z, vein_mask * 0.45);
            if (farina_strength > 0.001) {
                float lamina_wax_top = waxiness * top_face;
                leaf_farina(UV, along, abs(across) * 2.0, farina_strength, inst.w, micro_fade, c, rough, lamina_wax_top);
                waxiness = top_face > 0.5 ? lamina_wax_top : waxiness;
            }
            // Only waxy adaxial faces (and authored glossy shapes) may drop below the matte floor.
            leaf_floor = mix(LEAF_ROUGH_FLOOR, mix(LEAF_ROUGH_FLOOR_WAXY, leaf_roughness_params.w, 0.45), waxiness * top_face);
            rough = max(rough, leaf_floor);

        } else if (UV2.x > 0.5) {
            // Glossy fruit / berries: the only non-leaf organ that is glossy by default.
            // Authored shape roughness (berries .18, jelly .28) shifts it; the .55 default leaves it at .22.
            rough = clamp(0.22 + fruit_shape_set * (shape_rough - SHAPE_ROUGH_NEUTRAL) * 0.3, 0.14, 0.50);
        } else {
            // Living epidermis, not mature cork. Longitudinal ridges follow the
            // shaft, narrow transverse node scars mark growth interruptions.
            vec2 fiber_uv = vec2(UV.y * 22.0, UV.x * 2.4 + inst.w * 6.0);
            float rib = vnoise(fiber_uv * vec2(1.0, .55));
            float node = 1.0 - smoothstep(.04, .13 + fwidth(UV.x * 2.4),
                abs(fract(UV.x * 2.4 + inst.w * .31) - .5));
            float living_strength = clamp(u_living_stem, 0.0, 1.0);
            // Reeds show parallel epidermal fibers and occasional nodes; soft and
            // fleshy stems keep quieter, less interrupted tissue. Filter the fine
            // rib before it becomes subpixel to prevent a shimmering tube.
            float fiber_phase = UV.y * 32.0;
            float fiber_filter = 1.0 - smoothstep(.25, .75, fwidth(fiber_phase));
            float fiber = cos(fiber_phase * 6.2831853) * fiber_filter;
            float fiber_strength = stem_family == 1 ? .10 : stem_family == 3 ? .07 : stem_family == 2 ? .015 : .045;
            float node_strength = stem_family == 1 ? .07 : stem_family == 3 ? .035 : .015;
            c *= mix(1.0, .88 + .18 * rib + fiber * fiber_strength - node * node_strength, living_strength);
            vec3 shaft_normal = surface_normal(wn, world_pos, UV,
                normalize(vec3(node * living_strength * node_strength,
                    ((rib - .5) * .32 + fiber * fiber_strength * 1.4) * living_strength, 1.0)));
            n = normalize(mix(n, shaft_normal, living_strength * .68));
            rough = stem_family == 2 ? .56 : stem_family == 1 ? .72 : stem_family == 3 ? .78 : .70;
            rough = clamp(rough + .10 * node * living_strength, .45, .92);
            if (stem_family == 3) {
                c = max(c, vec3(0.026, 0.021, 0.017));
                vec2 buv = vec2(UV.y, UV.x * bark_repeats_per_metre + inst.w * 3.0);
                vec3 bn = unpack_normal(texture(bark_nrm, buv).rgb);
                n = normalize(mix(n, stem_surface_normal(wn, world_pos, buv, bn), 0.58));
            }
        }
    }
    float basal_contact = surface_mode == 0
        ? smoothstep(0.0, 0.04, max(obj_pos.y, 0.0))
        : smoothstep(0.0, 0.14, max(obj_pos.y, 0.0));
    float basal_shadow = surface_mode == 0
        ? mix(0.92, 1.0, basal_contact)
        : ((surface_mode == 3 && fungal_material_mode == 4) ? mix(0.88, 1.0, basal_contact) : mix(0.84, 1.0, basal_contact));
    c *= basal_shadow;
    // Stress fades to a luminance-matched olive-brown; only genuinely failing tissue reads as straw.
    // Only genuinely failing tissue fades; mid-health foliage keeps its full pigment.
    float health = smoothstep(0.0, 0.28, clamp(inst.y, 0.0, 1.0));
    vec3 faded = vec3(dot(c, vec3(0.33))) * vec3(1.25, 1.05, 0.55);
    ALBEDO = mix(faded, c, 0.30 + 0.70 * health);
    bool woody_surface = surface_mode == 2 && !is_shoot_card && !is_inflor_card && UV2.x > 1.5 && UV2.y <= 0.5;
    bool flower_surface = surface_mode == 2 && !is_shoot_card && !is_inflor_card && UV2.y > 0.5 && ((UV2.x >= 1.2 && UV2.x < 1.5) || UV2.x >= 4.0);
    bool lamina_surface = surface_mode == 2 && (is_shoot_card || (!woody_surface && !is_inflor_card && !flower_surface && UV2.y > 0.5 && UV2.x < 1.2));
    bool fruit_surface = surface_mode == 2 && !is_shoot_card && !is_inflor_card && UV2.y <= 0.5 && UV2.y >= 0.0 && UV2.x > 0.5 && UV2.x < 1.2;
    bool stem_surface = surface_mode == 2 && !is_shoot_card && !is_inflor_card && UV2.y <= 0.5 && UV2.y >= 0.0 && UV2.x <= 0.5;
    bool is_sundew_gland = sundew_mucilage && surface_mode == 2 && fruit_surface;
    bool is_velvet_flower = velvet_flower && flower_surface;
    // Authored shape roughness (default .55 is neutral): shifts leaf and flower roughness, never below the matte floor.
    rough += shape_set * (shape_rough - SHAPE_ROUGH_NEUTRAL) * (flower_surface ? 0.95 : SHAPE_ROUGH_WEIGHT);
    if (flower_surface && !is_sundew_gland) rough = clamp(rough, 0.22, 0.88);
    if (is_velvet_flower) rough = clamp(max(rough, 0.80), 0.78, 0.90);
    if (lamina_surface && !is_shoot_card) rough = max(rough, leaf_floor);
    if (is_sundew_gland) {
        float dew_ndv = clamp(dot(n, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
        ALBEDO = mix(vec3(0.014, 0.095, 0.175), vec3(0.055, 0.300, 0.480), pow(1.0 - dew_ndv, 2.4));
        rough = 0.045;
    }
    if (is_velvet_flower) {
        float fl_ndv = clamp(dot(n, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
        ALBEDO = mix(ALBEDO, max(ALBEDO * 1.40, vec3(0.045, 0.052, 0.125)), pow(1.0 - fl_ndv, 2.2) * 0.48);
    }
    // Per-organ albedo ceilings: foliage 0.55, bark/moss/lichen 0.45, fungi 0.75, slime unchanged.
    float albedo_max = surface_mode == 2 ? (woody_surface ? BARK_ALBEDO_MAX : FOLIAGE_ALBEDO_MAX)
        : surface_mode == 3 ? FUNGUS_ALBEDO_MAX : surface_mode == 4 ? 0.98 : BARK_ALBEDO_MAX;
    ALBEDO = min(ALBEDO, vec3(albedo_max));
    ROUGHNESS = (dry_fungal_cuticle && fungal_material_mode == 0) ? max(rough, 0.93) : rough;
    float is_bark = woody_surface ? 1.0 : 0.0;
    float depth_shade = clamp(1.0 - canopy_occlusion * (1.0 - clamp(obj_pos.y * 1.5, 0.0, 1.0)) * 0.75, 0.35, 1.0);
    float ao = depth_shade * mix(0.64, 1.0, basal_contact);
    if (surface_mode == 0) {
        ao = mix(0.76, 1.0, basal_contact) * moss_ao_extra;
    } else if (surface_mode == 1) {
        ao = mix(0.65, 1.0, basal_contact);
    }
    AO = clamp(ao * sc_cavity_ao, 0.20, 1.0);
    AO_LIGHT_AFFECT = mix(0.45, 0.65, is_bark);
    float repr_ao = 1.0;
    if (repr_skyvis_strength > 0.0) { // L1 cached occlusion (default off)
        repr_ao = repr_sky_ao(world_pos, wn, surface_mode == 2 && !woody_surface);
        AO *= repr_ao;
        AO_LIGHT_AFFECT = min(AO_LIGHT_AFFECT, REPR_SKYVIS_LIGHT_AFFECT);
    }
    float top_side = 1.0 - float(!FRONT_FACING || (!is_shoot_card && UV2.y > 0.5 && UV2.x > 0.5 && UV2.x < 1.2));
    float leaf_spec_top = mix(LEAF_SPEC_TOP_MIN, LEAF_SPEC_TOP_MAX, cuticle_sheen) + LEAF_SPEC_WAXY_ADD * waxiness;
    float leaf_spec = mix(LEAF_SPEC_BACK, leaf_spec_top, top_side);
    // A farina-coated blade is dust, not varnish: it keeps almost no specular lobe.
    if (leaf_pattern == 7) leaf_spec = mix(leaf_spec, 0.07, 0.86);
    float bark_spec = mix(BARK_SPEC_MAX, BARK_SPEC_MIN, smoothstep(0.55, 0.92, rough));
    if (UV2.x > 2.5 && UV2.y <= 0.5) bark_spec = BARK_SPEC_MIN;
    if (UV2.x > 3.5 && UV2.y <= 0.5) bark_spec = 0.50; // glossy black thorn cuticle
    float organ_spec = fruit_surface ? FRUIT_SPEC : stem_surface ? STEM_SPEC : flower_surface ? FLOWER_SPEC : leaf_spec;
    organ_spec = mix(organ_spec, 0.45, shape_gloss * (flower_surface || lamina_surface ? top_side : 0.0));
    if (is_shoot_card) {
        SPECULAR = sc_spec;
        RIM = sc_rim;
        tissue_rim = sc_rim;
    } else if (is_inflor_card) {
        SPECULAR = mix(0.24, 0.16, in_stem_mask);
        RIM = 0.24 * (1.0 - in_stem_mask);
        tissue_rim = RIM;
    } else {
        SPECULAR = surface_mode == 2 ? (woody_surface ? bark_spec : organ_spec) : surface_mode == 3 ? (dry_fungal_cuticle && fungal_material_mode == 0 ? 0.0 : 0.12) : MOSS_LICHEN_SPEC;
    }
    if (is_velvet_flower) {
        SPECULAR = 0.10;
        RIM = 0.65;
        tissue_rim = 0.65;
        tissue_phase_mask = 0.85;
        tissue_tau = 0.48;
    }
    // Custom light(): the near-mirror wax lobe is only for fruit, waxy adaxial leaf faces, glossy shapes and slime.
    tissue_wax_off = 1.0;
    if (fruit_surface || surface_mode == 4 || is_sundew_gland) tissue_wax_off = 0.0;
    else if (is_shoot_card) tissue_wax_off = 1.0 - sc_wax_top;
    else if (!is_inflor_card && !is_velvet_flower && (lamina_surface || flower_surface)) tissue_wax_off = 1.0 - waxiness * top_side;
    CLEARCOAT = 0.0;
    CLEARCOAT_ROUGHNESS = 0.0;
    float actual_leaf_trans = transmission >= 0.0 ? transmission : leaf_transmission;
    // Foliage (surface_mode 2) transmission is owned by light() in
    // leaf_direct_light.gdshaderinc; no built-in BACKLIGHT/SSS transmittance
    // duplicate and no residual c*0.02 leak when transmission is 0.
    BACKLIGHT = surface_mode == 2 ? vec3(0.0) : c * (surface_mode == 3 ? 0.18 : 0.05);
    if (is_sundew_gland) {
        CLEARCOAT = 1.0;
        CLEARCOAT_ROUGHNESS = 0.03;
        SPECULAR = 0.90;
        RIM = 0.85;
        tissue_rim = 0.85;
        tissue_nonleaf_mask = 0.0;
        tissue_wax_off = 0.0;
        tissue_is_thick = 1.0;
        tissue_phase_mask = 1.0;
        tissue_tau = 0.22;
        tissue_trans_tint_set = 1.0;
        tissue_trans_tint = vec3(0.22, 0.95, 1.50);
        SSS_STRENGTH = 0.85;
        SSS_TRANSMITTANCE_COLOR = vec4(0.18, 0.72, 0.96, 1.0);
        SSS_TRANSMITTANCE_DEPTH = 0.025;
        SSS_TRANSMITTANCE_BOOST = 0.45;
        BACKLIGHT = mix(c, vec3(0.16, 0.65, 0.95), 0.55) * 0.85;
    }
    if (surface_mode == 0) {
        if (moss_material_mode == 1) {
            float ndv_w = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
            float rim_damp = smoothstep(0.05, 0.35, ndv_w);
            CLEARCOAT = 0.38 * rim_damp;
            CLEARCOAT_ROUGHNESS = 0.20;
            SPECULAR = 0.34 * rim_damp;
            tissue_wax_off = 0.25;
            tissue_phase_mask = 0.45;
            tissue_tau = 0.65;
            SSS_STRENGTH = 0.35;
            BACKLIGHT = c * 0.22;
        } else if (moss_material_mode == 2) {
            RIM = 0.48;
            tissue_rim = 0.48;
            SPECULAR = 0.14;
        } else if (moss_material_mode == 3) {
            float ndv_d = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
            RIM = 0.36;
            tissue_rim = 0.36;
            SPECULAR = mix(0.22, 0.55, smoothstep(0.35, 0.85, 1.0 - rough)) * smoothstep(0.05, 0.35, ndv_d);
            CLEARCOAT = 0.20 * smoothstep(0.45, 0.18, rough);
            CLEARCOAT_ROUGHNESS = 0.12;
        } else {
            RIM = 0.16;
            tissue_rim = 0.16;
            tissue_phase_mask = 0.25;
            tissue_tau = 0.85;
        }
    }
    if (surface_mode == 3 && ghost_membrane <= 0.5) {
        if (fungal_material_mode == 1) {
            // Gelatinous wet SSS (rain_jelly)
            float ndv_j = clamp(dot(wn, normalize(CAMERA_POSITION_WORLD - world_pos)), 0.0, 1.0);
            float rim_damp_j = smoothstep(0.05, 0.35, ndv_j);
            CLEARCOAT = 0.42 * rim_damp_j;
            CLEARCOAT_ROUGHNESS = 0.16;
            SPECULAR = 0.38 * rim_damp_j;
            tissue_wax_off = 0.20;
            tissue_is_thick = 1.0;
            tissue_phase_mask = 0.90;
            tissue_tau = 0.38;
            tissue_trans_tint_set = 1.0;
            tissue_trans_tint = clamp(c * 2.4 + vec3(0.22, 0.10, 0.26), vec3(0.15), vec3(1.5));
            SSS_STRENGTH = 0.85;
            BACKLIGHT = c * vec3(0.70, 0.45, 0.75) + vec3(0.05, 0.02, 0.06);
            SSS_TRANSMITTANCE_COLOR = vec4(clamp(c * 2.2 + vec3(0.18, 0.08, 0.22), vec3(0.1), vec3(1.0)), 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.12;
            SSS_TRANSMITTANCE_BOOST = 0.35;
        } else if (fungal_material_mode == 2) {
            // Vitreous translucent SSS (glass_antlers)
            CLEARCOAT = 0.92;
            CLEARCOAT_ROUGHNESS = 0.05;
            SPECULAR = 0.55;
            tissue_wax_off = 0.0;
            tissue_is_thick = 1.0;
            tissue_phase_mask = 0.90;
            tissue_tau = 0.32;
            tissue_trans_tint_set = 1.0;
            tissue_trans_tint = vec3(0.68, 0.92, 1.10);
            SSS_STRENGTH = 0.82;
            BACKLIGHT = mix(c, vec3(0.32, 0.48, 0.56), 0.45) * 0.75;
            SSS_TRANSMITTANCE_COLOR = vec4(0.68, 0.86, 0.96, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.10;
            SSS_TRANSMITTANCE_BOOST = 0.35;
        } else if (fungal_material_mode == 3) {
            // Slimy wet gleba cap vs matte fibrous veil/stipe (carrion_bell / reekhorn)
            CLEARCOAT = fungi_gleba_cap * 0.48;
            CLEARCOAT_ROUGHNESS = 0.18;
            SPECULAR = mix(0.10, 0.42, fungi_gleba_cap);
            tissue_wax_off = 1.0 - fungi_gleba_cap;
            tissue_phase_mask = mix(0.45, 0.15, fungi_gleba_cap);
            tissue_tau = 0.65;
            SSS_STRENGTH = mix(0.42, 0.22, fungi_gleba_cap);
            BACKLIGHT = mix(c * vec3(0.36, 0.28, 0.20), c * vec3(0.24, 0.14, 0.10), fungi_gleba_cap);
            SSS_TRANSMITTANCE_COLOR = vec4(0.55, 0.45, 0.34, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.18;
        } else if (fungal_material_mode == 4) {
            // Velvety dusty peridium with Fresnel sheen (duskpuff)
            SPECULAR = 0.06;
            RIM = 0.45;
            tissue_rim = 0.45;
            tissue_wax_off = 1.0;
            SSS_STRENGTH = 0.18;
            BACKLIGHT = c * vec3(0.24, 0.18, 0.14);
            SSS_TRANSMITTANCE_COLOR = vec4(0.34, 0.24, 0.18, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.26;
        } else if (fungal_material_mode == 5) {
            // Dewy viscid hygrophanous cap (dewbonnet)
            CLEARCOAT = fungi_cap_mask * 0.72;
            CLEARCOAT_ROUGHNESS = 0.10;
            SPECULAR = mix(0.12, 0.48, fungi_cap_mask);
            tissue_wax_off = 1.0 - fungi_cap_mask * 0.85;
            tissue_phase_mask = mix(0.20, 0.75, fungi_cap_mask * fungi_rim);
            tissue_tau = 0.55;
            SSS_STRENGTH = mix(0.35, 0.65, fungi_cap_mask * fungi_rim);
            BACKLIGHT = c * vec3(0.42, 0.32, 0.20) * (1.0 + fungi_cap_mask * fungi_rim * 0.8);
            SSS_TRANSMITTANCE_COLOR = vec4(0.52, 0.36, 0.22, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.18;
        } else {
            // Warm fleshy subsurface glow. Fungal tissue is thin, damp and strongly
            // translucent, so low sun reads as amber flesh rather than a matte cone.
            BACKLIGHT = c * vec3(0.32, 0.20, 0.12);
            SSS_STRENGTH = dry_fungal_cuticle ? 0.13 : 0.35;
            SSS_TRANSMITTANCE_COLOR = vec4(0.42, 0.24, 0.12, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.22;
        }
    }
    if (surface_mode == 4) {
        SSS_STRENGTH = 0.85;
        BACKLIGHT = vec3(0.65, 0.48, 0.05);
        CLEARCOAT = 1.0;
        CLEARCOAT_ROUGHNESS = 0.03;
        SPECULAR = 0.50;
        SSS_TRANSMITTANCE_COLOR = vec4(0.90, 0.61, 0.06, 1.0);
        SSS_TRANSMITTANCE_DEPTH = 0.015;
    }
    if (surface_mode == 3 && ghost_membrane > 0.5) {
        // Stable opaque depth writes stay intact; thin gills/caps scatter
        // transmitted light rather than making a sorting-prone alpha cloud.
        float membrane = (1.0 - step(0.5, UV2.x)) * step(0.5, UV2.y);
        float gill = step(0.5, UV2.x);
        float edge = membrane * smoothstep(0.40, 0.98, UV.y);
        SPECULAR = mix(0.16, 0.34, membrane);
        tissue_wax_off = 1.0 - membrane * 0.45;
        tissue_phase_mask = 0.65 * membrane + 0.85 * edge + 0.35 * gill;
        tissue_tau = 0.36;
        tissue_trans_tint_set = 1.0;
        tissue_trans_tint = vec3(0.64, 0.86, 0.98);
        SSS_STRENGTH = 0.68;
        BACKLIGHT += vec3(0.18, 0.34, 0.42) * (0.45 * membrane + 0.75 * edge + 0.28 * gill);
        SSS_TRANSMITTANCE_COLOR = vec4(0.64, 0.86, 0.96, 1.0);
        SSS_TRANSMITTANCE_DEPTH = 0.12;
        SSS_TRANSMITTANCE_BOOST = 0.45;
    }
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
    else if (emission_mask_mode == 9) night_mask = step(1.40, UV2.x) * (1.0 - step(1.50, UV2.x)) * step(0.5, UV2.y);
    // 10: everything except the ground colony mat (UV2.x = -1), so only upright structures glow.
    else if (emission_mask_mode == 10) night_mask = 1.0 - step(UV2.x, -0.5) * step(-1.5, UV2.x);
    else if (emission_mask_mode == 7) {
        // Clover chevron: the same band the leaf shader paints, so the nocturnal glow follows the
        // marking instead of lighting the whole blade.
        float clover_across = UV.y - 0.5;
        float clover_axis = 0.34 + 0.30 * abs(clover_across);
        night_mask = (1.0 - smoothstep(0.030, 0.085, abs(UV.x - clover_axis)))
            * step(0.5, UV2.y) * float(FRONT_FACING);
    }
    else night_mask = smoothstep(0.45, 0.60, UV2.y);
    EMISSION = bioluminescence_color * bioluminescence_strength * night_factor * night_mask;
    if (surface_mode == 3 && ghost_membrane > 0.5) {
        float spectral_rim = (1.0 - step(0.5, UV2.x)) * step(0.5, UV2.y) *
            smoothstep(0.70, 1.0, UV.y);
        EMISSION += bioluminescence_color * bioluminescence_strength * night_factor * 0.11 * spectral_rim;
    }
    n = finite_surface_normal(n, wn);
    NORMAL = finite_surface_normal((VIEW_MATRIX * vec4(n, 0.0)).xyz, vec3(0.0, 0.0, 1.0));
    vec3 normal_dx = dFdx(NORMAL), normal_dy = dFdy(NORMAL);
    float normal_variance = dot(normal_dx, normal_dx) + dot(normal_dy, normal_dy);
    if (!(normal_variance >= 0.0 && normal_variance < 1e12)) normal_variance = 0.0;
    // Fiber axis for real leaf blades and vegetative shoot cards only.
    if (surface_mode == 2 && FRONT_FACING && (is_shoot_card || (!is_inflor_card && UV2.y > .5 && UV2.x < 1.2))) {
        float det = frag_duv_dx.x * frag_duv_dy.y - frag_duv_dy.x * frag_duv_dx.y;
        vec3 fiber_world = (frag_pw_dx * frag_duv_dy.y - frag_pw_dy * frag_duv_dx.y) /
            (abs(det) > 1e-7 ? det : 1.0);
        vec3 fiber_view = (VIEW_MATRIX * vec4(fiber_world, 0.0)).xyz;
        float fiber_len = length(fiber_view);
        if (fiber_len > 1e-5 && abs(det) > 1e-7) {
            tissue_fiber_view = fiber_view / fiber_len;
            tissue_fiber_mask = is_shoot_card ? 0.45 * sc_leaf_only : 1.0;
        }
    }
    if (is_shoot_card) {
        ROUGHNESS = clamp(sqrt(ROUGHNESS * ROUGHNESS + min(1.5 * normal_variance, 0.16)), sc_rough_floor, 0.96);
    } else if (surface_mode == 2 && !woody_surface && !is_inflor_card && UV2.y > .5 && UV2.x < 1.2) {
        ROUGHNESS = clamp(sqrt(ROUGHNESS * ROUGHNESS + min(2.0 * normal_variance, .25)), leaf_floor, 1.0);
    }
    if (!(ROUGHNESS >= 0.0 && ROUGHNESS <= 1.0)) ROUGHNESS = 0.75;
    if (corpse_decay > 0.0) {
        vec2 dry_uv = UV2.y < -10.0 ? UV * vec2(13.0, 2.0) : UV * 5.0;
        float dry = graph_plant_dryness(dry_uv, corpse_decay);
        ALBEDO = graph_dead_plant_color(ALBEDO, dry_uv, dry, woody_surface);
        ROUGHNESS = mix(ROUGHNESS, 0.88, dry);
        SPECULAR = mix(SPECULAR, 0.12, dry);
        tissue_phase_mask *= 1.0 - dry;
        tissue_fiber_mask *= 1.0 - dry;
        tissue_rim *= 1.0 - dry;
        tissue_wax_off = mix(tissue_wax_off, 1.0, dry);
        EMISSION *= 1.0 - dry;
    }
    // Photographic/color modulation changes reflectance, never emission.
    // Bright plume/scan ratios must remain inside the diffuse energy budget.
    ALBEDO = clamp(ALBEDO, vec3(0.0), vec3(albedo_max));
    if (repr_skyvis_strength > 0.0) EMISSION += repr_sky_bounce(ALBEDO, wn, repr_ao, surface_mode == 2 && !woody_surface); // L1b bounce (default off)
    if (tissue_light_diagnostic == 5) {
        SSS_STRENGTH = 0.0;
        SSS_TRANSMITTANCE_COLOR = vec4(0.0);
        SSS_TRANSMITTANCE_DEPTH = 0.1;
        SSS_TRANSMITTANCE_BOOST = 0.0;
        BACKLIGHT = vec3(0.0);
    }
}
