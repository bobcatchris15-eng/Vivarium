using System;
using Vivarium.Sim.Content;

namespace HerbariumBaker;

public readonly record struct SynthesizedAtlas(
    byte[] AlbedoAlpha,
    byte[] NormalRough,
    byte[] OpticsGrowth,
    float EnvelopeFillRatio);

public static class ShootSynthesizer
{
    private const float SafeUMin = 0.06f;
    private const float SafeUMax = 0.88f;
    private const float SafeVMin = 0.08f;
    private const float SafeVMax = 0.92f;

    private static readonly float[] SrgbToLinLut = BuildSrgbToLinLut();
    private static readonly byte[] LinToSrgbLut = BuildLinToSrgbLut();

    private static float[] BuildSrgbToLinLut()
    {
        var lut = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float c = i / 255.0f;
            lut[i] = c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        }
        return lut;
    }

    private static byte[] BuildLinToSrgbLut()
    {
        const int n = 4096;
        var lut = new byte[n];
        for (int i = 0; i < n; i++)
        {
            float lin = i / (float)(n - 1);
            float srgb = lin <= 0.0031308f ? lin * 12.92f : 1.055f * MathF.Pow(lin, 1.0f / 2.4f) - 0.055f;
            lut[i] = (byte)Math.Clamp((int)MathF.Round(srgb * 255.0f), 0, 255);
        }
        return lut;
    }

    private readonly struct Rgb
    {
        public readonly float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }
        public static Rgb operator +(Rgb a, Rgb b) => new(a.R + b.R, a.G + b.G, a.B + b.B);
        public static Rgb operator *(Rgb a, float s) => new(a.R * s, a.G * s, a.B * s);
        public static Rgb Lerp(Rgb a, Rgb b, float t) => new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    private struct DeterministicRng
    {
        private ulong _s;
        public DeterministicRng(uint seed)
        {
            _s = seed == 0 ? 0x9E3779B97F4A7C15UL : (ulong)seed * 0x9E3779B97F4A7C15UL;
            NextU64();
        }
        public ulong NextU64()
        {
            ulong z = (_s += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        public float NextFloat() => (NextU64() >> 40) * (1.0f / (1 << 24));
        public float Range(float min, float max) => min + (max - min) * NextFloat();
    }

    private enum LeafStyle : byte
    {
        Broad = 0,
        Serrated = 1,
        Lobed = 2,
        CompoundLeaflet = 3,
        FernPinna = 4,
        Needle = 5,
        Blade = 6,
        CordatePad = 7,
        Sagittate = 8,
        Obcordate = 9,
        Lanceolate = 10,
        LorateStrap = 11,
    }

    private sealed class SpeciesPalette
    {
        public Rgb LeafTop;
        public Rgb LeafTip;
        public Rgb LeafVein;
        public Rgb MarginTint;
        public Rgb StemColor;
        public float FrontRoughness;
        public float BackRoughness;
        public float VeinRoughness;
        public float StemRoughness;
        public float BaseOpticalTau;
        public float MidribOpticalTau;
        public float Farina;
        public float MarginBlush;
        public bool IsOpposite;
        public bool IsCompound;
        public bool IsLacyCompound;
        public bool OmitHeavyStem;
        public bool HasChevron;
        public bool HasCordateSinus;
        public int VenationClass;
        public float Serration;
        public float SerrationFreq;
        public float BasalLobeLength;
        public float TipNotchDepth;
        public float[]? WidthProfile;
        public MasterTexture? Master;
    }

    private sealed class SupersampledCanvas
    {
        public readonly int S;
        public readonly float[] Depth;
        public readonly float[] Cov;
        public readonly float[] AlbR, AlbG, AlbB;
        public readonly float[] NormX, NormY, NormZ;
        public readonly float[] Rough;
        public readonly float[] TauGrow;
        public readonly float[] OptTau;
        public readonly float[] Flex;
        public readonly ushort[] OrganId;
        public readonly float[] Ao;

        public SupersampledCanvas(int s)
        {
            S = s;
            int n = s * s;
            Depth = new float[n];
            Cov = new float[n];
            AlbR = new float[n];
            AlbG = new float[n];
            AlbB = new float[n];
            NormX = new float[n];
            NormY = new float[n];
            NormZ = new float[n];
            Rough = new float[n];
            TauGrow = new float[n];
            OptTau = new float[n];
            Flex = new float[n];
            OrganId = new ushort[n];
            Ao = new float[n];
            Array.Fill(Depth, -1e6f);
            Array.Fill(NormZ, 1.0f);
            Array.Fill(Ao, 1.0f);
        }
    }

    public static SynthesizedAtlas Synthesize(
        FloraSpeciesDef sp,
        ShootFamily family,
        int targetSize,
        uint seed,
        SpeciesMorphologyHint? hint,
        MasterTexture? master)
    {
        var pal = BuildPalette(sp, family, hint, master);
        return SynthesizePackedGrid(targetSize, seed, (canvas, qSeed) =>
        {
            var rng = new DeterministicRng(qSeed);
            switch (family)
            {
                case ShootFamily.Conifer:
                    RenderConifer(canvas, sp, pal, ref rng);
                    break;
                case ShootFamily.Frond:
                    RenderFrond(canvas, sp, pal, ref rng);
                    break;
                case ShootFamily.Rosette:
                    RenderRosette(canvas, sp, pal, ref rng);
                    break;
                case ShootFamily.Tussock:
                    RenderTussock(canvas, sp, pal, ref rng);
                    break;
                default:
                    RenderBroadleafShoot(canvas, sp, pal, ref rng);
                    break;
            }
        });
    }

    public static SynthesizedAtlas SynthesizeInflorescence(
        FloraSpeciesDef sp,
        int targetSize,
        uint seed,
        SpeciesMorphologyHint? hint)
    {
        var pal = BuildPalette(sp, ShootFamily.Tussock, hint, null);
        return SynthesizePackedGrid(targetSize, seed, (canvas, qSeed) =>
        {
            var rng = new DeterministicRng(qSeed);
            RenderInflorescence(canvas, sp, pal, ref rng);
        });
    }

    private static SynthesizedAtlas SynthesizePackedGrid(
        int targetSize,
        uint seed,
        Action<SupersampledCanvas, uint> renderTile)
    {
        if (targetSize < 1024)
        {
            var canvas = new SupersampledCanvas(targetSize * 2);
            renderTile(canvas, seed);
            ComputeHorizonAoAndBentNormals(canvas);
            return FinalizeAndPack(canvas, targetSize);
        }

        int quadSize = targetSize / 2;
        int totalBytes = targetSize * targetSize * 4;
        byte[] outAlb = new byte[totalBytes];
        byte[] outNrm = new byte[totalBytes];
        byte[] outOpt = new byte[totalBytes];
        float sumFill = 0f;

        for (int q = 0; q < 4; q++)
        {
            uint qSeed = seed ^ ((uint)q * 0x9E3779B9u);
            var canvas = new SupersampledCanvas(quadSize * 2);
            renderTile(canvas, qSeed);
            ComputeHorizonAoAndBentNormals(canvas);
            var tile = FinalizeAndPack(canvas, quadSize);
            sumFill += tile.EnvelopeFillRatio;

            int qx = (q & 1) * quadSize;
            int qy = (q >> 1) * quadSize;
            int rowBytes = quadSize * 4;
            for (int y = 0; y < quadSize; y++)
            {
                int srcOff = y * rowBytes;
                int dstOff = ((qy + y) * targetSize + qx) * 4;
                Buffer.BlockCopy(tile.AlbedoAlpha, srcOff, outAlb, dstOff, rowBytes);
                Buffer.BlockCopy(tile.NormalRough, srcOff, outNrm, dstOff, rowBytes);
                Buffer.BlockCopy(tile.OpticsGrowth, srcOff, outOpt, dstOff, rowBytes);
            }
        }

        return new SynthesizedAtlas(outAlb, outNrm, outOpt, sumFill * 0.25f);
    }

    // -------------------------------------------------------------------------
    // Calibrated Linear Reflectance & Bark Targets (matched to FloraSurfaceProfiles)
    // -------------------------------------------------------------------------
    private static (Rgb Top, Rgb Back, float Sheen, float Trans, bool PaleVeins) CalibratedLeafTarget(string id) => id switch
    {
        "embercrown" => (new(.055f, .145f, .032f), new(.090f, .185f, .055f), .40f, .24f, false),
        "lanternbrush" => (new(.050f, .125f, .085f), new(.085f, .185f, .105f), .35f, .25f, false),
        "shadebell" => (new(.028f, .092f, .045f), new(.072f, .165f, .085f), .32f, .22f, false),
        "clinglace" => (new(.035f, .125f, .044f), new(.095f, .165f, .075f), .44f, .23f, false),
        "spiralvine" => (new(.050f, .148f, .048f), new(.140f, .190f, .080f), .48f, .28f, false),
        "fenhook" => (new(.048f, .135f, .075f), new(.105f, .175f, .095f), .48f, .18f, false),
        "veilfern" => (new(.035f, .142f, .052f), new(.095f, .175f, .072f), .18f, .42f, false),
        "frosttussock" => (new(.105f, .152f, .135f), new(.155f, .180f, .150f), .16f, .22f, false),
        "glassrush" => (new(.058f, .165f, .048f), new(.085f, .190f, .062f), .38f, .22f, false),
        "ringreed" => (new(.045f, .150f, .054f), new(.075f, .175f, .068f), .28f, .22f, false),
        "brooklace" => (new(.035f, .152f, .038f), new(.070f, .185f, .050f), .46f, .28f, false),
        "mirrorleaf" => (new(.042f, .115f, .040f), new(.115f, .152f, .068f), .54f, .20f, true),
        "mooncoin" => (new(.102f, .126f, .110f), new(.185f, .198f, .175f), .14f, .06f, false),
        "coinrunner" => (new(.048f, .162f, .044f), new(.115f, .188f, .075f), .24f, .20f, false),
        "trifold" => (new(.068f, .145f, .052f), new(.120f, .175f, .078f), .20f, .32f, true),
        "prismstar" => (new(.052f, .155f, .050f), new(.082f, .190f, .065f), .27f, .32f, false),
        "streamribbon" => (new(.042f, .150f, .048f), new(.078f, .195f, .062f), .42f, .46f, false),
        "fencomb" => (new(.052f, .135f, .056f), new(.115f, .170f, .080f), .34f, .42f, false),
        "veilblade" => (new(.048f, .165f, .052f), new(.075f, .195f, .060f), .30f, .34f, false),
        "kinkcane" => (new(.052f, .168f, .040f), new(.078f, .195f, .055f), .30f, .32f, false),
        "hookthicket" => (new(.028f, .088f, .048f), new(.082f, .118f, .098f), .22f, .32f, false),
        "plumegrass" => (new(.080f, .112f, .064f), new(.125f, .142f, .088f), .10f, .28f, false),
        "vaultfern" => (new(.030f, .065f, .044f), new(.056f, .088f, .058f), .26f, .12f, false),
        "moonfern" => (new(.032f, .096f, .085f), new(.072f, .140f, .125f), .18f, .34f, false),
        "glowbriar" => (new(.028f, .088f, .068f), new(.062f, .132f, .105f), .28f, .22f, false),
        "rainshield" => (new(.028f, .105f, .065f), new(.065f, .150f, .095f), .48f, .24f, true),
        "cragparasol" => (new(.095f, .115f, .035f), new(.140f, .155f, .062f), .24f, .14f, false),
        "hollowcrown" => (new(.028f, .065f, .027f), new(.065f, .105f, .046f), .28f, .18f, false),
        "lacemantle" => (new(.034f, .104f, .055f), new(.074f, .145f, .080f), .26f, .28f, false),
        "splitcrown" => (new(.036f, .098f, .035f), new(.082f, .142f, .062f), .24f, .25f, false),
        "blackneedle" => (new(.036f, .078f, .034f), new(.165f, .185f, .150f), .14f, .14f, false),
        "coalspike" => (new(.035f, .095f, .045f), new(.075f, .130f, .072f), .22f, .18f, false),
        "lanternsedge" => (new(.038f, .105f, .058f), new(.082f, .148f, .095f), .24f, .22f, false),
        "silverweed" => (new(.030f, .088f, .062f), new(.095f, .145f, .120f), .30f, .38f, false),
        "glasslily" => (new(.028f, .082f, .060f), new(.095f, .128f, .085f), .54f, .18f, true),
        "tankbloom" => (new(.038f, .096f, .048f), new(.090f, .135f, .075f), .38f, .18f, false),
        "tidebell" => (new(.038f, .098f, .075f), new(.088f, .145f, .110f), .42f, .20f, false),
        "swanfrond" => (new(.050f, .136f, .028f), new(.115f, .185f, .082f), .18f, .42f, false),
        "sceptrefern" => (new(.034f, .120f, .042f), new(.105f, .180f, .082f), .16f, .38f, false),
        "emberbracken" => (new(.115f, .118f, .022f), new(.165f, .172f, .052f), .18f, .36f, false),
        "mirrorstrap_fern" => (new(.040f, .105f, .034f), new(.088f, .162f, .065f), .56f, .20f, true),
        "quillsedge" => (new(.062f, .125f, .038f), new(.125f, .175f, .065f), .28f, .30f, false),
        "cloudtuft" => (new(.095f, .132f, .052f), new(.115f, .145f, .065f), .22f, .26f, false),
        "duskbristle" => (new(.058f, .098f, .036f), new(.110f, .148f, .075f), .24f, .24f, false),
        "bannerreed" => (new(.054f, .118f, .034f), new(.120f, .175f, .065f), .30f, .32f, false),
        "ashwire" => (new(.112f, .148f, .165f), new(.165f, .190f, .185f), .16f, .22f, false),
        "sootband" => (new(.050f, .102f, .038f), new(.102f, .160f, .070f), .26f, .28f, false),
        "starveil" => (new(.028f, .092f, .026f), new(.065f, .125f, .052f), .20f, .33f, false),
        "butterglint" => (new(.046f, .120f, .026f), new(.088f, .155f, .052f), .34f, .28f, false),
        "cinderberry" => (new(.030f, .102f, .026f), new(.068f, .138f, .050f), .18f, .34f, false),
        "mistviolet" => (new(.032f, .102f, .038f), new(.075f, .140f, .068f), .28f, .24f, false),
        "hushclover" => (new(.036f, .096f, .032f), new(.078f, .138f, .058f), .20f, .36f, true),
        "hallowsting" => (new(.025f, .092f, .024f), new(.095f, .175f, .070f), .26f, .24f, false),
        "burlmantle" => (new(.048f, .112f, .042f), new(.095f, .148f, .072f), .14f, .22f, false),
        "heddlelace" => (new(.046f, .120f, .040f), new(.088f, .158f, .068f), .30f, .27f, false),
        "fenfoam" => (new(.052f, .112f, .032f), new(.095f, .155f, .058f), .32f, .26f, false),
        "marshkettle" => (new(.030f, .102f, .028f), new(.072f, .140f, .055f), .38f, .29f, false),
        "widowspire" => (new(.050f, .110f, .032f), new(.090f, .152f, .058f), .28f, .25f, false),
        "deepquill" => (new(.024f, .092f, .048f), new(.060f, .150f, .082f), .40f, .40f, false),
        "pondstars" => (new(.046f, .120f, .040f), new(.115f, .175f, .092f), .38f, .36f, false),
        "bogfringe" => (new(.046f, .120f, .040f), new(.088f, .158f, .068f), .24f, .35f, false),
        "burrflag" => (new(.052f, .110f, .030f), new(.120f, .152f, .050f), .25f, .36f, false),
        "paddlerib" => (new(.046f, .118f, .044f), new(.088f, .156f, .072f), .36f, .33f, true),
        "barbarrow" => (new(.046f, .120f, .040f), new(.088f, .158f, .068f), .42f, .34f, false),
        "shadewrap" => (new(.028f, .084f, .028f), new(.080f, .135f, .058f), .44f, .24f, false),
        "bitterbine" => (new(.068f, .128f, .026f), new(.112f, .165f, .052f), .40f, .25f, false),
        "trumpetbind" => (new(.046f, .118f, .038f), new(.088f, .156f, .065f), .38f, .26f, false),
        "miremyrtle" => (new(.052f, .135f, .068f), new(.092f, .175f, .095f), .30f, .34f, false),
        "nutglade" => (new(.056f, .152f, .044f), new(.102f, .192f, .072f), .28f, .36f, false),
        "thornmantle" => (new(.044f, .128f, .040f), new(.088f, .168f, .068f), .36f, .32f, false),
        "greywatch" => (new(.062f, .138f, .135f), new(.095f, .168f, .162f), .26f, .28f, false),
        "silverfelt" => (new(.142f, .185f, .148f), new(.175f, .210f, .175f), .12f, .36f, false),
        "moonbark" => (new(.064f, .152f, .050f), new(.108f, .192f, .080f), .32f, .35f, false),
        "shiverleaf" => (new(.062f, .155f, .054f), new(.110f, .195f, .085f), .38f, .36f, false),
        "fenforge" => (new(.044f, .122f, .042f), new(.085f, .162f, .072f), .30f, .32f, false),
        "banksorrow" => (new(.060f, .140f, .072f), new(.098f, .178f, .102f), .28f, .38f, false),
        "mirespire" => (new(.046f, .118f, .040f), new(.085f, .158f, .068f), .24f, .30f, false),
        "witchberry" => (new(.048f, .125f, .046f), new(.088f, .165f, .075f), .32f, .32f, false),
        "siltstars" => (new(.038f, .105f, .046f), new(.078f, .142f, .068f), .48f, .34f, false),
        "starbulb" => (new(.048f, .128f, .048f), new(.092f, .168f, .075f), .28f, .28f, false),
        "marrowbloom" => (new(.045f, .115f, .038f), new(.085f, .152f, .064f), .30f, .26f, false),
        _ => (new(.045f, .125f, .040f), new(.088f, .165f, .065f), .30f, .28f, false),
    };

    private static Rgb CalibratedBarkTarget(string id, Rgb leafTop, bool woodyOrConifer) => id switch
    {
        "moonbark" => new Rgb(0.21f, 0.20f, 0.18f),
        "shiverleaf" => new Rgb(0.15f, 0.15f, 0.12f),
        "splitcrown" => new Rgb(0.16f, 0.16f, 0.13f),
        "cragparasol" => new Rgb(0.13f, 0.12f, 0.11f),
        "rainshield" => new Rgb(0.14f, 0.13f, 0.09f),
        "embercrown" => new Rgb(0.10f, 0.075f, 0.060f),
        "lanternbrush" => new Rgb(0.13f, 0.055f, 0.060f),
        "fenforge" => new Rgb(0.036f, 0.032f, 0.028f),
        "hollowcrown" => new Rgb(0.065f, 0.050f, 0.038f),
        "banksorrow" => new Rgb(0.080f, 0.070f, 0.048f),
        "witchberry" => new Rgb(0.068f, 0.055f, 0.058f),
        "lacemantle" => new Rgb(0.085f, 0.074f, 0.065f),
        "mirespire" => new Rgb(0.062f, 0.036f, 0.024f),
        "greywatch" => new Rgb(0.105f, 0.102f, 0.105f),
        "silverfelt" => new Rgb(0.075f, 0.060f, 0.050f),
        "miremyrtle" => new Rgb(0.078f, 0.052f, 0.042f),
        "nutglade" => new Rgb(0.088f, 0.070f, 0.060f),
        "thornmantle" => new Rgb(0.052f, 0.044f, 0.038f),
        "hookthicket" => new Rgb(0.105f, 0.082f, 0.062f),
        "kinkcane" => new Rgb(0.075f, 0.105f, 0.048f),
        "glowbriar" => new Rgb(0.088f, 0.098f, 0.080f),
        "shadebell" => new Rgb(0.100f, 0.090f, 0.078f),
        "clinglace" => new Rgb(0.085f, 0.095f, 0.062f),
        "spiralvine" => new Rgb(0.095f, 0.082f, 0.060f),
        "shadewrap" => new Rgb(0.072f, 0.078f, 0.058f),
        "bitterbine" => new Rgb(0.110f, 0.100f, 0.072f),
        "trumpetbind" => new Rgb(0.105f, 0.088f, 0.072f),
        "fenhook" => new Rgb(0.058f, 0.085f, 0.055f),
        "vaultfern" => new Rgb(0.055f, 0.060f, 0.055f),
        "emberbracken" => new Rgb(0.075f, 0.048f, 0.032f),
        "sootband" or "ringreed" => new Rgb(0.048f, 0.115f, 0.048f),
        _ when woodyOrConifer => new Rgb(0.090f, 0.068f, 0.048f),
        _ => ClampFoliage(Rgb.Lerp(leafTop, new Rgb(0.06f, 0.11f, 0.035f), 0.45f) * 0.88f, 0.25f),
    };

    private static SpeciesPalette BuildPalette(
        FloraSpeciesDef sp,
        ShootFamily family,
        SpeciesMorphologyHint? hint,
        MasterTexture? master)
    {
        var (calTop, calBack, calSheen, calTrans, paleVeins) = CalibratedLeafTarget(sp.Id);

        Rgb leafTop = calTop;
        if (sp.Leaf != null)
        {
            // Gentle PROSPECT chlorophyll/carotenoid tuning around the calibrated profile
            float cabNorm = Math.Clamp((float)(sp.Leaf.Cab - 36.0) / 30.0f, -0.35f, 0.35f);
            float carNorm = Math.Clamp((float)(sp.Leaf.Car - 8.5) / 8.0f, -0.25f, 0.35f);
            leafTop = new Rgb(
                leafTop.R * (1.0f - 0.16f * cabNorm + 0.18f * carNorm),
                leafTop.G * (1.0f - 0.12f * cabNorm + 0.06f * carNorm),
                leafTop.B * (1.0f - 0.18f * cabNorm - 0.10f * carNorm));
        }

        leafTop = ClampFoliage(leafTop, 0.26f);

        // Natural young-flush / tip shift (NEVER pull flower sp.Color2!)
        bool isAnthocyaninTip = sp.Id is "emberbracken" or "embercrown" or "tankbloom" or "hookthicket" or "witchberry" or "fenforge";
        Rgb warmFlush = new(leafTop.R * 1.24f + 0.012f, leafTop.G * 1.16f + 0.014f, leafTop.B * 0.85f);
        Rgb leafTip = isAnthocyaninTip
            ? ClampFoliage(Rgb.Lerp(leafTop, new Rgb(0.16f, 0.075f, 0.028f), 0.36f), 0.26f)
            : ClampFoliage(Rgb.Lerp(leafTop, warmFlush, 0.48f), 0.28f);

        Rgb leafVein = paleVeins
            ? ClampFoliage(Rgb.Lerp(leafTop, calBack, 0.55f) + new Rgb(0.014f, 0.018f, 0.008f), 0.26f)
            : ClampFoliage(leafTop * 0.86f + new Rgb(0.004f, 0.008f, 0.002f), 0.22f);

        Rgb marginTint = isAnthocyaninTip
            ? ClampFoliage(Rgb.Lerp(leafTop, new Rgb(0.18f, 0.048f, 0.022f), 0.48f), 0.24f)
            : ClampFoliage(Rgb.Lerp(leafTop, leafTip, 0.55f), 0.26f);

        bool woodyOrConifer = sp.Woody != null || family == ShootFamily.Conifer;
        Rgb stemColor = CalibratedBarkTarget(sp.Id, leafTop, woodyOrConifer);

        float frontRough = (float)(sp.Leaf?.FrontRoughness ?? Math.Clamp(0.68f - calSheen * 0.65f, 0.18f, 0.88f));
        if (sp.Id is "mirrorleaf" or "mirrorstrap_fern" or "glasslily" or "rainshield" or "brooklace" or "siltstars" or "fenhook" or "streamribbon")
            frontRough = Math.Min(frontRough, 0.28f);
        else if (sp.Id is "silverfelt" or "burlmantle" or "mooncoin" or "frosttussock" or "ashwire")
            frontRough = Math.Max(frontRough, 0.78f);

        float backRough = (float)(sp.Leaf?.BackRoughness ?? Math.Clamp(frontRough + 0.18f, 0.35f, 0.94f));
        float veinRough = (float)(sp.Leaf?.VeinRoughness ?? Math.Clamp(frontRough + 0.08f, 0.26f, 0.90f));
        float farina = (float)(sp.Leaf?.Farina ?? (sp.Id is "silverfelt" or "ashwire" or "frosttussock" or "mooncoin" or "greywatch" ? 0.38 : 0.0));

        if (farina > 0.05f)
        {
            Rgb farinaTint = new(0.14f, 0.165f, 0.155f);
            leafTop = Rgb.Lerp(leafTop, farinaTint, farina * 0.28f);
            leafTip = Rgb.Lerp(leafTip, farinaTint, farina * 0.32f);
        }

        // Strict leaf optical thickness <= 0.76 (leaving >= 0.92 exclusively for painted stems/twigs)
        float trans = (float)(sp.Leaf?.TransmissionStrength ?? calTrans);
        float thickMm = (float)(sp.Leaf?.LaminaThicknessMm ?? 0.20);
        float baseTau = Math.Clamp(0.20f + 0.34f * (1.0f - trans) + 0.14f * Math.Clamp(thickMm / 1.4f, 0f, 1f), 0.18f, 0.62f);
        float midribTau = Math.Clamp(baseTau + 0.16f, 0.36f, 0.76f);

        bool isCompound = hint?.HasCompoundLeaflets == true
            || sp.Id is "witchberry" or "embercrown" or "splitcrown" or "fenforge" or "glowbriar" or "lacemantle" or "fenfoam" or "heddlelace" or "cinderberry" or "trifold" or "hushclover" or "bogfringe";

        bool isOpposite = sp.Id is "tidebell" or "hallowsting" or "trumpetbind" or "glowbriar" or "lanternbrush" or "shadebell" or "bitterbine";

        bool omitHeavyStem = sp.Id is "emberbracken" or "swanfrond" or "sceptrefern" or "deepquill" or "fencomb" or "brooklace";

        int venClass = hint?.VenationClass ?? (family == ShootFamily.Tussock ? 2 : family == ShootFamily.Rosette && sp.Id is "glasslily" or "mirrorleaf" or "marshkettle" or "mistviolet" or "rainshield" ? 1 : 0);

        float[]? normalizedProfile = null;
        if (hint?.LeafWidthProfile is { Length: >= 3 } rawProf)
        {
            float peak = 0f;
            foreach (float v in rawProf)
                if (v > peak) peak = v;
            if (peak > 1e-4f)
            {
                normalizedProfile = new float[rawProf.Length];
                for (int i = 0; i < rawProf.Length; i++)
                    normalizedProfile[i] = rawProf[i] / peak;
            }
        }

        return new SpeciesPalette
        {
            LeafTop = leafTop,
            LeafTip = leafTip,
            LeafVein = leafVein,
            MarginTint = marginTint,
            StemColor = stemColor,
            FrontRoughness = Math.Clamp(frontRough, 0.18f, 0.94f),
            BackRoughness = Math.Clamp(backRough, 0.25f, 0.96f),
            VeinRoughness = Math.Clamp(veinRough, 0.22f, 0.95f),
            StemRoughness = woodyOrConifer ? 0.84f : 0.66f,
            BaseOpticalTau = baseTau,
            MidribOpticalTau = midribTau,
            Farina = farina,
            MarginBlush = isAnthocyaninTip ? 0.38f : 0.10f,
            IsOpposite = isOpposite,
            IsCompound = isCompound,
            IsLacyCompound = sp.Id is "lacemantle" or "fenfoam" or "heddlelace",
            OmitHeavyStem = omitHeavyStem,
            HasChevron = sp.Id is "trifold" or "hushclover",
            HasCordateSinus = sp.Id is "glasslily" or "mirrorleaf" or "marshkettle" or "mistviolet",
            VenationClass = venClass,
            Serration = hint?.Serration ?? (sp.Id is "hallowsting" or "blackneedle" or "thornmantle" or "nutglade" or "embercrown" or "hookthicket" or "cinderberry" ? 0.15f : 0f),
            SerrationFreq = hint?.SerrationFreq ?? (sp.Id == "blackneedle" ? 5f : 8f),
            BasalLobeLength = hint?.BasalLobeLength ?? (sp.Id == "barbarrow" ? 0.42f : 0f),
            TipNotchDepth = hint?.TipNotchDepth ?? (sp.Id is "trifold" or "hushclover" ? 0.13f : 0f),
            WidthProfile = normalizedProfile,
            Master = master,
        };
    }

    // -------------------------------------------------------------------------
    // Family 1: Broadleaf Shoot (woody twigs, compound leaves, forbs, climbers)
    // -------------------------------------------------------------------------
    private static void RenderBroadleafShoot(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // Special single-organ & small-cluster broadleaf identities
        if (sp.Id == "barbarrow")
        {
            RenderSagittateArrowhead(c, pal, ref rng);
            return;
        }
        if (sp.Id is "trifold" or "cinderberry" or "hushclover" or "bogfringe")
        {
            RenderTrifoliateCluster(c, sp, pal, ref rng);
            return;
        }
        if (sp.Id == "starveil")
        {
            RenderPalmateLeaf(c, pal, ref rng);
            return;
        }
        if (sp.Id is "coinrunner" or "mooncoin")
        {
            RenderCoinStolon(c, pal, ref rng);
            return;
        }

        float curveAmp = rng.Range(-0.038f, 0.038f);
        float curveFreq = rng.Range(1.25f, 1.95f);
        float curvePhase = rng.Range(0f, MathF.Tau);
        float zigAmp = sp.Woody != null ? 0.011f : 0.007f;

        (float u, float v, float z) StemPos(float t)
        {
            float u = 0.070f + t * 0.610f; // 0.070..0.680 leaving safe terminal margin
            float sCurve = curveAmp * MathF.Sin(t * MathF.PI * curveFreq + curvePhase) * (0.35f + 0.65f * t);
            float zig = zigAmp * MathF.Sin(t * MathF.PI * 7.0f) * MathF.Sin(t * MathF.PI);
            float v = 0.50f + sCurve + zig;
            float z = 0.026f + 0.018f * MathF.Sin(t * MathF.PI * 0.9f);
            return (u, v, z);
        }

        if (pal.OmitHeavyStem)
        {
            Rgb slimGreen = Rgb.Lerp(pal.LeafTop, pal.StemColor, 0.30f);
            DrawSpineCurve(c, StemPos, 0.0024f, 0.0010f, 0.01f, 0.22f, slimGreen, pal.FrontRoughness, 0.92f, 0, 48);
        }
        else
        {
            DrawSpineCurve(c, StemPos, 0.0056f, 0.0020f, 0.01f, 0.22f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 56);
        }

        bool lobed = sp.Id is "hollowcrown" or "shadewrap";
        bool narrowWillow = sp.Id is "banksorrow" or "widowspire" or "spiralvine";
        bool orbicular = sp.Id is "brooklace" or "clinglace";
        LeafStyle style = lobed ? LeafStyle.Lobed
            : narrowWillow ? LeafStyle.Lanceolate
            : orbicular ? LeafStyle.CordatePad
            : pal.IsLacyCompound ? LeafStyle.Lobed
            : pal.IsCompound ? LeafStyle.CompoundLeaflet
            : pal.Serration > 0.02f ? LeafStyle.Serrated
            : LeafStyle.Broad;

        ushort organId = 1;

        if (pal.IsCompound)
        {
            int nodeCount = pal.IsLacyCompound ? 5 : 4;
            for (int i = 0; i < nodeCount; i++)
            {
                float nt = 0.12f + 0.74f * (i / (float)(nodeCount - 1));
                var (su, sv, sz) = StemPos(nt);
                float side = (i % 2 == 0) ? 1f : -1f;
                float rachisYaw = side * rng.Range(0.76f, 1.06f) + rng.Range(-0.08f, 0.08f);
                float rachisLen = rng.Range(0.14f, 0.19f) * (1.04f - 0.22f * nt);
                float baseTau = 0.14f + nt * 0.44f;

                DrawAxillaryBud(c, su, sv, sz - 0.002f, rachisYaw * 0.5f, 0.008f, baseTau * 0.85f, pal.StemColor, pal.StemRoughness, 0.94f, organId);

                float rEndU = su + MathF.Cos(rachisYaw) * rachisLen;
                float rEndV = sv + MathF.Sin(rachisYaw) * rachisLen;
                float rEndZ = sz + rng.Range(0.008f, 0.024f);
                DrawStraightPetiole(c, su, sv, sz, rEndU, rEndV, rEndZ, 0.0032f, 0.0016f, baseTau, baseTau + 0.05f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

                int pairs = 2;
                for (int p = 0; p < pairs; p++)
                {
                    float pt = 0.34f + 0.50f * p;
                    float pu = su + (rEndU - su) * pt;
                    float pv = sv + (rEndV - sv) * pt;
                    float pz = sz + (rEndZ - sz) * pt;
                    for (int ls = -1; ls <= 1; ls += 2)
                    {
                        float yaw = rachisYaw + ls * rng.Range(0.72f, 0.96f);
                        float len = rng.Range(0.082f, 0.115f) * (0.90f + 0.14f * (1 - p));
                        float hw = len * (pal.IsLacyCompound ? rng.Range(0.28f, 0.36f) : rng.Range(0.32f, 0.40f));
                        DrawLeaf3D(c, pu, pv, pz + ls * 0.005f + p * 0.004f, yaw, len, hw,
                            rng.Range(-0.24f, 0.32f), rng.Range(-0.34f, 0.34f), rng.Range(0.06f, 0.18f),
                            baseTau + 0.04f + pt * 0.06f, 0.18f, style, pal, organId++, ref rng);
                    }
                }
                float tLen = rng.Range(0.095f, 0.125f);
                float tHw = tLen * (pal.IsLacyCompound ? 0.34f : 0.38f);
                DrawLeaf3D(c, rEndU, rEndV, rEndZ + 0.007f, rachisYaw + rng.Range(-0.08f, 0.08f), tLen, tHw,
                    rng.Range(-0.20f, 0.28f), rng.Range(-0.26f, 0.26f), 0.10f,
                    baseTau + 0.09f, 0.18f, style, pal, organId++, ref rng);
            }
        }
        else if (pal.IsOpposite)
        {
            int nodeCount = rng.NextFloat() > 0.5f ? 5 : 6;
            for (int i = 0; i < nodeCount; i++)
            {
                float nt = 0.12f + 0.82f * (i / (float)(nodeCount - 1));
                var (su, sv, sz) = StemPos(nt);
                float baseTau = 0.14f + nt * 0.46f;
                float sizeEnv = 0.84f + 0.26f * MathF.Sin(MathF.PI * (0.16f + 0.72f * nt));

                for (int side = -1; side <= 1; side += 2)
                {
                    float yaw = side * rng.Range(0.68f, 1.08f) + rng.Range(-0.10f, 0.10f);
                    float petLen = rng.Range(0.028f, 0.046f);
                    float bu = su + MathF.Cos(yaw) * petLen;
                    float bv = sv + MathF.Sin(yaw) * petLen;
                    float bz = sz + rng.Range(-0.006f, 0.014f);
                    DrawStraightPetiole(c, su, sv, sz - 0.002f, bu, bv, bz - 0.002f, 0.0026f, 0.0014f, baseTau, baseTau + 0.04f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

                    float len = rng.Range(0.140f, 0.198f) * sizeEnv;
                    float hw = len * (narrowWillow ? rng.Range(0.17f, 0.22f) : lobed ? rng.Range(0.38f, 0.46f) : rng.Range(0.28f, 0.36f));
                    DrawLeaf3D(c, bu, bv, bz + side * 0.004f + i * 0.007f, yaw, len, hw,
                        rng.Range(-0.22f, 0.28f), rng.Range(-0.34f, 0.34f), rng.Range(0.08f, 0.20f),
                        baseTau + 0.03f, 0.20f, style, pal, organId++, ref rng);
                }
            }
        }
        else
        {
            int nodeCount = narrowWillow ? (rng.NextFloat() > 0.5f ? 10 : 12) : (rng.NextFloat() > 0.5f ? 8 : 9);
            for (int i = 0; i < nodeCount; i++)
            {
                float nt = 0.10f + 0.86f * (i / (float)(nodeCount - 1));
                var (su, sv, sz) = StemPos(nt);
                float side = (i % 2 == 0) ? 1f : -1f;
                float yaw = side * rng.Range(0.66f, 1.12f) + rng.Range(-0.12f, 0.12f);
                float baseTau = 0.14f + nt * 0.46f;
                float sizeEnv = 0.84f + 0.26f * MathF.Sin(MathF.PI * (0.14f + 0.76f * nt));

                float petLen = sp.Id == "shiverleaf" ? rng.Range(0.048f, 0.072f) : rng.Range(0.026f, 0.048f);
                float bu = su + MathF.Cos(yaw) * petLen;
                float bv = sv + MathF.Sin(yaw) * petLen;
                float bz = sz + (i % 2 == 0 ? 0.004f : -0.004f) + i * 0.005f;
                DrawStraightPetiole(c, su, sv, sz - 0.002f, bu, bv, bz - 0.002f, 0.0025f, 0.0014f, baseTau, baseTau + 0.04f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

                float len = rng.Range(0.145f, 0.210f) * sizeEnv;
                float hw = len * (orbicular ? rng.Range(0.40f, 0.48f)
                    : narrowWillow ? rng.Range(0.17f, 0.22f)
                    : lobed ? rng.Range(0.38f, 0.46f)
                    : rng.Range(0.28f, 0.36f));
                DrawLeaf3D(c, bu, bv, bz, yaw, len, hw,
                    rng.Range(-0.22f, 0.30f), rng.Range(-0.36f, 0.36f), rng.Range(0.08f, 0.20f),
                    baseTau + 0.03f, 0.20f, style, pal, organId++, ref rng);
            }
        }

        // Terminal vegetative leaves + small vegetative apical bud (NO cartoon flowers/berries!)
        var (tu, tv, tz) = StemPos(0.98f);
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            float tLen = rng.Range(0.11f, 0.14f);
            float tHw = tLen * (narrowWillow ? 0.19f : pal.IsLacyCompound ? 0.32f : 0.34f);
            DrawLeaf3D(c, tu, tv, tz + 0.060f + (sgn > 0 ? 0.007f : 0f), sgn * rng.Range(0.28f, 0.50f), tLen, tHw,
                0.03f, sgn * 0.08f, 0.09f, 0.66f, 0.20f, style, pal, organId++, ref rng);
        }
        DrawAxillaryBud(c, tu + 0.005f, tv, tz + 0.068f, 0.0f, 0.013f, 0.74f, pal.LeafTip, pal.FrontRoughness, 0.92f, organId++);
    }

    private static void RenderSagittateArrowhead(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float petCurve = rng.Range(-0.025f, 0.025f);
        (float u, float v, float z) PetPos(float t) =>
            (0.065f + t * 0.215f, 0.50f + petCurve * MathF.Sin(t * MathF.PI), 0.020f + 0.010f * t);

        DrawSpineCurve(c, PetPos, 0.0070f, 0.0042f, 0.02f, 0.16f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 24);
        var (bu, bv, bz) = PetPos(1.0f);
        DrawLeaf3D(c, bu, bv, bz + 0.006f, rng.Range(-0.06f, 0.06f), rng.Range(0.54f, 0.58f), rng.Range(0.24f, 0.28f),
            0.03f, rng.Range(-0.05f, 0.05f), rng.Range(-0.04f, 0.04f),
            0.14f, 0.72f, LeafStyle.Sagittate, pal, 1, ref rng);
    }

    private static void RenderTrifoliateCluster(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float petCurve = rng.Range(-0.022f, 0.022f);
        (float u, float v, float z) PetPos(float t) =>
            (0.065f + t * 0.165f, 0.50f + petCurve * MathF.Sin(t * MathF.PI), 0.018f + 0.010f * t);

        DrawSpineCurve(c, PetPos, 0.0062f, 0.0038f, 0.02f, 0.14f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 20);
        var (hu, hv, hz) = PetPos(1.0f);

        bool serrated = sp.Id == "cinderberry";
        LeafStyle style = pal.HasChevron ? LeafStyle.Obcordate : (serrated ? LeafStyle.Serrated : LeafStyle.Broad);

        // Terminal leaflet
        float tPet = rng.Range(0.035f, 0.052f);
        float tYaw = rng.Range(-0.06f, 0.06f);
        float tu = hu + MathF.Cos(tYaw) * tPet;
        float tv = hv + MathF.Sin(tYaw) * tPet;
        DrawStraightPetiole(c, hu, hv, hz, tu, tv, hz + 0.004f, 0.0034f, 0.0022f, 0.14f, 0.18f, pal.StemColor, pal.StemRoughness, 0.94f, 0);
        float tLen = rng.Range(0.38f, 0.43f);
        float tHw = tLen * (serrated ? 0.38f : 0.44f);
        DrawLeaf3D(c, tu, tv, hz + 0.010f, tYaw, tLen, tHw,
            rng.Range(-0.12f, 0.20f), rng.Range(-0.24f, 0.24f), rng.Range(-0.04f, 0.04f),
            0.18f, 0.68f, style, pal, 1, ref rng);

        // Two discrete lateral leaflets with crisp daylight gap
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            float yaw = sgn * rng.Range(1.04f, 1.22f) + rng.Range(-0.05f, 0.05f);
            float petLen = rng.Range(0.028f, 0.042f);
            float lu = hu + MathF.Cos(yaw) * petLen;
            float lv = hv + MathF.Sin(yaw) * petLen;
            DrawStraightPetiole(c, hu, hv, hz, lu, lv, hz + 0.002f, 0.0028f, 0.0018f, 0.14f, 0.18f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

            float len = rng.Range(0.30f, 0.35f);
            float hw = len * (serrated ? 0.38f : 0.44f);
            DrawLeaf3D(c, lu, lv, hz + 0.004f + sgn * 0.002f, yaw, len, hw,
                rng.Range(-0.18f, 0.24f), sgn * rng.Range(0.14f, 0.32f), sgn * 0.05f,
                0.20f, 0.66f, style, pal, (ushort)(sgn > 0 ? 2 : 3), ref rng);
        }
    }

    private static void RenderPalmateLeaf(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float petCurve = rng.Range(-0.020f, 0.020f);
        (float u, float v, float z) PetPos(float t) =>
            (0.065f + t * 0.195f, 0.50f + petCurve * MathF.Sin(t * MathF.PI), 0.018f + 0.010f * t);

        DrawSpineCurve(c, PetPos, 0.0062f, 0.0036f, 0.02f, 0.14f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 20);
        var (hu, hv, hz) = PetPos(1.0f);

        // 5 deeply incised radiating palmate lobes
        float[] lobeAngles = { -1.25f, -0.64f, 0.0f, 0.64f, 1.25f };
        float[] lobeLens = { 0.25f, 0.36f, 0.44f, 0.36f, 0.25f };
        for (int i = 0; i < lobeAngles.Length; i++)
        {
            float yaw = lobeAngles[i] + rng.Range(-0.05f, 0.05f);
            float len = lobeLens[i] * rng.Range(0.94f, 1.04f);
            float hw = len * (i == 2 ? 0.24f : 0.22f);
            DrawLeaf3D(c, hu, hv, hz + 0.005f + (i % 2) * 0.003f, yaw, len, hw,
                0.03f, (i - 2) * 0.04f, (i - 2) * 0.04f,
                0.16f, 0.70f, LeafStyle.Lobed, pal, (ushort)(i + 1), ref rng);
        }
    }

    private static void RenderCoinStolon(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float curveAmp = rng.Range(-0.055f, 0.055f);
        (float u, float v, float z) StemPos(float t) =>
            (0.068f + t * 0.610f, 0.50f + curveAmp * MathF.Sin(t * MathF.PI * 1.6f), 0.020f + 0.010f * MathF.Sin(t * MathF.PI));

        DrawSpineCurve(c, StemPos, 0.0034f, 0.0016f, 0.01f, 0.22f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 48);

        int coins = 11;
        for (int i = 0; i < coins; i++)
        {
            float nt = 0.06f + 0.90f * (i / (float)(coins - 1));
            var (su, sv, sz) = StemPos(nt);
            float side = (i % 2 == 0) ? 1f : -1f;
            float yaw = side * rng.Range(0.58f, 1.24f) + rng.Range(-0.14f, 0.14f);
            float petLen = rng.Range(0.030f, 0.062f);
            float bu = su + MathF.Cos(yaw) * petLen;
            float bv = sv + MathF.Sin(yaw) * petLen;
            float bz = sz + 0.005f + (i % 3) * 0.005f;
            DrawStraightPetiole(c, su, sv, sz, bu, bv, bz, 0.0022f, 0.0013f, 0.14f + nt * 0.42f, 0.18f + nt * 0.42f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

            float len = rng.Range(0.105f, 0.175f) * (1.0f - 0.14f * nt);
            float hw = len * 0.50f;
            DrawLeaf3D(c, bu, bv, bz + 0.004f, yaw, len, hw,
                rng.Range(-0.14f, 0.20f), rng.Range(-0.24f, 0.24f), 0f,
                0.18f + nt * 0.42f, 0.22f, LeafStyle.CordatePad, pal, (ushort)(i + 1), ref rng);
        }
    }

    // -------------------------------------------------------------------------
    // Family 2: Conifer (mirespire, greywatch, fencomb, deepquill, sootband, ringreed)
    // -------------------------------------------------------------------------
    private static void RenderConifer(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        bool aquaticWhorl = sp.Id is "fencomb" or "deepquill";
        bool horsetail = sp.Id is "sootband" or "ringreed";

        float bend = rng.Range(-0.030f, 0.030f);
        (float u, float v, float z) StemPos(float t)
        {
            float u = 0.068f + t * 0.640f; // 0.068..0.708
            float v = 0.50f + bend * MathF.Sin(t * MathF.PI * 1.1f) * t;
            float z = 0.024f + 0.014f * MathF.Sin(t * MathF.PI);
            return (u, v, z);
        }

        if (pal.OmitHeavyStem)
        {
            Rgb slimGreen = Rgb.Lerp(pal.LeafTop, pal.StemColor, 0.25f);
            DrawSpineCurve(c, StemPos, 0.0022f, 0.0010f, 0.01f, 0.22f, slimGreen, pal.FrontRoughness, 0.92f, 0, 44);
        }
        else
        {
            DrawSpineCurve(c, StemPos, 0.0060f, 0.0022f, 0.01f, 0.22f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 48);
        }

        ushort organId = 1;
        if (horsetail)
        {
            int nodes = 8;
            for (int n = 0; n < nodes; n++)
            {
                float nt = 0.10f + 0.86f * (n / (float)(nodes - 1));
                var (su, sv, sz) = StemPos(nt);
                float baseTau = 0.15f + nt * 0.54f;
                DrawAxillaryBud(c, su, sv, sz + 0.005f, 0f, 0.011f, baseTau * 0.85f, new Rgb(0.032f, 0.028f, 0.022f), 0.78f, 0.94f, 0);

                int rays = 7;
                float env = 1.02f - 0.34f * nt;
                for (int r = 0; r < rays; r++)
                {
                    float frac = (r / (float)(rays - 1)) * 2f - 1f;
                    float yaw = frac * 1.08f + rng.Range(-0.07f, 0.07f);
                    float len = rng.Range(0.13f, 0.21f) * env;
                    float zOff = sz + (r % 2 == 0 ? 0.010f : -0.006f);
                    DrawLeaf3D(c, su, sv, zOff, yaw, len, 0.0058f,
                        rng.Range(-0.12f, 0.20f), 0f, frac * 0.08f,
                        baseTau, 0.22f, LeafStyle.Needle, pal, organId++, ref rng);
                }
            }
            return;
        }

        if (aquaticWhorl)
        {
            // Fine feathery submerged whorl filaments with high daylight
            int whorlNodes = 10;
            for (int i = 0; i < whorlNodes; i++)
            {
                float nt = 0.08f + 0.86f * (i / (float)(whorlNodes - 1));
                var (su, sv, sz) = StemPos(nt);
                float baseTau = 0.14f + nt * 0.56f;
                float env = 0.76f + 0.32f * MathF.Sin(MathF.PI * (0.14f + 0.76f * nt));

                int rays = 6;
                for (int k = 0; k < rays; k++)
                {
                    float side = ((k + i) % 2 == 0) ? 1f : -1f;
                    float spread = 0.42f + (k / 2) * 0.34f + rng.Range(-0.08f, 0.08f);
                    float yaw = side * spread;
                    float len = rng.Range(0.12f, 0.19f) * env;
                    float zOff = sz + (k % 2 == 0 ? 0.010f : -0.007f);
                    DrawLeaf3D(c, su, sv, zOff, yaw, len, 0.0046f,
                        rng.Range(-0.16f, 0.24f), 0f, side * 0.10f,
                        baseTau, 0.20f, LeafStyle.Needle, pal, organId++, ref rng);
                }
            }
            return;
        }

        // Crisp separated conifer needle sprays (greywatch, mirespire): 35-45% daylight
        int sprayNodes = 14;
        for (int i = 0; i < sprayNodes; i++)
        {
            float nt = 0.07f + 0.89f * (i / (float)(sprayNodes - 1));
            var (su, sv, sz) = StemPos(nt);
            float baseTau = 0.14f + nt * 0.56f;
            float env = 0.72f + 0.34f * MathF.Sin(MathF.PI * (0.16f + 0.74f * nt));

            int perNode = 4;
            for (int k = 0; k < perNode; k++)
            {
                float side = ((k + i) % 2 == 0) ? 1f : -1f;
                float spread = 0.34f + (k / 2) * 0.42f + rng.Range(-0.08f, 0.08f);
                float yaw = side * spread;
                float len = rng.Range(0.10f, 0.15f) * env;
                float hw = rng.Range(0.0056f, 0.0078f);
                float zOff = sz + (k % 2 == 0 ? 0.012f : -0.008f);

                DrawLeaf3D(c, su, sv, zOff, yaw, len, hw,
                    rng.Range(-0.18f, 0.26f), rng.Range(-0.12f, 0.12f), rng.Range(0.02f, 0.09f),
                    baseTau, 0.20f, LeafStyle.Needle, pal, organId++, ref rng);
            }
        }

        // 2 slender lateral needle twiglets with separated needles
        for (int b = 0; b < 2; b++)
        {
            float bt = b == 0 ? 0.30f : 0.56f;
            var (bu, bv, bz) = StemPos(bt);
            float bSide = (b % 2 == 0) ? 1f : -1f;
            float bYaw = bSide * rng.Range(0.66f, 0.84f);
            float bLen = b == 0 ? 0.22f : 0.18f;
            float eu = bu + MathF.Cos(bYaw) * bLen;
            float ev = bv + MathF.Sin(bYaw) * bLen;
            float ez = bz + 0.012f;
            float bTau = 0.24f + bt * 0.30f;
            DrawStraightPetiole(c, bu, bv, bz, eu, ev, ez, 0.0046f, 0.0020f, bTau, bTau + 0.10f, pal.StemColor, pal.StemRoughness, 0.95f, 0);

            for (int j = 0; j < 9; j++)
            {
                float jt = 0.15f + 0.82f * (j / 8f);
                float ju = bu + (eu - bu) * jt;
                float jv = bv + (ev - bv) * jt;
                float jz = bz + (ez - bz) * jt;
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    float nYaw = bYaw + sgn * rng.Range(0.42f, 0.82f);
                    float nLen = rng.Range(0.075f, 0.115f) * (1.0f - 0.25f * jt);
                    DrawLeaf3D(c, ju, jv, jz + sgn * 0.005f, nYaw, nLen, 0.0058f,
                        rng.Range(-0.14f, 0.22f), 0f, 0.04f,
                        bTau + 0.06f + jt * 0.12f, 0.18f, LeafStyle.Needle, pal, organId++, ref rng);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // Family 3: Frond (ferns + tidebell)
    // -------------------------------------------------------------------------
    private static void RenderFrond(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float arch = rng.Range(-0.025f, 0.025f);
        (float u, float v, float z) RachisPos(float t)
        {
            float u = 0.065f + t * 0.700f; // 0.065..0.765
            float v = 0.50f + arch * MathF.Sin(t * MathF.PI * 0.85f) * t;
            float z = 0.022f + 0.022f * MathF.Sin(t * MathF.PI * 0.78f);
            return (u, v, z);
        }

        if (pal.OmitHeavyStem)
        {
            Rgb slimRachis = Rgb.Lerp(pal.LeafTop, pal.StemColor, 0.32f);
            DrawSpineCurve(c, RachisPos, 0.0032f, 0.0010f, 0.01f, 0.25f, slimRachis, pal.FrontRoughness, 0.92f, 0, 56);
        }
        else
        {
            DrawSpineCurve(c, RachisPos, 0.0075f, 0.0020f, 0.01f, 0.25f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 56);
        }

        ushort organId = 1;

        if (sp.Id == "tidebell")
        {
            // Clean separated compound ovate-lanceolate leaflets (NO baked flower!)
            int pairs = 5;
            for (int p = 0; p < pairs; p++)
            {
                float pt = 0.14f + 0.76f * (p / (float)(pairs - 1));
                float baseTau = 0.14f + pt * 0.52f;
                float env = MathF.Sin(MathF.PI * (0.16f + 0.72f * pt));
                float len = 0.165f * Math.Clamp(env, 0.50f, 1.0f);
                float hw = len * 0.34f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var (pu, pv, pz) = RachisPos(pt);
                    float yaw = side * MathHelperLerp(1.18f, 0.68f, pt) + rng.Range(-0.05f, 0.05f);
                    DrawLeaf3D(c, pu, pv, pz + side * 0.004f, yaw, len, hw,
                        rng.Range(-0.10f, 0.16f), side * 0.10f, 0.08f,
                        baseTau, 0.18f, LeafStyle.Broad, pal, organId++, ref rng);
                }
            }
            var (tu, tv, tz) = RachisPos(0.98f);
            DrawLeaf3D(c, tu - 0.01f, tv, tz + 0.006f, rng.Range(-0.04f, 0.04f), 0.095f, 0.032f,
                0.08f, 0f, 0.04f, 0.70f, 0.18f, LeafStyle.Broad, pal, organId++, ref rng);
            return;
        }

        if (sp.Id is "veilfern" or "emberbracken")
        {
            // Bipinnate / tripinnate lacy fern: crisp airy daylight gaps between pinnae and pinnules
            bool isVeil = sp.Id == "veilfern";
            int pairs = isVeil ? 10 : 9;
            LeafStyle pinnuleStyle = isVeil ? LeafStyle.FernPinna : LeafStyle.Serrated;
            for (int p = 0; p < pairs; p++)
            {
                float pt = 0.09f + 0.85f * (p / (float)(pairs - 1));
                float baseTau = 0.14f + pt * 0.56f;
                float frondProf = MathF.Sin(MathF.PI * MathF.Pow(pt * 0.92f + 0.05f, 0.72f)) * (1.10f - 0.30f * pt);
                float pinnaLen = (isVeil ? 0.31f : 0.33f) * Math.Clamp(frondProf, 0.28f, 1.0f);

                for (int side = -1; side <= 1; side += 2)
                {
                    float altShift = side > 0 ? 0.011f : -0.011f;
                    var (pu, pv, pz) = RachisPos(Math.Clamp(pt + altShift, 0.05f, 0.96f));
                    float sweep = MathHelperLerp(1.24f, 0.58f, pt) + rng.Range(-0.04f, 0.04f);
                    float pYaw = side * sweep;
                    float eu = pu + MathF.Cos(pYaw) * pinnaLen;
                    float ev = pv + MathF.Sin(pYaw) * pinnaLen;
                    float ez = pz + 0.006f;
                    Rgb subRachis = Rgb.Lerp(pal.LeafTop, pal.StemColor, 0.32f);
                    DrawStraightPetiole(c, pu, pv, pz, eu, ev, ez, 0.0030f, 0.0013f, baseTau, baseTau + 0.08f, subRachis, pal.FrontRoughness, 0.92f, 0);

                    int pinnules = Math.Max(4, (int)MathF.Round(pinnaLen * 21f));
                    for (int k = 0; k < pinnules; k++)
                    {
                        float kt = 0.10f + 0.80f * (k / (float)Math.Max(1, pinnules - 1));
                        float ku = pu + (eu - pu) * kt;
                        float kv = pv + (ev - pv) * kt;
                        float kz = pz + (ez - pz) * kt;
                        float subEnv = 1.0f - 0.48f * kt;
                        for (int ls = -1; ls <= 1; ls += 2)
                        {
                            float kYaw = pYaw + ls * rng.Range(0.76f, 1.02f);
                            float kLen = (isVeil ? 0.048f : 0.058f) * subEnv * rng.Range(0.90f, 1.12f);
                            float kHw = kLen * (isVeil ? 0.36f : 0.42f);
                            DrawLeaf3D(c, ku, kv, kz + ls * 0.003f, kYaw, kLen, kHw,
                                rng.Range(-0.14f, 0.18f), ls * rng.Range(0.10f, 0.22f), ls * 0.05f,
                                baseTau + kt * 0.08f, 0.16f, pinnuleStyle, pal, organId++, ref rng);
                        }
                    }
                    // Terminal pinnule at pinna apex so tips fill cleanly
                    float tipLen = isVeil ? 0.042f : 0.050f;
                    DrawLeaf3D(c, eu - MathF.Cos(pYaw) * 0.008f, ev - MathF.Sin(pYaw) * 0.008f, ez + 0.003f, pYaw,
                        tipLen, tipLen * 0.40f, 0.03f, 0f, 0.04f, baseTau + 0.12f, 0.16f, pinnuleStyle, pal, organId++, ref rng);
                }
            }
            var (tu, tv, tz) = RachisPos(0.98f);
            DrawLeaf3D(c, tu - 0.01f, tv, tz + 0.004f, 0f, 0.062f, 0.022f,
                0.08f, 0f, 0.04f, 0.72f, 0.18f, pinnuleStyle, pal, organId++, ref rng);
            return;
        }

        // vaultfern, swanfrond, sceptrefern, moonfern: cleanly separated pinnae (spacing >= 1.35 * pinnaHw)
        bool isMoon = sp.Id == "moonfern";
        int fPairs = isMoon ? 9 : 11;
        for (int p = 0; p < fPairs; p++)
        {
            float pt = 0.09f + 0.85f * (p / (float)(fPairs - 1));
            float baseTau = 0.14f + pt * 0.56f;
            float frondProf = MathF.Sin(MathF.PI * MathF.Pow(pt * 0.92f + 0.05f, 0.70f)) * (1.10f - 0.30f * pt);
            float pinnaLen = (isMoon ? 0.25f : 0.31f) * Math.Clamp(frondProf, 0.24f, 1.0f);
            float pinnaHw = Math.Min(isMoon ? 0.030f : 0.028f, pinnaLen * (isMoon ? 0.14f : 0.115f));

            for (int side = -1; side <= 1; side += 2)
            {
                float altShift = side > 0 ? 0.012f : -0.012f;
                var (pu, pv, pz) = RachisPos(Math.Clamp(pt + altShift, 0.05f, 0.96f));
                float sweepAngle = MathHelperLerp(1.25f, 0.58f, pt);
                float yaw = side * sweepAngle + rng.Range(-0.04f, 0.04f);
                float zOff = pz + (p % 2 == 0 ? 0.005f : -0.003f) + side * 0.003f;
                float crescentArch = isMoon ? -side * 0.26f : rng.Range(0.04f, 0.12f);

                DrawLeaf3D(c, pu, pv, zOff, yaw, pinnaLen, pinnaHw,
                    rng.Range(-0.12f, 0.18f), side * rng.Range(0.06f, 0.18f), crescentArch,
                    baseTau, 0.18f, LeafStyle.FernPinna, pal, organId++, ref rng);
            }
        }

        var (fTu, fTv, fTz) = RachisPos(0.98f);
        DrawLeaf3D(c, fTu - 0.01f, fTv, fTz + 0.005f, 0f, 0.080f, 0.020f,
            0.08f, 0f, 0.04f, 0.72f, 0.18f, LeafStyle.FernPinna, pal, organId++, ref rng);
    }

    // -------------------------------------------------------------------------
    // Family 4: Rosette (basal rosettes, water pads, mirrorstrap, pondstars)
    // -------------------------------------------------------------------------
    private static void RenderRosette(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        if (sp.Id is "bogfringe" or "hushclover")
        {
            RenderTrifoliateCluster(c, sp, pal, ref rng);
            return;
        }
        if (sp.Id == "starveil")
        {
            RenderPalmateLeaf(c, pal, ref rng);
            return;
        }

        if (sp.Id == "mirrorstrap_fern")
        {
            // Undivided glossy lorate/lanceolate strap frond with prominent central midrib
            float arch = rng.Range(-0.035f, 0.035f);
            DrawLeaf3D(c, 0.075f, 0.50f, 0.022f, rng.Range(-0.05f, 0.05f), rng.Range(0.74f, 0.78f), rng.Range(0.115f, 0.135f),
                0.04f, rng.Range(-0.08f, 0.08f), arch,
                0.10f, 0.74f, LeafStyle.LorateStrap, pal, 1, ref rng);
            // Secondary young strap nestled at base
            float sgn = rng.NextFloat() > 0.5f ? 1f : -1f;
            DrawLeaf3D(c, 0.075f, 0.50f, 0.034f, sgn * rng.Range(0.24f, 0.34f), rng.Range(0.42f, 0.48f), 0.068f,
                0.05f, sgn * 0.10f, sgn * 0.06f,
                0.35f, 0.50f, LeafStyle.LorateStrap, pal, 2, ref rng);
            return;
        }

        if (sp.Id is "pondstars" or "siltstars")
        {
            // Crisp 6-pointed stellate floating/submerged rosette with clean negative space
            float hubU = 0.24f;
            float hubV = 0.50f;
            DrawAxillaryBud(c, hubU, hubV, 0.015f, 0f, 0.016f, 0.06f, pal.StemColor, pal.StemRoughness, 0.94f, 0);
            int rays = 6;
            for (int i = 0; i < rays; i++)
            {
                float frac = (i / (float)(rays - 1)) * 2f - 1f;
                float yaw = frac * 1.38f + rng.Range(-0.06f, 0.06f);
                float len = rng.Range(0.26f, 0.34f) * (1.0f - 0.18f * MathF.Abs(frac));
                float hw = len * 0.12f;
                DrawLeaf3D(c, hubU, hubV, 0.016f + (i % 2) * 0.004f, yaw, len, hw,
                    0.02f, frac * 0.08f, frac * 0.04f,
                    0.12f + i * 0.05f, 0.42f, LeafStyle.Lanceolate, pal, (ushort)(i + 1), ref rng);
            }
            return;
        }

        if (sp.Id is "glasslily" or "mirrorleaf" or "rainshield")
        {
            // Clean separated 3-pad cluster on slender petioles tucked cleanly beneath each sinus (ZERO baked flowers!)
            float hubU = 0.095f;
            float hubV = 0.50f;
            DrawAxillaryBud(c, hubU, hubV, 0.010f, 0f, 0.012f, 0.06f, pal.StemColor, pal.StemRoughness, 0.95f, 0);
            float[] yaws = { -0.84f, 0.02f, 0.84f };
            float[] petLens = { 0.15f, 0.29f, 0.15f };
            float[] padLens = { 0.26f, 0.33f, 0.26f };
            for (int i = 0; i < 3; i++)
            {
                float yaw = yaws[i] + rng.Range(-0.10f, 0.10f);
                float petLen = petLens[i] * rng.Range(0.92f, 1.08f);
                float bu = hubU + MathF.Cos(yaw) * petLen;
                float bv = hubV + MathF.Sin(yaw) * petLen;
                float bz = 0.014f + (i == 1 ? 0.012f : 0f);
                // Petiole ends cleanly beneath the cordate sinus so it never creases across the top of the pad
                DrawStraightPetiole(c, hubU, hubV, 0.010f, bu, bv, bz - 0.004f, 0.0028f, 0.0017f, 0.08f, 0.18f, pal.StemColor, pal.StemRoughness, 0.95f, 0);

                float len = padLens[i] * rng.Range(0.92f, 1.08f);
                float hw = len * 0.50f;
                DrawLeaf3D(c, bu, bv, bz + 0.004f, yaw * 0.42f, len, hw,
                    rng.Range(-0.10f, 0.16f), (i - 1) * 0.14f, 0f,
                    0.18f + i * 0.10f, 0.32f, LeafStyle.CordatePad, pal, (ushort)(i + 1), ref rng);
            }
            return;
        }

        // Basal rosettes (blackneedle, burlmantle, tankbloom, starbulb, prismstar, marshkettle, mistviolet, cragparasol)
        // Layered 7-leaf rosette with 3D pitch/roll variation and ZERO baked flowers
        bool isCordate = sp.Id is "marshkettle" or "mistviolet";
        bool isStrap = sp.Id is "tankbloom" or "starbulb";
        bool isLance = sp.Id is "prismstar" or "blackneedle";
        LeafStyle rStyle = isCordate ? LeafStyle.CordatePad
            : pal.Serration > 0.02f ? LeafStyle.Serrated
            : isStrap ? LeafStyle.LorateStrap
            : isLance ? LeafStyle.Lanceolate
            : LeafStyle.Broad;

        float rHubU = 0.095f;
        float rHubV = 0.50f;
        DrawAxillaryBud(c, rHubU, rHubV, 0.016f, 0f, 0.016f, 0.05f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

        int count = 7;
        ushort org = 1;
        for (int i = 0; i < count; i++)
        {
            float frac = (i / (float)(count - 1)) * 2f - 1f;
            float yaw = frac * 0.84f + rng.Range(-0.08f, 0.08f);
            float petLen = isCordate ? rng.Range(0.040f, 0.064f) : 0.018f;
            float bu = rHubU + MathF.Cos(yaw) * petLen;
            float bv = rHubV + MathF.Sin(yaw) * petLen;
            float bz = 0.016f + (i % 2 == 0 ? 0.006f : 0.022f);
            if (isCordate)
                DrawStraightPetiole(c, rHubU, rHubV, 0.014f, bu, bv, bz, 0.0028f, 0.0016f, 0.08f, 0.16f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

            float len = (i % 2 == 0 ? rng.Range(0.42f, 0.50f) : rng.Range(0.30f, 0.39f)) * (1.0f - 0.22f * MathF.Abs(frac));
            float hw = len * (isCordate ? 0.38f : isStrap ? 0.16f : isLance ? 0.19f : 0.27f);
            DrawLeaf3D(c, bu, bv, bz + 0.004f, yaw, len, hw,
                rng.Range(-0.10f, 0.20f), frac * 0.22f, frac * 0.07f,
                0.14f + i * 0.06f, 0.38f, rStyle, pal, org++, ref rng);
        }
    }

    // -------------------------------------------------------------------------
    // Family 5: Tussock (graminoids, sedges, rushes, ribbon weeds)
    // -------------------------------------------------------------------------
    private static void RenderTussock(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        float baseU = 0.075f;
        float baseV = 0.50f;
        DrawAxillaryBud(c, baseU + 0.012f, baseV, 0.016f, 0f, 0.020f, 0.04f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

        bool fineTussock = sp.Id is "ashwire" or "frosttussock" or "cloudtuft" or "quillsedge" or "duskbristle" or "glassrush";
        int blades = fineTussock ? 14 : 11;
        ushort organId = 1;

        // Subtle dry straw basal sheath collar at root crown
        Rgb sheathCol = new(0.18f, 0.135f, 0.065f);
        for (int s = 0; s < 3; s++)
        {
            float sf = s - 1f;
            float syaw = sf * 0.34f + rng.Range(-0.06f, 0.06f);
            DrawPetalOrGlume(c, baseU, baseV + sf * 0.010f, 0.018f + s * 0.002f, syaw,
                rng.Range(0.10f, 0.16f), 0.016f, 0.04f, 0.18f, sheathCol, 0.86f, 0.93f, 0);
        }

        for (int i = 0; i < blades; i++)
        {
            float frac = (i / (float)(blades - 1)) * 2f - 1f;
            float yaw = frac * 0.44f + rng.Range(-0.07f, 0.07f);
            float archCurve = frac * rng.Range(0.08f, 0.22f) + rng.Range(-0.09f, 0.09f);
            float len = rng.Range(0.46f, 0.72f) * (1.0f - 0.18f * MathF.Abs(frac));
            float hw = fineTussock
                ? rng.Range(0.0075f, 0.0125f)
                : rng.Range(0.014f, 0.024f);

            float bz = 0.012f + 0.042f * ((i * 5) % blades) / (float)blades;
            float tauBase = 0.06f + 0.46f * (MathF.Abs(frac) * 0.35f + ((i % 3) * 0.25f));

            // Occasional dry/warm outer blade variation
            SpeciesPalette bladePal = pal;
            if (i == 0 || i == blades - 1)
            {
                bladePal = new SpeciesPalette
                {
                    LeafTop = Rgb.Lerp(pal.LeafTop, new Rgb(0.16f, 0.12f, 0.05f), 0.32f),
                    LeafTip = Rgb.Lerp(pal.LeafTip, new Rgb(0.24f, 0.18f, 0.07f), 0.55f),
                    LeafVein = pal.LeafVein,
                    MarginTint = pal.MarginTint,
                    StemColor = pal.StemColor,
                    FrontRoughness = Math.Clamp(pal.FrontRoughness + 0.12f, 0.25f, 0.92f),
                    BackRoughness = pal.BackRoughness,
                    VeinRoughness = pal.VeinRoughness,
                    StemRoughness = pal.StemRoughness,
                    BaseOpticalTau = pal.BaseOpticalTau,
                    MidribOpticalTau = pal.MidribOpticalTau,
                    Farina = pal.Farina,
                    MarginBlush = pal.MarginBlush,
                    VenationClass = pal.VenationClass,
                    Master = pal.Master,
                };
            }

            float sCurve = rng.Range(-0.16f, 0.16f);
            DrawLeaf3D(c, baseU + rng.Range(0f, 0.022f), baseV + frac * 0.018f, bz, yaw, len, hw,
                rng.Range(-0.14f, 0.20f), rng.Range(-0.12f, 0.12f), archCurve,
                tauBase, 0.32f, LeafStyle.Blade, bladePal, organId++, ref rng, sCurve);
        }
    }

    // -------------------------------------------------------------------------
    // Dedicated Inflorescence Atlases (13 airy ClusterHeadCard species)
    // -------------------------------------------------------------------------
    private static void RenderInflorescence(SupersampledCanvas c, FloraSpeciesDef sp, SpeciesPalette pal, ref DeterministicRng rng)
    {
        switch (sp.Id)
        {
            case "cloudtuft":
                RenderInflorCloudtuft(c, pal, ref rng);
                break;
            case "plumegrass":
                RenderInflorPlumegrass(c, pal, ref rng);
                break;
            case "bannerreed":
                RenderInflorBannerreed(c, pal, ref rng);
                break;
            case "fenfoam":
            case "heddlelace":
            case "paddlerib":
                RenderInflorCompoundFlorets(c, sp.Id, pal, ref rng);
                break;
            case "hallowsting":
                RenderInflorHallowsting(c, pal, ref rng);
                break;
            default:
                // ashwire, frosttussock, duskbristle, quillsedge, veilblade, glassrush
                RenderInflorSpikelets(c, sp.Id, pal, ref rng);
                break;
        }
    }

    private static void RenderInflorCloudtuft(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // Silky curved translucent-white/warm-ivory pappus hairs over dark papery involucral bracts
        float cu = 0.22f;
        float cv = 0.50f;
        DrawStraightPetiole(c, 0.065f, 0.50f, 0.020f, cu, cv, 0.024f, 0.0055f, 0.0042f, 0.04f, 0.14f, pal.StemColor, pal.StemRoughness, 0.95f, 0);

        // 190 silky curved pappus hairs radiating in an airy hemisphere
        Rgb ivory = new(0.68f, 0.65f, 0.58f);
        Rgb warmSilk = new(0.56f, 0.52f, 0.44f);
        int hairs = 190;
        for (int i = 0; i < hairs; i++)
        {
            float frac = (i / (float)(hairs - 1)) * 2f - 1f;
            float ang = frac * 1.28f + rng.Range(-0.07f, 0.07f);
            float len = rng.Range(0.22f, 0.46f) * (1.0f - 0.30f * MathF.Abs(frac));
            float curve = frac * rng.Range(0.04f, 0.14f) + rng.Range(-0.06f, 0.06f);
            float z = 0.020f + rng.Range(0f, 0.036f);
            Rgb col = Rgb.Lerp(warmSilk, ivory, rng.NextFloat());
            DrawSilkFilament(c, cu + rng.Range(-0.012f, 0.018f), cv + rng.Range(-0.015f, 0.015f), z,
                ang, len, rng.Range(0.0022f, 0.0034f), curve, 0.18f, 0.72f, col, 0.76f, 0.26f, (ushort)(i + 1));
        }

        // Dark papery involucral bracts cupping the base
        Rgb bractDark = new(0.065f, 0.045f, 0.032f);
        Rgb bractMid = new(0.115f, 0.085f, 0.055f);
        for (int b = 0; b < 7; b++)
        {
            float bf = (b / 6f) * 2f - 1f;
            float bYaw = bf * 0.95f + rng.Range(-0.06f, 0.06f);
            DrawPetalOrGlume(c, cu - 0.02f, cv + bf * 0.018f, 0.048f + (b % 2) * 0.006f, bYaw,
                rng.Range(0.11f, 0.16f), 0.020f, 0.10f, 0.28f,
                b % 2 == 0 ? bractDark : bractMid, 0.84f, 0.86f, 0);
        }
    }

    private static void RenderInflorPlumegrass(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // Silvery-plum / warm-champagne feathery panicle plume (base for thin-film shift)
        float arch = rng.Range(-0.040f, 0.040f);
        (float u, float v, float z) AxisPos(float t) =>
            (0.065f + t * 0.655f, 0.50f + arch * MathF.Sin(t * MathF.PI * 1.1f) * t, 0.024f + 0.014f * MathF.Sin(t * MathF.PI));

        DrawSpineCurve(c, AxisPos, 0.0042f, 0.0012f, 0.02f, 0.45f, new Rgb(0.24f, 0.20f, 0.15f), 0.78f, 0.95f, 0, 42);

        Rgb champagne = new(0.42f, 0.34f, 0.28f);
        Rgb silverPlum = new(0.34f, 0.26f, 0.30f);
        ushort org = 1;
        int branches = 16;
        for (int b = 0; b < branches; b++)
        {
            float bt = 0.08f + 0.86f * (b / (float)(branches - 1));
            var (bu, bv, bz) = AxisPos(bt);
            float env = MathF.Sin(MathF.PI * MathF.Pow(bt, 0.75f)) * (1.12f - 0.35f * bt);
            float side = (b % 2 == 0) ? 1f : -1f;
            float bYaw = side * rng.Range(0.32f, 0.62f);
            float bLen = rng.Range(0.13f, 0.22f) * Math.Clamp(env, 0.35f, 1.0f);
            float eu = bu + MathF.Cos(bYaw) * bLen;
            float ev = bv + MathF.Sin(bYaw) * bLen;
            DrawStraightPetiole(c, bu, bv, bz, eu, ev, bz + 0.006f, 0.0018f, 0.0008f, 0.12f + bt * 0.35f, 0.22f + bt * 0.35f, new Rgb(0.28f, 0.23f, 0.18f), 0.78f, 0.93f, 0);

            int fils = 14;
            for (int f = 0; f < fils; f++)
            {
                float ft = f / (float)(fils - 1);
                float fu = bu + (eu - bu) * ft;
                float fv = bv + (ev - bv) * ft;
                float fYaw = bYaw + ((f % 2 == 0) ? 1f : -1f) * rng.Range(0.18f, 0.54f);
                float fLen = rng.Range(0.055f, 0.115f) * (1.0f - 0.30f * ft);
                Rgb col = Rgb.Lerp(silverPlum, champagne, rng.NextFloat());
                DrawSilkFilament(c, fu, fv, bz + 0.010f + (f % 3) * 0.004f, fYaw, fLen, rng.Range(0.0022f, 0.0030f),
                    side * 0.08f, 0.16f + bt * 0.4f, 0.75f, col, 0.72f, 0.32f, org++);
                if (f % 3 == 1)
                {
                    DrawPetalOrGlume(c, fu, fv, bz + 0.008f, fYaw + rng.Range(-0.12f, 0.12f),
                        rng.Range(0.022f, 0.036f), 0.0048f, 0.16f + bt * 0.4f, 0.74f, col, 0.74f, 0.38f, org++);
                }
            }
        }
    }

    private static void RenderInflorBannerreed(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // Nodding feathery chaffy reed panicle in warm straw-gold chaff
        float droop = rng.Range(0.055f, 0.095f) * (rng.NextFloat() > 0.5f ? 1f : -1f);
        (float u, float v, float z) AxisPos(float t) =>
            (0.065f + t * 0.675f, 0.50f + droop * t * t, 0.024f + 0.015f * MathF.Sin(t * MathF.PI));

        Rgb strawStem = new(0.25f, 0.19f, 0.09f);
        DrawSpineCurve(c, AxisPos, 0.0045f, 0.0012f, 0.02f, 0.42f, strawStem, 0.80f, 0.95f, 0, 42);

        Rgb chaffGold = new(0.38f, 0.28f, 0.13f);
        Rgb paleOat = new(0.46f, 0.37f, 0.20f);
        ushort org = 1;
        int branches = 13;
        for (int b = 0; b < branches; b++)
        {
            float bt = 0.08f + 0.86f * (b / (float)(branches - 1));
            var (bu, bv, bz) = AxisPos(bt);
            float env = MathF.Sin(MathF.PI * MathF.Pow(bt, 0.70f)) * (1.10f - 0.32f * bt);
            float side = (b % 2 == 0) ? 1f : -1f;
            float bYaw = side * rng.Range(0.34f, 0.74f) + droop * 1.4f * bt;
            float bLen = rng.Range(0.12f, 0.21f) * Math.Clamp(env, 0.32f, 1.0f);
            float eu = bu + MathF.Cos(bYaw) * bLen;
            float ev = bv + MathF.Sin(bYaw) * bLen;
            DrawStraightPetiole(c, bu, bv, bz, eu, ev, bz + 0.004f, 0.0018f, 0.0008f, 0.12f + bt * 0.35f, 0.22f + bt * 0.35f, strawStem, 0.80f, 0.93f, 0);

            int glumes = 10;
            for (int g = 0; g < glumes; g++)
            {
                float gt = 0.15f + 0.82f * (g / (float)(glumes - 1));
                float gu = bu + (eu - bu) * gt;
                float gv = bv + (ev - bv) * gt;
                float gYaw = bYaw + ((g % 2 == 0) ? 1f : -1f) * rng.Range(0.16f, 0.45f);
                DrawPetalOrGlume(c, gu, gv, bz + 0.008f, gYaw, rng.Range(0.032f, 0.052f), 0.0055f,
                    0.18f + bt * 0.4f, 0.78f, g % 2 == 0 ? chaffGold : paleOat, 0.82f, 0.46f, org++);
                DrawSilkFilament(c, gu, gv, bz + 0.006f, gYaw + rng.Range(-0.2f, 0.2f), rng.Range(0.045f, 0.075f), 0.0014f,
                    side * 0.06f, 0.22f + bt * 0.4f, 0.80f, paleOat, 0.84f, 0.30f, org++);
            }
        }
    }

    private static void RenderInflorSpikelets(SupersampledCanvas c, string id, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // ashwire, frosttussock, duskbristle, quillsedge, veilblade, glassrush
        bool isSedge = id == "quillsedge";
        bool isRush = id == "glassrush";
        bool hasAwns = id is "duskbristle" or "frosttussock" or "ashwire";

        (Rgb glumeA, Rgb glumeB, Rgb awnCol, float rough, float glumeOptTau) = id switch
        {
            "ashwire" => (new Rgb(0.28f, 0.28f, 0.27f), new Rgb(0.38f, 0.37f, 0.34f), new Rgb(0.35f, 0.34f, 0.30f), 0.86f, 0.44f),
            "duskbristle" => (new Rgb(0.16f, 0.085f, 0.048f), new Rgb(0.24f, 0.14f, 0.075f), new Rgb(0.19f, 0.10f, 0.052f), 0.82f, 0.52f),
            "frosttussock" => (new Rgb(0.30f, 0.31f, 0.28f), new Rgb(0.42f, 0.41f, 0.36f), new Rgb(0.44f, 0.43f, 0.38f), 0.84f, 0.42f),
            "glassrush" => (new Rgb(0.28f, 0.22f, 0.13f), new Rgb(0.36f, 0.30f, 0.19f), new Rgb(0.34f, 0.28f, 0.18f), 0.56f, 0.36f),
            "quillsedge" => (new Rgb(0.085f, 0.068f, 0.045f), new Rgb(0.19f, 0.16f, 0.10f), new Rgb(0.34f, 0.29f, 0.16f), 0.82f, 0.58f),
            _ => (new Rgb(0.22f, 0.28f, 0.21f), new Rgb(0.34f, 0.38f, 0.30f), new Rgb(0.32f, 0.36f, 0.28f), 0.78f, 0.42f), // veilblade
        };

        float arch = (id == "duskbristle" ? 0.065f : 0.030f) * (rng.NextFloat() > 0.5f ? 1f : -1f);
        (float u, float v, float z) AxisPos(float t) =>
            (0.065f + t * 0.615f, 0.50f + arch * MathF.Sin(t * MathF.PI * 0.85f) * t, 0.022f + 0.012f * MathF.Sin(t * MathF.PI));

        DrawSpineCurve(c, AxisPos, 0.0042f, 0.0012f, 0.02f, 0.36f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 42);
        ushort org = 1;

        if (isSedge)
        {
            // Compact dark-bracted cylindrical/ovoid sedge spikes (2-3 spaced spikes along axis)
            float[] spikeTs = { 0.34f, 0.62f, 0.86f };
            for (int s = 0; s < spikeTs.Length; s++)
            {
                var (su, sv, sz) = AxisPos(spikeTs[s]);
                float side = (s % 2 == 0) ? 1f : -1f;
                float sYaw = s == 2 ? rng.Range(-0.08f, 0.08f) : side * rng.Range(0.28f, 0.45f);
                float spikeLen = s == 2 ? 0.14f : 0.12f;
                for (int k = 0; k < 14; k++)
                {
                    float kt = k / 13f;
                    float ku = su + MathF.Cos(sYaw) * (kt * spikeLen);
                    float kv = sv + MathF.Sin(sYaw) * (kt * spikeLen);
                    float kSide = (k % 2 == 0) ? 1f : -1f;
                    DrawPetalOrGlume(c, ku, kv, sz + 0.005f + (k % 3) * 0.003f, sYaw + kSide * 0.34f,
                        0.036f, 0.011f, 0.16f + spikeTs[s] * 0.4f, 0.78f,
                        k % 3 == 0 ? glumeB : glumeA, rough, glumeOptTau, org++);
                }
            }
            return;
        }

        if (isRush)
        {
            // Lateral/terminal chaffy translucent tan spikelet clusters + pointed involucral bract
            var (tu, tv, tz) = AxisPos(0.45f);
            DrawLeaf3D(c, tu, tv, tz + 0.002f, rng.Range(-0.10f, 0.10f), 0.38f, 0.0065f,
                0.03f, 0f, 0.05f, 0.25f, 0.45f, LeafStyle.Needle, pal, org++, ref rng);
            int clusters = 9;
            for (int i = 0; i < clusters; i++)
            {
                float ct = 0.26f + 0.56f * (i / (float)(clusters - 1));
                var (cu, cv, cz) = AxisPos(ct);
                float side = (i % 2 == 0) ? 1f : -1f;
                float cYaw = side * rng.Range(0.45f, 0.95f);
                float ped = rng.Range(0.03f, 0.08f);
                float eu = cu + MathF.Cos(cYaw) * ped;
                float ev = cv + MathF.Sin(cYaw) * ped;
                DrawStraightPetiole(c, cu, cv, cz, eu, ev, cz + 0.004f, 0.0020f, 0.0010f, 0.16f, 0.24f, pal.StemColor, pal.StemRoughness, 0.94f, 0);
                for (int g = 0; g < 5; g++)
                {
                    float gYaw = cYaw + (g - 2) * 0.24f;
                    DrawPetalOrGlume(c, eu, ev, cz + 0.006f + g * 0.002f, gYaw, rng.Range(0.034f, 0.052f), 0.0095f,
                        0.20f + ct * 0.3f, 0.76f, g % 2 == 0 ? glumeA : glumeB, rough, glumeOptTau, org++);
                }
            }
            return;
        }

        // Open panicle/raceme spikelets (ashwire, duskbristle, frosttussock, veilblade)
        int nodes = 10;
        for (int i = 0; i < nodes; i++)
        {
            float nt = 0.10f + 0.84f * (i / (float)(nodes - 1));
            var (nu, nv, nz) = AxisPos(nt);
            float side = (i % 2 == 0) ? 1f : -1f;
            float bYaw = side * rng.Range(0.35f, 0.76f) + arch * 1.1f * nt;
            float bLen = rng.Range(0.07f, 0.15f) * (1.0f - 0.35f * nt);
            float eu = nu + MathF.Cos(bYaw) * bLen;
            float ev = nv + MathF.Sin(bYaw) * bLen;
            DrawStraightPetiole(c, nu, nv, nz, eu, ev, nz + 0.004f, 0.0018f, 0.0008f, 0.14f + nt * 0.35f, 0.24f + nt * 0.35f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

            int spCount = 2;
            for (int s = 0; s < spCount; s++)
            {
                float st = s == 0 ? 0.55f : 1.0f;
                float su = nu + (eu - nu) * st;
                float sv = nv + (ev - nv) * st;
                float sYaw = bYaw + (s == 0 ? side * 0.24f : rng.Range(-0.14f, 0.14f));
                for (int g = -1; g <= 1; g++)
                {
                    DrawPetalOrGlume(c, su, sv, nz + 0.006f + Math.Abs(g) * 0.002f, sYaw + g * 0.16f,
                        rng.Range(0.038f, 0.058f), 0.0075f, 0.18f + nt * 0.4f, 0.78f,
                        g == 0 ? glumeB : glumeA, rough, glumeOptTau, org++);
                }
                if (hasAwns)
                {
                    for (int a = 0; a < 2; a++)
                    {
                        DrawSilkFilament(c, su + MathF.Cos(sYaw) * 0.025f, sv + MathF.Sin(sYaw) * 0.025f, nz + 0.010f,
                            sYaw + (a == 0 ? -0.15f : 0.15f), rng.Range(0.055f, 0.105f), 0.0013f,
                            side * 0.06f, 0.26f + nt * 0.4f, 0.84f, awnCol, rough, 0.40f, org++);
                    }
                }
            }
        }
    }

    private static void RenderInflorCompoundFlorets(SupersampledCanvas c, string id, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // fenfoam, heddlelace, paddlerib: airy branching compound corymb/umbel/verticil clusters of tiny 4-5 petal florets
        bool isUmbel = id == "heddlelace";
        bool isVerticil = id == "paddlerib";

        Rgb petalCol = id switch
        {
            "paddlerib" => new Rgb(0.46f, 0.40f, 0.48f), // pale lilac-ivory
            "heddlelace" => new Rgb(0.56f, 0.55f, 0.50f), // crisp ivory-cream
            _ => new Rgb(0.54f, 0.50f, 0.38f), // fenfoam warm cream-ivory
        };
        Rgb antherCol = id == "paddlerib" ? new Rgb(0.42f, 0.30f, 0.14f) : new Rgb(0.48f, 0.36f, 0.12f);

        float arch = rng.Range(-0.028f, 0.028f);
        (float u, float v, float z) StemPos(float t) =>
            (0.065f + t * (isUmbel ? 0.24f : isVerticil ? 0.54f : 0.46f), 0.50f + arch * MathF.Sin(t * MathF.PI), 0.020f + 0.010f * t);

        DrawSpineCurve(c, StemPos, 0.0052f, 0.0020f, 0.02f, 0.28f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 32);
        ushort org = 1;

        void DrawTinyFloret(float fu, float fv, float fz, float baseAngle, float radius, float tauBase, ref DeterministicRng localRng)
        {
            int petals = 5;
            for (int p = 0; p < petals; p++)
            {
                float ang = baseAngle + p * MathF.Tau / petals + localRng.Range(-0.08f, 0.08f);
                DrawPetalOrGlume(c, fu, fv, fz + (p % 2) * 0.002f, ang, radius, radius * 0.38f,
                    tauBase, tauBase + 0.18f, petalCol, 0.56f, 0.24f, org);
            }
            DrawSphereElement(c, fu, fv, fz + 0.006f, radius * 0.24f, tauBase + 0.08f, tauBase + 0.20f, antherCol, 0.68f, 0.68f, org);
            org++;
        }

        if (isUmbel)
        {
            // Compound Apiaceae umbel: primary rays -> secondary umbellets
            var (hu, hv, hz) = StemPos(1.0f);
            int primaryRays = 7;
            for (int r = 0; r < primaryRays; r++)
            {
                float rf = (r / (float)(primaryRays - 1)) * 2f - 1f;
                float rYaw = rf * 1.12f + rng.Range(-0.06f, 0.06f);
                float rLen = rng.Range(0.24f, 0.34f) * (1.0f - 0.16f * MathF.Abs(rf));
                float ru = hu + MathF.Cos(rYaw) * rLen;
                float rv = hv + MathF.Sin(rYaw) * rLen;
                float rz = hz + 0.012f;
                DrawStraightPetiole(c, hu, hv, hz, ru, rv, rz, 0.0024f, 0.0012f, 0.16f, 0.34f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

                int subRays = 5;
                for (int s = 0; s < subRays; s++)
                {
                    float sf = (s / (float)(subRays - 1)) * 2f - 1f;
                    float sYaw = rYaw + sf * 0.85f + rng.Range(-0.08f, 0.08f);
                    float sLen = rng.Range(0.065f, 0.115f);
                    float fu = ru + MathF.Cos(sYaw) * sLen;
                    float fv = rv + MathF.Sin(sYaw) * sLen;
                    float fz = rz + 0.008f + (s % 2) * 0.004f;
                    DrawStraightPetiole(c, ru, rv, rz, fu, fv, fz, 0.0015f, 0.0008f, 0.32f, 0.46f, pal.StemColor, pal.StemRoughness, 0.93f, 0);
                    DrawTinyFloret(fu, fv, fz + 0.004f, rng.Range(0f, MathF.Tau), rng.Range(0.022f, 0.030f), 0.48f, ref rng);
                }
            }
            return;
        }

        if (isVerticil)
        {
            // Tiered whorls of tiny florets on slender radiating pedicels
            float[] tierTs = { 0.28f, 0.56f, 0.82f, 1.0f };
            for (int t = 0; t < tierTs.Length; t++)
            {
                var (tu, tv, tz) = StemPos(tierTs[t]);
                int spokes = t == 3 ? 5 : 6;
                float env = 1.0f - 0.16f * t;
                for (int s = 0; s < spokes; s++)
                {
                    float sf = (s / (float)Math.Max(1, spokes - 1)) * 2f - 1f;
                    float yaw = sf * 1.15f + rng.Range(-0.08f, 0.08f);
                    float ped = rng.Range(0.075f, 0.135f) * env;
                    float fu = tu + MathF.Cos(yaw) * ped;
                    float fv = tv + MathF.Sin(yaw) * ped;
                    float fz = tz + 0.008f + (s % 2) * 0.005f;
                    DrawStraightPetiole(c, tu, tv, tz, fu, fv, fz, 0.0018f, 0.0009f, 0.16f + tierTs[t] * 0.3f, 0.30f + tierTs[t] * 0.3f, pal.StemColor, pal.StemRoughness, 0.94f, 0);
                    DrawTinyFloret(fu, fv, fz + 0.004f, rng.Range(0f, MathF.Tau), rng.Range(0.022f, 0.032f), 0.32f + tierTs[t] * 0.3f, ref rng);
                }
            }
            return;
        }

        // fenfoam: airy branching compound corymb
        int cBranches = 6;
        for (int b = 0; b < cBranches; b++)
        {
            float bt = 0.25f + 0.75f * (b / (float)(cBranches - 1));
            var (bu, bv, bz) = StemPos(bt);
            float side = (b % 2 == 0) ? 1f : -1f;
            float bYaw = b == cBranches - 1 ? rng.Range(-0.10f, 0.10f) : side * rng.Range(0.45f, 0.95f);
            float bLen = rng.Range(0.16f, 0.26f) * (1.0f - 0.25f * bt);
            float ru = bu + MathF.Cos(bYaw) * bLen;
            float rv = bv + MathF.Sin(bYaw) * bLen;
            DrawStraightPetiole(c, bu, bv, bz, ru, rv, bz + 0.008f, 0.0024f, 0.0011f, 0.14f + bt * 0.3f, 0.30f + bt * 0.3f, pal.StemColor, pal.StemRoughness, 0.94f, 0);

            int fCount = 5;
            for (int f = 0; f < fCount; f++)
            {
                float ff = (f / (float)(fCount - 1)) * 2f - 1f;
                float fYaw = bYaw + ff * 0.78f + rng.Range(-0.08f, 0.08f);
                float fLen = rng.Range(0.045f, 0.085f);
                float fu = ru + MathF.Cos(fYaw) * fLen;
                float fv = rv + MathF.Sin(fYaw) * fLen;
                float fz = bz + 0.012f + (f % 2) * 0.004f;
                DrawStraightPetiole(c, ru, rv, bz + 0.008f, fu, fv, fz, 0.0015f, 0.0008f, 0.28f + bt * 0.3f, 0.42f + bt * 0.3f, pal.StemColor, pal.StemRoughness, 0.93f, 0);
                DrawTinyFloret(fu, fv, fz + 0.004f, rng.Range(0f, MathF.Tau), rng.Range(0.022f, 0.030f), 0.42f + bt * 0.2f, ref rng);
            }
        }
    }

    private static void RenderInflorHallowsting(SupersampledCanvas c, SpeciesPalette pal, ref DeterministicRng rng)
    {
        // Pendant hairy/bristled pale-ochre nettle-like catkin/raceme tassels hanging cleanly from a thin axis
        float curve = rng.Range(-0.045f, 0.045f);
        (float u, float v, float z) AxisPos(float t) =>
            (0.065f + t * 0.735f, 0.50f + curve * MathF.Sin(t * MathF.PI * 1.2f) * t, 0.022f + 0.010f * MathF.Sin(t * MathF.PI));

        DrawSpineCurve(c, AxisPos, 0.0038f, 0.0012f, 0.02f, 0.45f, pal.StemColor, pal.StemRoughness, 0.95f, 0, 44);

        Rgb ochreFloret = new(0.38f, 0.31f, 0.14f);
        Rgb paleBristle = new(0.46f, 0.40f, 0.22f);
        ushort org = 1;

        int glomerules = 14;
        for (int g = 0; g < glomerules; g++)
        {
            float gt = 0.08f + 0.88f * (g / (float)(glomerules - 1));
            var (gu, gv, gz) = AxisPos(gt);
            float env = 0.72f + 0.34f * MathF.Sin(MathF.PI * gt);

            // Short lateral catkin cluster of 4 bristly florets + fine stinging hairs
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = side * rng.Range(0.65f, 1.15f);
                float off = rng.Range(0.015f, 0.042f) * env;
                float fu = gu + MathF.Cos(yaw) * off;
                float fv = gv + MathF.Sin(yaw) * off;
                DrawStraightPetiole(c, gu, gv, gz, fu, fv, gz + 0.004f, 0.0016f, 0.0009f, 0.16f + gt * 0.4f, 0.24f + gt * 0.4f, pal.StemColor, pal.StemRoughness, 0.93f, 0);

                for (int k = 0; k < 4; k++)
                {
                    float kYaw = yaw + (k - 1.5f) * 0.42f;
                    DrawPetalOrGlume(c, fu, fv, gz + 0.008f, kYaw, 0.024f * env, 0.0085f,
                        0.20f + gt * 0.4f, 0.75f, ochreFloret, 0.78f, 0.48f, org++);
                }
                for (int h = 0; h < 3; h++)
                {
                    float hYaw = yaw + rng.Range(-0.7f, 0.7f);
                    DrawSilkFilament(c, fu, fv, gz + 0.010f, hYaw, rng.Range(0.032f, 0.056f) * env, 0.0013f,
                        side * 0.05f, 0.24f + gt * 0.4f, 0.80f, paleBristle, 0.82f, 0.38f, org++);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // 3D Organ Rasterizers
    // -------------------------------------------------------------------------
    private static void DrawSpineCurve(
        SupersampledCanvas c,
        Func<float, (float u, float v, float z)> eval,
        float r0,
        float r1,
        float tau0,
        float tau1,
        Rgb color,
        float roughness,
        float optTau,
        ushort organId,
        int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            float t0 = i / (float)steps;
            float t1 = (i + 1) / (float)steps;
            var p0 = eval(t0);
            var p1 = eval(t1);
            float rad0 = MathHelperLerp(r0, r1, t0);
            float rad1 = MathHelperLerp(r0, r1, t1);
            float g0 = MathHelperLerp(tau0, tau1, t0);
            float g1 = MathHelperLerp(tau0, tau1, t1);
            DrawCapsuleSegment(c, p0.u, p0.v, p0.z, p1.u, p1.v, p1.z, rad0, rad1, g0, g1, color, roughness, optTau, organId);
        }
    }

    private static void DrawStraightPetiole(
        SupersampledCanvas c,
        float u0, float v0, float z0,
        float u1, float v1, float z1,
        float r0, float r1,
        float tau0, float tau1,
        Rgb color, float roughness, float optTau, ushort organId)
    {
        DrawCapsuleSegment(c, u0, v0, z0, u1, v1, z1, r0, r1, tau0, tau1, color, roughness, optTau, organId);
    }

    private static void DrawCapsuleSegment(
        SupersampledCanvas c,
        float u0, float v0, float z0,
        float u1, float v1, float z1,
        float r0, float r1,
        float tau0, float tau1,
        Rgb color, float roughness, float optTau, ushort organId)
    {
        float maxR = MathF.Max(r0, r1) + 2.0f / c.S;
        int minX = Math.Clamp((int)MathF.Floor((MathF.Min(u0, u1) - maxR) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((MathF.Max(u0, u1) + maxR) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((MathF.Min(v0, v1) - maxR) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((MathF.Max(v0, v1) + maxR) * c.S), 0, c.S - 1);

        float du = u1 - u0;
        float dv = v1 - v0;
        float lenSq = MathF.Max(1e-8f, du * du + dv * dv);
        float invLen = 1.0f / MathF.Sqrt(lenSq);
        float ax = du * invLen;
        float ay = dv * invLen;
        float aa = 1.15f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float t = Math.Clamp(((u - u0) * du + (v - v0) * dv) / lenSq, 0f, 1f);
                float cu = u0 + du * t;
                float cv = v0 + dv * t;
                float cz = z0 + (z1 - z0) * t;
                float r = MathHelperLerp(r0, r1, t);

                float dx = u - cu;
                float dy = v - cv;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float sdf = r - dist;
                float cov = SmoothStep(-aa, aa, sdf);
                if (cov <= 0.01f) continue;

                float radial = Math.Clamp(dist / MathF.Max(r, 1e-5f), 0f, 1f);
                float zSurf = cz + r * MathF.Sqrt(MathF.Max(0f, 1f - radial * radial));

                float lat = dx * (-ay) + dy * ax;
                float nLat = Math.Clamp(lat / MathF.Max(r, 1e-5f), -0.95f, 0.95f);
                float nz = MathF.Sqrt(MathF.Max(0.05f, 1f - nLat * nLat));
                float nx = (-ay) * nLat;
                float ny = -(ax * nLat);

                float barkStripe = 0.88f + 0.24f * ValueNoise2D(u * 65f + v * 12f, v * 90f);
                Rgb col = color * barkStripe;

                int idx = py * c.S + px;
                WriteTexel(c, idx, zSurf, cov, col, nx, ny, nz, roughness, MathHelperLerp(tau0, tau1, t), optTau, 0.0f, organId);
            }
        }
    }

    private static void DrawAxillaryBud(
        SupersampledCanvas c,
        float cu, float cv, float cz,
        float yaw, float size, float tau,
        Rgb color, float roughness, float optTau, ushort organId)
    {
        float cosY = MathF.Cos(yaw), sinY = MathF.Sin(yaw);
        float maxR = size * 1.4f + 2f / c.S;
        int minX = Math.Clamp((int)MathF.Floor((cu - maxR) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((cu + maxR) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((cv - maxR) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((cv + maxR) * c.S), 0, c.S - 1);
        float aa = 1.15f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float du = u - cu, dv = v - cv;
                float lx = (du * cosY + dv * sinY) / size;
                float ly = (-du * sinY + dv * cosY) / (size * 0.58f);
                float r2 = lx * lx + ly * ly;
                float sdf = (1.0f - MathF.Sqrt(r2)) * size * 0.6f;
                float cov = SmoothStep(-aa, aa, sdf);
                if (cov <= 0.01f) continue;

                float zSurf = cz + size * 0.45f * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Min(1f, r2)));
                float nx = lx * cosY - ly * sinY;
                float ny = -(lx * sinY + ly * cosY);
                float nz = MathF.Sqrt(MathF.Max(0.15f, 1f - MathF.Min(0.85f, nx * nx + ny * ny)));
                float shade = 0.85f + 0.30f * SmoothStep(-0.4f, 0.8f, lx);
                WriteTexel(c, py * c.S + px, zSurf, cov, color * shade, nx, ny, nz, roughness, tau, optTau, 0.02f, organId);
            }
        }
    }

    private static void DrawSilkFilament(
        SupersampledCanvas c,
        float baseU, float baseV, float baseZ,
        float yaw, float len, float halfW, float archCurve,
        float tau0, float tau1, Rgb color, float roughness, float optTau, ushort organId)
    {
        float cosY = MathF.Cos(yaw), sinY = MathF.Sin(yaw);
        float fwdU = cosY, fwdV = sinY;
        float latU = -sinY, latV = cosY;

        float tipU = baseU + fwdU * len + latU * (archCurve * len);
        float tipV = baseV + fwdV * len + latV * (archCurve * len);
        float pad = halfW * 2.0f + MathF.Abs(archCurve) * len * 0.5f + 3f / c.S;

        int minX = Math.Clamp((int)MathF.Floor((MathF.Min(baseU, tipU) - pad) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseU, tipU) + pad) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((MathF.Min(baseV, tipV) - pad) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseV, tipV) + pad) * c.S), 0, c.S - 1);
        float aa = 1.25f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float du = u - baseU, dv = v - baseV;
                float s = (du * fwdU + dv * fwdV) / MathF.Max(len, 1e-5f);
                if (s < 0f || s > 1f) continue;

                float midOff = archCurve * len * s * s;
                float mu = baseU + fwdU * (s * len) + latU * midOff;
                float mv = baseV + fwdV * (s * len) + latV * midOff;
                float dmdu = archCurve * 2f * s;
                float invTan = 1f / MathF.Sqrt(1f + dmdu * dmdu);
                float nxU = -(fwdV + latV * dmdu) * invTan;
                float nxV = (fwdU + latU * dmdu) * invTan;

                float latDist = MathF.Abs((u - mu) * nxU + (v - mv) * nxV);
                float hw = halfW * (1.0f - 0.58f * s * s);
                float cov = SmoothStep(-aa, aa, hw - latDist);
                // Soft tip taper so silky hairs feather naturally
                cov *= SmoothStep(1.0f, 0.72f, s);
                if (cov <= 0.01f) continue;

                float radial = Math.Clamp(latDist / MathF.Max(hw, 1e-5f), 0f, 1f);
                float nz = MathF.Sqrt(MathF.Max(0.15f, 1f - radial * radial * 0.75f));
                float nx = nxU * radial * 0.65f;
                float ny = -(nxV * radial * 0.65f);
                float zSurf = baseZ + 0.008f * MathF.Sin(s * MathF.PI * 0.8f);
                Rgb col = color * (0.86f + 0.26f * s);
                WriteTexel(c, py * c.S + px, zSurf, cov, col, nx, ny, nz, roughness, MathHelperLerp(tau0, tau1, s), optTau, Math.Clamp(0.25f + 0.75f * s, 0f, 1f), organId);
            }
        }
    }

    private static void DrawPetalOrGlume(
        SupersampledCanvas c,
        float baseU, float baseV, float baseZ,
        float yaw, float len, float halfW,
        float tau0, float tau1, Rgb color, float roughness, float optTau, ushort organId)
    {
        float fwdU = MathF.Cos(yaw), fwdV = MathF.Sin(yaw);
        float latU = -fwdV, latV = fwdU;
        float pad = halfW * 1.2f + 3f / c.S;
        float tipU = baseU + fwdU * len;
        float tipV = baseV + fwdV * len;

        int minX = Math.Clamp((int)MathF.Floor((MathF.Min(baseU, tipU) - pad) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseU, tipU) + pad) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((MathF.Min(baseV, tipV) - pad) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseV, tipV) + pad) * c.S), 0, c.S - 1);
        float aa = 1.15f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float du = u - baseU, dv = v - baseV;
                float s = (du * fwdU + dv * fwdV) / MathF.Max(len, 1e-5f);
                if (s < 0f || s > 1f) continue;

                float lat = du * latU + dv * latV;
                float hw = halfW * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * s)), 0.65f) * (0.70f + 0.45f * s);
                if (hw <= 1e-5f) continue;

                float sdf = hw - MathF.Abs(lat);
                float cov = SmoothStep(-aa, aa, sdf);
                if (cov <= 0.01f) continue;

                float wNorm = lat / hw;
                float zSurf = baseZ + 0.010f * MathF.Sin(s * MathF.PI) - 0.004f * wNorm * wNorm;
                float nx = latU * (-0.30f * wNorm) + fwdU * (-0.18f * MathF.Cos(s * MathF.PI));
                float ny = -(latV * (-0.30f * wNorm) + fwdV * (-0.18f * MathF.Cos(s * MathF.PI)));
                float nz = 1.0f;
                float inv = 1f / MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                Rgb col = color * (0.86f + 0.24f * s);
                WriteTexel(c, py * c.S + px, zSurf, cov, col, nx * inv, ny * inv, nz * inv, roughness, MathHelperLerp(tau0, tau1, s), optTau, 0.85f, organId);
            }
        }
    }

    private static void DrawSphereElement(
        SupersampledCanvas c,
        float cu, float cv, float cz, float r,
        float tau0, float tau1, Rgb color, float roughness, float optTau, ushort organId)
    {
        float maxR = r + 2f / c.S;
        int minX = Math.Clamp((int)MathF.Floor((cu - maxR) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((cu + maxR) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((cv - maxR) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((cv + maxR) * c.S), 0, c.S - 1);
        float aa = 1.15f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float dx = u - cu, dy = v - cv;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float cov = SmoothStep(-aa, aa, r - dist);
                if (cov <= 0.01f) continue;

                float radial = Math.Clamp(dist / MathF.Max(r, 1e-5f), 0f, 1f);
                float nz = MathF.Sqrt(MathF.Max(0.05f, 1f - radial * radial));
                float nx = dx / MathF.Max(r, 1e-5f);
                float ny = -(dy / MathF.Max(r, 1e-5f));
                float zSurf = cz + r * nz;
                float tau = MathHelperLerp(tau0, tau1, radial);
                WriteTexel(c, py * c.S + px, zSurf, cov, color, nx, ny, nz, roughness, tau, optTau, 0.85f, organId);
            }
        }
    }

    private static void DrawLeaf3D(
        SupersampledCanvas c,
        float baseU, float baseV, float baseZ,
        float yaw, float len, float halfW,
        float pitchZ, float roll, float archCurve,
        float tauBase, float tauSpan,
        LeafStyle style, SpeciesPalette pal,
        ushort organId, ref DeterministicRng rng,
        float sCurve = 0f)
    {
        float cosY = MathF.Cos(yaw), sinY = MathF.Sin(yaw);
        float fwdU = cosY, fwdV = sinY;
        float latU = -sinY, latV = cosY;

        float tipU = baseU + fwdU * len + latU * (archCurve * len * 0.85f);
        float tipV = baseV + fwdV * len + latV * (archCurve * len * 0.85f);
        float pad = halfW * 1.55f + (MathF.Abs(archCurve) + MathF.Abs(sCurve)) * len * 0.45f + 4f / c.S;

        int minX = Math.Clamp((int)MathF.Floor((MathF.Min(baseU, tipU) - pad) * c.S), 0, c.S - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseU, tipU) + pad) * c.S), 0, c.S - 1);
        int minY = Math.Clamp((int)MathF.Floor((MathF.Min(baseV, tipV) - pad) * c.S), 0, c.S - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling((MathF.Max(baseV, tipV) + pad) * c.S), 0, c.S - 1);

        float leafVar = rng.Range(-0.11f, 0.11f);
        float veinAngleTan = 0.72f;
        float aa = 1.20f / c.S;

        for (int py = minY; py <= maxY; py++)
        {
            float v = (py + 0.5f) / c.S;
            if (v < SafeVMin || v > SafeVMax) continue;
            for (int px = minX; px <= maxX; px++)
            {
                float u = (px + 0.5f) / c.S;
                if (u < SafeUMin || u > SafeUMax) continue;
                float du = u - baseU;
                float dv = v - baseV;

                float sApprox = (du * fwdU + dv * fwdV) / MathF.Max(len, 1e-5f);
                if (sApprox < -0.20f || sApprox > 1.12f) continue;

                float s = Math.Clamp(sApprox, -0.17f, 1.05f);
                float midOff = archCurve * len * s * (s - 0.15f) + sCurve * len * MathF.Sin(s * MathF.PI * 1.35f) * 0.30f;
                float mu = baseU + fwdU * (s * len) + latU * midOff;
                float mv = baseV + fwdV * (s * len) + latV * midOff;
                float dmdu = archCurve * (2f * s - 0.15f) + sCurve * (MathF.PI * 1.35f * 0.30f) * MathF.Cos(s * MathF.PI * 1.35f);
                float invTan = 1f / MathF.Sqrt(1f + dmdu * dmdu);
                float txU = (fwdU + latU * dmdu) * invTan;
                float txV = (fwdV + latV * dmdu) * invTan;
                float nxU = -txV;
                float nxV = txU;

                float latDist = (u - mu) * nxU + (v - mv) * nxV;
                if (s < 0f)
                {
                    if (style != LeafStyle.Sagittate && style != LeafStyle.CordatePad) continue;
                    if (style == LeafStyle.Sagittate && s < -0.155f) continue;
                    if (style == LeafStyle.CordatePad && s < -0.10f) continue;
                }
                if (s > 1.005f) continue;

                float sClamped = Math.Clamp(s, 0f, 1f);
                float orgUndul = 1.0f + 0.028f * MathF.Sin(sClamped * 17.0f + organId * 2.3f) * SmoothStep(0.08f, 0.25f, sClamped) * SmoothStep(0.98f, 0.80f, sClamped);
                float localHalfW = halfW * EvaluateHalfWidth(s, style, pal) * orgUndul;
                if (localHalfW <= 1e-5f) continue;

                float wNorm = latDist / localHalfW;
                float absW = MathF.Abs(wNorm);
                float sdf = localHalfW - MathF.Abs(latDist);

                // Sagittate basal V-sinus notch or cordate pad basal sinus
                if (style == LeafStyle.Sagittate && s < 0.06f)
                {
                    float sinFrac = Math.Clamp((0.06f - s) / 0.215f, 0f, 1f);
                    float innerHalfW = halfW * 0.46f * MathF.Pow(sinFrac, 0.75f);
                    sdf = MathF.Min(sdf, MathF.Abs(latDist) - innerHalfW);
                }
                else if (style == LeafStyle.CordatePad && pal.HasCordateSinus && s < 0.08f)
                {
                    float sinFrac = Math.Clamp((0.08f - s) / 0.18f, 0f, 1f);
                    float innerHalfW = halfW * 0.14f * MathF.Pow(sinFrac, 0.85f);
                    sdf = MathF.Min(sdf, MathF.Abs(latDist) - innerHalfW);
                }

                float cov = SmoothStep(-aa, aa, sdf);
                if (cov <= 0.01f) continue;

                float zArch = pitchZ * len * sClamped + 0.020f * MathF.Sin(sClamped * MathF.PI);
                float cup = 0.026f * absW * absW + 0.005f * MathF.Sin(sClamped * MathF.PI * 2.0f) * absW;
                float rollZ = roll * latDist;
                float zBase = baseZ + zArch + cup + rollZ;

                float midribWidth = style == LeafStyle.LorateStrap ? 0.095f * (1.0f - 0.55f * sClamped) : 0.045f * (1.0f - 0.65f * sClamped);
                float midribMask = MathF.Exp(-MathF.Pow(absW / MathF.Max(0.010f, midribWidth), 2f));

                float veinMask = 0f;
                float veinGradS = 0f;
                float veinGradW = 0f;
                float bullateBump = 0f;

                if (style == LeafStyle.Needle)
                {
                    float keel = MathF.Max(0f, 1f - absW);
                    zBase += 0.005f * keel;
                    veinMask = midribMask * 0.40f;
                    veinGradW = -MathF.Sign(wNorm) * 0.32f;
                }
                else if (pal.VenationClass == 2 || style == LeafStyle.Blade)
                {
                    float striaPhase = absW * 16f * MathF.PI;
                    float stria = 0.5f + 0.5f * MathF.Cos(striaPhase);
                    veinMask = MathF.Max(midribMask, MathF.Pow(stria, 4f) * 0.48f);
                    veinGradW = -MathF.Sign(wNorm) * (0.24f + 0.07f * MathF.Sin(striaPhase));
                }
                else if (pal.VenationClass == 1 || style == LeafStyle.CordatePad)
                {
                    float cx = (s - 0.22f) * len;
                    float cy = latDist;
                    float radDist = MathF.Sqrt(cx * cx + cy * cy);
                    float radNorm = Math.Clamp(radDist / MathF.Max(0.01f, len * 0.72f), 0f, 1f);
                    float hubFade = SmoothStep(0.008f, 0.045f * len, radDist);
                    float ang = MathF.Atan2(cy, cx);
                    float rays = MathF.Pow(0.5f + 0.5f * MathF.Cos(ang * 11.0f + 0.14f * MathF.Sin(radNorm * 6f)), 8.0f) * hubFade * (1.0f - 0.45f * radNorm);
                    float bifurcate = MathF.Pow(0.5f + 0.5f * MathF.Cos(ang * 22.0f), 10.0f) * SmoothStep(0.32f, 0.65f, radNorm) * (1.0f - 0.35f * radNorm);
                    veinMask = MathF.Max(midribMask * (s > 0.14f ? 0.55f : 0f), MathF.Max(rays * 0.58f, bifurcate * 0.38f));
                    float dAng = MathF.Sin(ang * 11.0f) * hubFade * (1.0f - 0.45f * radNorm);
                    veinGradS = -(cy / MathF.Max(0.005f, radDist)) * dAng * 0.055f;
                    veinGradW = (cx / MathF.Max(0.005f, radDist)) * dAng * 0.055f;
                }
                else
                {
                    float veinCoord = sClamped * 7.0f - veinAngleTan * MathF.Pow(absW, 0.84f) * 1.95f;
                    float fracVein = veinCoord - MathF.Floor(veinCoord);
                    float dVein = MathF.Abs(fracVein - 0.5f) * 2f;
                    float secVein = MathF.Exp(-MathF.Pow((1f - dVein) * 6.5f, 2f)) * SmoothStep(0.03f, 0.14f, absW) * SmoothStep(0.96f, 0.62f, absW);
                    float tert = 0.5f + 0.5f * MathF.Sin(sClamped * 42f + absW * 26f) * MathF.Cos(sClamped * 29f - absW * 34f);
                    veinMask = MathF.Max(midribMask, secVein * 0.65f);
                    bullateBump = 0.0018f * MathF.Sin(Math.Clamp(dVein, 0f, 1f) * MathF.PI) * (1f - absW * 0.6f) + 0.0005f * tert;
                    veinGradS = MathF.Cos(fracVein * MathF.Tau) * 0.16f * (1f - midribMask);
                    veinGradW = -MathF.Sign(wNorm) * (0.18f * absW + 0.12f * MathF.Sin(fracVein * MathF.Tau) * (1f - absW));
                }

                float zSurf = zBase + 0.0032f * midribMask + 0.0008f * veinMask + bullateBump;

                float dLocalS = -(pitchZ + 0.04f * MathF.Cos(sClamped * MathF.PI)) + veinGradS;
                float dLocalW = -(roll + 0.18f * wNorm) + veinGradW;

                float masterMod = 1.0f;
                float masterGradU = 0f, masterGradV = 0f;
                Rgb masterTint = pal.LeafTop;
                if (pal.Master != null)
                {
                    SampleMaster(pal.Master, sClamped, wNorm * 0.5f + 0.5f, organId, out masterTint, out masterMod, out masterGradU, out masterGradV);
                }
                else
                {
                    float meso = ValueNoise2D(sClamped * 28f + organId * 3.7f, wNorm * 22f + organId * 5.3f);
                    masterMod = 0.88f + 0.24f * meso;
                    masterGradU = (ValueNoise2D(sClamped * 28f + 0.2f + organId * 3.7f, wNorm * 22f) - meso) * 0.14f;
                    masterGradV = (ValueNoise2D(sClamped * 28f + organId * 3.7f, wNorm * 22f + 0.2f) - meso) * 0.14f;
                }

                float nxWorld = txU * dLocalS + nxU * dLocalW + masterGradU;
                float nyWorld = -(txV * dLocalS + nxV * dLocalW + masterGradV);
                float nzWorld = 1.0f;
                float invN = 1.0f / MathF.Sqrt(nxWorld * nxWorld + nyWorld * nyWorld + nzWorld * nzWorld);
                nxWorld *= invN;
                nyWorld *= invN;
                nzWorld *= invN;

                float tipFactor = SmoothStep(0.35f, 0.96f, sClamped);
                float marginFactor = SmoothStep(0.76f, 0.99f, absW);
                Rgb baseCol = Rgb.Lerp(pal.LeafTop, pal.LeafTip, tipFactor * 0.58f);
                if (pal.Master != null)
                {
                    float lumM = MathF.Max(0.01f, 0.2126f * masterTint.R + 0.7152f * masterTint.G + 0.0722f * masterTint.B);
                    float lumB = MathF.Max(0.01f, 0.2126f * baseCol.R + 0.7152f * baseCol.G + 0.0722f * baseCol.B);
                    Rgb matchedMaster = ClampFoliage(masterTint * (lumB / lumM), 0.28f);
                    baseCol = Rgb.Lerp(baseCol, matchedMaster, 0.48f);
                }
                baseCol = baseCol * (1.0f + leafVar) * MathHelperLerp(1.0f, masterMod, 0.85f);

                // Subtle clover chevron watermark (trifold, hushclover)
                if (pal.HasChevron)
                {
                    float chevCenter = 0.42f + 0.16f * absW;
                    float chev = MathF.Exp(-MathF.Pow((sClamped - chevCenter) * 14f, 2f)) * SmoothStep(0.95f, 0.55f, absW);
                    baseCol = Rgb.Lerp(baseCol, baseCol * 1.65f + new Rgb(0.018f, 0.026f, 0.014f), chev * 0.68f);
                }

                // Organic recessed or pale-midrib venation (never bright vector zigzags!)
                float veinBlend = style == LeafStyle.LorateStrap ? midribMask * 0.75f + veinMask * 0.22f : veinMask * 0.34f;
                baseCol = Rgb.Lerp(baseCol, pal.LeafVein, veinBlend);
                baseCol = Rgb.Lerp(baseCol, pal.MarginTint, marginFactor * pal.MarginBlush);

                float rough = MathHelperLerp(pal.FrontRoughness, pal.VeinRoughness, veinMask * 0.80f);
                rough = Math.Clamp(rough + 0.05f * (1f - masterMod), 0.15f, 0.96f);
                float optTau = Math.Clamp(MathHelperLerp(pal.BaseOpticalTau, pal.MidribOpticalTau, MathF.Max(midribMask, veinMask * 0.65f)), 0.12f, 0.78f);

                float localDist = Math.Clamp(0.68f * sClamped + 0.32f * absW, 0f, 1f);
                float tau = Math.Clamp(tauBase + localDist * tauSpan, 0.02f, 0.98f);
                float flex = Math.Clamp(0.15f + 0.85f * sClamped, 0f, 1f);

                WriteTexel(c, py * c.S + px, zSurf, cov, baseCol, nxWorld, nyWorld, nzWorld, rough, tau, optTau, flex, organId);
            }
        }
    }

    private static float EvaluateHalfWidth(float s, LeafStyle style, SpeciesPalette pal)
    {
        if (style == LeafStyle.Sagittate && s < 0f)
        {
            float t = Math.Clamp((-s) / 0.155f, 0f, 1f);
            return 0.96f - 0.52f * t;
        }
        if (style == LeafStyle.CordatePad && s < 0f)
        {
            float u = Math.Clamp((s + 0.10f) / 1.10f, 0f, 1f);
            return MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(2f * u - 1f, 2f)));
        }

        float sClamped = Math.Clamp(s, 0f, 1f);
        float w;
        if (pal.WidthProfile is { Length: >= 3 } prof && style is not (LeafStyle.Needle or LeafStyle.Blade or LeafStyle.FernPinna or LeafStyle.Sagittate or LeafStyle.CordatePad or LeafStyle.Obcordate or LeafStyle.LorateStrap or LeafStyle.Lanceolate))
        {
            float q = sClamped * (prof.Length - 1);
            int a = Math.Min((int)q, prof.Length - 2);
            float f = q - a;
            float p0 = prof[Math.Max(0, a - 1)];
            float p1 = prof[a];
            float p2 = prof[a + 1];
            float p3 = prof[Math.Min(prof.Length - 1, a + 2)];
            float m0 = a == 0 ? (p2 - p1) : 0.5f * (p2 - p0);
            float m1 = a + 2 >= prof.Length ? (p2 - p1) : 0.5f * (p3 - p1);
            float f2 = f * f;
            float f3 = f2 * f;
            float interp = (2f * f3 - 3f * f2 + 1f) * p1 + (f3 - 2f * f2 + f) * m0
                + (-2f * f3 + 3f * f2) * p2 + (f3 - f2) * m1;
            w = MathF.Max(0f, interp);
        }
        else
        {
            float sin = MathF.Max(0f, MathF.Sin(MathF.PI * sClamped));
            w = style switch
            {
                LeafStyle.Needle => MathF.Min(1f, 0.55f + sClamped * 6f) * (sClamped > 0.80f ? MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow((sClamped - 0.80f) / 0.20f, 2f))) : 1f),
                LeafStyle.Blade => MathF.Pow(1f - sClamped, 0.72f) * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * sClamped * 0.5f)), 0.16f),
                LeafStyle.CordatePad => MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(2f * ((sClamped + 0.10f) / 1.10f) - 1f, 2f))),
                LeafStyle.Obcordate => MathF.Pow(sin, 0.55f) * (0.65f + 0.55f * sClamped),
                LeafStyle.Sagittate => MathF.Pow(MathF.Max(0f, 1f - sClamped), 0.72f) * (0.96f - 0.14f * sClamped),
                LeafStyle.Lanceolate => MathF.Pow(sin, 0.78f) * (1.28f - 0.56f * sClamped),
                LeafStyle.LorateStrap => MathF.Pow(sin, 0.42f) * (1.0f - 0.24f * sClamped) * (1.0f + 0.06f * MathF.Sin(sClamped * 18f)),
                LeafStyle.FernPinna => MathF.Pow(sin, 0.70f) * (1.16f - 0.44f * sClamped),
                _ => MathF.Pow(sin, 0.78f) * (1.16f - 0.36f * sClamped),
            };
        }

        if (style == LeafStyle.FernPinna)
        {
            float pinnuleWave = 0.5f - 0.5f * MathF.Cos(sClamped * MathF.Tau * 8.0f);
            float lobeMask = SmoothStep(0.05f, 0.16f, sClamped) * SmoothStep(0.96f, 0.72f, sClamped);
            w *= 1.0f - lobeMask * (0.36f * MathF.Pow(pinnuleWave, 0.65f));
        }
        else if (style == LeafStyle.Lobed)
        {
            float lobe = MathF.Pow(MathF.Sin(4f * MathF.PI * sClamped), 2f);
            w *= 1.0f - 0.34f * lobe * SmoothStep(0.08f, 0.22f, sClamped) * SmoothStep(0.96f, 0.80f, sClamped);
        }
        else if (style == LeafStyle.Serrated || pal.Serration > 0.02f)
        {
            float freq = Math.Clamp(pal.SerrationFreq, 5f, 12f);
            float phase = (sClamped * freq) % 1.0f;
            float saw = phase < 0.72f ? MathF.Pow(phase / 0.72f, 1.5f) : MathF.Pow((1f - phase) / 0.28f, 0.7f);
            float serrAmt = Math.Clamp(pal.Serration > 0.02f ? pal.Serration : 0.13f, 0.08f, 0.22f);
            float marginMask = SmoothStep(0.08f, 0.20f, sClamped) * SmoothStep(0.98f, 0.85f, sClamped);
            w *= 1.0f - marginMask * serrAmt * saw;
        }

        if (pal.TipNotchDepth > 0.01f && sClamped > 1.0f - pal.TipNotchDepth)
        {
            float nt = (sClamped - (1.0f - pal.TipNotchDepth)) / pal.TipNotchDepth;
            w *= 1.0f - 0.52f * nt * nt;
        }

        return Math.Clamp(w, 0f, 1.15f);
    }

    private static void SampleMaster(
        MasterTexture m, float u, float v, ushort organId,
        out Rgb masterLin, out float lumaMod, out float gradU, out float gradV)
    {
        float su = (u * 0.72f + (organId * 0.371f % 1.0f)) % 1.0f;
        float sv = (v * 0.72f + (organId * 0.619f % 1.0f)) % 1.0f;
        if (su < 0) su += 1f;
        if (sv < 0) sv += 1f;

        int ix = Math.Clamp((int)(su * (m.Width - 1)), 0, m.Width - 2);
        int iy = Math.Clamp((int)(sv * (m.Height - 1)), 0, m.Height - 2);
        int i0 = (iy * m.Width + ix) * 3;
        int iR = (iy * m.Width + ix + 1) * 3;
        int iD = ((iy + 1) * m.Width + ix) * 3;

        float r = SrgbToLinLut[m.Rgb[i0]];
        float g = SrgbToLinLut[m.Rgb[i0 + 1]];
        float b = SrgbToLinLut[m.Rgb[i0 + 2]];
        masterLin = new Rgb(r, g, b);

        float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
        float meanLum = MathF.Max(0.03f, 0.2126f * m.MeanLinR + 0.7152f * m.MeanLinG + 0.0722f * m.MeanLinB);
        lumaMod = Math.Clamp(lum / meanLum, 0.45f, 1.75f);

        float lumR = 0.2126f * SrgbToLinLut[m.Rgb[iR]] + 0.7152f * SrgbToLinLut[m.Rgb[iR + 1]] + 0.0722f * SrgbToLinLut[m.Rgb[iR + 2]];
        float lumD = 0.2126f * SrgbToLinLut[m.Rgb[iD]] + 0.7152f * SrgbToLinLut[m.Rgb[iD + 1]] + 0.0722f * SrgbToLinLut[m.Rgb[iD + 2]];
        gradU = (lumR - lum) / meanLum * 0.18f;
        gradV = (lumD - lum) / meanLum * 0.18f;
    }

    private static void WriteTexel(
        SupersampledCanvas c,
        int idx, float zSurf, float cov,
        Rgb albedo, float nx, float ny, float nz,
        float roughness, float tauGrow, float optTau, float flex, ushort organId)
    {
        if (cov <= 0.01f) return;

        float prevCov = c.Cov[idx];
        if (prevCov <= 0.01f)
        {
            c.Cov[idx] = cov;
            c.Depth[idx] = zSurf;
            c.AlbR[idx] = albedo.R;
            c.AlbG[idx] = albedo.G;
            c.AlbB[idx] = albedo.B;
            c.NormX[idx] = nx;
            c.NormY[idx] = ny;
            c.NormZ[idx] = nz;
            c.Rough[idx] = roughness;
            c.TauGrow[idx] = tauGrow;
            c.OptTau[idx] = optTau;
            c.Flex[idx] = flex;
            c.OrganId[idx] = organId;
            return;
        }

        if (zSurf >= c.Depth[idx])
        {
            if (cov >= 0.98f)
            {
                c.Cov[idx] = MathF.Max(prevCov, cov);
                c.Depth[idx] = zSurf;
                c.AlbR[idx] = albedo.R;
                c.AlbG[idx] = albedo.G;
                c.AlbB[idx] = albedo.B;
                c.NormX[idx] = nx;
                c.NormY[idx] = ny;
                c.NormZ[idx] = nz;
                c.Rough[idx] = roughness;
                c.TauGrow[idx] = tauGrow;
                c.OptTau[idx] = optTau;
                c.Flex[idx] = flex;
                c.OrganId[idx] = organId;
                return;
            }

            float newCov = Math.Clamp(cov + prevCov * (1.0f - cov), 0.01f, 1.0f);
            float w = cov / newCov;
            BlendTexel(c, idx, newCov, w, cov >= 0.5f ? zSurf : MathHelperLerp(c.Depth[idx], zSurf, w),
                albedo, nx, ny, nz, roughness, tauGrow, optTau, flex, organId);
        }
        else if (prevCov < 0.98f)
        {
            float backVis = cov * (1.0f - prevCov);
            if (backVis <= 0.005f) return;
            float newCov = Math.Clamp(prevCov + backVis, 0.01f, 1.0f);
            float wBack = backVis / newCov;
            BlendTexel(c, idx, newCov, wBack, prevCov >= 0.5f ? c.Depth[idx] : MathHelperLerp(c.Depth[idx], zSurf, wBack),
                albedo, nx, ny, nz, roughness, tauGrow, optTau, flex, organId);
        }
    }

    private static void BlendTexel(
        SupersampledCanvas c,
        int idx, float newCov, float w, float newDepth,
        Rgb albedo, float nx, float ny, float nz,
        float roughness, float tauGrow, float optTau, float flex, ushort organId)
    {
        c.Cov[idx] = newCov;
        c.Depth[idx] = newDepth;
        c.AlbR[idx] = MathHelperLerp(c.AlbR[idx], albedo.R, w);
        c.AlbG[idx] = MathHelperLerp(c.AlbG[idx], albedo.G, w);
        c.AlbB[idx] = MathHelperLerp(c.AlbB[idx], albedo.B, w);

        float mx = MathHelperLerp(c.NormX[idx], nx, w);
        float my = MathHelperLerp(c.NormY[idx], ny, w);
        float mz = MathHelperLerp(c.NormZ[idx], nz, w);
        float invN = 1.0f / MathF.Max(1e-5f, MathF.Sqrt(mx * mx + my * my + mz * mz));
        c.NormX[idx] = mx * invN;
        c.NormY[idx] = my * invN;
        c.NormZ[idx] = mz * invN;

        c.Rough[idx] = MathHelperLerp(c.Rough[idx], roughness, w);
        c.TauGrow[idx] = MathHelperLerp(c.TauGrow[idx], tauGrow, w);
        c.OptTau[idx] = MathHelperLerp(c.OptTau[idx], optTau, w);
        c.Flex[idx] = MathHelperLerp(c.Flex[idx], flex, w);
        if (w >= 0.5f)
            c.OrganId[idx] = organId;
    }

    // -------------------------------------------------------------------------
    // 16-Direction Horizon Ray March: Inter-Leaf AO & Bent Normal
    // -------------------------------------------------------------------------
    private static void ComputeHorizonAoAndBentNormals(SupersampledCanvas c)
    {
        int s = c.S;
        float scale = s / 1024.0f;
        ReadOnlySpan<float> radii = stackalloc float[] { 2f, 5f, 10f, 17f, 27f, 42f };
        const int dirs = 16;

        Span<float> dirCos = stackalloc float[dirs];
        Span<float> dirSin = stackalloc float[dirs];
        for (int k = 0; k < dirs; k++)
        {
            float th = k * (MathF.Tau / dirs);
            dirCos[k] = MathF.Cos(th);
            dirSin[k] = MathF.Sin(th);
        }

        for (int py = 0; py < s; py++)
        {
            int row = py * s;
            for (int px = 0; px < s; px++)
            {
                int idx = row + px;
                if (c.Cov[idx] <= 0.05f) continue;

                float z0 = c.Depth[idx];
                float nx0 = c.NormX[idx];
                float ny0 = c.NormY[idx];
                float nz0 = c.NormZ[idx];

                float aoSum = 0f;
                float bentX = 0f, bentY = 0f, bentZ = 0f;

                for (int k = 0; k < dirs; k++)
                {
                    float dx = dirCos[k];
                    float dy = dirSin[k];
                    float tx = dx;
                    float ty = -dy;

                    float maxSlope = 0f;
                    for (int m = 0; m < radii.Length; m++)
                    {
                        float rPx = radii[m] * scale;
                        int sx = (int)MathF.Round(px + dx * rPx);
                        int sy = (int)MathF.Round(py + dy * rPx);
                        if ((uint)sx >= (uint)s || (uint)sy >= (uint)s) break;

                        int sIdx = sy * s + sx;
                        if (c.Cov[sIdx] <= 0.25f) continue;

                        float dz = c.Depth[sIdx] - z0;
                        if (dz <= 0f) continue;

                        float dr = rPx / s;
                        float atten = 1.0f / (1.0f + dr * 9.0f);
                        float slope = (dz / dr) * atten;
                        if (slope > maxSlope)
                            maxSlope = slope;
                    }

                    float horizAngle = MathF.Atan(maxSlope);
                    float vis = 1.0f - MathF.Sin(horizAngle);
                    aoSum += vis;

                    float midElev = 0.5f * (horizAngle + MathF.PI * 0.5f);
                    float cosE = MathF.Cos(midElev);
                    float sinE = MathF.Sin(midElev);
                    bentX += tx * cosE * vis;
                    bentY += ty * cosE * vis;
                    bentZ += sinE * vis;
                }

                c.Ao[idx] = Math.Clamp(aoSum / dirs, 0.30f, 1.0f);

                float bLenSq = bentX * bentX + bentY * bentY + bentZ * bentZ;
                if (bLenSq > 1e-6f)
                {
                    float invB = 1.0f / MathF.Sqrt(bLenSq);
                    bentX *= invB;
                    bentY *= invB;
                    bentZ *= invB;

                    float mx = MathHelperLerp(nx0, bentX, 0.14f);
                    float my = MathHelperLerp(ny0, bentY, 0.14f);
                    float mz = MathHelperLerp(nz0, bentZ, 0.14f);
                    float invM = 1.0f / MathF.Sqrt(mx * mx + my * my + mz * mz);
                    c.NormX[idx] = mx * invM;
                    c.NormY[idx] = my * invM;
                    c.NormZ[idx] = MathF.Max(0.10f, mz * invM);
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // 2x Downsample, Castaño Mip-Coverage Scaling, 6-Pass Edge Dilation & Pack
    // -------------------------------------------------------------------------
    private static SynthesizedAtlas FinalizeAndPack(SupersampledCanvas c, int targetSize)
    {
        int n = targetSize * targetSize;
        float[] albR = new float[n], albG = new float[n], albB = new float[n], alpha = new float[n];
        float[] nrmX = new float[n], nrmY = new float[n], nrmZ = new float[n], rough = new float[n];
        float[] tauGrow = new float[n], ao = new float[n], optTau = new float[n];
        float[] flex = new float[n];
        ushort[] organId = new ushort[n];
        bool[] valid = new bool[n];

        int cov2xCount = 0;
        int env1xCount = 0;
        int cov1xEnvCount = 0;

        for (int i = 0; i < c.Cov.Length; i++)
        {
            if (c.Cov[i] >= 0.5f) cov2xCount++;
        }
        float refCovRatio = cov2xCount / (float)c.Cov.Length;

        int s = c.S;
        for (int y = 0; y < targetSize; y++)
        {
            int sy = y * 2;
            float v = (y + 0.5f) / targetSize;
            for (int x = 0; x < targetSize; x++)
            {
                int sx = x * 2;
                float u = (x + 0.5f) / targetSize;
                int dst = y * targetSize + x;

                int i00 = sy * s + sx;
                int i10 = i00 + 1;
                int i01 = i00 + s;
                int i11 = i01 + 1;

                float c00 = c.Cov[i00], c10 = c.Cov[i10], c01 = c.Cov[i01], c11 = c.Cov[i11];
                float a = 0.25f * (c00 + c10 + c01 + c11);
                alpha[dst] = a;

                float wSum = c00 + c10 + c01 + c11;
                if (wSum > 1e-4f)
                {
                    valid[dst] = true;
                    float invW = 1.0f / wSum;
                    albR[dst] = (c.AlbR[i00] * c00 + c.AlbR[i10] * c10 + c.AlbR[i01] * c01 + c.AlbR[i11] * c11) * invW;
                    albG[dst] = (c.AlbG[i00] * c00 + c.AlbG[i10] * c10 + c.AlbG[i01] * c01 + c.AlbG[i11] * c11) * invW;
                    albB[dst] = (c.AlbB[i00] * c00 + c.AlbB[i10] * c10 + c.AlbB[i01] * c01 + c.AlbB[i11] * c11) * invW;

                    float nx = (c.NormX[i00] * c00 + c.NormX[i10] * c10 + c.NormX[i01] * c01 + c.NormX[i11] * c11) * invW;
                    float ny = (c.NormY[i00] * c00 + c.NormY[i10] * c10 + c.NormY[i01] * c01 + c.NormY[i11] * c11) * invW;
                    float nz = (c.NormZ[i00] * c00 + c.NormZ[i10] * c10 + c.NormZ[i01] * c01 + c.NormZ[i11] * c11) * invW;
                    float invN = 1.0f / MathF.Max(1e-5f, MathF.Sqrt(nx * nx + ny * ny + nz * nz));
                    nrmX[dst] = nx * invN;
                    nrmY[dst] = ny * invN;
                    nrmZ[dst] = nz * invN;

                    rough[dst] = (c.Rough[i00] * c00 + c.Rough[i10] * c10 + c.Rough[i01] * c01 + c.Rough[i11] * c11) * invW;
                    tauGrow[dst] = (c.TauGrow[i00] * c00 + c.TauGrow[i10] * c10 + c.TauGrow[i01] * c01 + c.TauGrow[i11] * c11) * invW;
                    ao[dst] = (c.Ao[i00] * c00 + c.Ao[i10] * c10 + c.Ao[i01] * c01 + c.Ao[i11] * c11) * invW;
                    optTau[dst] = (c.OptTau[i00] * c00 + c.OptTau[i10] * c10 + c.OptTau[i01] * c01 + c.OptTau[i11] * c11) * invW;
                    flex[dst] = (c.Flex[i00] * c00 + c.Flex[i10] * c10 + c.Flex[i01] * c01 + c.Flex[i11] * c11) * invW;

                    int best = i00;
                    float bestD = c00 > 0.2f ? c.Depth[i00] : -1e7f;
                    if (c10 > 0.2f && c.Depth[i10] > bestD) { bestD = c.Depth[i10]; best = i10; }
                    if (c01 > 0.2f && c.Depth[i01] > bestD) { bestD = c.Depth[i01]; best = i01; }
                    if (c11 > 0.2f && c.Depth[i11] > bestD) { best = i11; }
                    organId[dst] = c.OrganId[best];
                }
                else
                {
                    nrmZ[dst] = 1.0f;
                    ao[dst] = 1.0f;
                }

                if (u >= SafeUMin && u <= SafeUMax && v >= SafeVMin && v <= SafeVMax)
                {
                    env1xCount++;
                    if (a >= 0.5f) cov1xEnvCount++;
                }
            }
        }

        // Ignacio Castaño mip-coverage alpha scaling
        float lo = 1.0f, hi = 1.45f;
        for (int iter = 0; iter < 12; iter++)
        {
            float mid = 0.5f * (lo + hi);
            int passCount = 0;
            for (int i = 0; i < n; i++)
            {
                if (alpha[i] * mid >= 0.5f) passCount++;
            }
            if (passCount / (float)n < refCovRatio)
                lo = mid;
            else
                hi = mid;
        }
        float alphaScale = 0.5f * (lo + hi);
        for (int i = 0; i < n; i++)
            alpha[i] = Math.Clamp(alpha[i] * alphaScale, 0f, 1f);

        // 6-pass 8-neighbor edge color dilation into alpha == 0 pixels (contained within this quadrant)
        bool[] nextValid = new bool[n];
        Array.Copy(valid, nextValid, n);
        for (int pass = 0; pass < 6; pass++)
        {
            for (int y = 0; y < targetSize; y++)
            {
                int row = y * targetSize;
                for (int x = 0; x < targetSize; x++)
                {
                    int idx = row + x;
                    if (valid[idx]) continue;

                    float sr = 0, sg = 0, sb = 0;
                    float snx = 0, sny = 0, snz = 0, srgh = 0;
                    float stg = 0, sao = 0, sot = 0;
                    int cnt = 0;
                    ushort nearOrg = 0;
                    float nearFlex = 0;

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        if ((uint)ny >= (uint)targetSize) continue;
                        int nrow = ny * targetSize;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int nx = x + dx;
                            if ((uint)nx >= (uint)targetSize) continue;
                            int nIdx = nrow + nx;
                            if (!valid[nIdx]) continue;

                            sr += albR[nIdx];
                            sg += albG[nIdx];
                            sb += albB[nIdx];
                            snx += nrmX[nIdx];
                            sny += nrmY[nIdx];
                            snz += nrmZ[nIdx];
                            srgh += rough[nIdx];
                            stg += tauGrow[nIdx];
                            sao += ao[nIdx];
                            sot += optTau[nIdx];
                            if (nearOrg == 0 && organId[nIdx] != 0)
                            {
                                nearOrg = organId[nIdx];
                                nearFlex = flex[nIdx];
                            }
                            else if (cnt == 0)
                            {
                                nearFlex = flex[nIdx];
                            }
                            cnt++;
                        }
                    }

                    if (cnt > 0)
                    {
                        float inv = 1.0f / cnt;
                        albR[idx] = sr * inv;
                        albG[idx] = sg * inv;
                        albB[idx] = sb * inv;
                        float lenN = MathF.Max(1e-5f, MathF.Sqrt(snx * snx + sny * sny + snz * snz));
                        nrmX[idx] = snx / lenN;
                        nrmY[idx] = sny / lenN;
                        nrmZ[idx] = snz / lenN;
                        rough[idx] = srgh * inv;
                        tauGrow[idx] = stg * inv;
                        ao[idx] = sao * inv;
                        optTau[idx] = sot * inv;
                        flex[idx] = nearFlex;
                        organId[idx] = nearOrg;
                        nextValid[idx] = true;
                    }
                }
            }
            Array.Copy(nextValid, valid, n);
        }

        byte[] albedoBytes = new byte[n * 4];
        byte[] normalBytes = new byte[n * 4];
        byte[] opticsBytes = new byte[n * 4];

        for (int i = 0; i < n; i++)
        {
            int o = i * 4;
            albedoBytes[o] = LinearToSrgbByte(albR[i]);
            albedoBytes[o + 1] = LinearToSrgbByte(albG[i]);
            albedoBytes[o + 2] = LinearToSrgbByte(albB[i]);
            albedoBytes[o + 3] = ToByte(alpha[i]);

            normalBytes[o] = ToByte(nrmX[i] * 0.5f + 0.5f);
            normalBytes[o + 1] = ToByte(nrmY[i] * 0.5f + 0.5f);
            normalBytes[o + 2] = ToByte(nrmZ[i] * 0.5f + 0.5f);
            normalBytes[o + 3] = ToByte(rough[i]);

            opticsBytes[o] = ToByte(tauGrow[i]);
            opticsBytes[o + 1] = ToByte(ao[i]);
            opticsBytes[o + 2] = ToByte(optTau[i]);

            int hiPhase = organId[i] == 0 ? 0 : (organId[i] * 37) & 15;
            int loFlex = Math.Clamp((int)MathF.Round(flex[i] * 15.0f), 0, 15);
            opticsBytes[o + 3] = (byte)((hiPhase << 4) | loFlex);
        }

        float fillRatio = env1xCount > 0 ? cov1xEnvCount / (float)env1xCount : 0f;
        return new SynthesizedAtlas(albedoBytes, normalBytes, opticsBytes, fillRatio);
    }

    // -------------------------------------------------------------------------
    // Math & Color Helpers
    // -------------------------------------------------------------------------
    private static Rgb ClampFoliage(Rgb c, float maxPerChannel) =>
        new(Math.Clamp(c.R, 0.003f, maxPerChannel),
            Math.Clamp(c.G, 0.003f, maxPerChannel),
            Math.Clamp(c.B, 0.003f, maxPerChannel));

    private static byte LinearToSrgbByte(float lin)
    {
        int idx = Math.Clamp((int)MathF.Round(Math.Clamp(lin, 0f, 1f) * (LinToSrgbLut.Length - 1)), 0, LinToSrgbLut.Length - 1);
        return LinToSrgbLut[idx];
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255.0f), 0, 255);

    private static float MathHelperLerp(float a, float b, float t) => a + (b - a) * t;

    private static float SmoothStep(float e0, float e1, float x)
    {
        if (MathF.Abs(e1 - e0) < 1e-6f) return x >= e1 ? 1f : 0f;
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float ValueNoise2D(float x, float y)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        float ux = fx * fx * (3f - 2f * fx);
        float uy = fy * fy * (3f - 2f * fy);

        float n00 = Hash2(ix, iy);
        float n10 = Hash2(ix + 1, iy);
        float n01 = Hash2(ix, iy + 1);
        float n11 = Hash2(ix + 1, iy + 1);
        float nx0 = n00 + (n10 - n00) * ux;
        float nx1 = n01 + (n11 - n01) * ux;
        return nx0 + (nx1 - nx0) * uy;
    }

    private static float Hash2(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFu) / 65535.0f;
        }
    }
}
