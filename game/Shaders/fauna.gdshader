// Fauna instances. Species colours are material uniforms; per-individual genetics arrive in
// INSTANCE_CUSTOM = (hue shift, marking density, pattern contrast, packed appendage scale + speed + phase).
// The CPU accumulates phase from species-authored body-relative cadence. Vertex CUSTOM0.rgb is the signed
// appendage offset from its attachment and CUSTOM0.a flags appendages. UV2.x is the visual region; UV2.y is animation role:
// 0 body, 1 locomotor limb, 2 wing/fin, 3 sensory appendage.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;

uniform vec3 base_color : source_color = vec3(0.9, 0.3, 0.2);
uniform vec3 ornament_color : source_color = vec3(1.0);
uniform int anim_family = 0;
uniform int anim_body_style = 0; // 1 salamander, 2 toad, 3 harvestman, 4 slug, 5 worm
uniform float anim_half_stroke = 0.1;
uniform float toad_crawl_stroke = 0.15909;
uniform float toad_crawl_duty = 0.7;
uniform float anim_amplitude = 1.0;
uniform float anim_idle_motion = 0.0;
uniform float anim_body_wave = 0.2;
uniform float anim_limb_sweep = 0.5;
uniform float anim_limb_lift = 0.3;
uniform float anim_bob = 0.05;
uniform float anim_phase_spread = 0.5;
uniform float anim_duty_factor = 0.6;
uniform float translucency = 0.0;
uniform float carapace = 0.0;   // clearcoat for hard, glossy exoskeletons
uniform float scales = 0.0;     // 1 = fish scales + silvery sheen
uniform float segment_rings = 0.0;   // body segments to mark as faint grooves along UV.x (0 = none)
uniform float bloom = 0.5;      // waxy/dusty surface bloom: 1 = matte chalky cuticle, 0 = clean
uniform float preview_time = -1.0; // deterministic respiration in capture tools; live uses TIME
uniform float wet = 0.0;
uniform float night_factor = 0.0;        // aquatic animals: a thin wet film keeps a soft sheen
// Explicit opt-in: 1 dorsal arthropod cuticle, 2 Moonveil wing scales/thoracic pile.
// Zero preserves every existing species material and all animation attributes.
uniform int surface_family = 0;
// Optical layers are independently bound from species identity, never region labels.
uniform float tissue_chitin = 0.0;
uniform float tissue_mucus = 0.0;
uniform float tissue_aquatic = 0.0;
uniform float tissue_film_nm = 350.0;

varying vec4 genes;
varying float region;
varying vec2 body_uv;
varying float seed;
varying float anim_role;
varying float motion_amount;
varying vec3 skin_position;
varying vec3 physical_skin_position;
varying vec3 local_normal;

#include "res://Shaders/fauna_joint_ik.gdshaderinc"

// Interpolated/derivative frames may collapse on caps or subpixel triangles.
vec3 finite_surface_normal(vec3 value, vec3 fallback) {
    float magnitude_squared = dot(value, value);
    if (magnitude_squared > 1e-12 && magnitude_squared < 1e12)
        return value * inversesqrt(magnitude_squared);
    float fallback_squared = dot(fallback, fallback);
    return fallback_squared > 1e-12 && fallback_squared < 1e12
        ? fallback * inversesqrt(fallback_squared) : vec3(0.0, 1.0, 0.0);
}

vec3 safe_relief_gradient(vec3 rx, vec3 ry, float d_relief_x, float d_relief_y, float det) {
    float det_mag = abs(det);
    if (det_mag < 0.0001) return vec3(0.0);
    vec3 grad = (rx * d_relief_x + ry * d_relief_y) * (sign(det) / det_mag);
    float grad_len = length(grad);
    if (grad_len > 0.15) grad *= 0.15 / grad_len;
    return grad;
}


vec3 hue_rotate(vec3 c, float shift) {
    // rotate hue in YIQ space
    const mat3 toYIQ = mat3(vec3(0.299, 0.596, 0.211), vec3(0.587, -0.274, -0.523), vec3(0.114, -0.322, 0.312));
    const mat3 toRGB = mat3(vec3(1.0, 1.0, 1.0), vec3(0.956, -0.272, -1.106), vec3(0.621, -0.647, 1.703));
    vec3 yiq = toYIQ * c;
    float a = shift * 6.2831853;
    float cs = cos(a), sn = sin(a);
    yiq.yz = vec2(yiq.y * cs - yiq.z * sn, yiq.y * sn + yiq.z * cs);
    return clamp(toRGB * yiq, 0.0, 1.0);
}
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123); }
float vnoise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

vec3 rotate_x(vec3 p, float a) {
    float c = cos(a), s = sin(a);
    return vec3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
}

vec3 rotate_y(vec3 p, float a) {
    float c = cos(a), s = sin(a);
    return vec3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c);
}

vec3 rotate_z(vec3 p, float a) {
    float c = cos(a), s = sin(a);
    return vec3(p.x * c - p.y * s, p.x * s + p.y * c, p.z);
}

// Derivative of smoothstep(a, b, x): zero outside the ramp, peaking at the middle.
float smoothstep_slope(float a, float b, float x) {
    float t = clamp((x - a) / (b - a), 0.0, 1.0);
    return 6.0 * t * (1.0 - t) / (b - a);
}

// Spine wave and its analytic derivative, returned as (wave, dWave/dx).
// Each branch evaluates one sin/cos pair; the previous finite-difference slope
// evaluated the wave three times per vertex (three sin/cos pairs).
vec2 spine_wave_slope(float x, float theta, float pose) {
    if (anim_family == 4) {
        const float k = 6.2831853 * 0.85;
        float amp = anim_body_wave * 0.085 * pose;
        float phase = theta - x * k;
        return vec2(sin(phase), -cos(phase) * k) * amp;
    }
    if (anim_body_style == 1) {
        const float k = 6.2831853 * 0.65;
        float tail = 1.0 - smoothstep(-0.65, -0.20, x);
        float trunk = 1.0 - smoothstep(0.18, 0.40, x);
        float envelope = trunk + tail * 2.4;
        float d_envelope = -smoothstep_slope(0.18, 0.40, x) - 2.4 * smoothstep_slope(-0.65, -0.20, x);
        float amp = anim_body_wave * 0.036 * pose;
        float phase = theta - x * k;
        float s = sin(phase), c = cos(phase);
        return vec2(s * envelope, -c * k * envelope + s * d_envelope) * amp;
    }
    if (anim_body_style == 7) {
        float amp = anim_body_wave * 0.045 * pose;
        float phase = theta - x * 4.0;
        return vec2(sin(phase), -cos(phase) * 4.0) * amp;
    }
    if (anim_body_style == 8) {
        float amp = anim_body_wave * 0.018 * pose;
        float phase = theta - x * 5.0;
        return vec2(sin(phase), -cos(phase) * 5.0) * amp;
    }
    if (anim_body_style == 11) {
        float tail = clamp(0.42 - x, 0.0, 1.2);
        float d_tail = (x > -0.78 && x < 0.42) ? -1.0 : 0.0;
        float amp = anim_body_wave * 0.11 * pose;
        float phase = theta - x * 5.0;
        float s = sin(phase), c = cos(phase);
        return vec2(s * tail * tail, (-c * 5.0 * tail * tail + s * 2.0 * tail * d_tail)) * amp;
    }
    if (anim_body_style == 9 || anim_body_style == 10 || anim_body_style == 16) {
        float tail = 1.0 - smoothstep(-0.4, 0.15, x);
        float d_tail = -smoothstep_slope(-0.4, 0.15, x);
        float amp = anim_body_wave * 0.065 * pose;
        float phase = theta - x * 5.0;
        float s = sin(phase), c = cos(phase);
        return vec2(s * tail, -c * 5.0 * tail + s * d_tail) * amp;
    }
    if (anim_body_style == 4) {
        const float k = 6.2831853 * 0.55;
        float amp = anim_body_wave * 0.018 * pose;
        float phase = theta - x * k;
        return vec2(sin(phase), -cos(phase) * k) * amp;
    }
    if (anim_body_style == 5) {
        float k = 6.2831853 * max(anim_phase_spread, 1.0);
        float amp = anim_body_wave * 0.056 * pose;
        float phase = theta - x * k;
        return vec2(sin(phase), -cos(phase) * k) * amp;
    }
    return vec2(0.0);
}

float spine_wave(float x, float theta, float pose) {
    return spine_wave_slope(x, theta, pose).x;
}

// Foot trajectory with an authored stance fraction: sweep backward while planted, then recover forward
// through a lifted swing. This is the core contact-preserving primitive shared by walking families.
float gait_sweep(float phase01, float duty) {
    float p = fract(phase01);
    return p < duty
        ? mix(1.0, -1.0, p / max(duty, 0.001))
        : mix(-1.0, 1.0, (p - duty) / max(1.0 - duty, 0.001));
}

float gait_lift(float phase01, float duty) {
    float p = fract(phase01);
    if (p < duty) return 0.0;
    float swing = (p - duty) / max(1.0 - duty, 0.001);
    return sin(3.14159265359 * swing);
}

