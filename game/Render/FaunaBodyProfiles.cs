using System;
using Godot;
using Vivarium.Sim.Content;

namespace Vivarium.Game.Render;

/// <summary>Body-specific additions shared by live rendering and pose previews.</summary>
public static class FaunaBodyProfiles
{
    public static int Style(FaunaSpeciesDef sp) => sp.Model switch
    {
        "salamander" => 1, "toad" => 2, "harvestman" => 3, "slug" => 4, "worm" => 5,
        "beetle" => 6, "silverfish" => 7, "isopod" or "pill_bug" => 8,
        "shrimp" => 9, "triops" => 10, "minnow" => 11, "snail" => 12,
        "moth" => 13, "midge" => 14, "springtail" => 15, "aquatic_larva" => 16, "millipede" => 17, _ => 0,
    };
    public static bool Bends(FaunaSpeciesDef sp) => sp.Animation.Family == FaunaAnimationFamily.Metachronal
        || Style(sp) is 1 or 4 or 5 or 7 or 8 or 9 or 10 or 11 or 12 or 16 or 17;
    public static float PackHue(FaunaSpeciesDef sp, float hue, float bend, bool crawl = false, float sagittal = 0f)
    {
        float h = MathF.Round(hue * 1024f) / 1024f;
        int sagCode = MathF.Abs(sagittal) < 1e-4f ? 0
            : 1 + (int)Math.Round((Math.Clamp(sagittal, -0.45f, 0.45f) / 0.45f + 1f) * 15f);
        float packed = sp.Model == "toad" ? h + (crawl ? 4 : 0)
            : Bends(sp) ? h + 2 * (1 + (int)Math.Round((Math.Clamp(bend, -1.25f, 1.25f) / 1.25f + 1) * 15))
            : h;
        return packed + 64 * sagCode;
    }
    public static void Bind(ShaderMaterial mat, FaunaSpeciesDef sp)
    {
        var a = sp.Animation;
        mat.SetShaderParameter("anim_body_style", Style(sp));
        mat.SetShaderParameter("toad_crawl_stroke", (float)Vivarium.Sim.Geometry.FaunaGait.HalfStroke(Vivarium.Sim.Geometry.ToadLocomotion.Crawl));
        mat.SetShaderParameter("toad_crawl_duty", (float)Vivarium.Sim.Geometry.ToadLocomotion.Crawl.DutyFactor);
        mat.SetShaderParameter("anim_half_stroke", (float)Vivarium.Sim.Geometry.FaunaGait.HalfStroke(a));
        mat.SetShaderParameter("anim_family", (int)a.Family);
        mat.SetShaderParameter("anim_amplitude", (float)a.Amplitude);
        mat.SetShaderParameter("anim_idle_motion", (float)a.IdleMotion);
        mat.SetShaderParameter("anim_body_wave", (float)a.BodyWave);
        mat.SetShaderParameter("anim_limb_sweep", (float)a.LimbSweep);
        mat.SetShaderParameter("anim_limb_lift", (float)a.LimbLift);
        mat.SetShaderParameter("anim_bob", (float)a.Bob);
        mat.SetShaderParameter("anim_phase_spread", (float)a.PhaseSpread);
        mat.SetShaderParameter("anim_duty_factor", (float)a.DutyFactor);
        // Explicit tissue optics are shared by production and previews. Keep
        // these separate from surface_family, which describes geometry masks.
        mat.SetShaderParameter("tissue_chitin", sp.Model is "beetle" or "isopod" or "pill_bug" or "silverfish" or "harvestman" or "springtail" or "millipede" ? 1f : 0f);
        // Amphibians, molluscs and annelids live under a continuous mucus film;
        // damp-soil and semi-aquatic carapaces carry a thinner one. This selects
        // the dual-roughness wet optics and warm backlight in fauna.gdshader.
        mat.SetShaderParameter("tissue_mucus", sp.Model switch
        {
            "toad" or "salamander" or "newt" or "frog" => 0.88f,
            "slug" or "snail" or "planarian" => 0.90f,
            "worm" or "leech" => 0.80f,
            "isopod" or "pill_bug" or "silverfish" or "springtail" => 0.25f,
            _ => 0f
        });
        mat.SetShaderParameter("tissue_aquatic", sp.Id is "emberglass_swimmer" or "glasscoil" or "glintfin" ? 1f : 0f);
        mat.SetShaderParameter("tissue_film_nm", sp.Model switch
        {
            "beetle" => 340f, "isopod" or "pill_bug" => 385f,
            "silverfish" => 305f, "harvestman" => 365f, "springtail" => 310f, "millipede" => 335f, _ => 350f
        });
        // Production and review captures must use identical surface parameters.
        mat.SetShaderParameter("translucency", sp.Model is "shrimp" or "minnow" ? 0.42f : sp.Model == "midge" ? 0.25f : sp.Model == "moth" ? 0.10f : 0.1f);
        mat.SetShaderParameter("carapace", sp.Model switch { "isopod" => 0.15f, "triops" => 0.45f, "shrimp" => 0.35f,
            "beetle" => 0.3f, "silverfish" => 0.2f, "millipede" => 0.25f, "snail" => 0.12f, _ => 0.0f });
        mat.SetShaderParameter("segment_rings", sp.Model switch { "springtail" => 5.5f, "silverfish" => 4.5f, _ => 0.0f });
        mat.SetShaderParameter("bloom", sp.Model switch { "springtail" => 0.35f, "isopod" => 0.85f,
            "silverfish" or "beetle" => 0.7f, "millipede" => 0.55f, "triops" or "shrimp" or "minnow" => 0.1f, "moth" => 0.9f, _ => 0.6f });
        mat.SetShaderParameter("wet", sp.Model is "shrimp" or "minnow" or "triops" or "aquatic_larva" or "slug" or "worm" or "snail" ? 1.0f : 0.0f);
        mat.SetShaderParameter("scales", sp.Model is "minnow" or "silverfish" ? 1.0f : 0.0f);
        mat.SetShaderParameter("night_factor", NightFloraMaterials.CurrentNightFactor);
        if (sp.Id == "duskflicker" || sp.Model == "midge")
        {
            NightFloraMaterials.RegisterMaterial(mat);
        }
    }
}
