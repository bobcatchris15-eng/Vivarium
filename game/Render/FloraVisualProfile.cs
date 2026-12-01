using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using Vivarium.Game.App;
using Vivarium.Sim.Content;
using Vivarium.Sim.Geometry;

namespace Vivarium.Game.Render;

/// <summary>Editable visual recipes are independent of physiology and save files.</summary>
public sealed class FloraVisualProfile
{
    private sealed record PreparedSplit(MeshData Stem, MeshData Leaf);
    private static readonly ConditionalWeakTable<MeshData, PreparedSplit> PreparedSplits = new();
    private static PreparedSplit PrepareSplit(MeshData source)
    {
        var split = FloraVisualCompiler.Split(source);
        Bridge.PrepareMeshUpload(split.Stem);
        Bridge.PrepareMeshUpload(split.Leaf);
        return new(split.Stem, split.Leaf);
    }

    /// <summary>Prepares immutable completed geometry using managed arrays only; safe on mesh workers.</summary>
    public static void PrepareUpload(MeshData source) => PreparedSplits.GetValue(source, PrepareSplit);

    // Disposable review hook; ordinary gameplay leaves this unset.
    public static Func<string, MeshData, MeshData>? ReviewMeshTransform { get; set; }

    public const string FamilyCordateBullate = "CordateBullate";
    public const string FamilyRenyformVelvet = "RenyformVelvet";
    public const string FamilyLanceolateWaxy = "LanceolateWaxy";
    public const string FamilyPinnateFern = "PinnateFern";
    public const string FamilySucculentTranslucent = "SucculentTranslucent";
    public const string FamilyCarnivorousPitcher = "CarnivorousPitcher";
    public const string FamilyPeltateCoin = "PeltateCoin";
    public const string FamilyFenestrata = "Fenestrata";
    public const string FamilyStriateGraminoid = "StriateGraminoid";
    public const string FamilyAcicularNeedle = "AcicularNeedle";

    public string Species { get; set; } = "";
    public string PoolSpecies { get; set; } = "";
    public string MorphologicalFamily { get; set; } = "";
    public string Family
    {
        get => MorphologicalFamily;
        set => MorphologicalFamily = value;
    }
    public bool Enabled { get; set; } = true;
    public bool Volumetric { get; set; }
    public string Veins { get; set; } = "pinnate";
    public float[] Top { get; set; } = { .045f, .14f, .045f };
    public float[] Back { get; set; } = { .14f, .20f, .09f };
    public float Roughness { get; set; } = .65f;
    public float BackRoughness { get; set; } = .84f;
    public float Transmission { get; set; } = .28f;
    public float Relief { get; set; } = .48f;
    public float VeinStrength { get; set; } = .4f;
    public float Wind { get; set; } = 0.035f;
    public float TissueScale { get; set; } = 1.6f;
    public float CanopyOcclusion { get; set; } = 0.48f;
    public float MicroScale { get; set; } = 1f;
    public float MicroRelief { get; set; } = .025f;
    public float Striation { get; set; }
    public bool RotateTissue { get; set; }
    public float[] BarkTint { get; set; } = { .7f, .67f, .61f };
    public string Bark { get; set; } = "Bark014";
    public int LeafClass { get; set; }
    public float[] ThicknessMm { get; set; } = { .20f, .80f, .10f };
    public float[] RoughnessParams { get; set; } = { .35f, .65f, .55f, .25f };
    public float[] TransmissionColor { get; set; } = { .45f, .65f, .15f };
    public float[] CurlParams { get; set; } = { 16f, .25f, .20f };
    public float Farina { get; set; }
    public float Turgor { get; set; } = 1f;
    public float SpecularF0 { get; set; } = .035f;
    public float CuticleSheen { get; set; } = -1f;
    public float DiffuseWrap { get; set; }


    private static bool IsNonVascularId(string id) =>
        id.Contains("moss") || id.Contains("lichen") || id.Contains("fungus") || id.EndsWith("bonnet")
        || id is "dewbonnet" or "carrion_bell" or "glass_antlers" or "rain_jelly" or "bonecup" or "embercup" or "ghostbonnet"
        or "ashcomb" or "barrowbole" or "candlecoral" or "cradlecup" or "duskpuff" or "reekhorn" or "starsplit" or "slickmantle";