void vertex() {
    genes = INSTANCE_CUSTOM;
    float sag_bend = 0.0;
    if (genes.x > 63.0) {
        float sag_code = floor((genes.x + 0.5) / 64.0);
        genes.x -= sag_code * 64.0;
        sag_bend = ((sag_code - 1.0) / 15.0 - 1.0) * 0.45;
    }
    bool toad_crawl = anim_body_style == 2 && genes.x > 2.0;
    if (toad_crawl) genes.x -= 4.0;
    int locomotion = toad_crawl ? 8 : anim_family;
    float turn_bend = 0.0;
    bool bends = anim_family == 4 || anim_body_style == 1 || anim_body_style == 4 || anim_body_style == 5
        || anim_body_style == 7 || anim_body_style == 8 || anim_body_style == 9 || anim_body_style == 10
        || anim_body_style == 11 || anim_body_style == 12 || anim_body_style == 16 || anim_body_style == 17;
    if (bends && genes.x > 0.5) {
        float bend_code = floor(genes.x * 0.5 + 0.25);
        genes.x -= bend_code * 2.0;
        turn_bend = ((bend_code - 1.0) / 15.0 - 1.0) * 1.25;
    }
    turn_bend *= anim_amplitude;
    if (anim_body_style == 8 || anim_body_style == 10 || anim_body_style == 12) turn_bend *= 0.45;
    float packed = genes.w;
    float cycle = fract(packed);
    float code = floor(packed);
    float speed01 = mod(code, 16.0) / 15.0;
    genes.w = floor(code / 16.0) / 1000.0;

    region = UV2.x;
    anim_role = floor(UV2.y + 0.001);
    float foot_weight = clamp((UV2.y - 1.0) * 4.0, 0.0, 1.0);
    body_uv = UV;
    // Genetic identity is stable when MultiMesh slots are reordered by visibility/death.
    // Always derive the pattern seed from the packed individual hue/identity in
    // INSTANCE_CUSTOM.x: INSTANCE_ID changes whenever frustum culling reorders slots,
    // which made markings crawl across every species that was not in the old subset.
    seed = floor(fract(abs(genes.x)) * 4096.0 + 0.5) * 1.17;
    motion_amount = anim_amplitude * mix(anim_idle_motion, 1.0, speed01);
    // Distance-clock walkers retain their last support pose when stopping. Reducing
    // the wave amplitude at zero speed would pull planted toes sideways at rest.
    if (locomotion == 3 || locomotion == 4 || locomotion == 8 || anim_body_style == 5) motion_amount = anim_amplitude;

    float body_mask = 1.0 - CUSTOM0.a;
    VERTEX.y *= 1.0 + (genes.y - 0.5) * 0.08 * body_mask;
    VERTEX.z *= 1.0 + (genes.z - 0.5) * 0.07 * body_mask;

    skin_position = VERTEX;
    local_normal = NORMAL;
    physical_skin_position = VERTEX * vec3(length(MODEL_MATRIX[0].xyz),
        length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    vec3 attach = VERTEX - CUSTOM0.rgb;
    vec3 off = CUSTOM0.rgb * genes.w;
    if (CUSTOM0.a > 0.5) VERTEX = attach + off;

    const float TAU_ = 6.28318530718;
    const float PI_ = 3.14159265359;
    float theta = cycle * TAU_;
    float side = off.z < 0.0 ? -1.0 : 1.0;
    float reach = max(length(off), 0.001);
    float longitudinal = clamp(attach.x + 0.5, 0.0, 1.0);
    float pose = motion_amount;
    float stride = (toad_crawl ? toad_crawl_stroke : anim_half_stroke) * step(0.001, anim_amplitude);
    float hop_height = 0.0;
    float hop_pitch = 0.0;
    float hop_squash = 1.0;
    float hop_width = 1.0;
    float flight_pitch = 0.0;
    float flight_bob = 0.0;

    // 1: axial swimmer. Tail amplitude grows toward the rear while fins only make small stabilizing motions.
    if (locomotion == 1) {
        float along = clamp(0.58 - VERTEX.x, 0.0, 1.25);
        float wave = sin(theta - VERTEX.x * TAU_ * anim_phase_spread);
        if (anim_body_style != 11) VERTEX.z += wave * anim_body_wave * 0.065 * pose * along;
        if (CUSTOM0.a > 0.5 && anim_role > 1.5 && anim_role < 2.5) {
            float fin_angle = sin(theta + longitudinal * PI_) * anim_limb_lift * 0.25 * pose;
            off = rotate_x(off, side * fin_angle);
            NORMAL = rotate_x(NORMAL, side * fin_angle);
            VERTEX = attach + off;
        }
        VERTEX.y += sin(theta * 2.0) * anim_bob * 0.012 * pose;
    }
    // 2: paddler. Modest trunk wave, paired appendages sweep through the water continuously.
    else if (locomotion == 2) {
        if (anim_body_style == 0) VERTEX.z += sin(theta - VERTEX.x * TAU_ * anim_phase_spread) * anim_body_wave * 0.025 * pose;
        if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 2.5) {
            float lp = theta + longitudinal * TAU_ * anim_phase_spread + (side > 0.0 ? PI_ : 0.0);
            off.x += sin(lp) * anim_limb_sweep * reach * 0.38 * pose;
            off.y += cos(lp) * anim_limb_lift * reach * 0.18 * pose;
            VERTEX = attach + off;
        }
    }
    // 3: ordinary walking/scuttling. Contralateral phase and a real swing/stance lift instead of universal wriggle.
    else if (locomotion == 3) {
        if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
            float lp = cycle + longitudinal * anim_phase_spread + (side > 0.0 ? 0.5 : 0.0);
            if (anim_body_style == 6 || anim_body_style == 7) {
                float pair = floor(clamp((0.26 - attach.x) / (anim_body_style == 6 ? 0.16 : 0.08), 0.0, 2.0) + 0.25);
                lp = cycle + mod(pair, 2.0) * 0.5 + (side > 0.0 ? 0.5 : 0.0);
            } else if (anim_body_style == 3) {
                float pair = floor(clamp((0.14 - attach.x) / 0.085, 0.0, 3.0) + 0.25);
                lp = cycle + mod(pair, 2.0) * 0.5 + (side > 0.0 ? 0.5 : 0.0);
            }
            float sweep = gait_sweep(lp, anim_duty_factor);
            float lift = gait_lift(lp, anim_duty_factor);
            off.x += sweep * stride * foot_weight;
            off.y += lift * anim_limb_lift * reach * 0.32 * pose;
            VERTEX = attach + off;
        }
        if (anim_body_style == 0) VERTEX.z += sin(theta - VERTEX.x * TAU_) * anim_body_wave * 0.010 * pose * body_mask;
        VERTEX.y += abs(sin(theta * 2.0)) * anim_bob * 0.015 * pose * (1.0 - CUSTOM0.a * foot_weight);
    }
    // 4: many-legged metachronal walking. Longitudinal phase spread produces the visible leg wave.
    else if (locomotion == 4) {
        if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
            float lp = cycle + longitudinal * anim_phase_spread + (side > 0.0 ? 0.30 : 0.0);
            float lift = gait_lift(lp, anim_duty_factor);
            off.x += gait_sweep(lp, anim_duty_factor) * stride * foot_weight;
            off.y += lift * anim_limb_lift * reach * 0.50 * pose;
            off.z += side * lift * reach * 0.14 * pose;
            VERTEX = attach + off;
        }
    }
    // 5: slug/snail style muscular foot. No snake-like lateral motion; the body subtly advances a compression wave.
    else if (locomotion == 5) {
        float wave = sin(theta - (VERTEX.x + 0.5) * TAU_ * anim_phase_spread);
        if (anim_body_style == 4 || anim_body_style == 12) {
            // Applied after sensory articulation so the crowns follow their moving roots.
        } else {
            VERTEX.y += wave * anim_body_wave * 0.008 * pose * body_mask;
            VERTEX.z *= 1.0 + wave * anim_body_wave * 0.015 * pose * body_mask;
        }
    }
    // 6: annelid peristalsis: alternating longitudinal shortening and radial expansion.
    else if (locomotion == 6) {
        float local_phase = cycle - (VERTEX.x + 0.5) * anim_phase_spread;
        float wave = sin(local_phase * TAU_);
        float axial = 1.0;
        if (anim_body_style == 5) {
            // Supporting rings move backward by precisely the travelled distance;
            // recovering rings bunch forward into a travelling compression wave.
            VERTEX.x += gait_sweep(local_phase, anim_duty_factor) * anim_half_stroke * anim_amplitude;
            axial += (fract(local_phase) < anim_duty_factor ? 2.0 / anim_duty_factor
                : -2.0 / (1.0 - anim_duty_factor)) * anim_half_stroke * anim_phase_spread * anim_amplitude;
        } else VERTEX.x += cos(local_phase * TAU_) * anim_body_wave * 0.012 * pose;
        float radial = 1.0 + wave * anim_body_wave * (anim_body_style == 5 ? 0.12 : 0.075) * pose;
        VERTEX.y *= radial;
        VERTEX.z *= radial;
        NORMAL = finite_surface_normal(NORMAL / vec3(max(axial, 0.10), max(abs(radial), 0.01), max(abs(radial), 0.01)), NORMAL);
    }
    // 7: saltatory/hopping gait. The stance portion crouches; the remainder describes a clean airborne arc.
    else if (locomotion == 7) {
        float airborne = step(anim_duty_factor, cycle);
        float air_t = clamp((cycle - anim_duty_factor) / max(1.0 - anim_duty_factor, 0.01), 0.0, 1.0);
        float hop = sin(PI_ * air_t) * airborne;
        float crouch_t = clamp(cycle / max(anim_duty_factor, 0.01), 0.0, 1.0);
        float crouch = sin(PI_ * crouch_t) * (1.0 - airborne);
        if (anim_body_style == 2 || anim_body_style == 15) {
            // Load the hindquarters, extend at launch, then tuck and reach into landing.
            crouch = (smoothstep(0.12, 0.95, crouch_t) + 0.35 * (1.0 - smoothstep(0.0, 0.18, crouch_t))) * (1.0 - airborne)
                + ((1.0 - smoothstep(0.0, 0.18, air_t)) + 0.35 * smoothstep(0.8, 1.0, air_t)) * airborne;
            if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
                float hind = 1.0 - smoothstep(-0.18, 0.18, attach.x);
                float tuck = hop * hind;
                float flex = clamp(reach / 0.32, 0.0, 1.0);
                off.x += (-crouch * hind * 0.12 - tuck * 0.10 + hop * (1.0 - hind) * 0.06) * pose * flex;
                off.y += tuck * 0.09 * pose * flex;
                off.z *= 1.0 - crouch * hind * 0.12 * pose;
                if (anim_body_style == 2) {
                    // Extend the folded hind limb at take-off; gather it under the body
                    // at the apex, then spread the toes and reach the forelegs to land.
                    float launch = smoothstep(0.0, 0.09, air_t) * (1.0 - smoothstep(0.12, 0.40, air_t)) * airborne;
                    float landing = smoothstep(0.55, 0.98, air_t) * airborne;
                    off = CUSTOM0.rgb * genes.w;
                    float hinge = hind * (-0.20 * crouch + 0.65 * launch - 0.32 * hop)
                        + (1.0 - hind) * (0.28 * hop - 0.24 * landing);
                    off = rotate_z(off, hinge * pose);
                    NORMAL = rotate_z(NORMAL, hinge * pose);
                    off.x += (-0.10 * launch * hind + 0.055 * landing * (1.0 - hind)) * foot_weight * pose;
                    off.y += (0.09 * hop * hind + 0.03 * hop * (1.0 - hind)) * foot_weight * pose;
                    off.z *= 1.0 - 0.16 * hop * hind * pose;
                }
                VERTEX = attach + off;
            }
            hop_squash = 1.0 - crouch * 0.18 * pose;
            hop_width = 1.0 + crouch * 0.07 * pose;
            hop_pitch = sin(air_t * TAU_) * airborne * (anim_body_style == 15 ? 0.28 : 0.12) * pose;
            hop_height = hop * anim_bob * (anim_body_style == 15 ? 0.55 : 0.38) * pose;
            if (CUSTOM0.a > 0.5 && anim_role > 4.5) {
                float release = smoothstep(0.0, 0.12, air_t) * (1.0 - smoothstep(0.35, 0.85, air_t)) * airborne;
                VERTEX = attach + rotate_z(off, -release * 1.25 * pose);
                NORMAL = rotate_z(NORMAL, -release * 1.25 * pose);
            }
        } else {
            VERTEX.y += hop * anim_bob * 0.20 * pose;
            if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
                float hind = 1.0 - smoothstep(-0.18, 0.18, attach.x);
                off.x -= hind * (crouch - hop * 0.35) * anim_limb_sweep * reach * 0.50 * pose;
                off.y += (hop - crouch * 0.35) * anim_limb_lift * reach * 0.30 * pose;
                VERTEX = attach + off + vec3(0.0, hop * anim_bob * 0.20 * pose, 0.0);
            }
        }
    }
    // 8: sprawled tetrapod gait. Diagonal limb phasing is coupled to a small trunk/tail counter-wave.
    else if (locomotion == 8) {
        if (CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
            float fore = (toad_crawl || anim_body_style == 1) ? step(0.0, attach.x) : smoothstep(-0.05, 0.22, attach.x);
            float diagonal = side > 0.0 ? 0.5 : 0.0;
            float lp = cycle + diagonal + fore * 0.5 + longitudinal * anim_phase_spread;
            if (anim_body_style == 1 || anim_body_style == 2) lp = cycle + diagonal + fore * 0.5;
            float duty = toad_crawl ? toad_crawl_duty : anim_duty_factor;
            off.x += gait_sweep(lp, duty) * stride * foot_weight;
            off.y += gait_lift(lp, duty) * anim_limb_lift * reach * (toad_crawl ? 0.12 : 0.28) * pose;
            VERTEX = attach + off;
        }
        if (anim_body_style != 1 && anim_body_style != 2) VERTEX.z += sin(theta - VERTEX.x * TAU_ * 0.8) * anim_body_wave * 0.020 * pose * body_mask;
        float support = anim_body_style == 1 ? 1.0 - CUSTOM0.a * foot_weight : 1.0;
        VERTEX.y += abs(sin(theta * 2.0)) * anim_bob * 0.012 * pose * support;
    }
    // 9: flight. Only role-2 geometry hinges as a wing; legs and sensory structures are not forced to flap.
    else if (locomotion == 9) {
        if (CUSTOM0.a > 0.5 && anim_role > 1.5 && anim_role < 2.5) {
            float flap = sin(theta);
            // Hindwings lag slightly, without the pair separating at their hinges.
            if (anim_body_style == 13 && region > 7.5) flap = sin(theta - 0.14);
            // Duskflicker elytral wing-cases (region 6) spread and hold aloft while hindwings beat.
            if (anim_body_style == 14 && region > 5.5 && region < 6.5) flap = -0.24 + 0.08 * sin(theta);
            off = rotate_x(off, side * flap * anim_limb_sweep * 1.15 * pose);
            NORMAL = rotate_x(NORMAL, side * flap * anim_limb_sweep * 1.15 * pose);
            VERTEX = attach + off;
        }
        flight_bob = -cos(theta * 2.0) * anim_bob * 0.030 * pose;
        flight_pitch = -speed01 * (anim_body_style == 14 ? 0.18 : 0.10);
    }

    // Sensory structures get a slow independent searching motion regardless of gait family.
    if (CUSTOM0.a > 0.5 && anim_role > 2.5 && anim_role < 3.5) {
        float search = sin(theta * 0.37 + seed * 0.73 + longitudinal * 1.9);
        off = CUSTOM0.rgb * genes.w;
        off = rotate_y(off, search * anim_limb_sweep * 0.12 * max(pose, anim_idle_motion));
        off.y += cos(theta * 0.29 + seed) * anim_limb_lift * reach * 0.05 * max(pose, anim_idle_motion);
        VERTEX = attach + off;
    }

    // WP22: rest-chain metadata overrides the legacy rigid leg shear only
    // where a real knee/ankle chain was authored; sensory/wing roles stay intact.
    if (CUSTOM2.w > 0.5 && anim_role > 0.5 && anim_role < 1.5
        && (locomotion == 3 || locomotion == 4 || locomotion == 8)) {
        float joint_phase = cycle + longitudinal * anim_phase_spread + (side > 0.0 ? 0.5 : 0.0);
        float joint_duty = anim_duty_factor;
        if (locomotion == 3) {
            if (anim_body_style == 6 || anim_body_style == 7) {
                float pair = floor(clamp((0.26 - attach.x) / (anim_body_style == 6 ? 0.16 : 0.08), 0.0, 2.0) + 0.25);
                joint_phase = cycle + mod(pair, 2.0) * 0.5 + (side > 0.0 ? 0.5 : 0.0);
            } else if (anim_body_style == 3) {
                float pair = floor(clamp((0.14 - attach.x) / 0.085, 0.0, 3.0) + 0.25);
                joint_phase = cycle + mod(pair, 2.0) * 0.5 + (side > 0.0 ? 0.5 : 0.0);
            }
        } else if (locomotion == 4) {
            joint_phase = cycle + longitudinal * anim_phase_spread + (side > 0.0 ? 0.30 : 0.0);
        } else {
            float fore = (toad_crawl || anim_body_style == 1) ? step(0.0, attach.x) : smoothstep(-0.05, 0.22, attach.x);
            joint_phase = cycle + (side > 0.0 ? 0.5 : 0.0) + fore * 0.5;
            if (anim_body_style != 1 && anim_body_style != 2) joint_phase += longitudinal * anim_phase_spread;
            joint_duty = toad_crawl ? toad_crawl_duty : anim_duty_factor;
        }
        fauna_joint_ik(VERTEX, NORMAL, attach, CUSTOM0.rgb, CUSTOM1, CUSTOM2,
            genes.w, joint_phase, joint_duty, stride,
            anim_limb_lift * length(CUSTOM2.xyz) * 0.4 * pose);
    }

    if (anim_body_style == 1) {
        float rest_time = preview_time >= 0.0 ? preview_time : TIME;
        float breath = sin(rest_time * 2.3 + seed);
        float trunk = (1.0 - smoothstep(0.16, 0.32, VERTEX.x)) * smoothstep(-0.32, -0.20, VERTEX.x) * body_mask;
        VERTEX.y += breath * 0.0015 * trunk * (1.0 - speed01) * anim_amplitude;
    }
    if (anim_body_style == 2) {
        float rest_time = preview_time >= 0.0 ? preview_time : TIME;
        float breath = sin(rest_time * 2.7 + seed * 1.3);
        float resting = (1.0 - speed01) * anim_amplitude;
        float trunk = (1.0 - smoothstep(0.08, 0.28, VERTEX.x)) * body_mask;
        VERTEX.y += breath * 0.0025 * trunk * resting;
        VERTEX.z *= 1.0 + breath * 0.012 * trunk * resting;
        if (region > 7.5 && region < 8.5) {
            float pulse = sin(rest_time * 4.1 + seed);
            VERTEX.y -= (0.5 + 0.5 * pulse) * 0.0024 * resting;
            VERTEX.x += (0.5 + 0.5 * pulse) * 0.0030 * resting;
            VERTEX.z *= 1.0 + (0.5 + 0.5 * pulse) * 0.08 * resting;
        }
    }

    // Apply whole-animal poses after sensory articulation so antennae cannot be left behind in a jump/flight.
    if (locomotion == 7 && (anim_body_style == 2 || anim_body_style == 15)) {
        VERTEX.y *= hop_squash;
        VERTEX.z *= hop_width;
        NORMAL = finite_surface_normal(NORMAL / vec3(1.0, max(abs(hop_squash), 0.01), max(abs(hop_width), 0.01)), NORMAL);
        VERTEX = rotate_z(VERTEX - vec3(0.0, 0.15, 0.0), hop_pitch) + vec3(0.0, 0.15 + hop_height, 0.0);
        NORMAL = rotate_z(NORMAL, hop_pitch);
    }
    if (anim_family == 9) {
        VERTEX.y += flight_bob;
        VERTEX = rotate_z(VERTEX - vec3(0.0, 0.12, 0.0), flight_pitch) + vec3(0.0, 0.12, 0.0);
        NORMAL = rotate_z(NORMAL, flight_pitch);
    }

    if (anim_body_style == 4) {
        // Small pedal contractions hold the wide sole against its support.
        // The mantle remains a soft mass rather than inflating each stride.
        float x = CUSTOM0.a > 0.5 ? attach.x : VERTEX.x;
        float p = theta - (x + 0.5) * TAU_ * anim_phase_spread;
        float foot = 1.0 - smoothstep(0.006, 0.042, VERTEX.y);
        float active = speed01 * anim_amplitude * anim_body_wave;
        VERTEX.x += cos(p) * 0.007 * active * foot;
        float radial = 1.0 - sin(p) * 0.028 * active * foot;
        VERTEX.z *= radial;
        VERTEX.y += sin(p) * 0.002 * active * (1.0-foot);
        NORMAL = finite_surface_normal(NORMAL / vec3(1.0, 1.0, max(abs(radial), 0.01)), NORMAL);
    }

    if (anim_body_style == 12 && anim_role < 3.5) {
        // Narrow pedal contractions travel tail-to-head; the sole remains on the surface.
        // The shell has role 4 and is excluded from all muscular deformation.
        float x = CUSTOM0.a > 0.5 ? attach.x : VERTEX.x;
        float pedal = theta - (x + 0.5) * TAU_ * 2.5;
        float contraction = pow(0.5 + 0.5 * sin(pedal), 3.0);
        float foot = (1.0 - smoothstep(0.04, 0.10, VERTEX.y)) * float(anim_role < 0.5);
        float active = speed01 * anim_amplitude;
        VERTEX.x += cos(pedal) * 0.009 * anim_body_wave * active * foot;
        float lateral = 1.0 - contraction * 0.055 * anim_body_wave * active * foot;
        VERTEX.z *= lateral;
        VERTEX.y += contraction * 0.004 * active * foot * smoothstep(0.001, 0.018, VERTEX.y);
        NORMAL = finite_surface_normal(NORMAL / vec3(1.0, 1.0, max(abs(lateral), 0.01)), NORMAL);
    }

    if ((anim_body_style == 9 || anim_body_style == 10 || anim_body_style == 16) && anim_role < 3.5) {
        float x = CUSTOM0.a > 0.5 ? attach.x : VERTEX.x;
        float tail = 1.0 - smoothstep(-0.45, 0.10, x);
        float curl = sin(theta - x * 4.0) * anim_body_wave * 0.035 * pose * tail;
        VERTEX.y += curl;
        NORMAL = rotate_z(NORMAL, -cos(theta - x * 4.0) * anim_body_wave * 0.10 * pose * tail);
    }

    // Bend the complete animal after appendage articulation. Arc length is preserved along
    // the spine, and the local cross-section/normal rotates with it, keeping feet attached.
    // The front leads the turn; the rear retains the previous heading rather than pivoting.
    if (bends && !((anim_body_style == 12 || anim_body_style == 10) && anim_role > 3.5)) {
        float x = CUSTOM0.a > 0.5 ? attach.x : VERTEX.x;
        float z = VERTEX.z;
        vec2 spine = spine_wave_slope(x, theta, pose);
        float wave = spine.x;
        // A supporting millipede toe retains its touchdown wave position, while the
        // torso and upper leg continue their metachronal motion around it.
        if (anim_family == 4 && CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
            float leg_phase = fract(cycle + longitudinal * anim_phase_spread + (side > 0.0 ? 0.30 : 0.0));
            if (leg_phase < anim_duty_factor)
                wave = mix(wave, spine_wave(x, theta - leg_phase * TAU_, pose), foot_weight);
        }
        if (anim_body_style == 1 && CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5) {
            float leg_phase = fract(cycle + (off.z > 0.0 ? 0.5 : 0.0) + step(0.0, attach.x) * 0.5);
            if (leg_phase < anim_duty_factor) {
                // While supporting the trunk, the toe keeps the lateral position it had
                // at touchdown; the body wave bends the upper limb around that planted foot.
                float planted_wave = spine_wave(x, theta - leg_phase * TAU_, pose);
                wave = mix(wave, planted_wave, foot_weight);
            }
        }
        // Analytic dWave/dx replaces the two offset evaluations and their division.
        float slope = spine.y;
        if ((anim_body_style == 1 || anim_family == 4) && CUSTOM0.a > 0.5 && anim_role > 0.5 && anim_role < 1.5)
            slope *= 1.0 - foot_weight; // planted toes do not roll with the trunk's axial wave
        float a = turn_bend * (x - 0.5);
        float spine_x = x;
        float spine_z = 0.0;
        if (abs(turn_bend) > 0.001) {
            spine_x = 0.5 + sin(a) / turn_bend;
            spine_z = (cos(a) - 1.0) / turn_bend;
        }
        float tangent = a - atan(slope);
        float sag_y = 0.0;
        vec3 local_cs = vec3(VERTEX.x - x, VERTEX.y, z);
        if (abs(sag_bend) > 0.0001) {
            float ax = abs(x);
            sag_y = sag_bend * (ax <= 0.5 ? 4.0 * x * x : 4.0 * ax - 1.0);
            float sag_slope = sag_bend * (ax <= 0.5 ? 8.0 * x : 4.0 * sign(x));
            float sag_pitch = atan(sag_slope);
            local_cs = rotate_z(local_cs, sag_pitch);
            NORMAL = rotate_z(NORMAL, sag_pitch);
        }
        vec3 cross_section = rotate_y(local_cs, tangent);
        VERTEX = vec3(spine_x, sag_y, spine_z + wave) + cross_section;
        NORMAL = rotate_y(NORMAL, tangent);
    }
    if (anim_body_style == 3 || anim_body_style == 6) {
        // The rigid body rides between support groups. Leave planted toe tips down.
        float roll = sin(theta) * (anim_body_style == 6 ? 0.035 : 0.065) * pose;
        float weight = smoothstep(0.0, 0.11, VERTEX.y) * (1.0 - CUSTOM0.a * foot_weight);
        vec3 rocked = rotate_x(VERTEX - vec3(0.0, 0.10, 0.0), roll) + vec3(0.0, 0.10, 0.0);
        rocked.y += abs(sin(theta * 2.0)) * anim_bob * 0.12 * pose;
        VERTEX = mix(VERTEX, rocked, weight);
        NORMAL = rotate_x(NORMAL, roll * weight);
    }
    if (anim_body_style == 12 && anim_role > 3.5) {
        // Shell rides as a rigid mass above the rippling foot, without squash/stretch.
        VERTEX.y += sin(theta * 0.5) * anim_bob * 0.025 * speed01;
    }
}

