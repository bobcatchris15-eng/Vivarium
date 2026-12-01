using System;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

/// <summary>
/// Glowbriar: low woody shrub with arching canes from a short stool. Architecture: 6 canes (order 1), 4 side
/// branches per cane (order 2), 2 green twigs per branch (order 3). Phyllotaxy is OPPOSITE DECUSSATE (pairs
/// rotated 90 degrees per node, as in the legacy cane builder) with leaves on petioles at nodes of the twigs.
/// Recurved thorns on canes; one pendant emissive chalice per branch (legacy: 16-22 chalices).
/// Sizes from game/content/flora/glowbriar.json: height 1.12 m, canopy radius 0.95 m.
/// </summary>
public sealed class GlowbriarGenerator : PlanGenerator
{
    public sealed record FormSettings
    {
        public int CaneCount { get; init; } = 6;
        public int BranchCount { get; init; } = 4;
        public int LeafNodes { get; init; } = 5;
        public double CaneDroop { get; init; } = 0.55;
        public double CaneElevationMin { get; init; } = 0.7;
        public double CaneElevationMax { get; init; } = 1.15;
        public double CaneLengthMin { get; init; } = 0.65;
        public double CaneLengthMax { get; init; } = 1.10;
        public double BranchLength { get; init; } = 0.34;
        public double TwigLength { get; init; } = 0.20;
        public double LeafWidthRatio { get; init; } = 0.29;
        public double LeafLengthMin { get; init; } = 0.12;
        public double LeafLengthMax { get; init; } = 0.17;
        public double FlowerLength { get; init; } = 0.035;
        public double FlowerHalfWidth { get; init; } = 0.016;
    }

    private readonly FormSettings _form;
    public GlowbriarGenerator() : this(new FormSettings()) { }
    public GlowbriarGenerator(FormSettings form) => _form = form ?? throw new ArgumentNullException(nameof(form));
    public override string SpeciesId => "glowbriar";