    public static string DetermineMorphologicalFamily(string id, FloraSpeciesDef? sp = null, int leafType = 0)
    {
        string shape = sp?.Shape?.ToLowerInvariant() ?? "";
        string lowerId = id.ToLowerInvariant();

        if (string.IsNullOrEmpty(shape) && sp == null)
        {
            var contentInfo = TryReadContentFlora(id);
            if (!string.IsNullOrEmpty(contentInfo.shape))
                shape = contentInfo.shape.ToLowerInvariant();
        }

        // 1. Carnivorous Pitchers / Traps
        if (lowerId is "pitcher_plant" or "snaptrap" or "blue_sundew"
            || shape.Contains("pitcher") || shape.Contains("snaptrap") || shape.Contains("sundew"))
            return FamilyCarnivorousPitcher;

        // 2. Succulents / Translucent Fleshy Leaves
        if (leafType == 4 || lowerId is "glassfinger" or "sunstone_rosette" or "fenhook" or "fenbead" or "marrowbloom" or "starbulb" or "tidebell" or "brightknot" or "cragset"
            || shape.Contains("succulent") || shape.Contains("iceplant") || shape.Contains("pairedleaf") || shape.Contains("bulb") || shape.Contains("stone"))
            return FamilySucculentTranslucent;

        // 3. Ferns & Divided Pinnae Fronds
        if (leafType == 2 || lowerId is "veilfern" or "moonfern" or "vaultfern" or "silverweed" or "fencomb" or "swanfrond" or "sceptrefern" or "emberbracken" or "mirrorstrap_fern"
            || shape.Contains("fern") || shape.Contains("frond") || shape.Contains("bracken") || shape.Contains("milfoil") || shape.Contains("whorl"))
            return FamilyPinnateFern;

        // 4. Grasses / Reeds / Linear Blades / Sedges
        if (leafType == 5 || lowerId is "frosttussock" or "glassrush" or "ringreed" or "veilblade" or "kinkcane" or "plumegrass" or "streamribbon" or "lanternsedge" or "coalspike" or "siltstars" or "quillsedge" or "cloudtuft" or "duskbristle" or "bannerreed" or "sootband" or "mirrorstrap_fern"
            || shape.Contains("reed") || shape.Contains("tussock") || shape.Contains("pampas") || shape.Contains("cattail") || shape.Contains("ribbon") || shape.Contains("curtain") || shape.Contains("cane") || shape.Contains("carpet"))
            return FamilyStriateGraminoid;

        // 5. Acicular / Spiny / Needle
        if (leafType == 1 || lowerId is "blackneedle" or "deepquill" or "mirepocket" or "greywatch" or "mirespire" || shape.Contains("thistle") || shape.Contains("needle") || shape.Contains("spike"))
            return FamilyAcicularNeedle;

        // 6. Peltate / Coin / Round Leaves
        if (lowerId is "mooncoin" or "coinrunner" or "glasslily" or "pondstars" or "cinderberry"
            || shape.Contains("roundleaf") || shape.Contains("creeper") || shape.Contains("pad") || shape.Contains("peltate") || shape.Contains("coin"))
            return FamilyPeltateCoin;

        // 7. Broadleaf Climbers & Bullate Cordate Leaves
        if (lowerId is "clinglace" or "spiralvine" or "hookthicket" or "starveil" or "butterglint" or "mistviolet" or "hushclover" or "marshkettle" or "nutglade" or "bogfringe" or "burrflag" or "paddlerib" or "barbarrow"
            || shape.Contains("vine") || shape.Contains("hookthicket") || (sp != null && sp.Climber != null) || shape.Contains("cordate"))
            return FamilyCordateBullate;

        // 8. Fenestrated / Dissected / Compound Foliage
        if (lowerId is "embercrown" or "trifold" or "prismstar" or "brooklace" or "hallowsting" or "burlmantle" or "heddlelace" or "fenfoam" or "widowspire" or "witchberry"
            || shape.Contains("compound") || shape.Contains("trifoliate") || shape.Contains("herb"))
            return FamilyFenestrata;

        // 9. Reniform / Soft Velvet Groundcover
        if (shape.Contains("reniform") || shape.Contains("velvet"))
            return FamilyRenyformVelvet;

        // 10. Lanceolate Waxy Foliage (Default for woody shrubs, canopy trees, and leathery broadleaves)
        if (leafType == 3 || (sp != null && (sp.Woody != null || sp.IsTree || sp.IsShrub))
            || shape.Contains("shrub") || shape.Contains("microcanopy") || shape.Contains("tree") || shape.Contains("floatleaf") || shape.Contains("bromeliad") || shape.Contains("canopy"))
            return FamilyLanceolateWaxy;

        return FamilyLanceolateWaxy;
    }