// Object-space noise follows amphibian skin across separately authored head/limb UV islands.
float skin_noise(vec3 p) {
    return (vnoise(p.xy) + vnoise(p.yz + 17.3) + vnoise(p.zx + 31.7)) / 3.0;
}

// Two interleaved triangular lattices form the nearest hexagonal lens cell.
// Returning the analytic cell offset permits smooth lens/cuticle slopes without
// differentiating high-frequency value noise.
vec2 tissue_hex_cell(vec2 p) {
    vec2 grid = vec2(1.0, 1.7320508);
    vec2 a = mod(p, grid) - grid * 0.5;
    vec2 b = mod(p - grid * 0.5, grid) - grid * 0.5;
    return dot(a, a) < dot(b, b) ? a : b;
}

// Unpolarized Airy reflectance: air -> chitin film -> hydrated protein.
// Thickness/wavelengths are both nm, so the phase is dimensionless.
vec3 tissue_airy(float view_cos, float thickness_nm) {
    float n0 = 1.0, n1 = 1.56, n2 = 1.38;
    float c0 = clamp(view_cos, 0.04, 1.0);
    float s02 = 1.0 - c0 * c0;
    float c1 = sqrt(max(0.0, 1.0 - s02 * n0 * n0 / (n1 * n1)));
    float c2 = sqrt(max(0.0, 1.0 - s02 * n0 * n0 / (n2 * n2)));
    float rs01 = (n0 * c0 - n1 * c1) / (n0 * c0 + n1 * c1);
    float rs12 = (n1 * c1 - n2 * c2) / (n1 * c1 + n2 * c2);
    float rp01 = (n1 * c0 - n0 * c1) / (n1 * c0 + n0 * c1);
    float rp12 = (n2 * c1 - n1 * c2) / (n2 * c1 + n1 * c2);
    vec3 phase = 6.2831853 * (2.0 * n1 * thickness_nm * c1) / vec3(650.0, 510.0, 475.0);
    vec3 interference = cos(phase);
    vec3 s_cross = vec3(2.0 * rs01 * rs12) * interference;
    vec3 p_cross = vec3(2.0 * rp01 * rp12) * interference;
    vec3 Rs = (vec3(rs01 * rs01 + rs12 * rs12) + s_cross)
        / max(vec3(1.0 + rs01 * rs01 * rs12 * rs12) + s_cross, vec3(0.001));
    vec3 Rp = (vec3(rp01 * rp01 + rp12 * rp12) + p_cross)
        / max(vec3(1.0 + rp01 * rp01 * rp12 * rp12) + p_cross, vec3(0.001));
    return clamp((Rs + Rp) * 0.5, vec3(0.0), vec3(1.0));
}

// Analytical canopy/sky catchlight for wet corneas. A broad sky dome plus one
// tight softbox highlight reads as a corneal reflection without probe capture.
vec3 eye_catchlight(vec3 world_vertex, vec3 world_normal, vec3 camera_position) {
    vec3 view_dir = normalize(camera_position - world_vertex);
    vec3 r = reflect(-view_dir, world_normal);
    float sky = smoothstep(-0.08, 0.92, r.y);
    float hotspot = pow(max(dot(r, normalize(vec3(-0.34, 0.80, 0.50))), 0.0), 360.0);
    vec3 tint = mix(vec3(0.62, 0.76, 0.95), vec3(1.0, 0.94, 0.85), clamp(r.y * 1.4, 0.0, 1.0));
    return tint * (sky * 0.08 + hotspot * 0.45);
}