    protected override void Design(PlanBuilder b)
    {
        // Mature form controls: cane count, arch, branch reach and blade size.
        var form = _form;
        var up = Vec3.Up;
        ushort leafShape = b.AddShape(new OrganShape
        {
            Name = "glowbriar_leaf", Type = OrganType.Leaf,
            SurfaceForm = OrganSurfaceForm.ShootCard,
            WidthProfile = PlantShapes.Profile(t => 0.2 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 0.82))), 0.72) * (1 - 0.20 * t)),
            LengthToWidth = 2.5f, MidribCurl = 0.24f, CrossCurl = 0.26f, Twist = 0.14f,
            EdgeWave = 0.014f, EdgeWaveFreq = 5f, Serration = 0.014f, SerrationFreq = 9f,
            Thickness = 0.0004f,
            ColorAdaxial = PlantShapes.Srgb(0.14, 0.30, 0.18), ColorAbaxial = PlantShapes.Srgb(0.30, 0.46, 0.30),
            Transmission = 0.32f, Roughness = 0.46f, Wax = 0.40f,
        });
        ushort chalice = b.AddShape(new OrganShape
        {
            Name = "glowbriar_chalice", Type = OrganType.Flower,
            SurfaceForm = OrganSurfaceForm.Cup,
            WidthProfile = PlantShapes.Profile(t => 0.14 + 0.36 * Math.Pow(t, 0.65)),
            LobeCount = 5, LobeDepth = 0.24f, RimCurl = 0.22f,
            LengthToWidth = 1.4f, Thickness = 0.0006f,
            ColorAdaxial = PlantShapes.Srgb(0.76, 0.88, 0.78), ColorAbaxial = PlantShapes.Srgb(0.54, 0.70, 0.60),
            Transmission = 0.50f, Roughness = 0.40f, Wax = 0.25f,
        });
        ushort calyx = b.AddShape(new OrganShape
        {
            Name = "glowbriar_calyx", Type = OrganType.Fruit,
            SurfaceForm = OrganSurfaceForm.Cup,
            WidthProfile = PlantShapes.Profile(t => 0.16 + 0.34 * Math.Pow(t, 0.55)),
            LobeCount = 5, LobeDepth = 0.30f, RimCurl = 0.18f,
            ColorAdaxial = PlantShapes.Srgb(0.18, 0.32, 0.16), ColorAbaxial = PlantShapes.Srgb(0.14, 0.25, 0.12),
            Roughness = 0.58f,
        });

        int stool = b.AddAxis(-1, 0, up + new Vec3(b.Range(-0.08, 0.08), 0, b.Range(-0.08, 0.08)), 0.022,
            new Vec3(b.Range(-0.12, 0.12), 0, b.Range(-0.12, 0.12)), 0.024, 0.017, 0, Tissue.Wood, 0, 0.25);

        double baseRot = b.Range(0, Math.Tau);
        // Each low runner turns upward into a cane. Their inner ends begin inside
        // the stool; the runner/cane transition itself is a welded continuous skin.
        for (int c = 0; c < form.CaneCount; c++)
        {
            double az = baseRot + c * Math.Tau / form.CaneCount + b.Range(-0.42, 0.42);
            var hCane = PlantMath.Horizontal(az);
            var sCane = PlantMath.Horizontal(az + Math.PI / 2);
            double cSpread = b.Range(0.45, 0.85);
            // Uneven cane cohorts: a few shorter, steeper young canes end inside the
            // crown so the canopy has depth instead of one flat plate of foliage.
            bool youngCane = c % 3 == 2;
            double caneLen = youngCane
                ? b.Range(form.CaneLengthMin * 0.55, form.CaneLengthMin * 0.88)
                : b.Range(form.CaneLengthMin * 0.95, form.CaneLengthMax * 1.12);
            double caneElevation = youngCane
                ? b.Range(1.05, 1.38)
                : b.Range(form.CaneElevationMin * 0.55, form.CaneElevationMax * 1.10);
            var caneDir = hCane * (youngCane ? cSpread * 0.70 : cSpread) + up * caneElevation;
            var caneBend = up * (-form.CaneDroop * b.Range(0.85, 1.45)) + hCane * b.Range(0.10, 0.35) + sCane * b.Range(-0.32, 0.32);
            double rootLength = b.Range(0.24, 0.34);
            int root = b.AddAxis(stool, 0.08, hCane, rootLength, Vec3.Zero,
                0.020, 0.015, 1, Tissue.Wood, 0.02 * b.Draw(), 0.2, OrganFlags.Continuous);
            var runner = b[root];
            runner.P0 = PlantMath.Hermite(b[stool].P0, b[stool].T0, b[stool].P1, b[stool].T1, 0.08);
            runner.T0 = hCane * rootLength;
            runner.T1 = caneDir.Normalized() * rootLength;
            runner.P1 = runner.P0 + (runner.T0 + runner.T1) * 0.5;
            int cane = b.AddAxis(root, 1, caneDir, caneLen,
                caneBend, 0.015, 0.0030, 1, Tissue.Wood, 0.03 * b.Draw(), 0.2, OrganFlags.Continuous);
            var shoot = b[cane];
            // AddAxis normally attaches at the parent's side; this is a continuation.
            var displacement = runner.P1 - shoot.P0;
            shoot.P0 += displacement;
            shoot.P1 += displacement;
            shoot.R0 = runner.R1;

            // Visible curved briar thorns along the cane internodes.
            for (int th = 0; th < 10; th++)
            {
                double tt = 0.12 + 0.82 * (th + 0.6 * b.Draw()) / 10.0;
                double side = (th & 1) == 0 ? 1 : -1;
                var tdir = (hCane * 0.45 + sCane * (0.75 * side) + up * 0.35).Normalized();
                b.AddAxis(cane, tt, tdir, 0.024, Vec3.Down * 0.65 - hCane * 0.25, 0.0046, 0.00025, 2, Tissue.Bark, 0.03 * b.Draw(), 0.12, OrganFlags.GlossyBlack);
            }

            for (int k = 0; k < form.BranchCount; k++)
            {
                double baz = az + ((k & 1) == 0 ? 0.75 : -0.75) + b.Range(-0.40, 0.40);
                var bo = PlantMath.Horizontal(baz);
                var bs = PlantMath.Horizontal(baz + Math.PI / 2);
                var brDir = bo * b.Range(0.55, 0.95) + up * b.Range(0.30, 0.95) + bs * b.Range(-0.2, 0.2);
                double branchPos = 0.13 + 0.78 * (k / (double)Math.Max(1, form.BranchCount - 1));
                var brBend = up * b.Range(-0.48, -0.05) + bs * b.Range(-0.35, 0.35) + bo * b.Range(0.05, 0.25);
                int br = b.AddAxis(cane, Math.Clamp(branchPos + b.Range(-0.06, 0.06), 0.08, 0.98), brDir,
                    form.BranchLength * (1 - 0.25 * k / Math.Max(1, form.BranchCount - 1.0)) * b.Range(0.70, 1.30), brBend, 0.0065, 0.0018, 2, Tissue.Wood,
                    0.03 * b.Draw(), 0.18);

                for (int tw = 0; tw < 2; tw++)
                {
                    double twigT = tw == 0 ? b.Range(0.35, 0.62) : b.Range(0.88, 0.98);
                    double twAz = baz + (tw == 0 ? 0.85 : -0.85) + b.Range(-0.35, 0.35);
                    var twOut = PlantMath.Horizontal(twAz);
                    var twSide = PlantMath.Horizontal(twAz + Math.PI / 2);
                    var twigDir = twOut * b.Range(0.7, 0.95) + up * b.Range(-.02,1.02);
                    var twigBend = up * b.Range(-0.45, -0.05) + twSide * b.Range(-0.35, 0.35);
                    int twig = b.AddAxis(br, twigT, twigDir, form.TwigLength * b.Range(0.65,1.38), twigBend, 0.0045, 0.0016, 3, Tissue.Green,
                        0.03 * b.Draw(), 0.14);

                    // Three staggered decussate ShootCard pairs per twig cover the foliage silhouette cleanly.
                    double[] nodeTs = { 0.30, 0.62, 0.94 };
                    for (int nd = 0; nd < nodeTs.Length; nd++)
                    {
                        double nt = nodeTs[nd];
                        for (int sd = 0; sd < 2; sd++)
                        {
                            double la = nd * (Math.PI / 2) + sd * Math.PI + twAz + b.Range(-0.24, 0.24);
                            var h = PlantMath.Horizontal(la);
                            var ld = PlantMath.SafeNormal(h * 0.88 + up * b.Range(-0.12, 0.42), h);
                            double ll = b.Range(form.LeafLengthMin, form.LeafLengthMax) * (1.05 - 0.14 * nd);
                            double cardLen = ll * 1.38;
                            double cardHalfW = Math.Min(cardLen * 0.56, Math.Max(0.025, ll * Math.Max(0.38, form.LeafWidthRatio * 1.45)));
                            int card = b.AddFlat(twig, nt, ld, cardLen, cardHalfW, 0.0004,
                                OrganType.Leaf, leafShape, 4, 0.03 * b.Draw(), 0.14);
                            b[card].Up = PlantMath.Rotate(b[card].Up, ld, b.Range(-0.55, 0.55));
                        }
                    }
                }

                // One pendant luminous chalice per branch with a cupped calyx collar, hanging from a pedicel.
                int ped = b.AddAxis(br, b.Range(0.52, 0.86), Vec3.Down * 0.95 + bo * 0.3, 0.038, bs * b.Range(-0.2, 0.2), 0.0012, 0.0008, 5,
                    Tissue.Green, 0.03 * b.Draw(), 0.12);
                var flowerDir = PlantMath.SafeNormal(Vec3.Down * 0.9 + bo * 0.3, Vec3.Down);
                b.AddFlat(ped, 1.0, flowerDir, form.FlowerLength * 0.35, form.FlowerHalfWidth * 0.78, 0.002, OrganType.Fruit, calyx, 6,
                    0.03 * b.Draw(), 0.12);
                b.AddFlat(ped, 1.0, flowerDir, form.FlowerLength * 1.15, form.FlowerHalfWidth * 1.15, 0.008, OrganType.Flower, chalice, 6,
                    0.03 * b.Draw(), 0.15, OrganFlags.Emissive);
            }
        }
    }
}