    public static string FallbackPoolSpecies(string id, int leafType, FloraSpeciesDef? sp = null)
    {
        string family = DetermineMorphologicalFamily(id, sp, leafType);
        return family switch
        {
            FamilySucculentTranslucent => "glassfinger",
            FamilyCordateBullate or FamilyPeltateCoin or FamilyRenyformVelvet => "shadebell",
            FamilyLanceolateWaxy or FamilyStriateGraminoid or FamilyCarnivorousPitcher => "lanternbrush",
            FamilyPinnateFern or FamilyFenestrata or FamilyAcicularNeedle => "embercrown",
            _ => (id is "shadebell" or "mooncoin" or "coinrunner" or "hookthicket") ? "shadebell" : "embercrown"
        };
    }

    public static string FallbackPoolSpecies(string id, int leafType) =>
        FallbackPoolSpecies(id, leafType, null);

    private static (string shape, Vector3? col, Vector3? col2, bool isClimber, bool isWoody) TryReadContentFlora(string id)
    {
        string simPath = $"res://content/flora/{id}.json";
        if (!Godot.FileAccess.FileExists(simPath)) return ("", null, null, false, false);
        try
        {
            string json = Godot.FileAccess.GetFileAsString(simPath);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string shape = "";
            Vector3? col = null, col2 = null;
            if (root.TryGetProperty("visual", out var v))
            {
                if (v.TryGetProperty("shape", out var s)) shape = s.GetString() ?? "";
                if (v.TryGetProperty("color", out var c) && c.GetArrayLength() >= 3)
                    col = new((float)c[0].GetDouble(), (float)c[1].GetDouble(), (float)c[2].GetDouble());
                if (v.TryGetProperty("color2", out var c2) && c2.GetArrayLength() >= 3)
                    col2 = new((float)c2[0].GetDouble(), (float)c2[1].GetDouble(), (float)c2[2].GetDouble());
            }
            bool isClimber = root.TryGetProperty("climber", out _);
            bool isWoody = root.TryGetProperty("woody", out _);
            return (shape, col, col2, isClimber, isWoody);
        }
        catch { return ("", null, null, false, false); }
    }