void fragment() {
    // Double-sided wing/fin membranes: light the face the camera actually sees.
    // With cull_disabled the back face otherwise keeps the front-face normal and
    // shades as if lit through the membrane.
    if (!FRONT_FACING && anim_role > 1.5) NORMAL = -NORMAL;
    // Transmission is enabled shader-wide, including species without a tissue layer.
    // A positive depth prevents division by zero in the renderer's transmission term.
    SSS_TRANSMITTANCE_DEPTH = 0.001;
    SSS_TRANSMITTANCE_COLOR = vec4(0.0);
    vec3 world_vertex = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float cam_dist = length(CAMERA_POSITION_WORLD - world_vertex);
    // Sub-centimetre skin pores, setal pits and chitin grain disappear past a few
    // metres. Fading them to their mean before they alias keeps distant insects
    // from shimmering, and keeps near skin fully detailed.
    float micro_lod = 1.0 - smoothstep(2.5, 4.5, cam_dist);
    vec3 tissue_base_normal = NORMAL;
    vec3 base = hue_rotate(base_color, genes.x);
    float density = genes.y, contrast = genes.z;
    // markings: spots whose count follows density; contrast follows pattern strength
    float scale = mix(3.0, 14.0, density);
    vec2 warped = body_uv * vec2(scale, scale * 0.62);
    warped += vec2(vnoise(body_uv * 4.1 + seed * 0.17), vnoise(body_uv.yx * 3.7 + seed * 0.31)) * 0.85;
    float spots = smoothstep(0.64, 0.78, vnoise(warped + seed * 0.13));
    float streaks = smoothstep(0.68, 0.82, vnoise(body_uv * vec2(mix(2.2, 5.2, density), 1.7) + seed * 0.47));
    float mark = clamp(max(spots, streaks * density * 0.65), 0.0, 1.0) * contrast;
    vec3 col = mix(base, hue_rotate(ornament_color, genes.x * 0.5), mark * step(region, 1.5));
    if (region > 1.5 && region < 2.5) col = vec3(0.03);                    // eyes
    else if (region > 2.5 && region < 3.5) col = mix(col, col * 1.4 + vec3(0.04), 0.35); // slightly lighter belly, same hue (pure white read as a toy)
    else if (region > 3.5) col = base * 1.15 + vec3(0.02);                // limbs & fins
    // fine surface grain (chitin pits / skin) so bodies don't read as smooth plastic
    float micro = mix(0.5, vnoise(body_uv * vec2(90.0, 60.0) + seed * 0.37), micro_lod);
    col *= 0.92 + 0.16 * micro;
    if (segment_rings > 0.5 && region < 1.5) {
        float sw = (vnoise(body_uv * vec2(3.0, 1.4) + seed * 0.21) - 0.5) * 0.18;
        col *= 1.0 - 0.10 * smoothstep(0.43, 0.5, abs(fract((body_uv.x + sw) * segment_rings) - 0.5));
    }
    float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
    if (scales > 0.5 && region < 3.5 && !(region > 1.5 && region < 2.5)) {
        vec2 sc = body_uv * vec2(27.0, 18.0);
        sc += vec2(vnoise(body_uv * 5.0 + seed * 0.23), vnoise(body_uv.yx * 4.0 + seed * 0.41)) * 0.42;
        sc.x += floor(sc.y) * 0.5;
        float edge = smoothstep(0.34, 0.5, length(fract(sc) - 0.5));
        col *= 1.0 - 0.09 * edge;
        col = mix(col, vec3(0.85, 0.9, 0.95), fres * 0.35 + (region > 2.5 ? 0.35 : 0.0));   // silvery flank and belly
    }
    // Real cuticle is mostly matte: waxy bloom, dust and soil grime break up whatever gloss there is, and it
    // varies over the body (worn shiny on the back, dull in the joints and underside). A uniform low roughness
    // everywhere is what made every critter read as moulded plastic.
    bool eye = region > 1.5 && region < 2.5;
    float grime = vnoise(body_uv * vec2(9.0, 6.0) + seed * 0.71);
    float dullPatch = smoothstep(0.35, 0.75, grime) * bloom;
    float wear = smoothstep(0.55, 0.9, vnoise(body_uv * vec2(4.0, 3.0) + seed * 1.9)) * step(region, 1.5);   // polished high spots
    col = mix(col, col * 0.85 + vec3(0.05, 0.045, 0.035), dullPatch * 0.5);   // dusty, slightly desaturated
    float rough = mix(0.62, 0.42, carapace) + 0.18 * micro + 0.25 * dullPatch - 0.15 * wear * carapace;
    rough = mix(rough, 0.3, wet * 0.6);
    if (region > 2.5) rough += 0.1;          // bellies, legs and joints are duller
    float beetle_ember = 0.0;
    float kintsugi_vein = 0.0;
    if (anim_body_style == 6) {
        // Matte charcoal elytra, fluted stria grooves with smoldering copper-ember suture glint, and matte charcoal labrum.
        // Object-space detail preserves its scale across different UV regions.
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 170.0 + vec3(seed)), micro_lod);
        float dust = smoothstep(0.48, 0.74, skin_noise(p * 19.0 + vec3(seed * 0.31)));
        col = mix(base, vec3(0.065, 0.060, 0.055), 0.72) * mix(0.84, 1.16, grain);
        col = mix(col, vec3(0.11, 0.090, 0.065), dust * 0.16);
        float suture = (1.0 - smoothstep(0.008, 0.024, abs(p.z))) * step(p.x, 0.14) * step(0.20, p.y);
        float pronotal_rim = smoothstep(0.09, 0.12, p.x) * (1.0 - smoothstep(0.13, 0.16, p.x)) * step(0.14, p.y);
        float angle_el = atan(abs(p.z) / 0.207, max(0.001, (p.y - 0.171) / 0.161));
        float stria_groove = pow(max(0.0, cos((angle_el - 0.2225) / 0.185 * 6.2831853)), 4.0)
            * smoothstep(0.18, 0.26, p.y) * step(p.x, 0.18) * smoothstep(0.015, 0.035, abs(p.z));
        beetle_ember = clamp(max(suture, max(pronotal_rim, stria_groove * 0.65)), 0.0, 1.0) * step(region, 1.5);
        vec3 ember_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 405.0 + p.x * 35.0);
        ember_irid /= max(dot(ember_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
        vec3 ember_col = mix(vec3(0.58, 0.20, 0.05), vec3(0.76, 0.30, 0.08) * clamp(ember_irid, vec3(0.7), vec3(1.5)), 0.55);
        col = mix(col, ember_col, beetle_ember * 0.65);
        rough = mix(0.65, 0.79, grain) + dust * 0.05 - beetle_ember * 0.36;
        if (region > 6.5) {
            col = vec3(0.022, 0.020, 0.018);
            rough = 0.80;
        } else if (region > 2.5) {
            col *= 0.78;
            rough = mix(0.65, 0.82, grain);
        }
        if (eye) { col = vec3(0.008, 0.011, 0.010); rough = 0.16; }
        else {
            float relief = grain * 0.00020 - stria_groove * 0.00018;
            vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
            vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
            float det = dot(dx, rx);
            vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
            NORMAL = finite_surface_normal(NORMAL - gradient, NORMAL);
        }
    }
    if (anim_body_style == 7) {
        // Moonstone-silver overlapping scales + opalescent 5 plume-cerci + tucked dark coxal leg roots.
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 210.0 + vec3(seed * 0.31)), micro_lod);
        float tarnish = skin_noise(p * 27.0 + vec3(seed * 0.51));
        float seams = smoothstep(0.38, 0.49, abs(fract(p.x * 27.0 + p.z * 0.9) - 0.5));
        col = mix(vec3(0.56, 0.59, 0.64), base * 0.92, tarnish) * mix(0.95, 1.07, grain);
        col *= 1.0 - 0.08 * seams;
        col = mix(col, vec3(0.76, 0.80, 0.86), fres * 0.28);
        rough = mix(0.36, 0.54, grain) + seams * 0.05;
        if (region > 4.5 && anim_role > 2.5) {
            vec3 plume_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 315.0 + body_uv.x * 90.0);
            plume_irid /= max(dot(plume_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            col = mix(vec3(0.74, 0.78, 0.84), vec3(0.78, 0.82, 0.88) * clamp(plume_irid, vec3(0.7), vec3(1.5)), 0.60);
            rough = 0.28;
        } else if (region > 3.5 && anim_role < 2.5) {
            col *= 0.74;
            if (abs(p.z) < 0.095) col *= 0.48;
            rough += 0.14;
        } else if (region > 2.5) {
            col *= 0.74;
            rough += 0.12;
        }
        if (eye) { col = vec3(0.012, 0.014, 0.012); rough = 0.17; }
    }
    if (anim_body_style == 8) {
        // Polished pale cream-and-jade serpentine marble with recessed dark-umber sutures and kintsugi-gold veins.
        vec3 p = skin_position;
        vec3 offset = vec3(seed * 0.19, seed * 0.37, seed * 0.61);
        float grain = mix(0.5, skin_noise(p * 185.0 + offset), micro_lod);
        float warp = skin_noise(p * 14.0 + offset) * 0.35;
        float swirl = smoothstep(0.36, 0.68, skin_noise(p * 22.0 + vec3(warp) + offset));
        vec3 cream_marble = mix(base, vec3(0.70, 0.68, 0.58), 0.55);
        vec3 jade_serp = mix(ornament_color, vec3(0.28, 0.48, 0.38), 0.55);
        vec3 shell = mix(cream_marble, jade_serp, swirl * 0.75);
        float suture = smoothstep(0.41, 0.49, abs(fract(body_uv.x * 12.0) - 0.5)) * step(region, 1.5);
        shell = mix(shell, vec3(0.14, 0.11, 0.08), suture * 0.55);
        kintsugi_vein = (1.0 - smoothstep(0.014, 0.042, abs(skin_noise(p * 26.0 + offset * 1.3) - 0.5))) * step(region, 1.5);
        float sparkle = pow(grain, 6.0) * 0.12;
        shell = mix(shell, vec3(0.84, 0.63, 0.22), kintsugi_vein * 0.90) + vec3(sparkle);
        col = shell * mix(0.95, 1.05, grain);
        rough = mix(0.22, 0.36, grain) - kintsugi_vein * 0.12;
        if (region > 2.5) { col = mix(vec3(0.34, 0.32, 0.26), shell * 0.65, 0.4); rough = mix(0.66, 0.80, grain); }
        if (eye) col = vec3(0.007, 0.008, 0.009);
        else {
            float relief = grain * 0.00010 - suture * 0.00018 - kintsugi_vein * 0.00008;
            vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
            vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
            float det = dot(dx, rx);
            vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
            NORMAL = finite_surface_normal(NORMAL - gradient, NORMAL);
        }
    }
    if (anim_body_style == 2) {
        vec3 p = skin_position;
        float identity = hash(genes.xy * 39.1 + genes.z * 117.3);
        vec3 olive = vec3(0.16, 0.19, 0.085);
        vec3 umber = vec3(0.23, 0.15, 0.075);
        vec3 stone = vec3(0.21, 0.205, 0.16);
        vec3 skin = mix(olive, umber, smoothstep(0.05, 0.65, identity));
        skin = mix(skin, stone, smoothstep(0.65, 1.0, identity));
        skin *= mix(0.78, 1.25, clamp(0.5 + genes.x * 3.0, 0.0, 1.0));
        vec3 offset = vec3(seed * 0.73, seed * 0.39, seed * 0.57);
        float blotches = skin_noise(p * mix(18.0, 32.0, density) + offset);
        float mottling = skin_noise(p * 72.0 + offset);
        float pores = mix(0.5, skin_noise(p * 230.0 + offset), micro_lod);
        float patch = smoothstep(0.48, 0.63, blotches);
        float rim = smoothstep(0.40, 0.49, blotches) - patch;
        col = skin * mix(0.91, 1.16, mottling);
        col = mix(col, skin * 0.32, patch * mix(0.4, 0.92, contrast));
        col += rim * vec3(0.040, 0.032, 0.015);
        // Faint broken dorsal stripe; only some individuals carry it.
        float stripe = (1.0 - smoothstep(0.007, 0.020, abs(p.z)))
            * smoothstep(0.25, 0.33, p.y) * smoothstep(0.58, 0.85, identity);
        col = mix(col, vec3(0.36, 0.30, 0.15), stripe * 0.45);
        vec3 wn_local = finite_surface_normal(local_normal, vec3(0.0, 1.0, 0.0));
        float v_role = anim_role;
        float ventral = (v_role < 0.5 && wn_local.y < -0.25)
            ? (1.0 - smoothstep(0.065, 0.15, p.y)) * smoothstep(0.25, 0.45, -wn_local.y)
            : 0.0;
        col = mix(col, vec3(0.29, 0.25, 0.18) * mix(0.8, 1.12, mottling), ventral * 0.88);
        rough = mix(0.68, 0.87, pores) - patch * 0.045;
        if (region > 7.5 && region < 8.5) {
            // Translucent bronze-amber resonant vocal bell pouch
            float ribs = 0.5 + 0.5 * sin(p.z * 95.0);
            float fleck = smoothstep(0.58, 0.78, mottling);
            col = mix(vec3(0.42, 0.22, 0.06), vec3(0.70, 0.46, 0.15), ribs * 0.55 + fleck * 0.45);
            rough = 0.34;
        } else if (region > 8.5) {
            // Bronze-flecked tympanum disc behind the eye
            col = mix(vec3(0.16, 0.11, 0.05), vec3(0.46, 0.30, 0.11), 0.35 + 0.50 * mottling);
            rough = 0.42;
        }
        eye = (region > 1.5 && region < 2.5) || (region > 4.5 && region < 6.5);
        if (eye) {
            col = region < 2.5 ? vec3(0.13, 0.09, 0.025) : vec3(0.008, 0.010, 0.005);
            if (region > 4.5 && region < 5.5) {
                float fibers = vnoise(body_uv * vec2(100.0, 8.0) + seed);
                col = mix(vec3(0.16, 0.095, 0.026), vec3(0.49, 0.33, 0.09), fibers);
            }
        } else if (region > 6.5 && region < 7.5) {
            col = mix(skin, vec3(0.08, 0.06, 0.04), 0.5);
            rough = 0.65;
        } else {
            // Screen derivatives turn attached object-space relief into a view-space
            // surface gradient, without UV seams or texture tangents on procedural tubes.
            float relief = mottling * 0.00105 + pores * 0.00030;
            vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
            vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
            float det = dot(dx, rx);
            vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
            NORMAL = finite_surface_normal(NORMAL - gradient * (1.0 - ventral * 0.65), NORMAL);
        }
    }
    if (anim_body_style == 1) {
        vec3 p = skin_position;
        float identity = hash(genes.yz * 47.9 + vec2(8.3, 21.7));
        vec3 skin = hue_rotate(base, genes.x * 0.2);
        vec3 marking = hue_rotate(ornament_color, genes.x * 0.5);
        vec3 offset = vec3(seed * 0.17, seed * 0.41, seed * 0.63);
        float coarse = skin_noise(p * 17.0 + offset);
        float grain = mix(0.5, skin_noise(p * 130.0 + offset), micro_lod);
        float pores = mix(0.5, skin_noise(p * 300.0 + offset), micro_lod);
        float warp = skin_noise(p * 8.0 + offset) - 0.5;
        float pattern = floor(hash(genes.zy * 99.7 + 3.4) * 5.0);
        float mask = 0.0;
        if (pattern == 0.0) mask = smoothstep(0.54, 0.64, skin_noise(p * mix(17.0, 35.0, density) + offset));
        else if (pattern == 1.0) {
            float stripe = abs(p.z + warp * 0.017);
            mask = 1.0 - smoothstep(0.023, 0.043, stripe);
        } else if (pattern == 2.0) {
            float bands = abs(sin((p.x + warp * 0.10) * 42.0 + seed));
            mask = smoothstep(0.62, 0.82, bands);
        } else if (pattern == 3.0) mask = smoothstep(0.43, 0.56, coarse);
        else mask = smoothstep(0.63, 0.72, skin_noise(p * 75.0 + offset));
        float tail_level = clamp((-0.22 - p.x) / 0.55, 0.0, 1.0) * 0.065;
        float dorsal = smoothstep(0.040 - tail_level, 0.085 - tail_level, p.y);
        col = mix(skin, marking, mask * mix(0.6, 1.0, contrast) * dorsal);
        col *= mix(0.94, 1.05, grain);
        vec3 belly = mix(skin * 0.65 + vec3(0.07, 0.055, 0.032), marking * 0.38, 0.2);
        col = mix(belly, col, dorsal);
        // Restrained costal folds along the trunk; smooth head and tail remain uninterrupted.
        float folds = pow(abs(sin(p.x * 140.0)), 14.0) * smoothstep(0.047, 0.086, abs(p.z))
            * smoothstep(-0.28, -0.20, p.x) * (1.0 - smoothstep(0.15, 0.23, p.x));
        col *= 1.0 - folds * 0.09;
        rough = mix(0.35, 0.54, grain) - smoothstep(.30,.43,p.x)*.035;
        if (region > 7.5) {
            // Scalloped translucent amber-vermilion dorsal tail-fin crest
            float edge = smoothstep(0.05, 0.85, body_uv.x);
            col = mix(vec3(0.08, 0.11, 0.09), vec3(0.88, 0.36, 0.12), edge) * (0.94 + 0.08 * grain);
            rough = 0.26;
        }
        eye = (region > 1.5 && region < 2.5) || (region > 4.5 && region < 6.5);
        if (eye) {
            col = region < 2.5 ? vec3(0.13, 0.09, 0.025) : vec3(0.015, 0.012, 0.010);
            if (region > 4.5 && region < 5.5) col = mix(vec3(0.18, 0.11, 0.03), vec3(0.55, 0.38, 0.10), grain);
        } else if (region > 6.5 && region < 7.5) {
            col = mix(skin, vec3(0.07, 0.05, 0.035), 0.5);
            rough = 0.48;
        } else {
            float relief = grain * 0.00020 + pores * 0.000075 - folds * 0.00030;
            vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
            vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
            float det = dot(dx, rx);
            vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
            NORMAL = finite_surface_normal(NORMAL - gradient, NORMAL);
        }
    }
    bool detailed = anim_body_style == 3 || anim_body_style == 4 || anim_body_style == 5
        || anim_body_style == 10 || anim_body_style == 12 || anim_body_style == 13
        || anim_body_style == 16 || (anim_family == 4 && anim_body_style == 0);
    if (detailed) {
        vec3 p = skin_position;
        vec3 offset = vec3(seed * 0.17, seed * 0.41, seed * 0.63);
        float identity = hash(genes.yz * 47.9 + vec2(8.3, 21.7));
        float choice = floor(identity * 6.0);
        float variant = floor(hash(genes.zy * 99.7 + 3.4) * 4.0);
        float coarse = skin_noise(p * 19.0 + offset);
        float grain = mix(0.5, skin_noise(p * 140.0 + offset), micro_lod);
        float pores = mix(0.5, skin_noise(p * 330.0 + offset), micro_lod);
        vec3 skin = base, marking = ornament_color;
        float relief = 0.00012 * grain + 0.00006 * pores;
        float mask = smoothstep(0.49, 0.64, coarse);
        if (anim_body_style == 3) {
            // Burnished hammered-copper chitin morphs, bronze turret/pincer accents, and pale banded tarsal tips.
            skin = vec3(0.56, 0.26, 0.10); marking = vec3(0.24, 0.10, 0.04);
            if (choice == 1.0) skin = vec3(0.66, 0.34, 0.13);
            else if (choice == 2.0) { skin = vec3(0.46, 0.20, 0.08); marking = vec3(0.76, 0.44, 0.18); }
            else if (choice == 3.0) skin = vec3(0.72, 0.40, 0.15);
            else if (choice == 4.0) skin = vec3(0.52, 0.22, 0.09);
            else if (choice == 5.0) skin = vec3(0.60, 0.31, 0.14);
            float saddle = 1.0 - smoothstep(0.04, 0.08, abs(p.z + (coarse - 0.5) * 0.08));
            float hammer = skin_noise(p * 110.0 + offset);
            mask = variant == 0.0 ? saddle : variant == 1.0 ? mask
                : variant == 2.0 ? smoothstep(0.56, 0.66, skin_noise(p * 65.0 + offset)) : saddle * mask;
            col = mix(skin, marking, mask * mix(0.32, 0.72, contrast)) * (0.90 + 0.20 * hammer);
            if (region > 4.5 && region < 6.5) {
                col = vec3(0.76, 0.46, 0.18) * (0.92 + 0.16 * grain);
                rough = 0.24;
            } else if (region > 3.5 && region < 4.5) {
                float leg_dist = clamp((length(p.xz) - 0.18) / 0.52, 0.0, 1.0);
                float tarsal_band = smoothstep(0.60, 0.90, abs(sin(leg_dist * 28.0))) * smoothstep(0.42, 0.75, leg_dist);
                col = mix(skin * 0.58, vec3(0.84, 0.78, 0.64), tarsal_band * 0.88);
                rough = mix(0.42, 0.54, grain);
            } else {
                rough = mix(0.26, 0.40, hammer);
            }
            float sutures = pow(abs(sin(p.x * 95.0)), 28.0) * (1.0 - smoothstep(-0.025, 0.07, p.x));
            col *= 1.0 - sutures * 0.05;
            relief = hammer * 0.00012 + grain * 0.00003 - sutures * 0.000045;
        } else if (anim_body_style == 4) {
            // Mantle granules, elongated flank folds, pearlescent silver-dew mucus rim, and 3-lobed dew-crown calyces.
            skin = vec3(0.32, 0.34, 0.12); marking = vec3(0.045, 0.041, 0.023);
            if (choice == 1.0) skin = vec3(0.52, 0.36, 0.11);
            else if (choice == 2.0) skin = vec3(0.24, 0.25, 0.24);
            else if (choice == 3.0) { skin = vec3(0.070, 0.065, 0.046); marking = vec3(0.37, 0.31, 0.17); }
            else if (choice == 4.0) skin = vec3(0.39, 0.11, 0.045);
            else if (choice == 5.0) skin = vec3(0.54, 0.46, 0.33);
            float leopard = smoothstep(0.40, 0.72, skin_noise(p * mix(20.0, 38.0, density) + offset));
            float stripe = smoothstep(0.80, 0.95, abs(sin(p.z * 75.0 + coarse * 1.7)));
            mask = variant == 0.0 ? leopard : variant == 1.0 ? stripe : variant == 2.0 ? mask : leopard * 0.20;
            col = mix(skin, marking, mask * mix(0.28, 0.62, contrast));
            float sole = 1.0 - smoothstep(0.020, 0.052, p.y);
            vec3 dew_pearl = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 320.0 + p.x * 40.0);
            dew_pearl /= max(dot(dew_pearl, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            vec3 mucus_rim = mix(vec3(0.58, 0.66, 0.60), vec3(0.68, 0.74, 0.72) * clamp(dew_pearl, vec3(0.75), vec3(1.35)), 0.55);
            float rim_mask = sole * (region > 2.5 && region < 3.5 ? 1.0 : 0.45);
            col = mix(col, mucus_rim, rim_mask * 0.78);
            float folds = pow(abs(sin(p.z * 230.0 + coarse * 4.0)), 10.0) * (region < 1.5 ? 1.0 : 0.3);
            col *= 0.92 + grain * 0.16 - folds * 0.075;
            rough = mix(0.28, 0.42, grain) - rim_mask * 0.12;
            relief = pow(grain, 3.0) * 0.000045 + pores * 0.000008 - folds * 0.00002;
            if (anim_role > 2.5 && region > 7.5 && region < 8.5) {
                col = vec3(0.56, 0.78, 0.62);
                rough = 0.22;
            } else if (anim_role > 2.5 && region > 8.5) {
                col = vec3(0.76, 0.84, 0.82);
                rough = 0.04;
            }
        } else if (anim_body_style == 5) {
            skin = mix(vec3(0.24, 0.065, 0.040), vec3(0.54, 0.25, 0.17), identity);
            if (choice == 0.0) skin = vec3(0.36, 0.21, 0.13);
            else if (choice == 4.0) skin = vec3(0.28, 0.15, 0.23);
            else if (choice == 5.0) skin = vec3(0.56, 0.37, 0.26);
            float annulus = pow(0.5 + 0.5 * cos((0.51 - p.x) / 1.02 * 6.2831853 * 60.0), 6.0);
            float dorsal = smoothstep(0.035, 0.070, p.y);
            col = skin * mix(1.08, 0.80, dorsal) * (0.97 + 0.06 * grain - annulus * 0.065);
            vec3 oil_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 335.0 + annulus * 55.0 + p.x * 28.0);
            oil_irid /= max(dot(oil_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            col = mix(col, col * clamp(oil_irid, vec3(0.70), vec3(1.55)), dorsal * 0.38);
            float axial = 1.0 - body_uv.x;
            float collar = smoothstep(0.18, 0.22, axial) * (1.0 - smoothstep(0.32, 0.36, axial));
            col = mix(col, mix(skin * 1.12, vec3(0.74, 0.45, 0.35), 0.72), collar);
            rough = mix(0.22, 0.34, grain);
            relief = grain * 0.000025 - annulus * 0.00004 * (1.0 - collar);
        } else if (anim_family == 4) {
            skin = vec3(0.17, 0.055, 0.020); marking = vec3(0.56, 0.19, 0.035);
            if (choice == 1.0) { skin = vec3(0.040, 0.036, 0.029); marking = vec3(0.48, 0.33, 0.090); }
            else if (choice == 2.0) { skin = vec3(0.22, 0.10, 0.040); marking = vec3(0.65, 0.45, 0.15); }
            else if (choice == 3.0) { skin = vec3(0.045, 0.070, 0.10); marking = vec3(0.21, 0.35, 0.41); }
            else if (choice == 4.0) { skin = vec3(0.15, 0.13, 0.08); marking = vec3(0.44, 0.49, 0.21); }
            else if (choice == 5.0) { skin = vec3(0.055, 0.020, 0.023); marking = vec3(0.49, 0.064, 0.039); }
            float edge = smoothstep(0.53, 0.82, body_uv.x);
            float stripe = 1.0 - smoothstep(0.014, 0.027, abs(p.z));
            mask = variant == 0.0 ? edge : variant == 1.0 ? stripe : variant == 2.0 ? max(edge, stripe * 0.6) : mask * 0.55;
            col = mix(skin, marking, mask * mix(0.55, 1.0, contrast));
            if (region > 3.5 && region < 4.5) col = marking * 0.72;
            rough = mix(0.42, 0.62, grain);
        } else if (anim_body_style == 10) {
            // Siltshield (triops): mottled river-bronze + iridescent silt-opal shield, crimson gill-legs, crystal-amber dorsal ocellus.
            skin = vec3(0.38, 0.26, 0.12); marking = vec3(0.16, 0.12, 0.07);
            if (choice == 1.0) { skin = vec3(0.44, 0.30, 0.14); marking = vec3(0.19, 0.14, 0.08); }
            else if (choice == 2.0) { skin = vec3(0.34, 0.25, 0.13); marking = vec3(0.14, 0.11, 0.06); }
            else if (choice == 3.0) { skin = vec3(0.42, 0.31, 0.16); marking = vec3(0.18, 0.13, 0.08); }
            else if (choice == 4.0) { skin = vec3(0.36, 0.24, 0.11); marking = vec3(0.15, 0.10, 0.05); }
            else if (choice == 5.0) { skin = vec3(0.40, 0.28, 0.15); marking = vec3(0.17, 0.12, 0.07); }
            float line = 1.0 - smoothstep(0.006, 0.018, abs(p.z + (coarse - 0.5) * 0.008));
            float flecks = smoothstep(0.54, 0.65, skin_noise(p * 75.0 + offset));
            mask = variant == 0.0 ? mask : variant == 1.0 ? flecks : variant == 2.0 ? max(line, mask * 0.45) : mask * 0.35;
            col = mix(skin, marking, mask * mix(0.45, 0.85, contrast));
            if (region > 7.5 && region < 8.5) {
                col = vec3(0.88, 0.56, 0.14);
                rough = 0.04;
            } else if (region > 4.5 && region < 5.5) {
                float growth = pow(abs(sin(length((p.xz - vec2(0.135, 0.0)) / vec2(0.34, 0.28)) * 100.0 + coarse)), 12.0);
                vec3 opal = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 340.0 + p.x * 55.0);
                opal /= max(dot(opal, vec3(0.2126, 0.7152, 0.0722)), 0.01);
                col = mix(col, col * clamp(opal, vec3(0.75), vec3(1.45)), 0.38) * (1.0 - growth * 0.08);
                rough = mix(0.22, 0.36, grain);
                relief -= growth * 0.0001;
            } else if (region > 3.5 && region < 4.5 && anim_role < 2.5) {
                col = vec3(0.70, 0.14, 0.12) * (0.86 + grain * 0.24);
                rough = 0.32;
            } else {
                rough = mix(0.34, 0.52, grain);
            }
        } else if (anim_body_style == 16) {
            // Reedjaw (aquatic_larva): olive-sedge camouflage, leaf-ribbed wing pads, pink-tipped gills, folded jaw mask & amber hooks.
            skin = vec3(0.24, 0.29, 0.12); marking = vec3(0.09, 0.11, 0.04);
            if (choice == 1.0) { skin = vec3(0.32, 0.26, 0.11); marking = vec3(0.12, 0.09, 0.03); }
            else if (choice == 2.0) { skin = vec3(0.16, 0.22, 0.16); marking = vec3(0.05, 0.08, 0.06); }
            else if (choice == 3.0) { skin = vec3(0.34, 0.33, 0.21); marking = vec3(0.11, 0.11, 0.07); }
            else if (choice == 4.0) { skin = vec3(0.26, 0.16, 0.08); marking = vec3(0.08, 0.05, 0.025); }
            else if (choice == 5.0) { skin = vec3(0.14, 0.16, 0.09); marking = vec3(0.30, 0.27, 0.12); }
            float line = 1.0 - smoothstep(0.006, 0.018, abs(p.z + (coarse - 0.5) * 0.008));
            float flecks = smoothstep(0.57, 0.66, skin_noise(p * 80.0 + offset));
            mask = variant == 0.0 ? mask : variant == 1.0 ? flecks : variant == 2.0 ? max(line, mask * 0.4) : mask * 0.25;
            col = mix(skin, marking, mask * mix(0.55, 0.95, contrast));
            rough = mix(0.35, 0.55, grain);
            if (region > 4.5 && region < 5.5 && anim_role < 0.5) {
                float leaf_vein = pow(abs(sin(p.x * 110.0 + abs(p.z) * 160.0)), 10.0);
                col = mix(vec3(0.26, 0.34, 0.14), vec3(0.46, 0.42, 0.18), leaf_vein * 0.65);
                relief += leaf_vein * 0.00012;
            } else if (region > 4.5 && region < 5.5 && anim_role > 1.5) {
                float tip_pink = smoothstep(0.45, 0.92, body_uv.x);
                col = mix(skin * 1.15, vec3(0.78, 0.42, 0.46), tip_pink * 0.80);
            } else if (region > 6.5 && region < 7.5) {
                col = vec3(0.24, 0.26, 0.14) * (0.9 + grain * 0.2);
                rough = 0.45;
            } else if (region > 7.5 && region < 8.5) {
                col = vec3(0.72, 0.38, 0.08);
                rough = 0.16;
            } else if (region > 3.5 && region < 4.5) {
                col = mix(skin, vec3(0.45, 0.37, 0.20), 0.5) * (0.8 + grain * 0.2);
            }
        } else if (anim_body_style == 12) {
            // Glasscoil: pale celadon ruffled foot, golden-tipped optic tentacles, and clear amber spiral shell.
            skin = mix(vec3(0.42, 0.56, 0.46), vec3(0.56, 0.68, 0.54), identity);
            col = skin * (0.94 + grain * 0.14);
            if (region > 2.5 && region < 3.5) {
                col = mix(col, vec3(0.68, 0.78, 0.66), 0.65);
            }
            if (anim_role > 2.5 && anim_role < 3.5 && (region > 7.5 || p.y > 0.185)) {
                col = vec3(0.88, 0.70, 0.22);
            }
            rough = mix(0.26, 0.40, grain);
            if ((region > 4.5 && region < 5.5) || (region > 6.5 && region < 7.5)) {
                vec3 shell = vec3(0.64, 0.40, 0.12), band = vec3(0.28, 0.14, 0.04);
                if (choice == 1.0) shell = vec3(0.72, 0.54, 0.24);
                else if (choice == 2.0) { shell = vec3(0.58, 0.36, 0.12); band = vec3(0.30, 0.16, 0.05); }
                else if (choice == 3.0) shell = vec3(0.68, 0.42, 0.14);
                else if (choice == 4.0) { shell = vec3(0.54, 0.40, 0.22); band = vec3(0.78, 0.62, 0.28); }
                else if (choice == 5.0) { shell = vec3(0.70, 0.60, 0.42); band = vec3(0.40, 0.28, 0.15); }
                float bands = smoothstep(0.60, 0.84, abs(sin(body_uv.y * 6.2831853 * 3.0 + coarse * 0.4)));
                float growth = pow(abs(sin(body_uv.x * 740.0 + coarse)), 16.0);
                mask = variant == 0.0 ? bands : variant == 1.0 ? mask : variant == 2.0 ? max(bands, mask * 0.5) : mask * 0.25;
                col = mix(shell, band, mask * mix(0.15, 0.32, contrast)) * (0.95 + grain * 0.10 - growth * 0.08);
                rough = mix(0.14, 0.24, grain);
                relief = grain * 0.00010 - growth * 0.00010;
            }
        } else if (anim_body_style == 13) {
            // Moonveil: powdery celadon-ivory, moonlit pearl, and pale lavender-ash morphs with crescent window-ocelli.
            skin = vec3(0.54, 0.60, 0.55); marking = vec3(0.22, 0.18, 0.30);
            if (choice == 1.0) { skin = vec3(0.60, 0.62, 0.64); marking = vec3(0.24, 0.22, 0.34); }
            else if (choice == 2.0) { skin = vec3(0.56, 0.52, 0.62); marking = vec3(0.20, 0.16, 0.28); }
            else if (choice == 3.0) { skin = vec3(0.50, 0.62, 0.58); marking = vec3(0.20, 0.24, 0.32); }
            else if (choice == 4.0) { skin = vec3(0.58, 0.56, 0.64); marking = vec3(0.24, 0.18, 0.30); }
            else if (choice == 5.0) { skin = vec3(0.62, 0.60, 0.54); marking = vec3(0.24, 0.22, 0.28); }
            col = skin * (0.93 + grain * 0.14);
            rough = mix(0.74, 0.88, grain);
            if (region > 4.5 && (region < 5.5 || region > 7.5)) {
                float bands = smoothstep(0.54, 0.78, abs(sin(p.x * 28.0 + abs(p.z) * 17.0 + coarse * 2.0 + seed)));
                float fringe = smoothstep(0.86, 0.99, body_uv.x);
                vec2 spot = (vec2(p.x, abs(p.z)) - vec2(region < 5.5 ? 0.045 : -0.19, region < 5.5 ? 0.39 : 0.30))
                    / vec2(region < 5.5 ? 0.058 : 0.050, region < 5.5 ? 0.068 : 0.058);
                float eye_radius = length(spot);
                float inner_cut = length(spot - vec2(-0.34, 0.0));
                float crescent = (1.0 - smoothstep(0.85, 1.12, eye_radius)) * smoothstep(0.52, 0.76, inner_cut);
                float ring = clamp((1.0 - smoothstep(0.85, 1.24, eye_radius)) - crescent * 0.9, 0.0, 1.0);
                mask = variant == 0.0 ? bands * 0.55 : variant == 1.0 ? mask * 0.45 : variant == 2.0 ? max(bands * 0.35, ring) : bands * 0.28;
                col = mix(skin, marking, mask * mix(0.45, 0.85, contrast));
                col = mix(col, vec3(0.18, 0.13, 0.26), ring * 0.85);
                col = mix(col, vec3(0.86, 0.88, 0.90), crescent * 0.85);
                // Radiating veins and overlapping scales are attached to the wing membrane.
                float veins = pow(abs(sin(body_uv.y * 6.2831853 * 12.0)), 30.0) * smoothstep(0.08, 0.23, body_uv.x);
                float scalelets = pow(abs(sin(p.x * 780.0 + floor(abs(p.z) * 650.0) * 0.9)), 8.0);
                col *= 0.97 + grain * 0.07 - veins * 0.14 - fringe * 0.10 - scalelets * 0.035;
                relief = grain * 0.00004 + veins * 0.00018 + scalelets * 0.00002;
            }
        }
        col = hue_rotate(col, genes.x * 0.35);
        // Interpolated sole/mantle labels pass through region2. Only sensory geometry is an eye.
        eye = anim_body_style != 5 && region > 1.5 && region < 2.5 && (anim_body_style != 4 || anim_role > 2.5);
        if (eye) col = vec3(0.008, 0.011, 0.008);
        // mouth retains soft anatomical lip tone
        else {
            vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
            vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
            float det = dot(dx, rx);
            vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
            NORMAL = finite_surface_normal(NORMAL - gradient, NORMAL);
        }
    }
    ALBEDO = col;
    METALLIC = 0.0;
    SSS_STRENGTH = 0.0;
    ROUGHNESS = eye ? 0.08 : clamp(rough, 0.25, 0.95);
    SPECULAR = eye ? 0.5 : anim_body_style == 1 ? 0.42 : mix(0.3, 0.45, max(carapace, wet));
    CLEARCOAT = eye ? 0.0 : anim_body_style == 6 ? 0.025 : carapace * (1.0 - dullPatch) * 0.6;
    CLEARCOAT_ROUGHNESS = mix(0.35, 0.7, micro);
    RIM = anim_body_style == 1 || anim_body_style == 2 || detailed ? 0.025 : mix(0.08, 0.2, wet);
    RIM_TINT = 0.6;
    // Thin-tissue transmission: toes, ear margins, fins and lateral body edges
    // scatter warm light when the sun is behind them. Shrimp and larvae, whose
    // translucent flag is already high, transmit most.
    float thin_limb = smoothstep(0.55, 0.85, anim_role) * (1.0 - smoothstep(1.5, 2.1, anim_role));
    float thin_fin = smoothstep(1.5, 1.9, anim_role) * (1.0 - smoothstep(2.4, 2.9, anim_role));
    vec3 cross_section = normalize(vec3(0.0, skin_position.y, skin_position.z) + vec3(0.0, 0.0001, 0.0001));
    float lateral_margin = pow(abs(cross_section.z), 4.0) * (1.0 - smoothstep(1.5, 2.5, anim_role));
    float thin_tissue = clamp(thin_limb * 0.70 + thin_fin + lateral_margin * 0.45, 0.0, 1.0);
    BACKLIGHT = col * vec3(1.0, 0.46, 0.22) * translucency
        * mix(0.55, 1.9, thin_tissue) * (1.0 - 0.45 * night_factor);

    // Species-specific photorealistic + mildly whimsical material finishes
    bool glintfin_fin = false;
    float prism_a34 = 0.0;
    if (anim_body_style == 11) {
        // Glintfin (minnow): olive-bronze dorsum, liquid-silver guanine flanks, 7 mirror-prism lateral scales,
        // pearly belly, and translucent rayed ribbon-pennant fins.
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 180.0 + vec3(seed)), micro_lod);
        bool fin = anim_role > 1.5 && anim_role < 2.5 && region > 4.5 && region < 5.5;
        glintfin_fin = fin;
        bool fish_iris = anim_role < 0.5 && region > 4.5 && region < 5.5;
        bool fish_pupil = anim_role < 0.5 && region > 5.5 && region < 6.5;
        bool fish_cornea = anim_role < 0.5 && region > 1.5 && region < 2.5;
        if (fish_iris) {
            float radial = 0.85 + 0.15 * sin(atan(p.y - 0.162, p.x - 0.325) * 32.0);
            ALBEDO = vec3(0.76, 0.68, 0.44) * radial;
            METALLIC = 0.65;
            ROUGHNESS = 0.22;
            SPECULAR = 0.65;
            CLEARCOAT = 0.85;
            CLEARCOAT_ROUGHNESS = 0.04;
        } else if (fish_pupil || fish_cornea) {
            eye = true;
            ALBEDO = fish_pupil ? vec3(0.004, 0.005, 0.007) : vec3(0.015, 0.018, 0.020);
            ROUGHNESS = 0.04;
            SPECULAR = 0.70;
            CLEARCOAT = 1.0;
            CLEARCOAT_ROUGHNESS = 0.02;
            vec3 fish_world_n = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
            EMISSION += eye_catchlight(world_vertex, fish_world_n, CAMERA_POSITION_WORLD) * 0.65 * (1.0 - 0.55 * night_factor);
        } else if (fin) {
            float rays = pow(abs(sin(body_uv.y * 6.2831853 * 11.0)), 14.0);
            float margin = smoothstep(0.48, 1.0, body_uv.x);
            vec3 pennant_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 300.0 + body_uv.x * 160.0);
            pennant_irid /= max(dot(pennant_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            vec3 fin_col = mix(vec3(0.62, 0.68, 0.72), vec3(0.88, 0.76, 0.66) * clamp(pennant_irid, vec3(0.75), vec3(1.4)), margin * 0.68);
            ALBEDO = fin_col * (0.92 - rays * 0.14);
            ROUGHNESS = 0.20;
            SPECULAR = 0.62;
            CLEARCOAT = 0.45;
            CLEARCOAT_ROUGHNESS = 0.10;
            BACKLIGHT = ALBEDO * vec3(0.95, 0.72, 0.48) * 1.45;
        } else {
            float dorsal = smoothstep(0.115, 0.205, p.y);
            float belly = 1.0 - smoothstep(0.055, 0.115, p.y);
            vec3 dorsum = mix(vec3(0.16, 0.19, 0.12), vec3(0.24, 0.22, 0.14), grain);
            vec3 flank = vec3(0.66, 0.72, 0.77);
            vec3 ventral_col = vec3(0.84, 0.85, 0.82);
            vec3 fish_col = mix(flank, dorsum, dorsal);
            fish_col = mix(fish_col, ventral_col, belly * 0.85);
            float lat_band = (1.0 - smoothstep(0.008, 0.026, abs(p.y - 0.142)));
            vec3 irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 330.0 + genes.y * 45.0);
            irid /= max(dot(irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            fish_col = mix(fish_col, fish_col * clamp(irid, vec3(0.7), vec3(1.45)), lat_band * 0.55);
            // 7 discrete mirror-prism lateral scale platelets flashing kingfisher-cyan to rose-gold
            float scale_idx = (p.x + 0.255) / 0.070;
            float cell_f = fract(scale_idx) - 0.5;
            float dy = (p.y - 0.142) / 0.022;
            float prism_scale = (1.0 - smoothstep(0.26, 0.42, length(vec2(cell_f, dy))))
                * step(-0.255, p.x) * step(p.x, 0.235) * smoothstep(0.014, 0.028, abs(p.z));
            vec3 prism_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 285.0 + floor(clamp(scale_idx, 0.0, 6.0)) * 34.0 + p.x * 50.0);
            prism_irid /= max(dot(prism_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            vec3 prism_col = clamp(prism_irid * vec3(0.82, 0.92, 1.05), vec3(0.18), vec3(1.0));
            ALBEDO = mix(fish_col * mix(0.95, 1.05, grain), prism_col, prism_scale * 0.85);
            METALLIC = mix(mix(0.35, 0.12, dorsal), 0.92, prism_scale);
            ROUGHNESS = mix(mix(0.16, 0.28, grain), 0.06, prism_scale);
            SPECULAR = mix(0.60, 0.95, prism_scale);
            CLEARCOAT = mix(0.55, 1.0, prism_scale);
            CLEARCOAT_ROUGHNESS = mix(0.10, 0.03, prism_scale);
        }
    } else if (anim_body_style == 9 && !eye) {
        // Emberglass swimmer (shrimp): pale crystalline amber-glass cuticle (opaque-safe Snell glass optics)
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 160.0 + vec3(seed)), micro_lod);
        vec3 glass_col = mix(vec3(0.76, 0.70, 0.60), vec3(0.86, 0.80, 0.72), fres);
        if (anim_role > 0.5) glass_col = mix(glass_col, vec3(0.88, 0.78, 0.66), 0.55);
        ALBEDO = glass_col * mix(0.95, 1.05, grain);
        ROUGHNESS = 0.08;
        SPECULAR = 0.86;
        CLEARCOAT = 0.95;
        CLEARCOAT_ROUGHNESS = 0.04;
        RIM = 0.38;
        RIM_TINT = 0.85;
    } else if (anim_body_style == 15 && !eye) {
        // Prismhopper (springtail): micro-scaled collembolan cuticle with amplified A3-A4 rainbow iridescence
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 220.0 + vec3(seed)), micro_lod);
        float band = smoothstep(0.35, 0.65, sin(p.x * 26.0 + seed));
        prism_a34 = smoothstep(-0.36, -0.30, p.x) * (1.0 - smoothstep(-0.20, -0.14, p.x));
        float graz = pow(1.0 - max(dot(NORMAL, VIEW), 0.0), 1.4);
        vec3 pearl = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 310.0 + p.x * 55.0 + prism_a34 * ((p.x + 0.35) * 850.0 + abs(p.z) * 420.0));
        pearl /= max(dot(pearl, vec3(0.2126, 0.7152, 0.0722)), 0.01);
        vec3 body_col = mix(base * 0.85, ornament_color * 0.92, band * 0.45);
        float irid_mix = mix(0.55, 0.88, prism_a34 * (0.45 + 0.55 * graz));
        ALBEDO = mix(body_col, body_col * clamp(pearl, vec3(0.55), vec3(1.85)), irid_mix) * mix(0.92, 1.08, grain);
        METALLIC = mix(0.04, 0.34, prism_a34 * (0.4 + 0.6 * graz));
        ROUGHNESS = mix(mix(0.30, 0.44, grain), 0.16, prism_a34);
        SPECULAR = mix(0.52, 0.78, prism_a34);
        CLEARCOAT = mix(0.38, 0.80, prism_a34);
        CLEARCOAT_ROUGHNESS = mix(0.16, 0.06, prism_a34);
    } else if (anim_body_style == 14 && !eye) {
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 170.0 + vec3(seed)), micro_lod);
        if (anim_role > 1.5 && anim_role < 2.5 && region > 5.5 && region < 6.5) {
            // Duskflicker translucent bronze-amber elytral wing-cases
            float edge = smoothstep(0.65, 0.98, body_uv.x);
            ALBEDO = mix(vec3(0.36, 0.21, 0.08), vec3(0.52, 0.33, 0.12), edge) * (0.94 + 0.12 * grain);
            ROUGHNESS = 0.22;
            SPECULAR = 0.65;
            CLEARCOAT = 0.65;
            CLEARCOAT_ROUGHNESS = 0.08;
            SSS_STRENGTH = 0.30;
            SSS_TRANSMITTANCE_COLOR = vec4(0.85, 0.50, 0.18, 1.0);
            BACKLIGHT = ALBEDO * vec3(0.95, 0.58, 0.22) * 0.95;
        } else if (anim_role > 1.5 && anim_role < 2.5 && region > 4.5 && region < 5.5) {
            // Duskflicker: gossamer translucent iridescent hindwing membrane with delicate venation
            float veins = pow(abs(sin(body_uv.y * 6.2831853 * 7.0)), 22.0) * smoothstep(0.05, 0.25, body_uv.x);
            float rim_edge = smoothstep(0.75, 0.98, body_uv.x);
            vec3 soap = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 290.0 + body_uv.x * 130.0);
            soap /= max(dot(soap, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            vec3 wing_col = mix(vec3(0.46, 0.43, 0.38), vec3(0.18, 0.15, 0.12), veins * 0.70 + rim_edge * 0.30);
            ALBEDO = mix(wing_col, wing_col * clamp(soap, vec3(0.65), vec3(1.65)), 0.65);
            ROUGHNESS = 0.20;
            SPECULAR = 0.68;
            CLEARCOAT = 0.50;
            CLEARCOAT_ROUGHNESS = 0.10;
            BACKLIGHT = ALBEDO * vec3(1.0, 0.85, 0.65) * 1.55;
        } else if (region < 8.5) {
            // Dark bronze pronotal shield with warm amber edge and dark charcoal needle body
            float pronotum = smoothstep(0.04, 0.08, p.x);
            float p_rim = pronotum * smoothstep(0.040, 0.058, abs(p.z));
            vec3 body_col = mix(vec3(0.09, 0.08, 0.075), vec3(0.22, 0.13, 0.08), pronotum);
            body_col = mix(body_col, vec3(0.62, 0.38, 0.14), p_rim * 0.80);
            ALBEDO = body_col * (0.94 + 0.12 * grain);
            ROUGHNESS = mix(0.32, 0.48, grain);
            CLEARCOAT = 0.30;
        }
    } else if (anim_body_style == 17 && !eye) {
        // Rustcoil (millipede): burnished copper & oxidized-verdigris keeled paranota rims
        vec3 p = skin_position;
        float grain = mix(0.5, skin_noise(p * 190.0 + vec3(seed)), micro_lod);
        float groove = smoothstep(0.26, 0.48, abs(body_uv.x - 0.5)) * (1.0 - smoothstep(0.092, 0.118, p.y));
        float keel_rim = smoothstep(0.054, 0.074, abs(p.z)) * smoothstep(0.076, 0.105, p.y);
        vec3 dark_umber = vec3(0.095, 0.055, 0.032);
        vec3 copper = vec3(0.46, 0.18, 0.055);
        vec3 polished_copper = vec3(0.72, 0.30, 0.085);
        vec3 verdigris = vec3(0.14, 0.42, 0.31);
        float band = smoothstep(0.35, 0.75, 0.5 + 0.5 * cos(p.x * 72.0));
        vec3 mili_col = mix(dark_umber, copper, band * mix(0.55, 0.95, contrast));
        mili_col = mix(mili_col, verdigris, groove * 0.78);
        mili_col = mix(mili_col, polished_copper, keel_rim * 0.85);
        if (region > 2.5 && region < 3.5) mili_col = vec3(0.14, 0.16, 0.12);
        if (region > 3.5) {
            float tip_w = clamp((anim_role - 1.0) * 4.0, 0.0, 1.0);
            mili_col = mix(vec3(0.22, 0.11, 0.05), vec3(0.64, 0.28, 0.09), tip_w);
        }
        ALBEDO = hue_rotate(mili_col, genes.x * 0.18) * mix(0.92, 1.08, grain);
        METALLIC = region > 2.5 ? 0.10 : mix(0.14, 0.48, keel_rim);
        ROUGHNESS = region > 2.5 ? 0.54 : mix(mix(0.36, 0.48, grain), 0.20, keel_rim);
        SPECULAR = mix(0.48, 0.75, keel_rim);
        CLEARCOAT = region > 2.5 ? 0.08 : mix(0.28, 0.65, keel_rim);
        CLEARCOAT_ROUGHNESS = mix(0.22, 0.08, keel_rim);
    }

    // Subtle grounding AO on terrestrial ground-hugging species
    if (!eye && (anim_body_style == 1 || anim_body_style == 2 || anim_body_style == 4 || anim_body_style == 5
        || anim_body_style == 6 || anim_body_style == 7 || anim_body_style == 8 || anim_body_style == 17)) {
        ALBEDO *= mix(0.76, 1.0, smoothstep(0.0, 0.055, skin_position.y));
    }

    if (surface_family == 1 && region > 0.5 && region < 1.5 && anim_role < 0.5) {
        // Silverfish/isopod region 1 includes dorsal cuticle AND head. Their
        // plate UV.x is a constant body station, so it is not a root-tip mask.
        float grain = mix(0.5, skin_noise(skin_position * 260.0 + vec3(seed * 0.31)), micro_lod);
        float ridge_phase = skin_position.z * 220.0 + sin(skin_position.x * 52.0) * 0.4;
        float resolved = 1.0 - smoothstep(0.35, 1.2, fwidth(ridge_phase));
        float ridge = (0.5 + 0.5 * sin(ridge_phase)) * resolved;
        if (anim_body_style == 7) {
            vec3 moonstone = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 305.0 + skin_position.x * 80.0 + skin_position.z * 60.0);
            moonstone /= max(dot(moonstone, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            ALBEDO = mix(ALBEDO, ALBEDO * clamp(moonstone, vec3(0.72), vec3(1.48)), 0.45) * mix(0.96, 1.03, grain);
            METALLIC = 0.18;
            ROUGHNESS = clamp(mix(0.28, 0.42, grain) + ridge * 0.02, 0.28, 0.45);
            SPECULAR = 0.56;
            CLEARCOAT = 0.42;
            CLEARCOAT_ROUGHNESS = 0.14;
            RIM = 0.20;
            RIM_TINT = 0.90;
        } else {
            ALBEDO = ALBEDO * mix(0.97, 1.02, grain);
            ROUGHNESS = clamp(mix(0.20, 0.34, grain) - kintsugi_vein * 0.10 + ridge * 0.02, 0.12, 0.38);
            METALLIC = max(0.06, kintsugi_vein * 0.78);
            SPECULAR = 0.55;
            CLEARCOAT = 0.45 * (1.0 - dullPatch * 0.35);
            CLEARCOAT_ROUGHNESS = 0.14;
        }
        // Directional micro-relief produces restrained broken highlights,
        // including on the head, without requiring missing mesh tangents.
        float relief = grain * 0.000025 + ridge * 0.000035;
        vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX);
        vec3 rx = cross(dy, NORMAL), ry = cross(NORMAL, dx);
        float det = dot(dx, rx);
        vec3 gradient = safe_relief_gradient(rx, ry, dFdx(relief), dFdy(relief), det);
        NORMAL = finite_surface_normal(NORMAL - gradient, NORMAL);
    }
    if (surface_family == 2) {
        bool wing = anim_role > 1.5 && anim_role < 2.5
            && ((region > 4.5 && region < 5.5) || (region > 7.5 && region < 8.5));
        bool pile = anim_role < 0.5 && region > 5.5 && region < 6.5;
        if (wing || pile) {
            // Verified Moth.Wing UV.x=f is radial root-to-rim; region-6 pile
            // tubes use UV.x=i for their two endpoint rings (root=0, tip=1).
            float tip = smoothstep(0.0, 1.0, clamp(body_uv.x, 0.0, 1.0));
            float neutral = dot(col, vec3(0.2126, 0.7152, 0.0722));
            ALBEDO = mix(col, vec3(neutral), tip * 0.12) * mix(0.88, 1.10, tip);
            float farina = pow(1.0 - max(dot(NORMAL, VIEW), 0.0), 2.2);
            ALBEDO = mix(ALBEDO, min(ALBEDO * 1.18 + vec3(0.06), vec3(0.92)), farina * 0.35);
            float ridge_phase = body_uv.y * 603.18579;
            float resolved = 1.0 - smoothstep(0.35, 1.2, fwidth(ridge_phase));
            float ridge = (0.5 + 0.5 * sin(ridge_phase)) * resolved;
            ROUGHNESS = clamp(rough + ridge * 0.035, 0.70, 0.92);
            SPECULAR = 0.32;
            CLEARCOAT = 0.0;
            // Lit grazing response and translucent wing scattering only; zero emission.
            RIM = pile ? 0.20 : 0.24;
            RIM_TINT = 0.92;
            if (wing) {
                SSS_STRENGTH = 0.24;
                SSS_TRANSMITTANCE_COLOR = vec4(0.88, 0.92, 0.96, 1.0);
                SSS_TRANSMITTANCE_DEPTH = 0.004;
                BACKLIGHT += ALBEDO * vec3(0.92, 0.95, 1.0) * 0.55;
            }
        }
    }
    // WP23 optical tissue layers. Palette and anatomical masks above remain the
    // pigment authority; no emission, global silver wash or animation changes.
    bool compound_eye = eye && (anim_body_style == 3 || anim_body_style == 6
        || anim_body_style == 7 || anim_body_style == 8 || anim_body_style == 9
        || anim_body_style == 10 || anim_body_style == 14 || anim_body_style == 15
        || anim_body_style == 16);
    bool amphibian_eye = (anim_body_style == 1 || anim_body_style == 2)
        && ((region > 1.5 && region < 2.5) || (region > 4.5 && region < 6.5));
    vec3 tissue_n = finite_surface_normal(tissue_base_normal, NORMAL);
    vec3 tissue_axis = finite_surface_normal((VIEW_MATRIX * MODEL_MATRIX * vec4(1.0, 0.0, 0.0, 0.0)).xyz, vec3(1.0, 0.0, 0.0));
    vec3 tissue_t = tissue_axis - tissue_n * dot(tissue_axis, tissue_n);
    if (dot(tissue_t, tissue_t) < 0.001) {
        tissue_axis = finite_surface_normal((VIEW_MATRIX * MODEL_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
        tissue_t = tissue_axis - tissue_n * dot(tissue_axis, tissue_n);
    }
    tissue_t = finite_surface_normal(tissue_t, vec3(1.0, 0.0, 0.0));
    vec3 tissue_b = finite_surface_normal(cross(tissue_n, tissue_t), vec3(0.0, 0.0, 1.0));
    bool dorsal_cuticle = tissue_chitin > 0.0 && !eye && region < 1.5;
    if (dorsal_cuticle) {
        // 40 micrometre epicuticle cells in physical instance space. Cells fade
        // before Nyquist instead of becoming sparkling subpixel polygons.
        vec2 micro_coord = physical_skin_position.xz / 0.00004;
        vec2 cell = tissue_hex_cell(micro_coord);
        float footprint = max(length(dFdx(micro_coord)), length(dFdy(micro_coord)));
        float resolved = 1.0 - smoothstep(0.35, 1.2, footprint);
        float r2 = dot(cell, cell);
        float pit = exp(-r2 * 90.0);
        float stria = 0.5 + 0.5 * sin(skin_position.z * 240.0);
        // Analytic height derivatives: convex cell plus recessed setal pore.
        vec2 slope = clamp((-0.09 * cell + cell * 2.6 * pit * stria) * resolved, vec2(-0.15), vec2(0.15));
        NORMAL = finite_surface_normal(tissue_n - tissue_t * slope.x - tissue_b * slope.y, tissue_n);
        float thickness = clamp(tissue_film_nm + (genes.x + genes.y - 0.5) * 40.0, 280.0, 420.0);
        vec3 film_R = tissue_airy(max(dot(NORMAL, VIEW), 0.0), thickness);
        float mean_R = max(dot(film_R, vec3(0.2126, 0.7152, 0.0722)), 0.004);
        vec3 structural_tint = clamp(film_R / mean_R, vec3(0.55), vec3(1.55));
        float clean = (1.0 - dullPatch * 0.65) * tissue_chitin;
        // Stock GGX remains in charge of illumination. A small metallic fraction
        // carries colored structural reflectance; pigment stays dominant.
        ALBEDO *= mix(vec3(1.0), structural_tint, clean * 0.42);
        METALLIC = max(METALLIC, clean * clamp(mean_R * 2.5, 0.06, 0.22));
        if (anim_body_style == 3) {
            METALLIC = max(METALLIC, 0.42 * clean);
            ROUGHNESS = mix(ROUGHNESS, 0.28, clean);
        } else if (anim_body_style == 6 && beetle_ember > 0.01) {
            METALLIC = max(METALLIC, 0.36 * beetle_ember);
        } else if (anim_body_style == 8 && kintsugi_vein > 0.01) {
            METALLIC = max(METALLIC, 0.78 * kintsugi_vein);
        } else if (anim_body_style == 15 && prism_a34 > 0.01) {
            METALLIC = max(METALLIC, 0.34 * prism_a34);
        }
        SPECULAR = max(SPECULAR, clamp(mean_R / 0.08, 0.35, 0.70));
        ROUGHNESS = mix(ROUGHNESS, 0.24, clean * 0.68);
        CLEARCOAT = max(CLEARCOAT, 0.35 * clean);
        CLEARCOAT_ROUGHNESS = 0.18;
    }
    // Shell and mouth labels must not turn into wet translucent body tissue.
    bool mucus_body = tissue_mucus > 0.0 && !eye && !amphibian_eye
        && !(anim_body_style == 12 && region > 4.5 && region < 5.5)
        && !(region > 6.5 && region < 7.5);
    if (mucus_body) {
        // Amphibian/mollusc mucus: a rough hydrated epidermis under a smooth,
        // continuous film. Keeping two lobes (CLEARCOAT) preserves glandular
        // relief and the diffuse skin tone instead of blowing the body into one
        // glossy plastic shell.
        SSS_STRENGTH = 0.10 * tissue_mucus;
        SSS_TRANSMITTANCE_COLOR = vec4(0.85, 0.22, 0.14, 1.0);
        SSS_TRANSMITTANCE_DEPTH = 0.002;
        BACKLIGHT += ALBEDO * vec3(0.24, 0.12, 0.07) * tissue_mucus;
        CLEARCOAT = clamp(0.42 * tissue_mucus, 0.0, 0.85);
        CLEARCOAT_ROUGHNESS = mix(0.20, 0.09, tissue_mucus);
        SPECULAR = mix(0.42, 0.56, tissue_mucus);
        // Keep the glandular relief visible: the film is thin, not a lacquer.
        ROUGHNESS = clamp(ROUGHNESS * mix(1.0, 0.86, tissue_mucus), 0.26, 0.62);
    }
    // Post-mucus species accents & translucent anatomical structures
    if (anim_body_style == 2 && !eye) {
        if (region > 7.5 && region < 8.5) {
            float fleck = smoothstep(0.50, 0.78, skin_noise(skin_position * 85.0 + vec3(seed)));
            METALLIC = 0.22 * fleck;
            ROUGHNESS = 0.34;
            SSS_STRENGTH = 0.48;
            SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.52, 0.16, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.004;
            BACKLIGHT += ALBEDO * vec3(1.0, 0.55, 0.18) * 0.65;
        } else if (region > 8.5) {
            METALLIC = 0.26;
            CLEARCOAT = 0.55;
        }
    } else if (anim_body_style == 1 && !eye && region > 7.5) {
        SSS_STRENGTH = 0.68;
        SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.42, 0.14, 1.0);
        SSS_TRANSMITTANCE_DEPTH = 0.005;
        BACKLIGHT += ALBEDO * vec3(1.0, 0.45, 0.16) * 0.95;
        CLEARCOAT = 0.68;
    } else if (anim_body_style == 5 && !eye) {
        METALLIC = 0.12;
        CLEARCOAT = 0.62;
        CLEARCOAT_ROUGHNESS = 0.08;
        float axial = 1.0 - body_uv.x;
        float collar = smoothstep(0.18, 0.22, axial) * (1.0 - smoothstep(0.32, 0.36, axial));
        SSS_STRENGTH = mix(SSS_STRENGTH, 0.35, collar);
        BACKLIGHT += ALBEDO * vec3(0.95, 0.55, 0.40) * collar * 0.45;
    } else if (anim_body_style == 4 && anim_role > 2.5 && !eye) {
        if (region > 7.5 && region < 8.5) {
            SSS_STRENGTH = 0.50;
            SSS_TRANSMITTANCE_COLOR = vec4(0.68, 0.92, 0.74, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.004;
            BACKLIGHT += ALBEDO * 0.65;
        } else if (region > 8.5) {
            ROUGHNESS = 0.035;
            SPECULAR = 0.92;
            CLEARCOAT = 1.0;
            CLEARCOAT_ROUGHNESS = 0.02;
            vec3 drop_world_n = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
            EMISSION += eye_catchlight(world_vertex, drop_world_n, CAMERA_POSITION_WORLD) * 0.38 * (1.0 - 0.55 * night_factor);
        }
    } else if (anim_body_style == 7 && region > 4.5 && anim_role > 2.5) {
        BACKLIGHT += ALBEDO * vec3(0.85, 0.90, 1.0) * 0.55;
        CLEARCOAT = 0.45;
    } else if (anim_body_style == 10 && !eye) {
        if (region > 7.5 && region < 8.5) {
            ROUGHNESS = 0.04;
            SPECULAR = 0.90;
            CLEARCOAT = 1.0;
            CLEARCOAT_ROUGHNESS = 0.02;
            SSS_STRENGTH = 0.55;
            SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.65, 0.18, 1.0);
            BACKLIGHT += vec3(0.95, 0.62, 0.18) * 0.65;
            vec3 oc_world_n = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
            EMISSION += eye_catchlight(world_vertex, oc_world_n, CAMERA_POSITION_WORLD) * 0.35 * (1.0 - 0.55 * night_factor);
        } else if (region > 4.5 && region < 5.5) {
            METALLIC = 0.14;
            CLEARCOAT = 0.45;
        } else if (region > 3.5 && region < 4.5 && anim_role < 2.5) {
            SSS_STRENGTH = 0.45;
            SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.25, 0.20, 1.0);
            BACKLIGHT = ALBEDO * vec3(1.0, 0.35, 0.22) * 1.3;
        }
    } else if (anim_body_style == 16 && !eye) {
        if (region > 7.5 && region < 8.5) {
            ROUGHNESS = 0.16;
            CLEARCOAT = 0.75;
            SPECULAR = 0.72;
        } else if (region > 4.5 && region < 5.5 && anim_role > 1.5) {
            SSS_STRENGTH = 0.45;
            BACKLIGHT = ALBEDO * vec3(0.95, 0.62, 0.68) * 0.95;
        }
    }
    if (tissue_aquatic > 0.0 && !eye && (!(region > 6.5 && region < 7.5) || anim_body_style == 12)) {
        vec3 p = skin_position;
        vec3 ray = refract(-VIEW, tissue_n, 1.0 / 1.38);
        if (anim_body_style == 9) {
            // Emberglass swimmer: Snell-refracted golden hepatopancreas & crimson-ember dorsal artery
            vec2 ip = p.xy + vec2(dot(ray, tissue_t), dot(ray, tissue_b)) * 0.032;
            float hepato = 1.0 - smoothstep(0.65, 1.05, length((ip - vec2(0.20, 0.195)) / vec2(0.095, 0.045)));
            float ab_t = clamp((-0.02 - ip.x) / 0.41, 0.0, 1.0);
            float y_spine = ip.x > -0.02 ? 0.220 - 0.025 * (1.0 - smoothstep(0.0, 0.32, ip.x))
                : 0.225 - ab_t * ab_t * 0.088;
            float artery_d = abs(ip.y - y_spine);
            float main_artery = (1.0 - smoothstep(0.008, 0.022, artery_d)) * smoothstep(-0.46, -0.34, ip.x) * (1.0 - smoothstep(0.28, 0.36, ip.x));
            float lateral_veins = pow(max(0.0, sin(ip.x * 55.0 + artery_d * 80.0)), 6.0) * (1.0 - smoothstep(0.020, 0.065, artery_d))
                * smoothstep(-0.40, -0.20, ip.x) * (1.0 - smoothstep(0.24, 0.34, ip.x));
            float artery = clamp(main_artery + lateral_veins * 0.55, 0.0, 1.0);
            ALBEDO = mix(ALBEDO, vec3(0.88, 0.56, 0.14), hepato * 0.72);
            ALBEDO = mix(ALBEDO, vec3(0.90, 0.10, 0.06), artery * 0.85);
            SSS_STRENGTH = 0.78;
            SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.42, 0.18, 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.006;
            BACKLIGHT = mix(ALBEDO, vec3(0.95, 0.42, 0.18), 0.55) * 1.15;
        } else if (anim_body_style == 12) {
            if ((region > 4.5 && region < 5.5) || (region > 6.5 && region < 7.5)) {
                // Glasscoil shell: Snell-refracted glowing honey-amber internal spire whorls
                vec2 shell_xy = (p.xy - vec2(-0.09, 0.200)) + vec2(dot(ray, tissue_t), dot(ray, tissue_b)) * 0.032;
                float r_s = length(shell_xy);
                float ang_s = dot(shell_xy, shell_xy) > 1e-8 ? atan(shell_xy.y, shell_xy.x) : 0.0;
                float whorl = 1.0 - smoothstep(0.18, 0.45, abs(sin(log(max(r_s, 0.008)) * 7.5 - ang_s)));
                float inner_glow = (1.0 - smoothstep(0.04, 0.17, r_s)) * (1.0 - smoothstep(0.65, 0.95, body_uv.x));
                float viscera_mask = clamp(max(whorl * 0.65, inner_glow * 0.85), 0.0, 1.0);
                ALBEDO = mix(ALBEDO, vec3(0.92, 0.58, 0.16), viscera_mask * 0.75);
                ROUGHNESS = 0.12;
                CLEARCOAT = 0.88;
                CLEARCOAT_ROUGHNESS = 0.04;
                SSS_STRENGTH = 0.65;
                SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.65, 0.22, 1.0);
                SSS_TRANSMITTANCE_DEPTH = 0.005;
                BACKLIGHT = vec3(0.95, 0.62, 0.20) * 0.85;
            } else {
                SSS_STRENGTH = 0.35;
                SSS_TRANSMITTANCE_COLOR = vec4(0.62, 0.82, 0.65, 1.0);
                SSS_TRANSMITTANCE_DEPTH = 0.004;
                BACKLIGHT = ALBEDO * vec3(0.75, 0.90, 0.72) * 0.55;
            }
        } else if (anim_body_style == 11) {
            SSS_STRENGTH = max(SSS_STRENGTH, 0.35 * tissue_aquatic);
            SSS_TRANSMITTANCE_COLOR = vec4(ALBEDO * vec3(0.85, 0.65, 0.40), 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.004;
            if (!glintfin_fin) {
                BACKLIGHT = ALBEDO * vec3(0.45, 0.35, 0.25) * tissue_aquatic;
            }
        } else {
            float stripe = (1.0 - smoothstep(0.012, 0.035, abs(p.y - 0.055)))
                * smoothstep(0.018, 0.055, abs(p.z));
            float platelet = 0.8 + 0.2 * sin(p.x * 240.0 + p.z * 65.0);
            vec3 guanine = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 310.0 + genes.y * 65.0);
            guanine /= max(dot(guanine, vec3(0.2126, 0.7152, 0.0722)), 0.01);
            ALBEDO = mix(ALBEDO, ALBEDO * clamp(guanine, vec3(0.65), vec3(1.5)), stripe * 0.45);
            METALLIC = max(METALLIC, 0.65 * stripe * platelet);
            ROUGHNESS = mix(ROUGHNESS, 0.12, stripe);
            SSS_STRENGTH = max(SSS_STRENGTH, 0.45 * tissue_aquatic);
            SSS_TRANSMITTANCE_COLOR = vec4(ALBEDO * vec3(0.85, 0.55, 0.30), 1.0);
            SSS_TRANSMITTANCE_DEPTH = 0.004;
            BACKLIGHT = ALBEDO * vec3(0.38, 0.20, 0.09) * tissue_aquatic;
            vec2 internal_p = p.xy + vec2(dot(ray, tissue_t), dot(ray, tissue_b)) * 0.025;
            float axial = 1.0 - smoothstep(0.007, 0.017, abs(internal_p.y - 0.055));
            float nodes = 0.65 + 0.35 * cos(internal_p.x * 100.0);
            float gut = (1.0 - smoothstep(0.025, 0.050, length(internal_p - vec2(0.02, 0.045))));
            float internal_mask = max(axial * nodes * 0.24, gut * 0.18) * tissue_aquatic;
            ALBEDO = mix(ALBEDO, ALBEDO * vec3(0.55, 0.30, 0.22), internal_mask);
        }
    }
    if (compound_eye) {
        vec2 lens = tissue_hex_cell(body_uv * 65.0);
        float lens_footprint = max(length(dFdx(body_uv * 65.0)), length(dFdy(body_uv * 65.0)));
        float resolved = 1.0 - smoothstep(0.45, 1.5, lens_footprint);
        // Convex corneal dome over the ommatidial array: lenses stay resolved at
        // close range while the whole eye still reads as a wet curved surface.
        vec2 dome_uv = body_uv - vec2(0.5);
        vec3 dome_n = finite_surface_normal(vec3(dome_uv * 0.9, 1.0), vec3(0.0, 0.0, 1.0));
        NORMAL = finite_surface_normal(tissue_n
            + (tissue_t * (lens.x + dome_n.x * 0.85) + tissue_b * (lens.y + dome_n.y * 0.85)) * 0.35 * resolved,
            tissue_n);
        float pseudopupil = pow(max(dot(NORMAL, VIEW), 0.0), 6.0);
        // Dark glossy ommatidia around a deeper central pseudopupil (olive-gold horizontal banding on reedjaw).
        vec3 ommatidia = mix(vec3(0.014, 0.006, 0.003), vec3(0.003, 0.003, 0.004), pseudopupil);
        if (anim_body_style == 16) {
            float eye_band = 0.5 + 0.5 * sin(skin_position.y * 260.0 + skin_position.x * 20.0);
            vec3 olive_eye = mix(vec3(0.06, 0.07, 0.02), vec3(0.28, 0.24, 0.06), smoothstep(0.45, 0.85, eye_band));
            ommatidia = mix(olive_eye, vec3(0.006, 0.008, 0.004), pseudopupil * 0.75);
        }
        ALBEDO = mix(ommatidia, anim_body_style == 16 ? ommatidia : vec3(0.002, 0.002, 0.003), 1.0 - resolved * 0.55);
        ROUGHNESS = 0.055;
        SPECULAR = 0.55;
        METALLIC = 0.0;
        CLEARCOAT = 0.85;
        CLEARCOAT_ROUGHNESS = 0.04;
        SSS_STRENGTH = 0.0;
        BACKLIGHT = vec3(0.0);
        vec3 compound_world_n = finite_surface_normal((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, vec3(0.0, 1.0, 0.0));
        vec3 view_dir = normalize(CAMERA_POSITION_WORLD - world_vertex);
        vec3 half_vec = normalize(view_dir + normalize(vec3(-0.34, 0.80, 0.50)));
        float NdotH = max(dot(compound_world_n, half_vec), 0.0);
        float pinpoint = pow(NdotH, 96.0);
        EMISSION += vec3(1.0, 0.96, 0.90) * pinpoint * 0.42 * (1.0 - 0.55 * night_factor);
    } else if (amphibian_eye) {
        vec2 eye_uv = body_uv - vec2(0.5);
        vec3 view_ts = vec3(dot(VIEW, tissue_t), dot(VIEW, tissue_b), max(dot(VIEW, tissue_n), 0.05));
        vec3 ts_v = finite_surface_normal(view_ts, vec3(0.0, 0.0, 1.0));
        vec3 cornea_n = finite_surface_normal(vec3(eye_uv * 0.45, 1.0), vec3(0.0, 0.0, 1.0));
        vec3 cornea_ray = refract(-ts_v, cornea_n, 1.0 / 1.376);
        float ray_z = abs(cornea_ray.z);
        vec2 iris_uv = eye_uv + (ray_z > 0.001 ? cornea_ray.xy * 0.08 / max(ray_z, 0.25) : vec2(0.0));
        float iris_r = length(iris_uv);
        float iris_angle = (dot(iris_uv, iris_uv) > 1e-8) ? atan(iris_uv.y, iris_uv.x) : 0.0;
        float filament = 0.74 + 0.26 * sin(iris_angle * 137.0 + iris_r * 210.0);
        // Toads are golden amber with flecks; salamanders a warmer bronze/copper.
        vec3 iris_low = anim_body_style == 2 ? vec3(0.30, 0.135, 0.020) : vec3(0.25, 0.088, 0.030);
        vec3 iris_high = anim_body_style == 2 ? vec3(0.88, 0.63, 0.13) : vec3(0.68, 0.35, 0.11);
        float flecks = smoothstep(0.52, 0.90, vnoise(vec2(iris_angle * 9.0, iris_r * 27.0) + seed));
        vec3 iris_color = mix(iris_low, iris_high, clamp(flecks * 0.75 + filament * 0.35, 0.0, 1.0));
        // Darker limbal ring where the iris meets the sclera, brighter near the pupil.
        iris_color *= mix(0.50, 1.12, 1.0 - smoothstep(0.18, 0.42, iris_r));
        float pupil;
        if (anim_body_style == 2) {
            // Toad: wide horizontal pupil.
            pupil = 1.0 - smoothstep(0.14, 0.24, length(vec2(iris_uv.x * 0.72, iris_uv.y * 3.0)));
        } else {
            // Salamander: round pupil.
            pupil = 1.0 - smoothstep(0.10, 0.17, iris_r);
        }
        // Region6 is a separately authored pupil; preserve that geometry label.
        if (region > 5.5 && region < 6.5) pupil = 1.0;
        ALBEDO = mix(iris_color, vec3(0.002, 0.003, 0.004), pupil);
        ROUGHNESS = 0.035;
        SPECULAR = 0.70;
        METALLIC = 0.0;
        // Convex corneal dome: the catchlight rolls across the eye like a lens.
        NORMAL = finite_surface_normal(tissue_n
            + (tissue_t * cornea_n.x + tissue_b * cornea_n.y) * 0.55, tissue_n);
        CLEARCOAT = 1.0;
        CLEARCOAT_ROUGHNESS = 0.03;
        SSS_STRENGTH = 0.0;
        BACKLIGHT = vec3(0.0);
        float eye_fresnel = 0.04 + 0.96 * pow(1.0 - max(dot(NORMAL, VIEW), 0.0), 5.0);
        vec3 eye_world_n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
        EMISSION += eye_catchlight(world_vertex, eye_world_n, CAMERA_POSITION_WORLD)
            * (0.25 + 0.75 * eye_fresnel) * (1.0 - 0.55 * night_factor);
    }

    // Fantastical firefly lantern (duskflicker / midge terminal 3 needle segments, region 9):
    // Pearlescent amber-opal with cyan/rose iridescence by day; spectrum-pulsing bioluminescence at night.
    if (anim_body_style == 14 && region > 8.5) {
        float butt_mask = step(8.5, region);
        float firefly_clock = (preview_time >= 0.0 ? preview_time : TIME) + seed * 2.37;
        float firefly_period = 3.6;
        float cycle_t = mod(firefly_clock, firefly_period);

        // Active glow window: 0.0 to 2.4s (turns on 0.0..0.4s, holds/cycles, turns off 2.0..2.4s, off 2.4..3.6s)
        float turn_on = smoothstep(0.0, 0.4, cycle_t);
        float shut_off = 1.0 - smoothstep(2.0, 2.4, cycle_t);
        // During preview captures (where preview_time >= 0.0), allow previewing the lantern; live simulation strictly follows night_factor
        float active_night = preview_time >= 0.0 ? 1.0 : night_factor;
        float pulse = turn_on * shut_off * butt_mask * active_night;

        // Traverse the continuous RGB spectrum during the active window
        float spectrum_phase = clamp(cycle_t / 2.0, 0.0, 1.0);
        vec3 rainbow = clamp(abs(mod(spectrum_phase * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
        rainbow = rainbow * rainbow * (3.0 - 2.0 * rainbow);

        // Pearlescent amber-opal daylight base with thin-film cyan/rose iridescence
        vec3 opal_irid = tissue_airy(max(dot(NORMAL, VIEW), 0.0), 395.0 + skin_position.x * 160.0);
        opal_irid /= max(dot(opal_irid, vec3(0.2126, 0.7152, 0.0722)), 0.01);
        vec3 unlit_organ = mix(vec3(0.78, 0.72, 0.52), vec3(0.78, 0.72, 0.52) * clamp(opal_irid, vec3(0.65), vec3(1.55)), 0.55);
        ALBEDO = mix(ALBEDO, mix(unlit_organ, rainbow, pulse), butt_mask);
        EMISSION = rainbow * pulse * 4.8;
        ROUGHNESS = mix(ROUGHNESS, 0.14, butt_mask);
        CLEARCOAT = max(CLEARCOAT, 0.65 * butt_mask);
        CLEARCOAT_ROUGHNESS = 0.04;
        SSS_STRENGTH = max(SSS_STRENGTH, 0.35 * butt_mask);
        SSS_TRANSMITTANCE_COLOR = vec4(0.95, 0.80, 0.48, 1.0);
        BACKLIGHT += unlit_organ * vec3(1.0, 0.82, 0.48) * 0.55 * butt_mask;
    }

    // Specular anti-aliasing: subpixel relief and pore gradients must widen the
    // highlight lobe instead of sparkling. Reads the final normal, so every
    // material branch above benefits, and glossy wet amphibians / chitinous
    // beetles stay stable at distance. Eyes keep their sharp corneal highlight.
    if (!eye) {
        vec3 normal_dx = dFdx(NORMAL);
        vec3 normal_dy = dFdy(NORMAL);
        float normal_variance = dot(normal_dx, normal_dx) + dot(normal_dy, normal_dy);
        if (normal_variance > 1e-7)
            ROUGHNESS = min(sqrt(ROUGHNESS * ROUGHNESS + min(normal_variance * 0.35, 0.30)), 0.97);
    }
}