    public static FloraVisualProfile? Load(string id, bool includeInactive = false, FloraSpeciesDef? sp = null)
    {
        string path = $"res://content/visuals/flora/{id}.json";
        if (Godot.FileAccess.FileExists(path))
        {
            var p = JsonSerializer.Deserialize<FloraVisualProfile>(Godot.FileAccess.GetFileAsString(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (p == null || p.Species != id) throw new InvalidOperationException($"Invalid flora visual recipe: {path}");
            if (!p.Enabled && !includeInactive) return null;
            if (string.IsNullOrEmpty(p.PoolSpecies))
                p.PoolSpecies = id;
            if (string.IsNullOrEmpty(p.MorphologicalFamily))
                p.MorphologicalFamily = DetermineMorphologicalFamily(id, sp);
            p.ApplyContentLeaf(sp);
            return p;
        }

        // When JSON is not on disk, synthesize species-specific profile for vascular species
        if (sp != null)
        {
            if (sp.Archetype is "moss" or "lichen" or "fungus" or "slime" || (sp.Colony != null && sp.Archetype != "plant"))
                return null;
        }
        else if (IsNonVascularId(id))
        {
            return null;
        }

        return Synthesize(id, sp);
    }

    private void ApplyContentLeaf(FloraSpeciesDef? sp)
    {
        var leaf = FloraSurfaceProfiles.Leaf(Species);
        var optics = FloraSurfaceProfiles.ResolveLeafOptics(Species, sp, leaf);
        LeafClass = optics.LeafClass;
        Volumetric = optics.LeafClass == (int)LeafOpticsClass.Thick;
        ThicknessMm = new[] { optics.ThicknessMm.X, optics.ThicknessMm.Y, optics.ThicknessMm.Z };
        RoughnessParams = new[] { optics.RoughnessParams.X, optics.RoughnessParams.Y, optics.RoughnessParams.Z, optics.RoughnessParams.W };
        TransmissionColor = new[] { optics.TransmissionColor.X, optics.TransmissionColor.Y, optics.TransmissionColor.Z };
        Farina = optics.Farina;
        Turgor = optics.Turgor;
        SpecularF0 = optics.SpecularF0;
        CuticleSheen = optics.CuticleSheen;
        DiffuseWrap = optics.DiffuseWrap;
        Roughness = optics.FrontRoughness;
        BackRoughness = optics.BackRoughness;
        Transmission = optics.TransmissionStrength;
        if (sp?.Leaf is { } lm)
        {
            CurlParams = new[] { (float)lm.CurlEdgeDeg, (float)lm.CurlCup, (float)lm.CurlDroop };
        }
    }

    public static FloraVisualProfile Synthesize(string id, FloraSpeciesDef? sp = null)
    {
        var leaf = FloraSurfaceProfiles.Leaf(id);
        var bark = FloraSurfaceProfiles.Bark(id);
        Vector3 top = leaf.Top, back = leaf.Back;
        int leafType = leaf.Type;
        float veinStrength = leaf.Veins, sheen = leaf.Sheen, transmission = leaf.Transmission;
        string barkAsset = bark.Asset;
        Vector3 barkTint = bark.Tint;

        string family = DetermineMorphologicalFamily(id, sp, leafType);

        string veinStyle = family switch
        {
            FamilyAcicularNeedle => "needle",
            FamilyPinnateFern => "pinnate",
            FamilyCordateBullate => "cordate",
            FamilyPeltateCoin or FamilyRenyformVelvet => "peltate",
            FamilyStriateGraminoid => "striate",
            FamilySucculentTranslucent => "succulent",
            FamilyCarnivorousPitcher => "pitcher",
            FamilyFenestrata => "compound",
            FamilyLanceolateWaxy => "leathery",
            _ => leafType switch
            {
                1 => "needle",
                2 => "pinnate",
                3 => "leathery",
                4 => "succulent",
                5 => "slender",
                _ => (sp?.Shape is "cordate" or "peltate" || id is "mooncoin" or "coinrunner") ? "cordate" :
                     (sp?.Shape is "compound" ? "compound" : "pinnate")
            }
        };

        string pool = Godot.FileAccess.FileExists($"res://Textures/LeafPools/{id}/color.res")
            ? id
            : FallbackPoolSpecies(id, leafType, sp);

        bool isVolumetric = family == FamilySucculentTranslucent || leafType == 4 || sp?.Shape is "succulent" or "stone" or "bulb" or "iceplant" || id == "glassfinger";

        float relief = family switch
        {
            FamilyCordateBullate => 0.42f,
            FamilyPinnateFern => 0.36f,
            FamilySucculentTranslucent => 0.14f,
            FamilyAcicularNeedle => 0.38f,
            FamilyStriateGraminoid => 0.30f,
            FamilyFenestrata => 0.34f,
            FamilyPeltateCoin => 0.26f,
            _ => 0.32f
        };

        float striation = family == FamilyStriateGraminoid ? 0.85f : (family == FamilyAcicularNeedle ? 0.50f : (leafType == 5 ? 0.85f : (leafType == 1 ? 0.50f : 0f)));

        if (veinStrength == 0.45f)
        {
            veinStrength = family switch
            {
                FamilyPinnateFern => 0.65f,
                FamilySucculentTranslucent => 0.10f,
                FamilyCordateBullate => 0.45f,
                FamilyStriateGraminoid => 0.28f,
                FamilyAcicularNeedle => 0.42f,
                _ => 0.35f
            };
        }

        float backRoughness = family == FamilySucculentTranslucent ? 0.55f : 0.82f;

        float tissueScale = family switch
        {
            FamilyStriateGraminoid => 1.4f,
            FamilyCordateBullate => 1.2f,
            FamilyPinnateFern => 1.3f,
            FamilyPeltateCoin => 1.0f,
            _ => 1.25f
        };

        float microScale = family switch
        {
            FamilySucculentTranslucent => 0.8f,
            FamilyStriateGraminoid => 1.2f,
            FamilyPinnateFern => 1.1f,
            _ => 1.0f
        };

        float microRelief = family switch
        {
            FamilySucculentTranslucent => 0.014f,
            FamilyCordateBullate => 0.026f,
            FamilyStriateGraminoid => 0.025f,
            _ => 0.020f
        };

        bool isTree = (sp != null && sp.IsTree) || id.Contains("tree") || id.Contains("canopy");
        bool isShrub = (sp != null && sp.IsShrub) || id.Contains("shrub") || id.Contains("brush") || id.Contains("thicket");
        bool isGram = family == FamilyStriateGraminoid || leafType == 5;
        float canopyOcc = isTree ? 0.62f : isShrub ? 0.54f : isGram ? 0.42f : 0.46f;
        float wind = family switch
        {
            FamilySucculentTranslucent => 0.012f,
            FamilyStriateGraminoid => 0.045f,
            FamilyPinnateFern => 0.040f,
            FamilyCordateBullate => 0.032f,
            _ => 0.030f
        };

        var profile = new FloraVisualProfile
        {
            Species = id,
            PoolSpecies = pool,
            MorphologicalFamily = family,
            Enabled = true,
            Volumetric = isVolumetric,
            Veins = veinStyle,
            Top = new[] { top.X, top.Y, top.Z },
            Back = new[] { back.X, back.Y, back.Z },
            Roughness = Mathf.Clamp(0.72f - sheen * 0.22f, 0.42f, 0.85f),
            BackRoughness = backRoughness,
            Transmission = transmission,
            Relief = relief,
            VeinStrength = veinStrength,
            Wind = wind,
            TissueScale = tissueScale,
            CanopyOcclusion = canopyOcc,
            MicroScale = microScale,
            MicroRelief = microRelief,
            Striation = striation,
            RotateTissue = false,
            BarkTint = new[] { barkTint.X, barkTint.Y, barkTint.Z },
            Bark = barkAsset
        };
        profile.ApplyContentLeaf(sp);
        return profile;
    }

    public ShaderMaterial LeafMaterial(bool animated = false)
    {
        var mat = Bridge.Shader("res://Shaders/leaf.gdshader");
        var colorPool = Pool("color");
        mat.SetShaderParameter("tissue_layers", colorPool.GetLayers());
        mat.SetShaderParameter("tissue_color", colorPool);
        mat.SetShaderParameter("tissue_normal", Pool("normal"));
        mat.SetShaderParameter("tissue_physical", Pool("physical"));

        string poolSp = !string.IsNullOrEmpty(PoolSpecies) ? PoolSpecies : Species;
        string veinSp = Godot.FileAccess.FileExists($"res://Textures/LeafPools/{Species}/vein_normal.png") ? Species : poolSp;
        if (!Godot.FileAccess.FileExists($"res://Textures/LeafPools/{veinSp}/vein_normal.png"))
            veinSp = FallbackPoolSpecies(Species, 0);
        if (!Godot.FileAccess.FileExists($"res://Textures/LeafPools/{veinSp}/vein_normal.png"))
            veinSp = "embercrown";

        mat.SetShaderParameter("vein_normal", GD.Load<Texture2D>($"res://Textures/LeafPools/{veinSp}/vein_normal.png"));
        mat.SetShaderParameter("vein_mask", GD.Load<Texture2D>($"res://Textures/LeafPools/{veinSp}/vein_mask.png"));
        // Lanternbrush's legacy recipe predates its blue-green tissue palette. Keep the
        // rest of the recipe (including its pool and relief) while binding that palette.
        var top = Species == "lanternbrush" ? FloraSurfaceProfiles.Leaf(Species).Top : new Vector3(Top[0], Top[1], Top[2]);
        var back = Species == "lanternbrush" ? FloraSurfaceProfiles.Leaf(Species).Back : new Vector3(Back[0], Back[1], Back[2]);
        // Own compact pool (baked from this species' masters, colour kept): texture carries colour.
        bool ownPool = poolSp == Species && colorPool.GetWidth() == 512 && Species != "bannerreed";
        mat.SetShaderParameter("tissue_albedo_mode", ownPool ? 1f : 0f);
        mat.SetShaderParameter("tissue_gain", ownPool ? OwnPoolGain(Species) : 1f);
        // Generated masters are photographic and slightly muted; a modest lift keeps species apart at distance.
        mat.SetShaderParameter("tissue_saturation", ownPool ? 1.25f : 1f);
        mat.SetShaderParameter("top_pigment", top);
        mat.SetShaderParameter("back_pigment", back);
        mat.SetShaderParameter("leaf_roughness", Roughness);
        mat.SetShaderParameter("back_roughness", BackRoughness);
        mat.SetShaderParameter("cuticle_sheen", CuticleSheen >= 0f ? CuticleSheen : Mathf.Clamp((0.72f - Roughness) / 0.22f, 0.05f, 0.85f));
        mat.SetShaderParameter("transmission", Transmission);
        mat.SetShaderParameter("normal_strength", Relief);
        mat.SetShaderParameter("vein_strength", VeinStrength);
        mat.SetShaderParameter("wind_strength", 0f);
        mat.SetShaderParameter("tissue_scale", TissueScale);
        mat.SetShaderParameter("canopy_occlusion", CanopyOcclusion);
        mat.SetShaderParameter("volumetric", Volumetric);
        mat.SetShaderParameter("leaf_variegation", FloraSurfaceProfiles.Variegation(Species));
        mat.SetShaderParameter("leaf_type", FloraSurfaceProfiles.Leaf(Species).Type);
        mat.SetShaderParameter("leaf_pattern", FloraSurfaceProfiles.LeafPattern(Species));
        mat.SetShaderParameter("leaf_class", LeafClass);
        mat.SetShaderParameter("leaf_thickness_mm", new Vector3(ThicknessMm[0], ThicknessMm[1], ThicknessMm[2]));
        mat.SetShaderParameter("leaf_roughness_params", new Vector4(RoughnessParams[0], RoughnessParams[1], RoughnessParams[2], RoughnessParams[3]));
        mat.SetShaderParameter("leaf_transmission_color", new Vector3(TransmissionColor[0], TransmissionColor[1], TransmissionColor[2]));
        mat.SetShaderParameter("leaf_curl_params", new Vector3(CurlParams[0], CurlParams[1], CurlParams[2]));
        mat.SetShaderParameter("farina_strength", Farina);
        mat.SetShaderParameter("leaf_turgor", Turgor);
        mat.SetShaderParameter("tissue_material_f0", SpecularF0);
        if (DiffuseWrap > 0f) mat.SetShaderParameter("tissue_diffuse_wrap", DiffuseWrap);
        ShootCardTextureCache.TryBind(mat, Species);
        return mat;
    }

    // Brightness trim so photographed masters land at plausible foliage albedo. Written per species by
    // build/overhaul/TX/masters2.py from the master's mean linear luminance (dark and pale tissues both stay plausible).
    private static float OwnPoolGain(string id)
    {
        string path = $"res://Textures/LeafPools/{id}/tissue_gain.txt";
        if (Godot.FileAccess.FileExists(path)
            && float.TryParse(Godot.FileAccess.GetFileAsString(path).Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float g))
            return Mathf.Clamp(g, .2f, 1.4f);
        return .5f;
    }

    private Texture2DArray Pool(string kind)
    {
        string poolSp = !string.IsNullOrEmpty(PoolSpecies) ? PoolSpecies : Species;
        string path = $"res://Textures/LeafPools/{poolSp}/{kind}.res";
        if (!Godot.FileAccess.FileExists(path))
            poolSp = FallbackPoolSpecies(Species, 0);
        path = $"res://Textures/LeafPools/{poolSp}/{kind}.res";
        if (!Godot.FileAccess.FileExists(path))
            path = $"res://Textures/LeafPools/embercrown/{kind}.res";
        var pool = GD.Load<Texture2DArray>(path);
        if (pool == null || (pool.GetWidth() != 512 && pool.GetWidth() != 1024 && pool.GetWidth() != 2048) || pool.GetLayers() < 1 || pool.GetLayers() > 4)
            throw new InvalidOperationException($"Invalid leaf pool {path}; rebuild using --flora-bake with a rendering device.");
        return pool;
    }

    public ArrayMesh Compile(MeshData source, ShaderMaterial stem, ShaderMaterial leaf)
    {
        stem.SetShaderParameter("canopy_occlusion", CanopyOcclusion);
        var reviewTransform = ReviewMeshTransform;
        PreparedSplit split;
        if (reviewTransform != null)
        {
            // Review transforms may access native resources and remain on the
            // publishing thread. Never reuse an ordinary source's cached split.
            source = reviewTransform(Species, source);
            var transformed = FloraVisualCompiler.Split(source);
            split = new(transformed.Stem, transformed.Leaf);
        }
        else split = PreparedSplits.GetValue(source, PrepareSplit);
        var result = Bridge.ToArrayMesh(split.Stem, stem);
        using var blade = Bridge.ToArrayMesh(split.Leaf, leaf);
        if (blade.GetSurfaceCount() > 0)
        {
            using var arrays = blade.SurfaceGetArrays(0);
            var flags = (Mesh.ArrayFormat)((int)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)
                | (Mesh.ArrayFormat)((int)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift);
            result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: flags);
            result.SurfaceSetMaterial(result.GetSurfaceCount() - 1, leaf);
        }
        return result;
    }
}
