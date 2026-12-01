using System;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

public static partial class HerbGraphSpecies
{
    private sealed partial class Generator
    {
        // Buried connectors distribute shoots among crowns while keeping the visible
        // above-ground growth independent. The first axis descends before traveling.
        private int UprightOffset(PlanBuilder b, int crown, double rotation, int index, int count, double distance)
        {
            double a = rotation + index * 2.399963229728653;
            var d = PlantMath.Horizontal(a);
            int buried = b.AddAxis(crown, 1, Vec3.Down, h * .055, Vec3.Zero, r * .002, r * .001, 0, Tissue.Green, 0, .1, OrganFlags.Hidden);
            int rhizome = b.AddAxis(buried, 1, d, r * distance * Math.Sqrt((index + .5) / count), Vec3.Zero, r * .002, r * .001, 0, Tissue.Green, 0, .1, OrganFlags.Hidden);
            return b.AddAxis(rhizome, 1, Vec3.Up, h * .020, Vec3.Zero, r * .035, r * .035, 0, Tissue.Green, 0, .1, OrganFlags.Hidden | OrganFlags.Basal);
        }

        private static void AddCrossedCards(PlanBuilder b, int parent, double t, Vec3 dir, double len, double halfWidth, double thickness,
            OrganType type, ushort shape, ushort order, double emergeBase, double dur, OrganFlags flags = OrganFlags.None)
        {
            int c1 = b.AddFlat(parent, t, dir, len, halfWidth, thickness, type, shape, order, emergeBase, dur, flags);
            int c2 = b.AddFlat(parent, t, dir, len, halfWidth, thickness, type, shape, order, emergeBase, dur, flags);
            b[c2].Up = PlantMath.SafeNormal(b[c2].T0.Cross(b[c1].Up), PlantMath.Perpendicular(b[c2].T0));
        }

        private static ushort MakeSheathShape(PlanBuilder b, string name, Vec3 adaxial, Vec3 abaxial, float rough = .78f)
        {
            return b.AddShape(new OrganShape
            {
                Name = name,
                Type = OrganType.Leaf,
                SurfaceForm = OrganSurfaceForm.Lamina,
                WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .45)),
                MidribCurl = .28f,
                CrossCurl = .035f,
                ColorAdaxial = adaxial,
                ColorAbaxial = abaxial,
                Thickness = .0004f,
                Roughness = rough
            });
        }

        private static void AddBasalSheaths(PlanBuilder b, int parent, double t, double azBase, int count,
            double len, double halfWidth, ushort sheathShape, ushort order, double emerge)
        {
            for (int k = 0; k < count; k++)
            {
                double a = azBase + k * Math.Tau / count + b.Range(-.25, .25);
                var d = PlantMath.SafeNormal(Vec3.Up + PlantMath.Horizontal(a) * b.Range(.22, .48), Vec3.Up);
                b.AddFlat(parent, t, d, len * b.Range(.80, 1.20), halfWidth, .0004, OrganType.Leaf, sheathShape, order, emerge, .18, OrganFlags.Basal);
            }
        }

        private static Vec3 AxisPoint(PlanBuilder b, int gen, double t)
        {
            var o = b[gen];
            return PlantMath.Hermite(o.P0, o.T0, o.P1, o.T1, t);
        }

        private bool TryUprightHabit(PlanBuilder b, int crown, double rotation, HabitPalette p)
        {
            ushort leaf = p.Leaf, pale = p.Pale;

            if (s.Id == "widowspire")
            {
                ushort narrowLeaf = b.AddShape(new OrganShape
                {
                    Name = "widowspire_narrow_leaf",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .62) * (1 - .25 * t)),
                    MidribCurl = .48f,
                    CrossCurl = .006f,
                    ColorAdaxial = PlantShapes.Srgb(.20, .40, .20),
                    ColorAbaxial = PlantShapes.Srgb(.26, .42, .22),
                    Thickness = .0004f,
                    Roughness = LeafRough(s.Id)
                });
                // Deep velvet midnight-indigo hooded monkshood helmets.
                ushort floret = b.AddShape(new OrganShape
                {
                    Name = "widowspire_floret",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 5,
                    LobeDepth = .34f,
                    RimCurl = -.18f,
                    MidribCurl = .55f,
                    ShellThickness = .014f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Pow(t, .62)),
                    ColorAdaxial = PlantShapes.Srgb(.14, .09, .34),
                    ColorAbaxial = PlantShapes.Srgb(.08, .05, .22),
                    Roughness = .85f,
                    Transmission = .32f
                });
                // Twin long silver-white nectary spurs trailing behind each hood.
                ushort nectarySpur = b.AddShape(new OrganShape
                {
                    Name = "widowspire_nectary_spur",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => .45 * Math.Pow(1 - t, .72)),
                    MidribCurl = .62f,
                    CrossCurl = .008f,
                    ColorAdaxial = PlantShapes.Srgb(.92, .93, .97),
                    ColorAbaxial = PlantShapes.Srgb(.76, .78, .88),
                    Thickness = .0004f,
                    Roughness = .36f,
                    Transmission = .45f
                });
                ushort bract = MakeSheathShape(b, "widowspire_bract", PlantShapes.Srgb(.26, .34, .22), PlantShapes.Srgb(.18, .24, .16), .74f);

                for (int i = 0; i < 6; i++)
                {
                    double a = rotation + i * Math.Tau / 6 + b.Range(-.15, .15);
                    var d = PlantMath.Horizontal(a);
                    int baseNode = UprightOffset(b, crown, rotation, i / 2, 3, .18);
                    // Preserve Sheet21GeometrySelfTest invariants: stem R0 >= 4*R1, curl Order=2 Continuous with R1 < R0 and welded P0.
                    int stem = b.AddAxis(baseNode, 1, Vec3.Up + d * b.Range(.08, .22), h * b.Range(.75, 1.05),
                        d * b.Range(-.22, .22), r * .018, r * .0042, 1, Tissue.Green, 0, .45, OrganFlags.Basal);
                    int curl = b.AddAxis(stem, 1, Vec3.Up + d * .12, h * .035, d * .8 - Vec3.Up * .45,
                        r * .0042, r * .0034, 2, Tissue.Green, .52, .12, OrganFlags.Continuous);
                    int tip = b.AddAxis(curl, 1, d + Vec3.Up * .25, h * .025, -d * 1.5 - Vec3.Up * .65,
                        r * .0034, r * .0010, 3, Tissue.Green, .57, .10, OrganFlags.Continuous);
                    b[stem].Flags |= OrganFlags.Continuous;
                    var shift = b[stem].P1 - b[curl].P0; b[curl].P0 += shift; b[curl].P1 += shift; b[curl].R0 = b[stem].R1;
                    shift = b[curl].P1 - b[tip].P0; b[tip].P0 += shift; b[tip].P1 += shift; b[tip].R0 = b[curl].R1;

                    // Grounded basal rosette leaves wrapping stem base.
                    AddBasalSheaths(b, stem, .02, a, 3, h * .14, r * .026, narrowLeaf, 2, .05);

                    // Dense narrow-lanceolate stem leaves up the lower/mid stem.
                    for (int j = 0; j < 7; j++)
                    {
                        double t = .08 + j * .065 + b.Range(-.01, .01);
                        var ldir = PlantMath.SafeNormal(PlantMath.Horizontal(a + j * 2.39996) * .75 + Vec3.Up * b.Range(.55, .90), Vec3.Up);
                        b.AddFlat(stem, t, ldir, h * b.Range(.14, .21) * (1 - .35 * j / 6.0), r * b.Range(.020, .030),
                            .0004, OrganType.Leaf, narrowLeaf, 2, .08 + j * .03, .22);
                    }

                    // Dense racemose spire of velvet midnight-indigo hooded helmets with twin trailing silver-white nectary spurs.
                    for (int j = 0; j < 11; j++)
                    {
                        double u = j / 10.0;
                        double t = Math.Clamp(.54 + u * .43 + b.Range(-.008, .008), .52, .98);
                        double fa = a + j * 2.399963229728653;
                        var outward = PlantMath.Horizontal(fa);
                        var fdir = PlantMath.SafeNormal(outward * .85 + Vec3.Up * (.40 + .25 * u), Vec3.Up);
                        var fside = PlantMath.SafeNormal(Vec3.Up.Cross(fdir), PlantMath.Horizontal(fa + Math.PI * .5));
                        double fScale = 1.0 - .35 * u;
                        int hoodIdx = b.AddFlat(stem, t, fdir, h * .044 * fScale, r * .032 * fScale, .001, OrganType.Flower, floret, 2, .54 + u * .12, .18);
                        var hoodBase = b[hoodIdx].P0;
                        for (int sp = -1; sp <= 1; sp += 2)
                        {
                            var spurDir = PlantMath.SafeNormal(-fdir * .78 + Vec3.Up * .55 + fside * (sp * .34), Vec3.Up);
                            int spurIdx = b.AddFlat(stem, t, spurDir, h * .050 * fScale, r * .0075 * fScale, .0004, OrganType.Flower, nectarySpur, 3, .56 + u * .12, .16);
                            b[spurIdx].P0 = hoodBase + fdir * (h * .004 * fScale);
                            b[spurIdx].P1 = b[spurIdx].P0 + spurDir * (h * .050 * fScale);
                        }
                        b.AddFlat(stem, Math.Max(.50, t - .01), PlantMath.SafeNormal(fdir + Vec3.Up * .25, Vec3.Up),
                            h * .022 * fScale, r * .011 * fScale, .0003, OrganType.Leaf, bract, 2, .52 + u * .12, .15);
                    }
                }
                return true;
            }

            if (s.Id == "bannerreed")
            {
                // Rebuilt tall jointed marsh reed with one-sided weather-vane cauline straps and silky silver-rose banners (NO TussockWedgeCard).
                ushort glume = b.AddShape(new OrganShape
                {
                    Name = "bannerreed_glume",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.94, .78, .82),
                    ColorAbaxial = PlantShapes.Srgb(.78, .62, .68),
                    Roughness = .74f,
                    Transmission = .45f
                });
                ushort silkBanner = b.AddShape(new OrganShape
                {
                    Name = "bannerreed_silk_banner",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .45) * (1 - .25 * t)),
                    MidribCurl = .85f,
                    CrossCurl = .012f,
                    Twist = .30f,
                    EdgeWave = .035f,
                    EdgeWaveFreq = 4f,
                    ColorAdaxial = PlantShapes.Srgb(.96, .84, .86),
                    ColorAbaxial = PlantShapes.Srgb(.82, .66, .70),
                    Thickness = .0003f,
                    Roughness = .48f,
                    Transmission = .58f
                });
                ushort reedBlade = b.AddShape(new OrganShape
                {
                    Name = "bannerreed_curling_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .68)),
                    MidribCurl = .72f,
                    CrossCurl = .008f,
                    Twist = .28f,
                    EdgeWave = .028f,
                    EdgeWaveFreq = 3f,
                    ColorAdaxial = PlantShapes.Srgb(.24, .48, .20),
                    ColorAbaxial = PlantShapes.Srgb(.18, .38, .15),
                    Roughness = .62f
                });
                ushort drySheath = MakeSheathShape(b, "bannerreed_sheath", PlantShapes.Srgb(.64, .56, .38), PlantShapes.Srgb(.48, .42, .28), .82f);
                ushort nodeCollar = b.AddShape(new OrganShape
                {
                    Name = "bannerreed_node_collar",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1.0 - .18 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.52, .56, .30),
                    ColorAbaxial = PlantShapes.Srgb(.38, .42, .22),
                    Roughness = .72f
                });

                double windAz = rotation + .35;
                var windDir = PlantMath.Horizontal(windAz);
                var windSide = PlantMath.Horizontal(windAz + Math.PI * .5);

                for (int i = 0; i < s.Shoots; i++)
                {
                    double az = rotation + Math.Tau * (i + b.Range(-.30, .30)) / s.Shoots;
                    var outward = PlantMath.Horizontal(az);
                    var side = PlantMath.Horizontal(az + Math.PI / 2);
                    double height = h * b.Range(.85, 1.15);
                    int baseNode = UprightOffset(b, crown, rotation, i, s.Shoots, .40);
                    int culm = b.AddAxis(baseNode, 1, Vec3.Up + outward * b.Range(.02, .08) + windDir * .05, height,
                        windDir * b.Range(.14, .28) + outward * b.Range(.04, .12) + side * b.Range(-.05, .05),
                        r * .013, r * .0045, 1, Tissue.Green, .015 * i / s.Shoots, .45);

                    // Grounded basal dry-reed sheaths (no TussockWedgeCard paddles).
                    AddBasalSheaths(b, culm, .02, az, 3, h * .14, r * .026, drySheath, 2, .04);

                    // Jointed bamboo-like node collars + streaming one-sided weather-vane cauline strap leaves.
                    double[] leafAt = { .14, .29, .45, .60, .74 };
                    double[] leafScale = { 1.0, .94, .82, .68, .50 };
                    for (int j = 0; j < leafAt.Length; j++)
                    {
                        double t = Math.Clamp(leafAt[j] + b.Range(-.02, .02), .08, .78);
                        double bladeAz = windAz + b.Range(-.38, .38);
                        b.AddFlat(culm, Math.Max(.02, t - .03), b.TangentAt(culm, t), h * .048, r * .019 * (1 - .25 * t),
                            .0005, OrganType.Leaf, nodeCollar, 2, .06 + t * .15, .20);
                        var bladeDir = PlantMath.SafeNormal(PlantMath.Horizontal(bladeAz) * 1.05 + Vec3.Up * b.Range(.38, .68), Vec3.Up);
                        b.AddFlat(culm, t, bladeDir, h * b.Range(.34, .46) * leafScale[j], r * .028 * leafScale[j],
                            .0004, OrganType.Leaf, reedBlade, 2, .08 + t * .15, .30);
                    }

                    // Preserve Order == 2 rachis for PlantCatalogDemo & CoverageRenderer; big silky silver-rose asymmetric plume banners.
                    double panLen = h * b.Range(.24, .34);
                    int rachis = b.AddAxis(culm, 1, Vec3.Up * .82 + windDir * .58, panLen,
                        windDir * 1.15 + Vec3.Down * .85, r * .0045, r * .0012, 2, Tissue.Green, .5, .25);
                    for (int j = 0; j < 7; j++)
                    {
                        double t = .10 + j * .14;
                        var plumeDir = PlantMath.SafeNormal(windDir * .82 + windSide * b.Range(-.26, .26) + Vec3.Down * (.24 + .38 * t), Vec3.Down);
                        b.AddFlat(rachis, t, plumeDir, panLen * b.Range(.42, .58) * (1 - .18 * t), r * b.Range(.092, .115), .0003,
                            OrganType.Flower, glume, 3, .55 + j * .03, .20);
                        if (j % 2 == 0)
                        {
                            var wispDir = PlantMath.SafeNormal(windDir * .95 + windSide * b.Range(-.32, .32) + Vec3.Down * (.18 + .35 * t), Vec3.Down);
                            b.AddFlat(rachis, t, wispDir, panLen * b.Range(.38, .54) * (1 - .15 * t), r * .022, .0003,
                                OrganType.Flower, silkBanner, 3, .57 + j * .03, .18);
                        }
                    }
                }
                return true;
            }

            if (s.Id == "ashwire")
            {
                // Wiry, wind-bent dry turf with slender chaffy spikelets and dense wire-blade cushion.
                ushort turfWedge = b.AddShape(new OrganShape
                {
                    Name = "ashwire_pale_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.TussockWedgeCard,
                    ColorAdaxial = PlantShapes.Srgb(.58, .64, .52),
                    ColorAbaxial = PlantShapes.Srgb(.44, .50, .40),
                    Thickness = .0003f,
                    Roughness = .80f
                });
                ushort wireBlade = b.AddShape(new OrganShape
                {
                    Name = "ashwire_wire_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .65)),
                    MidribCurl = 1.15f,
                    CrossCurl = .012f,
                    ColorAdaxial = PlantShapes.Srgb(.62, .66, .54),
                    ColorAbaxial = PlantShapes.Srgb(.48, .52, .42),
                    Thickness = .0003f,
                    Roughness = .82f
                });
                ushort drySheath = MakeSheathShape(b, "ashwire_dry_sheath", PlantShapes.Srgb(.56, .51, .38), PlantShapes.Srgb(.42, .38, .28), .86f);
                ushort glume = b.AddShape(new OrganShape
                {
                    Name = "ashwire_silver_glume",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.86, .83, .71),
                    ColorAbaxial = PlantShapes.Srgb(.68, .66, .55),
                    Roughness = .82f
                });

                var wind = PlantMath.Horizontal(rotation + .4);
                const int groups = 7;
                var bases = new int[groups];
                for (int g = 0; g < groups; g++) bases[g] = UprightOffset(b, crown, rotation, g, groups, .34);

                for (int g = 0; g < groups; g++)
                {
                    int root = bases[g];
                    AddBasalSheaths(b, root, 1, rotation + g * 1.9, 3, h * .10, r * .018, drySheath, 1, .03);
                    for (int c = 0; c < 2; c++)
                    {
                        double a = rotation + g * 2.3999632 + c * Math.PI * .7 + b.Range(-.25, .25);
                        var d = PlantMath.SafeNormal(PlantMath.Horizontal(a) + wind * .42, PlantMath.Horizontal(a));
                        b.AddFlat(root, 1, Vec3.Up + d * b.Range(.35, 1.05), h * b.Range(.40, .70), r * .22,
                            .0003, OrganType.Leaf, turfWedge, 1, .05, .30);
                    }
                    for (int w = 0; w < 2; w++)
                    {
                        double a = rotation + g * 1.4 + w * 2.8 + b.Range(-.3, .3);
                        var d = PlantMath.SafeNormal(PlantMath.Horizontal(a) + wind * .35, PlantMath.Horizontal(a));
                        b.AddFlat(root, 1, Vec3.Up + d * b.Range(.45, 1.15), h * b.Range(.44, .74), r * .014,
                            .0003, OrganType.Leaf, wireBlade, 1, .06, .32);
                    }
                }

                for (int i = 0; i < 11; i++)
                {
                    double a = rotation + i * 2.3999632 + b.Range(-.2, .2);
                    var d = PlantMath.SafeNormal(PlantMath.Horizontal(a) * .65 + wind * .55, PlantMath.Horizontal(a));
                    int root = bases[i % groups];
                    int culm = b.AddAxis(root, 1, Vec3.Up + d * b.Range(.10, .28), h * b.Range(.56, 1.06),
                        d * b.Range(.18, .48), r * .010, r * .0035, 1, Tissue.Green, .10, .40);
                    AddBasalSheaths(b, culm, .02, a, 2, h * .11, r * .016, drySheath, 2, .05);
                    int rachis = b.AddAxis(culm, 1, b.TangentAt(culm, 1) + wind * .22, h * b.Range(.20, .30),
                        d * .28 + Vec3.Down * .15, r * .0035, r * .0012, 2, Tissue.Green, .5, .25);
                    foreach (double t in new[] { .25, .52, .78, .98 })
                    {
                        double az = a + t * 4.5;
                        var ray = PlantMath.SafeNormal(PlantMath.Horizontal(az) * .42 + wind * .25 + Vec3.Up * .78, Vec3.Up);
                        b.AddFlat(rachis, t, ray, h * (.095 - .025 * t), r * .045, .0003, OrganType.Flower, glume, 3, .58, .18);
                    }
                }
                return true;
            }

            if (s.Id == "frosttussock")
            {
                // Dense hemispherical arching glaucous-blue needle-grass cushion with shorter, slenderer arching culms.
                ushort frostWedge = b.AddShape(new OrganShape
                {
                    Name = "frosttussock_pale_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.TussockWedgeCard,
                    ColorAdaxial = PlantShapes.Srgb(.52, .69, .74),
                    ColorAbaxial = PlantShapes.Srgb(.36, .52, .59),
                    Thickness = .0003f,
                    Roughness = .74f
                });
                ushort needleBlade = b.AddShape(new OrganShape
                {
                    Name = "frosttussock_needle_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .62)),
                    MidribCurl = 1.38f,
                    CrossCurl = .014f,
                    ColorAdaxial = PlantShapes.Srgb(.56, .72, .77),
                    ColorAbaxial = PlantShapes.Srgb(.39, .56, .62),
                    Thickness = .0003f,
                    Roughness = .76f
                });
                ushort drySheath = MakeSheathShape(b, "frosttussock_sheath", PlantShapes.Srgb(.64, .63, .54), PlantShapes.Srgb(.48, .48, .40), .80f);
                ushort glume = b.AddShape(new OrganShape
                {
                    Name = "frosttussock_silver_glume",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.88, .87, .78),
                    ColorAbaxial = PlantShapes.Srgb(.70, .72, .66),
                    Roughness = .78f
                });

                const int groups = 8;
                var bases = new int[groups];
                for (int g = 0; g < groups; g++) bases[g] = UprightOffset(b, crown, rotation, g, groups, .22);

                for (int g = 0; g < groups; g++)
                {
                    int root = bases[g];
                    AddBasalSheaths(b, root, 1, rotation + g * 1.7, 2, h * .09, r * .016, drySheath, 1, .03);
                    for (int c = 0; c < 3; c++)
                    {
                        double a = rotation + g * 2.3999632 + c * Math.Tau / 3 + b.Range(-.22, .22);
                        var d = PlantMath.Horizontal(a);
                        double splay = c == 0 ? b.Range(.28, .55) : b.Range(.75, 1.45);
                        b.AddFlat(root, 1, Vec3.Up + d * splay, h * b.Range(.50, .78), r * .24,
                            .0003, OrganType.Leaf, frostWedge, 1, .05, .32);
                    }
                    for (int n = 0; n < 4; n++)
                    {
                        double a = rotation + g * 1.9 + n * Math.Tau / 4 + b.Range(-.25, .25);
                        var d = PlantMath.Horizontal(a);
                        double splay = b.Range(.45, 1.55);
                        b.AddFlat(root, 1, Vec3.Up + d * splay, h * b.Range(.52, .84), r * .012,
                            .0003, OrganType.Leaf, needleBlade, 1, .06, .34);
                    }
                }

                for (int i = 0; i < 8; i++)
                {
                    double a = rotation + i * 2.3999632 + b.Range(-.2, .2);
                    var d = PlantMath.Horizontal(a);
                    int root = bases[i % groups];
                    int culm = b.AddAxis(root, 1, Vec3.Up + d * b.Range(.14, .34), h * b.Range(.60, .90),
                        d * b.Range(.22, .48) - Vec3.Up * .12, r * .008, r * .0025, 1, Tissue.Green, .12, .40);
                    int rachis = b.AddAxis(culm, 1, b.TangentAt(culm, 1), h * b.Range(.18, .26),
                        d * .25 + Vec3.Down * .10, r * .003, r * .001, 2, Tissue.Green, .5, .25);
                    foreach (double t in new[] { .32, .64, .95 })
                    {
                        var ray = PlantMath.SafeNormal(PlantMath.Horizontal(a + t * 4.0) * .38 + Vec3.Up * .85, Vec3.Up);
                        b.AddFlat(rachis, t, ray, h * (.09 - .025 * t), r * .048, .0003, OrganType.Flower, glume, 3, .58, .18);
                    }
                }
                return true;
            }

            if (s.Id == "marrowbloom")
            {
                // S1 + §3.8: chlorophyll-free ghost-pipe with warm bone-ivory Tissue.PaleFungal stems/necks,
                // translucent waxy alabaster-pearl bells & scale bracts (OrganType.Flower so zero chlorophyll green mix),
                // faint bruising violet-rose bract undersides, and deep shepherd's-crook arch.
                ushort bellShape = b.AddShape(new OrganShape
                {
                    Name = "marrowbloom_bell",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 6,
                    LobeDepth = .26f,
                    RimCurl = .24f,
                    ShellThickness = .016f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Sin(Math.PI * t * .58)),
                    ColorAdaxial = PlantShapes.Srgb(.97, .94, .90),
                    ColorAbaxial = PlantShapes.Srgb(.88, .76, .80),
                    Transmission = .62f,
                    Roughness = .28f
                });
                ushort pistilShape = b.AddShape(new OrganShape
                {
                    Name = "marrowbloom_pistil",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .35 * Math.Pow(Math.Sin(Math.PI * t), .45)),
                    ColorAdaxial = PlantShapes.Srgb(.90, .78, .50),
                    ColorAbaxial = PlantShapes.Srgb(.74, .62, .38),
                    Roughness = .44f
                });
                ushort scaleBract = b.AddShape(new OrganShape
                {
                    Name = "marrowbloom_scale_bract",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .52)),
                    MidribCurl = .26f,
                    CrossCurl = .02f,
                    ColorAdaxial = PlantShapes.Srgb(.95, .92, .88),
                    ColorAbaxial = PlantShapes.Srgb(.80, .64, .74),
                    Thickness = .0004f,
                    Transmission = .62f,
                    Roughness = .32f
                });
                ushort paleSheath = b.AddShape(new OrganShape
                {
                    Name = "marrowbloom_base_sheath",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .45)),
                    MidribCurl = .28f,
                    CrossCurl = .035f,
                    ColorAdaxial = PlantShapes.Srgb(.94, .91, .86),
                    ColorAbaxial = PlantShapes.Srgb(.82, .72, .76),
                    Thickness = .0004f,
                    Transmission = .60f,
                    Roughness = .34f
                });

                for (int i = 0; i < s.Shoots; i++)
                {
                    double a = rotation + i * 2.39996;
                    var d = PlantMath.Horizontal(a);
                    int baseNode = UprightOffset(b, crown, rotation, i, s.Shoots, .24);
                    b[baseNode].P0 = new Vec3(b[baseNode].P0.X, 0, b[baseNode].P0.Z);
                    b[baseNode].P1 = new Vec3(b[baseNode].P1.X, 0, b[baseNode].P1.Z);
                    double stemLen = h * b.Range(.58, 1.00);
                    int stem = b.AddAxis(baseNode, 1, Vec3.Up + d * b.Range(.04, .18), stemLen, Vec3.Up * .38 + d * .92,
                        r * .016, r * .0075, 1, Tissue.PaleFungal, 0, .5, OrganFlags.Continuous);
                    b[stem].T1 = PlantMath.SafeNormal(Vec3.Up * .38 + d * .92, Vec3.Up) * stemLen;
                    b[stem].P1 = b[stem].P0 + (b[stem].T0 + b[stem].T1) * .5;

                    for (int k = 0; k < 3; k++)
                    {
                        double sa = a + k * Math.Tau / 3 + b.Range(-.25, .25);
                        var sd = PlantMath.SafeNormal(Vec3.Up + PlantMath.Horizontal(sa) * b.Range(.22, .45), Vec3.Up);
                        b.AddFlat(stem, .02, sd, h * b.Range(.075, .105), r * .022, .0004, OrganType.Flower, paleSheath, 2, .04, .18, OrganFlags.Basal);
                    }

                    // Translucent waxy alabaster-pearl scale bracts hugging the stem.
                    for (int j = 0; j < 5; j++)
                    {
                        double t = Math.Clamp(.12 + j * .15 + b.Range(-.02, .02), .08, .78);
                        var bractDir = PlantMath.SafeNormal(b.TangentAt(stem, t) * .88 + PlantMath.Horizontal(a + j * 2.39996) * .24, Vec3.Up);
                        b.AddFlat(stem, t, bractDir, h * b.Range(.048, .068), r * b.Range(.017, .025), .0004, OrganType.Flower, scaleBract, 2, .18, .20);
                    }

                    double neckLen = h * b.Range(.13, .18);
                    int neck = b.AddAxis(stem, 1, b.TangentAt(stem, 1), neckLen,
                        Vec3.Down * 1.18 + d * .20, r * .0075, r * .0045, 2, Tissue.PaleFungal, .5, .2, OrganFlags.Continuous);
                    b[neck].P0 = b[stem].P1;
                    b[neck].R0 = b[stem].R1;
                    b[neck].T0 = PlantMath.SafeNormal(b[stem].T1, Vec3.Up) * neckLen;
                    b[neck].T1 = PlantMath.SafeNormal(Vec3.Down * 1.18 + d * .20, Vec3.Down) * neckLen;
                    b[neck].P1 = b[neck].P0 + (b[neck].T0 + b[neck].T1) * .5;

                    var bellDir = PlantMath.SafeNormal(b.TangentAt(neck, 1) + Vec3.Down * .60 + d * b.Range(-.06, .12), Vec3.Down);
                    double bellLen = h * b.Range(.14, .20);
                    int bell = b.AddFlat(neck, 1, bellDir, bellLen, r * b.Range(.098, .138), .001, OrganType.Flower, bellShape, 3, .65, .20);
                    b[bell].P0 = b[neck].P1;
                    b[bell].P1 = b[bell].P0 + b[bell].T0 * bellLen;
                    int pistil = b.AddFlat(neck, 1, bellDir, bellLen * .75, r * .022, .001, OrganType.Flower, pistilShape, 3, .68, .18);
                    b[pistil].P0 = b[neck].P1;
                    b[pistil].P1 = b[pistil].P0 + b[pistil].T0 * (bellLen * .75);
                }
                return true;
            }

            if (s.Id == "coalspike")
            {
                ushort strap = b.AddShape(new OrganShape
                {
                    Name = "coalspike_arching_strap",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .68)),
                    MidribCurl = .75f,
                    CrossCurl = .015f,
                    ColorAdaxial = PlantShapes.Srgb(.20, .33, .15),
                    ColorAbaxial = PlantShapes.Srgb(.34, .44, .20),
                    Roughness = .64f
                });
                ushort basalWedge = b.AddShape(new OrganShape
                {
                    Name = "coalspike_basal_wedge",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.TussockWedgeCard,
                    ColorAdaxial = PlantShapes.Srgb(.20, .33, .15),
                    ColorAbaxial = PlantShapes.Srgb(.34, .44, .20),
                    Roughness = .64f
                });
                ushort spikeVelvet = b.AddShape(new OrganShape
                {
                    Name = "coalspike_velvet_spike",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .46 * Math.Pow(Math.Sin(Math.PI * t), .18) * (1 - .14 * t)),
                    RadialPitDepth = .10f,
                    ColorAdaxial = PlantShapes.Srgb(.14, .08, .055),
                    ColorAbaxial = PlantShapes.Srgb(.22, .14, .085),
                    Roughness = .88f
                });
                ushort spatheCollar = MakeSheathShape(b, "coalspike_spathe", PlantShapes.Srgb(.58, .48, .32), PlantShapes.Srgb(.42, .34, .22), .82f);

                const int culmCount = 7;
                for (int c = 0; c < culmCount; c++)
                {
                    double a = rotation + c * 2.3999632 + b.Range(-.15, .15);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, c, culmCount, .24);
                    double culmH = h * b.Range(.65, 1.04);
                    int stem = b.AddAxis(foot, 1, Vec3.Up + d * b.Range(.03, .12), culmH, d * b.Range(.04, .14),
                        r * .022, r * .009, 1, Tissue.Green, .02 * c, .45, OrganFlags.Basal);
                    AddBasalSheaths(b, stem, .02, a, 3, h * .16, r * .036, spatheCollar, 2, .04);

                    for (int k = 0; k < 3; k++)
                    {
                        double sa = a + k * 2.3 + b.Range(-.25, .25);
                        var sd = PlantMath.Horizontal(sa);
                        b.AddFlat(stem, .08 + k * .09, Vec3.Up + sd * b.Range(.28, .78), h * b.Range(.42, .68),
                            r * b.Range(.034, .050), .0004, OrganType.Leaf, strap, 2, .06 + k * .03, .30);
                    }

                    // Papery bract collar below each tapered velvety coal spike.
                    b.AddFlat(stem, .87, PlantMath.SafeNormal(b.TangentAt(stem, .87) + d * .35, Vec3.Up),
                        h * .08, r * .026, .0004, OrganType.Leaf, spatheCollar, 2, .60, .18);
                    b.AddFlat(stem, .90, b.TangentAt(stem, .90), h * b.Range(.16, .22), r * .055, .001,
                        OrganType.Flower, spikeVelvet, 2, .65, .20);
                }

                // Cohesive grounded fan of basal wedge blades (no detached ground fans).
                for (int i = 0; i < 8; i++)
                {
                    double a = rotation + i * Math.Tau / 8 + b.Range(-.15, .15);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 8, .18);
                    b.AddFlat(foot, 1, Vec3.Up + d * b.Range(.25, .85), h * b.Range(.38, .62),
                        r * .22, .0004, OrganType.Leaf, basalWedge, 1, .04, .35);
                }
                return true;
            }

            if (s.Id == "duskbristle")
            {
                // Shaggy woodland grass: 32 narrow arching filiform Lamina blades (NO TussockWedgeCard)
                // + nodding dusky plum-violet capillary awn panicles.
                ushort fountainBlade = b.AddShape(new OrganShape
                {
                    Name = "duskbristle_fountain_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .65)),
                    MidribCurl = .92f,
                    CrossCurl = .010f,
                    Twist = .35f,
                    EdgeWave = .035f,
                    EdgeWaveFreq = 3f,
                    ColorAdaxial = PlantShapes.Srgb(.24, .39, .21),
                    ColorAbaxial = PlantShapes.Srgb(.18, .30, .16),
                    Thickness = .0004f,
                    Roughness = LeafRough(s.Id)
                });
                ushort drySheath = MakeSheathShape(b, "duskbristle_sheath", PlantShapes.Srgb(.38, .32, .20), PlantShapes.Srgb(.26, .22, .14), .82f);
                ushort spikelet = b.AddShape(new OrganShape
                {
                    Name = "duskbristle_spikelet",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 3,
                    LobeDepth = .35f,
                    ShellThickness = .010f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .32 * Math.Sin(Math.PI * t * .7)),
                    ColorAdaxial = PlantShapes.Srgb(.48, .20, .42),
                    ColorAbaxial = PlantShapes.Srgb(.30, .14, .28),
                    Roughness = .58f,
                    Transmission = .38f
                });
                ushort capillaryAwn = b.AddShape(new OrganShape
                {
                    Name = "duskbristle_capillary_awn",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .60)),
                    MidribCurl = .48f,
                    CrossCurl = .004f,
                    Twist = .25f,
                    ColorAdaxial = PlantShapes.Srgb(.62, .26, .54),
                    ColorAbaxial = PlantShapes.Srgb(.42, .18, .38),
                    Thickness = .00025f,
                    Roughness = .50f,
                    Transmission = .55f
                });

                for (int i = 0; i < 16; i++)
                {
                    double a = rotation + i * 2.3999632 + b.Range(-.18, .18);
                    int foot = UprightOffset(b, crown, rotation, i, 16, .34);
                    AddBasalSheaths(b, foot, 1, a, 2, h * .09, r * .014, drySheath, 1, .03);
                    for (int k = 0; k < 2; k++)
                    {
                        double ba = a + k * 2.1 + b.Range(-.30, .30);
                        var bray = PlantMath.Horizontal(ba);
                        b.AddFlat(foot, 1, Vec3.Up + bray * b.Range(.40, 1.25), h * b.Range(.55, .92),
                            r * b.Range(.009, .012), .0004, OrganType.Leaf, fountainBlade, 1, .05, .36);
                    }
                }

                for (int i = 0; i < 7; i++)
                {
                    int foot = UprightOffset(b, crown, rotation, i, 7, .26);
                    double a = rotation + i * 2.3999632;
                    var lean = PlantMath.Horizontal(a) * b.Range(.10, .34);
                    int stem = b.AddAxis(foot, 1, Vec3.Up + lean, h * b.Range(.74, 1.06), lean * .55,
                        r * .0085, r * .0028, 1, Tissue.Green, .05, .42);
                    int head = b.AddAxis(stem, 1, b.TangentAt(stem, 1), h * b.Range(.19, .27),
                        lean * .85 + Vec3.Down * .70, r * .0035, r * .0012, 2, Tissue.Green, .55, .20);
                    for (int j = 0; j < 7; j++)
                    {
                        double t = .10 + j * .14;
                        double wa = a + j * 2.3999632;
                        var ray = PlantMath.SafeNormal(PlantMath.Horizontal(wa) * .55 + Vec3.Down * .35, Vec3.Down);
                        b.AddFlat(head, t, ray, h * .038, r * .016, .0004, OrganType.Flower, spikelet, 3, .60 + j * .02, .18);
                        for (int aw = 0; aw < 4; aw++)
                        {
                            double aa = wa + aw * Math.Tau / 4 + b.Range(-.25, .25);
                            var adir = PlantMath.SafeNormal(PlantMath.Horizontal(aa) * .78 + Vec3.Down * b.Range(.15, .55) + Vec3.Up * .25, Vec3.Down);
                            b.AddFlat(head, t, adir, h * b.Range(.08, .13), r * .0075, .00025,
                                OrganType.Flower, capillaryAwn, 3, .62 + j * .02, .18);
                        }
                    }
                }
                return true;
            }

            if (s.Id == "glassrush")
            {
                // Jointed rush clump with backlit translucent jade-amber pith chambers banded by dark ring diaphragms
                // and fuller chestnut-gold lateral glomerule bursts at t = 0.78.
                ushort floret = b.AddShape(new OrganShape
                {
                    Name = "glassrush_lacy_floret",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.76, .58, .24),
                    ColorAbaxial = PlantShapes.Srgb(.56, .40, .16),
                    Roughness = .62f,
                    Transmission = .35f
                });
                b[crown].Flags |= OrganFlags.Hidden;
                ushort pithChamber = b.AddShape(new OrganShape
                {
                    Name = "glassrush_pith_chamber",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .48 + .04 * Math.Sin(Math.PI * t)),
                    ColorAdaxial = PlantShapes.Srgb(.46, .74, .36),
                    ColorAbaxial = PlantShapes.Srgb(.76, .70, .28),
                    Roughness = .28f,
                    Transmission = .55f
                });
                ushort sheath = b.AddShape(new OrganShape
                {
                    Name = "glassrush_tubular_sheath",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1.0 - .35 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.52, .48, .30),
                    ColorAbaxial = PlantShapes.Srgb(.38, .35, .22),
                    Roughness = .76f
                });
                ushort nodeRing = b.AddShape(new OrganShape
                {
                    Name = "glassrush_node_ring",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1.0 - .05 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.18, .15, .09),
                    ColorAbaxial = PlantShapes.Srgb(.14, .11, .07),
                    Roughness = .65f
                });

                for (int i = 0; i < 22; i++)
                {
                    double a = rotation + i * 2.3999632;
                    var ray = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 22, .36);
                    bool tall = i < 15;
                    double culmH = h * b.Range(tall ? .70 : .42, tall ? .98 : .64);
                    int stem = b.AddAxis(foot, 1, Vec3.Up + ray * b.Range(.06, .34), culmH,
                        ray * b.Range(.05, .16), r * .0055, r * .0018, 1, Tissue.Green, .02, .42);
                    b.AddFlat(stem, .0, b.TangentAt(stem, .02), h * .09, r * .010, .0005, OrganType.Leaf, sheath, 2, .02, .22);

                    // Translucent jade-amber pith chambers separated by crisp dark ring diaphragms.
                    const int chambers = 4;
                    for (int c = 0; c < chambers; c++)
                    {
                        double t0 = .09 + c * .205;
                        double t1 = t0 + .190;
                        var p0 = AxisPoint(b, stem, t0);
                        var p1 = AxisPoint(b, stem, t1);
                        var seg = p1 - p0;
                        double segLen = seg.Length;
                        if (segLen > 1e-5)
                        {
                            double rad = r * .0072 * (1 - .50 * ((t0 + t1) * .5));
                            int ch = b.AddFlat(stem, t0, seg / segLen, segLen, rad, .0004,
                                OrganType.Flower, pithChamber, 2, .10 + c * .08, .24);
                            b[ch].P0 = p0;
                            b[ch].P1 = p1;
                        }
                    }
                    for (int n = 0; n <= chambers; n++)
                    {
                        double nt = .085 + n * .205;
                        b.AddFlat(stem, nt, b.TangentAt(stem, nt), h * .009, r * .0080 * (1 - .50 * nt),
                            .0005, OrganType.Leaf, nodeRing, 2, .12 + n * .06, .16);
                    }

                    if (!tall) continue;
                    // Fuller chestnut-gold lateral glomerule bursts at t = 0.78.
                    for (int g = 0; g < 3; g++)
                    {
                        double ga = a + g * Math.Tau / 3 + .4;
                        var gdir = PlantMath.SafeNormal(PlantMath.Horizontal(ga) * .72 + Vec3.Up * .68, Vec3.Up);
                        int ped = b.AddAxis(stem, .76 + g * .02, gdir, r * b.Range(.06, .10),
                            PlantMath.Horizontal(ga) * .12, r * .0022, r * .0010, 2, Tissue.Green, .56, .18);
                        AddCrossedCards(b, ped, .85, gdir, r * .24, r * .17, .0003, OrganType.Flower, floret, 3, .60, .18);
                    }
                }
                return true;
            }

            if (s.Id == "quillsedge")
            {
                // Preserve Sheet15GeometrySelfTest: "quillsedge_curled_blade" Lamina with ColorAdaxial.Y >= ColorAbaxial.Y + .1.
                ushort curl = b.AddShape(new OrganShape
                {
                    Name = "quillsedge_curled_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .7)),
                    MidribCurl = 1.1f,
                    Twist = 5.2f,
                    TwistDepth = .02f,
                    CrossCurl = .002f,
                    EdgeWave = .05f,
                    EdgeWaveFreq = 2.5f,
                    ColorAdaxial = PlantShapes.Srgb(0.211, 0.42, 0.154),
                    ColorAbaxial = PlantShapes.Srgb(.06, .09, .04),
                    Thickness = .0003f,
                    Roughness = .70f
                });
                for (int i = 0; i < 72; i++)
                {
                    int fan = i % 3;
                    double a = rotation + fan * Math.Tau / 3 + b.Range(-.34, .34) + (i % 9 == 0 ? Math.PI * .8 + b.Range(-.30, .30) : 0);
                    var ray = PlantMath.Horizontal(a);
                    var swirl = PlantMath.Horizontal(a + Math.PI / 2);
                    int foot = UprightOffset(b, crown, rotation, i, 72, .08);
                    double outer = (i + .5) / 72.0;
                    b.AddFlat(foot, 1, Vec3.Up + ray * (.30 + 1.4 * outer) * b.Range(.55, 1.3) + swirl * b.Range(.08, .55) + PlantMath.Horizontal(rotation) * .32,
                        h * b.Range(.85, 1.25), r * b.Range(.0055, .0105), .0003, OrganType.Leaf, curl, 1, .03, .34);
                }

                // Replace pink bulbous sphere with dark-brown/olive fibrous sedge sheaths.
                ushort crownSheath = MakeSheathShape(b, "quillsedge_crown_sheath", PlantShapes.Srgb(.28, .24, .14), PlantShapes.Srgb(.18, .15, .09), .82f);
                ushort ivory = b.AddShape(new OrganShape
                {
                    Name = "quillsedge_quill_ivory",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1 - .12 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.74, .69, .56),
                    ColorAbaxial = PlantShapes.Srgb(.58, .54, .42),
                    Roughness = .58f
                });
                ushort umber = b.AddShape(new OrganShape
                {
                    Name = "quillsedge_quill_umber",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1 - .12 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.22, .17, .12),
                    ColorAbaxial = PlantShapes.Srgb(.15, .11, .08),
                    Roughness = .62f
                });
                ushort bristle = b.AddShape(new OrganShape
                {
                    Name = "quillsedge_bristle",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.82, .68, .38),
                    ColorAbaxial = PlantShapes.Srgb(.64, .52, .28),
                    Thickness = .0002f,
                    Roughness = .78f
                });

                int heart = b.AddAxis(crown, 1, Vec3.Up, h * .14, Vec3.Zero, r * .04, r * .03, 1, Tissue.Green, 0, .1, OrganFlags.Hidden);
                AddBasalSheaths(b, heart, .1, rotation, 6, h * .16, r * .028, crownSheath, 2, .05);

                int quills = (int)Math.Round(b.Range(7, 10));
                for (int q = 0; q < quills; q++)
                {
                    double a = rotation + q * 2.399963 + b.Range(-.25, .25);
                    var d = PlantMath.Horizontal(a);
                    double len = h * b.Range(.60, .92), rad = r * b.Range(.010, .013);
                    int quill = b.AddAxis(heart, .95, Vec3.Up + d * b.Range(.10, .32), len, d * b.Range(.05, .15), rad, rad * .5, 2, Tissue.Green, .3, .15, OrganFlags.Hidden);
                    const int bands = 9;
                    double unitSum = 5 * 1.3 + 4 * .7, pos = 0;
                    for (int k = 0; k < bands; k++)
                    {
                        double t0 = .97 * pos / unitSum; pos += k % 2 == 0 ? 1.3 : .7; double t1 = .97 * pos / unitSum;
                        b.AddFlat(quill, t0, b.TangentAt(quill, t0), len * (t1 - t0) * 1.02, rad * (1 - .45 * t0), .0004,
                            OrganType.Flower, k % 2 == 0 ? ivory : umber, 3, .35, .15);
                    }
                    var plumeDir = PlantMath.SafeNormal(b.TangentAt(quill, .97) + Vec3.Up * .45, Vec3.Up);
                    AddCrossedCards(b, quill, .97, plumeDir, h * .085, r * .045, .0002, OrganType.Flower, bristle, 3, .7, .2);
                }
                return true;
            }

            if (s.Id == "veilblade")
            {
                // Preserve Sheet21GeometrySelfTest:
                // - veilblade_basal_blade (IsBlade): >=24 instances across >=12 distinct parents
                // - veilblade_seed (IsFlat): >=12 instances
                // - heads.Min(P0.Y) > blades.Max(P1.Y)
                // S4: tall emerald-jade fountain ribbons topped by taller wiry seed panicles.
                ushort curtainBlade = b.AddShape(new OrganShape
                {
                    Name = "veilblade_basal_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .55)),
                    MidribCurl = .72f,
                    CrossCurl = .010f,
                    Twist = .28f,
                    EdgeWave = .032f,
                    EdgeWaveFreq = 3f,
                    ColorAdaxial = PlantShapes.Srgb(.18, .45, .22),
                    ColorAbaxial = PlantShapes.Srgb(.14, .36, .18),
                    Thickness = .0005f,
                    Roughness = .58f,
                    Transmission = .48f
                });
                ushort basalSheath = MakeSheathShape(b, "veilblade_sheath", PlantShapes.Srgb(.42, .46, .26), PlantShapes.Srgb(.30, .35, .19), .76f);
                ushort seed = b.AddShape(new OrganShape
                {
                    Name = "veilblade_seed",
                    Type = OrganType.Fruit,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.80, .76, .56),
                    ColorAbaxial = PlantShapes.Srgb(.60, .58, .40),
                    Roughness = .74f
                });

                for (int i = 0; i < 36; i++)
                {
                    int group = i % 3;
                    double a = rotation + group * Math.Tau / 3 + b.Range(-.55, .55) + (i % 5 == 0 ? Math.PI + b.Range(-.45, .45) : 0);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 36, .26);
                    AddBasalSheaths(b, foot, 1, a, 2, h * .09, r * .018, basalSheath, 1, .03);
                    b.AddFlat(foot, 1, Vec3.Up * b.Range(1.20, 1.45) + d * b.Range(.45, .62), h * b.Range(.76, .98),
                        r * b.Range(.018, .026), .0005, OrganType.Leaf, curtainBlade, 1, .04, .36);
                }

                for (int i = 0; i < 4; i++)
                {
                    double a = rotation + i * 2.1 + b.Range(-.2, .2);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 4, .16);
                    int stem = b.AddAxis(foot, 1, Vec3.Up + d * b.Range(.03, .10), h * b.Range(1.20, 1.36),
                        d * .14, r * .012, r * .0035, 1, Tissue.Green, .05, .42, OrganFlags.Basal);
                    AddBasalSheaths(b, stem, .02, a, 3, h * .12, r * .024, basalSheath, 2, .05);
                    for (int tier = 0; tier < 5; tier++)
                    {
                        double t = .82 + tier * .04;
                        var ray = PlantMath.SafeNormal(PlantMath.Horizontal(a + tier * 2.1) * .45 + Vec3.Down * .25 + Vec3.Up * .65, Vec3.Up);
                        b.AddFlat(stem, t, ray, h * b.Range(.09, .13), r * .042, .0003, OrganType.Fruit, seed, 2, .52 + tier * .02, .18);
                    }
                }
                return true;
            }

            if (s.Id == "plumegrass")
            {
                // Preserve PlantForbSystemSelfTest: monotonic growth & LocalBounds.Min.Y <= 0.015.
                // S4 + §3.7: narrow TussockWedgeCard (<= r*0.09), golden-angle staggered 9-tier plumes with pearlescent champagne sheen.
                double[][] colors =
                {
                    new[] { .58, .44, .48 }, new[] { .66, .52, .50 }, new[] { .74, .62, .52 },
                    new[] { .82, .72, .58 }, new[] { .88, .80, .64 }, new[] { .93, .88, .74 }
                };
                var fronds = new ushort[colors.Length];
                for (int c = 0; c < colors.Length; c++)
                {
                    var col = colors[c];
                    fronds[c] = b.AddShape(new OrganShape
                    {
                        Name = "plumegrass_silky_frond_" + c,
                        Type = OrganType.Flower,
                        SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                        ColorAdaxial = PlantShapes.Srgb(col[0], col[1], col[2]),
                        ColorAbaxial = PlantShapes.Srgb(col[0] * .84, col[1] * .84, col[2] * .84),
                        Thickness = .0002f,
                        Roughness = .74f
                    });
                }
                ushort basalWedge = b.AddShape(new OrganShape
                {
                    Name = "plumegrass_basal_wedge",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.TussockWedgeCard,
                    LengthToWidth = 6.5f,
                    ColorAdaxial = PlantShapes.Srgb(.48, .58, .38),
                    ColorAbaxial = PlantShapes.Srgb(.35, .45, .28),
                    Roughness = .70f
                });
                ushort basal = b.AddShape(new OrganShape
                {
                    Name = "plumegrass_basal_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .75)),
                    MidribCurl = .95f,
                    CrossCurl = .004f,
                    ColorAdaxial = PlantShapes.Srgb(.50, .60, .39),
                    ColorAbaxial = PlantShapes.Srgb(.38, .48, .30),
                    Roughness = .70f
                });
                ushort drySheath = MakeSheathShape(b, "plumegrass_sheath", PlantShapes.Srgb(.60, .54, .38), PlantShapes.Srgb(.45, .40, .28), .82f);

                for (int j = 0; j < 12; j++)
                {
                    double a = rotation + j * 2.3999632 + b.Range(-.15, .15);
                    var ray = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, j, 12, .14);
                    b.AddFlat(foot, 1, Vec3.Up + ray * b.Range(.45, 1.25), h * b.Range(.38, .64),
                        r * .085, .0004, OrganType.Leaf, basalWedge, 1, .04, .32);
                    b.AddFlat(foot, 1, Vec3.Up + ray * b.Range(.35, 1.15), h * b.Range(.42, .70),
                        r * .020, .0004, OrganType.Leaf, basal, 1, .05, .32);
                }

                for (int c = 0; c < 6; c++)
                {
                    double a = rotation + c * 2.3999632 + b.Range(-.25, .25);
                    var lean = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, c, 6, .12);
                    int culm = b.AddAxis(foot, 1, Vec3.Up + lean * b.Range(.04, .14), h * b.Range(.76, 1.04),
                        lean * b.Range(.12, .28), r * .016, r * .005, 1, Tissue.Green, .02 * c, .45, OrganFlags.Basal);
                    AddBasalSheaths(b, culm, .02, a, 2, h * .12, r * .024, drySheath, 2, .04);
                    for (int k = 0; k < 2; k++)
                    {
                        var d = PlantMath.Horizontal(a + k * 2.4);
                        b.AddFlat(culm, .10 + k * .14, Vec3.Up + d * .35, h * .24, r * .030, .0004, OrganType.Leaf, basal, 2, .08, .25);
                    }
                    const int tiers = 9;
                    for (int tier = 0; tier < tiers; tier++)
                    {
                        double t = Math.Clamp(.50 + tier * .058 + b.Range(-.015, .015), .48, .96), u = tier / (double)(tiers - 1);
                        ushort frond = fronds[Math.Min(fronds.Length - 1, (int)(u * fronds.Length))];
                        double rollAz = a + tier * 2.399963229728653;
                        var rd = PlantMath.SafeNormal(PlantMath.Horizontal(rollAz) * (.38 - .14 * u) + Vec3.Up * (.64 + .28 * u), Vec3.Up);
                        double plumeLen = Math.Max(r * (.25 - .11 * u), h * (.12 - .045 * u)) * b.Range(.90, 1.15);
                        double plumeHalfW = r * (.165 - .095 * u);
                        int c1 = b.AddFlat(culm, t, rd, plumeLen * 1.1, plumeHalfW, .0002, OrganType.Flower, frond, 2, .48 + u * .12, .20);
                        b[c1].Up = PlantMath.SafeNormal(PlantMath.Horizontal(rollAz + 1.1) * .55 + Vec3.Up * .65, PlantMath.Perpendicular(rd));
                        if (tier < tiers - 2)
                        {
                            var rd2 = PlantMath.SafeNormal(PlantMath.Horizontal(rollAz + 2.3999632) * (.34 - .12 * u) + Vec3.Up * (.66 + .24 * u), Vec3.Up);
                            int c2 = b.AddFlat(culm, t, rd2, plumeLen * 1.0, plumeHalfW * .90, .0002, OrganType.Flower, frond, 2, .49 + u * .12, .20);
                            b[c2].Up = PlantMath.SafeNormal(PlantMath.Horizontal(rollAz + 3.5) * .55 + Vec3.Up * .65, PlantMath.Perpendicular(rd2));
                        }
                    }
                    int topC = b.AddFlat(culm, 1, PlantMath.SafeNormal(Vec3.Up + lean * .18, Vec3.Up), h * .10, r * .072, .0002,
                        OrganType.Flower, fronds[^1], 3, .68, .18);
                    b[topC].Up = PlantMath.SafeNormal(PlantMath.Horizontal(a + 2.3999632), PlantMath.Perpendicular(b[topC].T0));
                }
                return true;
            }

            if (s.Id == "burrflag")
            {
                // §3.5 REWORK: lush wet-ribbon emerald blades + spherical burr heads studded with 20 3D Fibonacci hooked spines (NO Star polygons).
                ushort burrBlade = b.AddShape(new OrganShape
                {
                    Name = "burrflag_ribbon_blade",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .55)),
                    MidribCurl = .68f,
                    CrossCurl = .012f,
                    Twist = .30f,
                    EdgeWave = .030f,
                    EdgeWaveFreq = 3f,
                    ColorAdaxial = PlantShapes.Srgb(.14, .46, .16),
                    ColorAbaxial = PlantShapes.Srgb(.12, .38, .14),
                    Thickness = .0005f,
                    Roughness = .58f
                });
                ushort burrBody = b.AddShape(new OrganShape
                {
                    Name = "burrflag_dark_burr",
                    Type = OrganType.Fruit,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - (2 * t - 1) * (2 * t - 1)))),
                    RadialPitDepth = .12f,
                    ColorAdaxial = PlantShapes.Srgb(.30, .20, .09),
                    ColorAbaxial = PlantShapes.Srgb(.20, .14, .06),
                    Roughness = .68f
                });
                ushort burrBract = MakeSheathShape(b, "burrflag_bract", PlantShapes.Srgb(.20, .44, .18), PlantShapes.Srgb(.16, .34, .14), .66f);

                b[crown].Flags |= OrganFlags.Hidden;
                for (int i = 0; i < s.Shoots; i++)
                {
                    int group = i % 3;
                    double az = rotation + (i % 2) * Math.PI + b.Range(-.22, .22);
                    Vec3 outwards = PlantMath.Horizontal(az), side = PlantMath.Horizontal(az + Math.PI / 2);
                    double variance = b.Range(.82, 1.14), phase = .015 * i / s.Shoots;
                    double splay = s.Spread * b.Range(.45, 1.35);
                    var d = outwards * splay + Vec3.Up + side * b.Range(-.12, .12);
                    var arch = -Vec3.Up * splay * b.Range(.3, .65) + side * b.Range(-.15, .15);
                    int baseNode = UprightOffset(b, crown, rotation, group, 3, .34);
                    int culm = b.AddAxis(baseNode, 1, d, h * variance * (1.08 - .2 * splay / Math.Max(.1, s.Spread)), arch,
                        r * .018, r * .006, 1, Tissue.Green, phase, .45, OrganFlags.Basal);

                    b.AddFlat(culm, .04, d + side * b.Range(-.25, .25) + outwards * b.Range(0, .35),
                        h * b.Range(.60, .95) * variance, r * s.Width * b.Range(.75, 1.15), .0004, OrganType.Leaf, burrBlade, 2, .05, .38);

                    if (i % 2 == 0)
                    {
                        AddBasalSheaths(b, culm, .02, az, 2, h * .14, r * .030, burrBract, 2, .04);
                        for (int head = 0; head < 3; head++)
                        {
                            double t = .62 + head * .14 + b.Range(-.02, .02);
                            var hdir = PlantMath.Horizontal(az + head * 2.4);
                            int peduncle = b.AddAxis(culm, t, Vec3.Up + hdir * .22, h * b.Range(.035, .055), hdir * .10 + side * (head % 2 == 0 ? .05 : -.05),
                                r * .009, r * .005, 2, Tissue.Green, .55, .18);
                            for (int br = 0; br < 3; br++)
                            {
                                var bdir = PlantMath.SafeNormal(PlantMath.Horizontal(az + br * Math.Tau / 3 + .4) * .85 + Vec3.Up * .45, Vec3.Up);
                                b.AddFlat(peduncle, .86, bdir, h * .038, r * .014, .0004, OrganType.Leaf, burrBract, 3, .56, .16);
                            }
                            double burrR = r * .044;
                            var burrCenter = b[peduncle].P1;
                            int bodyIdx = b.AddFlat(peduncle, 1, Vec3.Up, burrR * 2.0, burrR, .001, OrganType.Fruit, burrBody, 2, .60, .20);
                            b[bodyIdx].P0 = burrCenter - Vec3.Up * burrR;
                            b[bodyIdx].P1 = burrCenter + Vec3.Up * burrR;

                            // 20 Fibonacci-sphere-distributed 3D hooked spines (amber-tipped chestnut).
                            const int spineCount = 20;
                            for (int sp = 0; sp < spineCount; sp++)
                            {
                                double y = 1.0 - 2.0 * (sp + 0.5) / spineCount;
                                double radXZ = Math.Sqrt(Math.Max(0.0, 1.0 - y * y));
                                double theta = sp * 2.399963229728653;
                                var sdir = new Vec3(radXZ * Math.Cos(theta), y, radXZ * Math.Sin(theta));
                                var hookBend = PlantMath.SafeNormal(Vec3.Up * .55 + PlantMath.Perpendicular(sdir) * .35, Vec3.Up) * .65;
                                int spine = b.AddAxis(peduncle, 1, sdir, r * .022, hookBend,
                                    r * .0042, r * .0009, 3, Tissue.Fungal, .62, .16, OrganFlags.Basal);
                                b[spine].P0 = burrCenter + sdir * (burrR * .84);
                                b[spine].P1 = b[spine].P0 + (b[spine].T0 + b[spine].T1) * .5;
                            }
                        }
                    }
                }
                return true;
            }

            if (s.Id is "cloudtuft" or "lanternsedge")
            {
                ushort lantern = p.Lantern;
                ushort cloudWisp = 0, cloudBasal = 0, cloudBract = 0, cloudBlade = 0, cloudThread = 0;
                if (s.Id == "cloudtuft")
                {
                    cloudWisp = b.AddShape(new OrganShape
                    {
                        Name = "cloudtuft_wisp",
                        Type = OrganType.Flower,
                        SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                        ColorAdaxial = PlantShapes.Srgb(.98, .97, .94),
                        ColorAbaxial = PlantShapes.Srgb(.90, .89, .85),
                        Thickness = .00018f,
                        Transmission = .72f,
                        Roughness = .86f
                    });
                    cloudThread = b.AddShape(new OrganShape
                    {
                        Name = "cloudtuft_silk_thread",
                        Type = OrganType.Flower,
                        SurfaceForm = OrganSurfaceForm.Lamina,
                        WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .45)),
                        MidribCurl = .88f,
                        CrossCurl = .006f,
                        Twist = .35f,
                        ColorAdaxial = PlantShapes.Srgb(.98, .97, .94),
                        ColorAbaxial = PlantShapes.Srgb(.91, .90, .86),
                        Thickness = .0002f,
                        Transmission = .72f,
                        Roughness = .82f
                    });
                    cloudBasal = b.AddShape(new OrganShape
                    {
                        Name = "cloudtuft_basal_wedge",
                        Type = OrganType.Leaf,
                        SurfaceForm = OrganSurfaceForm.TussockWedgeCard,
                        LengthToWidth = 6.5f,
                        ColorAdaxial = PlantShapes.Srgb(.22, .43, .20),
                        ColorAbaxial = PlantShapes.Srgb(.32, .46, .25),
                        Thickness = .0003f,
                        Roughness = LeafRough(s.Id)
                    });
                    cloudBlade = b.AddShape(new OrganShape
                    {
                        Name = "cloudtuft_sedge_blade",
                        Type = OrganType.Leaf,
                        SurfaceForm = OrganSurfaceForm.Lamina,
                        WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .68)),
                        MidribCurl = 1.1f,
                        CrossCurl = .008f,
                        ColorAdaxial = PlantShapes.Srgb(.24, .44, .21),
                        ColorAbaxial = PlantShapes.Srgb(.32, .46, .25),
                        Thickness = .0003f,
                        Roughness = LeafRough(s.Id)
                    });
                    cloudBract = b.AddShape(new OrganShape
                    {
                        Name = "cloudtuft_involucral_bract",
                        Type = OrganType.Leaf,
                        SurfaceForm = OrganSurfaceForm.Cup,
                        LobeCount = 3,
                        LobeDepth = .45f,
                        ShellThickness = .012f,
                        ColorAdaxial = PlantShapes.Srgb(.20, .14, .09),
                        ColorAbaxial = PlantShapes.Srgb(.14, .10, .07),
                        Roughness = .82f
                    });
                    for (int j = 0; j < 12; j++)
                    {
                        double a = rotation + j * 2.3999632 + b.Range(-.18, .18);
                        var ray = PlantMath.Horizontal(a);
                        int foot = UprightOffset(b, crown, rotation, j, 12, .28);
                        b.AddFlat(foot, 1, Vec3.Up + ray * b.Range(.35, 1.05), h * b.Range(.38, .64),
                            r * .08, .0003, OrganType.Leaf, cloudBasal, 1, .04, .32);
                        b.AddFlat(foot, 1, Vec3.Up + ray * b.Range(.40, 1.15), h * b.Range(.42, .68),
                            r * .018, .0003, OrganType.Leaf, cloudBlade, 1, .05, .32);
                    }
                }

                ushort lanternSheath = 0, lanternHead = 0, lanternBlade = 0;
                if (s.Id == "lanternsedge")
                {
                    lanternSheath = MakeSheathShape(b, "lanternsedge_sheath", PlantShapes.Srgb(.48, .44, .26), PlantShapes.Srgb(.36, .34, .20), .78f);
                    lanternBlade = b.AddShape(new OrganShape
                    {
                        Name = "lanternsedge_blade",
                        Type = OrganType.Leaf,
                        SurfaceForm = OrganSurfaceForm.Lamina,
                        WidthProfile = PlantShapes.Profile(t => Math.Pow(1 - t, .65)),
                        MidribCurl = .85f,
                        CrossCurl = .014f,
                        ColorAdaxial = PlantShapes.Srgb(.26, .46, .20),
                        ColorAbaxial = PlantShapes.Srgb(.34, .50, .24),
                        Thickness = .0004f,
                        Roughness = LeafRough(s.Id)
                    });
                    lanternHead = b.AddShape(new OrganShape
                    {
                        Name = "lanternsedge_papery_lantern",
                        Type = OrganType.Flower,
                        SurfaceForm = OrganSurfaceForm.Cup,
                        LobeCount = 3,
                        LobeDepth = .12f,
                        ShellThickness = .008f,
                        WidthProfile = PlantShapes.Profile(t => .16 + .34 * Math.Sin(Math.PI * t * .82)),
                        ColorAdaxial = PlantShapes.Srgb(.82, .92, .72),
                        ColorAbaxial = PlantShapes.Srgb(.62, .76, .54),
                        Transmission = .65f,
                        Roughness = .58f
                    });
                    // Clean overlapping olive/tan sheaths at the central base.
                    AddBasalSheaths(b, crown, .5, rotation, 6, h * .16, r * .032, lanternSheath, 1, .03);
                    lantern = lanternHead;
                }

                int groups = s.Id switch { "cloudtuft" => 6, "lanternsedge" => 3, _ => 2 };
                double patch = s.Id switch { "cloudtuft" => .48, "lanternsedge" => .22, _ => .12 };

                for (int i = 0; i < s.Shoots; i++)
                {
                    int group = i % groups;
                    double az = rotation + i * 2.399963229728653;
                    Vec3 outwards = PlantMath.Horizontal(az), side = PlantMath.Horizontal(az + Math.PI / 2);
                    double variance = b.Range(.82, 1.14), phase = .015 * i / s.Shoots;
                    double splay = s.Spread * b.Range(.45, 1.35);
                    var d = outwards * splay + Vec3.Up + side * b.Range(-.12, .12);
                    var arch = -Vec3.Up * splay * b.Range(.3, .65) + side * b.Range(s.Id == "cloudtuft" ? -.35 : -.15, s.Id == "cloudtuft" ? .35 : .15);
                    int baseNode = UprightOffset(b, crown, rotation, group, groups, patch);
                    int culm = b.AddAxis(baseNode, 1, d, h * variance * (1.08 - .2 * splay / Math.Max(.1, s.Spread)), arch,
                        r * .009, r * .003, 1, Tissue.Green, phase, .45, OrganFlags.Basal);

                    if (s.Id != "cloudtuft")
                    {
                        b.AddFlat(culm, .04, d + side * b.Range(-.25, .25) + outwards * b.Range(0, .35),
                            h * b.Range(.55, .9) * variance, r * s.Width * b.Range(.7, 1.1), .0004, OrganType.Leaf, lanternBlade, 2, .05, .38);
                        if (s.Leaves > 1)
                            b.AddFlat(culm, b.Range(.18, .32), Vec3.Up * .65 + outwards * s.Spread * b.Range(.7, 1.4) + side * b.Range(-.5, .5),
                                h * b.Range(.35, .6), r * s.Width * .75, .0004, OrganType.Leaf, lanternBlade, 2, .12, .32);
                    }

                    if (s.Id == "lanternsedge" && i % 3 == 0)
                    {
                        AddBasalSheaths(b, culm, .02, az, 2, h * .12, r * .026, lanternSheath, 2, .04);
                        for (int ray = 0; ray < 8; ray++)
                        {
                            var rd = PlantMath.Horizontal(az + ray * Math.Tau / 8 + b.Range(-.16, .16)) + Vec3.Up * b.Range(.30, .83);
                            int branch = b.AddAxis(culm, 1, rd, r * b.Range(.16, .32), Vec3.Down * .16, r * .006, r * .0025, 2, Tissue.Green, .5, .2);
                            b.AddFlat(branch, 1, PlantMath.SafeNormal(Vec3.Down * .35 + rd * .45, Vec3.Down), h * .052, r * .038, .001, OrganType.Flower, lantern, 3, .7, .2);
                        }
                    }
                    else if (s.Id == "cloudtuft" && i % 2 == 0)
                    {
                        var tuftTip = b.TangentAt(culm, 1);
                        b.AddFlat(culm, .95, tuftTip, h * .034, r * .024, .0006, OrganType.Leaf, cloudBract, 2, .60, .18);
                        for (int w = 0; w < 5; w++)
                        {
                            double angle = az + w * 2.3999632 + b.Range(-.22, .22);
                            var haloDir = PlantMath.SafeNormal(tuftTip + PlantMath.Horizontal(angle) * b.Range(.45, .75) + Vec3.Up * b.Range(.50, .80), Vec3.Up);
                            AddCrossedCards(b, culm, .98, haloDir, h * b.Range(.065, .092), r * b.Range(.048, .064),
                                .00018, OrganType.Flower, cloudWisp, 3, .63, .19);
                            b.AddFlat(culm, .98, haloDir, h * b.Range(.075, .105), r * .018,
                                .0002, OrganType.Flower, cloudThread, 3, .64, .18);
                        }
                    }
                }
                return true;
            }

            if (s.Id == "butterglint")
            {
                // Preserve PlantForbSystemSelfTest: monotonic growth & LocalBounds.Min.Y <= 0.015.
                // Sculpted 3D cupped 5-petal mirror-gloss buttercup blooms (Roughness = 0.14) + deeply palmately 5-parted basal leaves with pale watermark chevrons.
                ushort butterLeaf = b.AddShape(new OrganShape
                {
                    Name = "butterglint_basal_leaf",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.ShootCard,
                    MidribCurl = .22f,
                    ColorAdaxial = PlantShapes.Srgb(.30, .54, .24),
                    ColorAbaxial = PlantShapes.Srgb(.38, .54, .28),
                    Roughness = LeafRough(s.Id)
                });
                ushort palmateLobe = b.AddShape(new OrganShape
                {
                    Name = "butterglint_palmate_lobe",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .55) * (.62 + .38 * Math.Pow(Math.Cos(3 * Math.PI * t), 2))),
                    MidribCurl = .24f,
                    CrossCurl = .02f,
                    Serration = .24f,
                    SerrationFreq = 5f,
                    ColorAdaxial = PlantShapes.Srgb(.32, .56, .26),
                    ColorAbaxial = PlantShapes.Srgb(.42, .56, .32),
                    Thickness = .0004f,
                    Roughness = LeafRough(s.Id)
                });
                ushort watermarkChevron = b.AddShape(new OrganShape
                {
                    Name = "butterglint_watermark_chevron",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .6) * (1 - .3 * t)),
                    MidribCurl = .115f,
                    CrossCurl = .015f,
                    ColorAdaxial = PlantShapes.Srgb(.74, .84, .54),
                    ColorAbaxial = PlantShapes.Srgb(.58, .70, .42),
                    Thickness = .0003f,
                    Roughness = .58f,
                    Transmission = .35f
                });
                ushort butterCup = b.AddShape(new OrganShape
                {
                    Name = "butterglint_cup",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 5,
                    LobeDepth = .48f,
                    RimCurl = .18f,
                    ShellThickness = .012f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Pow(t, .65)),
                    ColorAdaxial = PlantShapes.Srgb(.99, .82, .20),
                    ColorAbaxial = PlantShapes.Srgb(.78, .60, .14),
                    Roughness = .14f
                });
                ushort butterStamen = b.AddShape(new OrganShape
                {
                    Name = "butterglint_stamen",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .45 * Math.Pow(Math.Sin(Math.PI * t), .5)),
                    ColorAdaxial = PlantShapes.Srgb(.94, .76, .16),
                    ColorAbaxial = PlantShapes.Srgb(.58, .68, .18),
                    Roughness = .48f
                });
                ushort butterCalyx = b.AddShape(new OrganShape
                {
                    Name = "butterglint_calyx",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Star,
                    LobeCount = 5,
                    LobeDepth = .55f,
                    WidthProfile = PlantShapes.Profile(t => .45 * Math.Sin(Math.PI * t)),
                    ColorAdaxial = PlantShapes.Srgb(.28, .48, .20),
                    ColorAbaxial = PlantShapes.Srgb(.22, .38, .16),
                    Roughness = .62f
                });
                ushort sheath = MakeSheathShape(b, "butterglint_sheath", PlantShapes.Srgb(.30, .48, .20), PlantShapes.Srgb(.22, .38, .15), .68f);

                b[crown].Flags |= OrganFlags.Hidden;
                // Grounded basal petioles bearing deeply palmately 5-parted basal leaves with pale watermark chevrons.
                double[] lobeAngles = { -1.01, -.49, 0.0, .49, 1.01 };
                double[] lobeScales = { .68, .88, 1.0, .88, .68 };
                for (int i = 0; i < 10; i++)
                {
                    double a = rotation + i * 2.39996 + b.Range(-.20, .20);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 10, .12);
                    int pet = b.AddAxis(foot, 1, Vec3.Up + d * .65, h * b.Range(.14, .24), d * .15, r * .005, r * .002, 1, Tissue.Green, 0, .22);
                    double petGate = b[pet].Emerge + b[pet].Dur * PlantMath.InvSmooth(.92) + 0.003;
                    int[] lobeIds = new int[5];
                    for (int lb = 0; lb < 5; lb++)
                    {
                        var ld = PlantMath.Horizontal(a + lobeAngles[lb]);
                        var ldir = PlantMath.SafeNormal(ld * .85 + Vec3.Up * (.48 + .10 * (1 - Math.Abs(lb - 2) * .4)), Vec3.Up);
                        double lLen = r * b.Range(.19, .26) * lobeScales[lb];
                        double lHalfW = r * b.Range(.065, .088) * lobeScales[lb];
                        double lobeEmerge = petGate + .001 * Math.Abs(lb - 2);
                        int leafIdx = b.AddFlat(pet, .92, ldir, lLen, lHalfW, .0004, OrganType.Leaf, palmateLobe, 2, lobeEmerge, .20);
                        lobeIds[lb] = leafIdx;
                        if (lb is 1 or 2 or 3)
                        {
                            int chev = b.AddFlat(pet, .92, ldir, lLen * .48, lHalfW * .56, .0003, OrganType.Flower, watermarkChevron, 3, lobeEmerge + .002, .18);
                            b[chev].P0 = b[leafIdx].P0 + ldir * (lLen * .18) + b[leafIdx].Up * (.0008 - lLen * .004);
                            b[chev].P1 = b[chev].P0 + ldir * (lLen * .48);
                            b[chev].AttachedTo = leafIdx;
                        }
                    }
                    for (int lb = 0; lb < 5; lb++)
                        if (lb != 2) b[lobeIds[lb]].AttachedTo = lobeIds[2];
                }

                for (int sIdx = 0; sIdx < 2; sIdx++)
                {
                    double stemAz = rotation + sIdx * 2.5 + b.Range(-.3, .3);
                    var sd = PlantMath.Horizontal(stemAz);
                    int stem = b.AddAxis(crown, 1, Vec3.Up + sd * .08, h * b.Range(.56, .68),
                        sd * .18, r * .008, r * .0025, 1, Tissue.Green, .1, .4);
                    b[stem].P0 = Vec3.Zero;
                    b[stem].P1 = b[stem].P0 + (b[stem].T0 + b[stem].T1) * .5;
                    AddBasalSheaths(b, stem, .02, stemAz, 3, h * .09, r * .018, sheath, 2, .04);

                    for (int j = 0; j < 5; j++)
                    {
                        double a = stemAz + j * 2.4;
                        var d = PlantMath.Horizontal(a);
                        int fork = b.AddAxis(stem, Math.Clamp(.42 + j * .11 + b.Range(-.02, .02), .38, .95),
                            d * .75 + Vec3.Up * .95, h * b.Range(.20, .34), d * .55 + Vec3.Down * b.Range(.85, 1.15),
                            r * .003, r * .0012, 2, Tissue.Green, .4, .25);
                        b.AddFlat(fork, .28, d + Vec3.Up * .45, r * .16, r * .06, .0004, OrganType.Leaf, butterLeaf, 3, .25, .20);
                        double bloom = b.Range(.85, 1.15);
                        var flowerDir = PlantMath.SafeNormal(Vec3.Up + d * .32, Vec3.Up);
                        b.AddFlat(fork, .90, flowerDir, h * .022 * bloom, r * .045 * bloom, .0005, OrganType.Leaf, butterCalyx, 3, .68, .18);
                        b.AddFlat(fork, .92, flowerDir, h * .054 * bloom, r * .070 * bloom, .001, OrganType.Flower, butterCup, 3, .70, .20);
                        b.AddFlat(fork, .93, flowerDir, h * .024 * bloom, r * .022 * bloom, .001, OrganType.Flower, butterStamen, 3, .72, .18);
                    }
                }
                return true;
            }

            if (s.Id == "fenfoam")
            {
                // §3.8 TUNE: billowing asymmetric froth clouds of cream-rose florets on crimson-flushed zig-zag stems
                // with interruptedly pinnate ferny cauline leaves.
                ushort shootLeaf = b.AddShape(new OrganShape
                {
                    Name = "fenfoam_shoot_card",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.ShootCard,
                    MidribCurl = .15f,
                    ColorAdaxial = PlantShapes.Srgb(.22, .43, .20),
                    ColorAbaxial = PlantShapes.Srgb(.32, .46, .25),
                    Roughness = LeafRough(s.Id)
                });
                ushort fernLeaflet = b.AddShape(new OrganShape
                {
                    Name = "fenfoam_pinnate_leaflet",
                    Type = OrganType.Leaflet,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * t), .60) * (1.1 - .25 * t)),
                    MidribCurl = .22f,
                    CrossCurl = .02f,
                    Serration = .25f,
                    SerrationFreq = 7f,
                    ColorAdaxial = PlantShapes.Srgb(.22, .44, .19),
                    ColorAbaxial = PlantShapes.Srgb(.32, .48, .24),
                    Thickness = .0004f,
                    Roughness = LeafRough(s.Id)
                });
                ushort stemFlush = b.AddShape(new OrganShape
                {
                    Name = "fenfoam_crimson_flush",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1 - .12 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.58, .16, .20),
                    ColorAbaxial = PlantShapes.Srgb(.42, .10, .14),
                    Roughness = .58f
                });
                ushort foamCard = b.AddShape(new OrganShape
                {
                    Name = "fenfoam_corymb_card",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.97, .92, .86),
                    ColorAbaxial = PlantShapes.Srgb(.86, .74, .74),
                    Roughness = PetalRough(s.Id),
                    Transmission = .52f
                });
                ushort foamFloret = b.AddShape(new OrganShape
                {
                    Name = "fenfoam_froth_floret",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 5,
                    LobeDepth = .45f,
                    RimCurl = .20f,
                    ShellThickness = .010f,
                    WidthProfile = PlantShapes.Profile(t => .15 + .35 * Math.Pow(t, .65)),
                    ColorAdaxial = PlantShapes.Srgb(.98, .93, .88),
                    ColorAbaxial = PlantShapes.Srgb(.90, .66, .72),
                    Roughness = .46f,
                    Transmission = .48f
                });
                ushort sheath = MakeSheathShape(b, "fenfoam_sheath", PlantShapes.Srgb(.36, .34, .22), PlantShapes.Srgb(.46, .22, .22), .74f);

                b[crown].Flags |= OrganFlags.Hidden;
                for (int bIdx = 0; bIdx < 6; bIdx++)
                {
                    double ba = rotation + bIdx * Math.Tau / 6 + b.Range(-.22, .22);
                    var bd = PlantMath.Horizontal(ba);
                    int foot = UprightOffset(b, crown, rotation, bIdx, 6, .10);
                    int pet = b.AddAxis(foot, 1, Vec3.Up + bd * .72, r * b.Range(.16, .24), bd * .14, r * .004, r * .0018, 1, Tissue.Bark, 0, .20);
                    b.AddFlat(pet, .90, PlantMath.SafeNormal(bd * .85 + Vec3.Up * .45, Vec3.Up), r * b.Range(.22, .30), r * b.Range(.13, .18),
                        .0004, OrganType.Leaf, shootLeaf, 2, .05, .20);
                }

                for (int sIdx = 0; sIdx < 3; sIdx++)
                {
                    double saz = rotation + sIdx * Math.Tau / 3 + b.Range(-.25, .25);
                    var d = PlantMath.Horizontal(saz);
                    var side = PlantMath.Horizontal(saz + Math.PI / 2);
                    double totalH = h * b.Range(.70, .90);
                    double[] segFracs = { .26, .26, .25, .23 };
                    var segs = new int[4];
                    int prev = crown;
                    for (int sg = 0; sg < 4; sg++)
                    {
                        double zig = (sg % 2 == 0 ? 1 : -1) * .28;
                        var dir = PlantMath.SafeNormal(Vec3.Up + d * (.14 + sg * .08) + side * zig, Vec3.Up);
                        double r0 = r * (.009 - sg * .0015);
                        double r1 = r * (.009 - (sg + 1) * .0015);
                        int seg = b.AddAxis(prev, 1, dir, totalH * segFracs[sg], side * (-zig * .35) + d * .10,
                            r0, r1, 1, Tissue.Bark, sg * .10, .22, OrganFlags.Continuous);
                        if (sg == 0)
                        {
                            b[seg].P0 = Vec3.Zero;
                            b[seg].P1 = b[seg].P0 + (b[seg].T0 + b[seg].T1) * .5;
                            AddBasalSheaths(b, seg, .02, saz, 3, h * .10, r * .020, sheath, 2, .04);
                        }
                        else
                        {
                            b[seg].P0 = b[prev].P1;
                            b[seg].R0 = b[prev].R1;
                            b[seg].P1 = b[seg].P0 + (b[seg].T0 + b[seg].T1) * .5;
                        }
                        // Crimson-wine stem epidermis flush along internode.
                        var sp0 = b[seg].P0;
                        var sp1 = b[seg].P1;
                        var svec = sp1 - sp0;
                        if (svec.Length > 1e-5)
                        {
                            int flush = b.AddFlat(seg, 0, svec / svec.Length, svec.Length, r0 * 1.06, .0004, OrganType.Flower, stemFlush, 2, sg * .10 + .04, .20);
                            b[flush].P0 = sp0;
                            b[flush].P1 = sp1;
                        }
                        segs[sg] = seg;
                        prev = seg;
                    }

                    // Interruptedly pinnate ferny cauline leaves along lower/mid zig-zag segments.
                    for (int j = 0; j < 6; j++)
                    {
                        int hostSeg = segs[j / 2];
                        double t = (j % 2 == 0) ? .32 : .76;
                        var ray = side * (j % 2 == 0 ? 1 : -1) * b.Range(.65, 1.05) + d * b.Range(.0, .45);
                        var petDir = PlantMath.SafeNormal(ray + Vec3.Up * b.Range(.75, 1.15), Vec3.Up);
                        int rachis = b.AddAxis(hostSeg, t, petDir, r * b.Range(.26, .38),
                            ray * .25 + Vec3.Down * b.Range(.08, .22), r * .003, r * .001, 2, Tissue.Bark, .12 + j * .03, .22);
                        // Alternating large lateral leaflets and smaller intercalary leaflets.
                        for (int k = 0; k < 5; k++)
                        {
                            double lt = .22 + k * .18;
                            bool major = k % 2 == 0;
                            double lScale = major ? 1.0 : .42;
                            for (int lr = -1; lr <= 1; lr += 2)
                            {
                                var ldir = PlantMath.SafeNormal(ray * .55 + d * (lr * .75) + Vec3.Up * .30, ray);
                                b.AddFlat(rachis, lt, ldir, r * b.Range(.12, .17) * lScale, r * b.Range(.055, .075) * lScale,
                                    .0004, OrganType.Leaflet, fernLeaflet, 3, .22 + j * .03, .20);
                            }
                        }
                        b.AddFlat(rachis, .98, PlantMath.SafeNormal(ray + Vec3.Up * .25, ray), r * .16, r * .085,
                            .0004, OrganType.Leaflet, fernLeaflet, 3, .25 + j * .03, .20);
                    }

                    // Billowing asymmetric froth clouds of cream-rose florets.
                    int corymbs = sIdx == 0 ? 10 : 8;
                    for (int j = 0; j < corymbs; j++)
                    {
                        int hostSeg = segs[j < 3 ? 2 : 3];
                        double t = j < 3 ? (.45 + j * .22) : (.18 + (j - 3) * .16);
                        double a = saz + j * 2.39996;
                        var ray = PlantMath.Horizontal(a);
                        double lop = .75 + .55 * Math.Max(0, ray.Dot(d) * .5 + .5);
                        int branch = b.AddAxis(hostSeg, Math.Clamp(t, .15, .98), ray * b.Range(.55, .95) + Vec3.Up * b.Range(.85, 1.35),
                            r * b.Range(.14, .26) * lop, Vec3.Down * b.Range(.04, .16), r * .0036, r * .0013, 2, Tissue.Bark, .38, .22);
                        var corymbDir = PlantMath.SafeNormal(ray * .55 + Vec3.Up, Vec3.Up);
                        AddCrossedCards(b, branch, .88, corymbDir, r * b.Range(.10, .16), r * b.Range(.07, .11), .0004, OrganType.Flower, foamCard, 3, .54, .18);
                        for (int fl = 0; fl < 4; fl++)
                        {
                            double fa = a + fl * 1.57 + b.Range(-.3, .3);
                            var fdir = PlantMath.SafeNormal(PlantMath.Horizontal(fa) * .65 + Vec3.Up * b.Range(.65, 1.15), Vec3.Up);
                            b.AddFlat(branch, .72 + fl * .08, fdir, r * b.Range(.032, .048), r * b.Range(.028, .040),
                                .0005, OrganType.Flower, foamFloret, 3, .58 + fl * .02, .18);
                        }
                    }
                }
                return true;
            }

            if (s.Id == "hallowsting")
            {
                // §3.8 TUNE: glistening translucent glass-needle trichome hairs along stem angles/petioles
                // and pendulous catkins of pale jade-and-violet pearls in upper axils.
                ushort shootLeaf = b.AddShape(new OrganShape
                {
                    Name = "hallowsting_shoot_card",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.ShootCard,
                    MidribCurl = .14f,
                    ColorAdaxial = PlantShapes.Srgb(.22, .43, .20),
                    ColorAbaxial = PlantShapes.Srgb(.32, .46, .25),
                    Roughness = LeafRough(s.Id)
                });
                ushort trichome = b.AddShape(new OrganShape
                {
                    Name = "hallowsting_trichome",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Needle,
                    LengthToWidth = 14f,
                    ColorAdaxial = PlantShapes.Srgb(.90, .96, .94),
                    ColorAbaxial = PlantShapes.Srgb(.76, .88, .86),
                    Roughness = .14f,
                    Transmission = .68f
                });
                ushort pearlBead = b.AddShape(new OrganShape
                {
                    Name = "hallowsting_pearl",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .46 * Math.Sin(Math.PI * t)),
                    ColorAdaxial = PlantShapes.Srgb(.68, .86, .66),
                    ColorAbaxial = PlantShapes.Srgb(.64, .48, .74),
                    Roughness = .32f,
                    Transmission = .50f
                });
                ushort catkin = b.AddShape(new OrganShape
                {
                    Name = "hallowsting_catkin_card",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.72, .80, .60),
                    ColorAbaxial = PlantShapes.Srgb(.58, .50, .64),
                    Roughness = PetalRough(s.Id)
                });
                ushort litter = MakeSheathShape(b, "hallowsting_litter", PlantShapes.Srgb(.36, .34, .20), PlantShapes.Srgb(.26, .24, .14), .82f);

                b[crown].Flags |= OrganFlags.Hidden;
                for (int i = 0; i < 5; i++)
                {
                    int root = UprightOffset(b, crown, rotation, i, 5, .44);
                    var lean = PlantMath.Horizontal(rotation + i * 2.4 + b.Range(-.5, .5));
                    int stem = b.AddAxis(root, 1, Vec3.Up + lean * b.Range(.04, .12), h * b.Range(.72, 1.0),
                        lean * b.Range(-.45, .45) + PlantMath.Horizontal(rotation + i * 2.4 + 1.9) * b.Range(-.4, .4),
                        r * .009, r * .003, 1, Tissue.Green, 0, .45);
                    AddBasalSheaths(b, stem, .02, rotation + i, 3, h * .10, r * .020, litter, 2, .03);

                    // Glistening translucent glass-needle trichomes along the 4 square stem ridges.
                    for (int tr = 0; tr < 24; tr++)
                    {
                        double tt = .08 + (tr / 23.0) * .84;
                        var tang = b.TangentAt(stem, tt);
                        var rad = PlantMath.Horizontal(rotation + (tr % 4) * (Math.PI * .5) + .2);
                        var hairDir = PlantMath.SafeNormal(rad * .85 + tang * .50, rad);
                        b.AddFlat(stem, tt, hairDir, r * b.Range(.024, .038), r * .0024, .0002,
                            OrganType.Flower, trichome, 2, .12 + tt * .25, .16);
                    }

                    // Acute upward-angled curving petioles (35-55 deg) for opposite leaves.
                    for (int j = 0; j < 6; j++)
                    {
                        double t = Math.Clamp(.10 + j * .15 + b.Range(-.025, .025), .05, .95);
                        double a = rotation + j * Math.PI / 2 + b.Range(-.4, .4);
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            var ray = PlantMath.Horizontal(a + b.Range(-.25, .25)) * sign;
                            int pet = b.AddAxis(stem, t, PlantMath.SafeNormal(ray + Vec3.Up * b.Range(.8, 1.25), Vec3.Up),
                                r * .075, ray * .15 + Vec3.Down * .10, r * .0022, r * .001, 2, Tissue.Green, .10 + j * .03, .18);
                            b.AddFlat(pet, .90, ray + Vec3.Up * b.Range(.25, .55), r * (.28 - j * .025) * b.Range(.85, 1.15),
                                r * s.Width * (1.05 - j * .08), .0005, OrganType.Leaf, shootLeaf, 3, .15, .20);
                            for (int pt = 0; pt < 2; pt++)
                            {
                                var hdir = PlantMath.SafeNormal(ray * .4 + Vec3.Up * .8 + PlantMath.Horizontal(a + 1.57 * (pt == 0 ? 1 : -1)) * .4, Vec3.Up);
                                b.AddFlat(pet, .35 + pt * .35, hdir, r * .026, r * .0022, .0002, OrganType.Flower, trichome, 3, .16 + j * .03, .15);
                            }
                        }
                    }

                    for (int j = 3; j < 8; j++)
                    {
                        double t = Math.Clamp(.08 + j * .125 + b.Range(-.04, .04), .03, .97);
                        double a = rotation + j * Math.PI / 2 + b.Range(-.4, .4);
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            var ray = PlantMath.Horizontal(a + b.Range(-.25, .25)) * sign;
                            int tassel = b.AddAxis(stem, t, ray * .7 + Vec3.Up * .35, r * b.Range(.14, .22),
                                Vec3.Down * .65 + PlantMath.Horizontal(a + 1.5) * b.Range(-.3, .3), r * .002, r * .0006, 2, Tissue.Green, .5, .2);
                            b.AddFlat(tassel, .25, PlantMath.SafeNormal(Vec3.Down + ray * .25, Vec3.Down),
                                r * b.Range(.12, .17), r * .030, .0004, OrganType.Flower, catkin, 3, .6, .15);
                            for (int pIdx = 0; pIdx < 5; pIdx++)
                            {
                                double pt = .24 + pIdx * .17;
                                var pdir = PlantMath.SafeNormal(Vec3.Down * .85 + ray * .30, Vec3.Down);
                                b.AddFlat(tassel, pt, pdir, r * .024, r * .012, .0004, OrganType.Flower, pearlBead, 3, .62 + pIdx * .02, .15);
                            }
                        }
                    }
                }
                return true;
            }

            if (s.Id == "heddlelace")
            {
                // §3.8 FANTASTICAL UPGRADE: concave geometric filigree basket ("heddle" loom wheel)
                // with a single deep ruby-garnet sterile central "weaver's jewel" floret at each umbel hub.
                ushort frondShape = b.AddShape(new OrganShape
                {
                    Name = "heddlelace_frond_card",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.FrondCard,
                    MidribCurl = .15f,
                    ColorAdaxial = PlantShapes.Srgb(.22, .43, .20),
                    ColorAbaxial = PlantShapes.Srgb(.32, .46, .25),
                    Roughness = LeafRough(s.Id)
                });
                ushort umbelCard = b.AddShape(new OrganShape
                {
                    Name = "heddlelace_umbel_card",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.ClusterHeadCard,
                    ColorAdaxial = PlantShapes.Srgb(.96, .95, .91),
                    ColorAbaxial = PlantShapes.Srgb(.82, .81, .76),
                    Roughness = PetalRough(s.Id)
                });
                ushort jewelCup = b.AddShape(new OrganShape
                {
                    Name = "heddlelace_weaver_jewel",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 5,
                    LobeDepth = .35f,
                    RimCurl = .18f,
                    ShellThickness = .012f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Pow(t, .62)),
                    ColorAdaxial = PlantShapes.Srgb(.68, .04, .14),
                    ColorAbaxial = PlantShapes.Srgb(.38, .02, .08),
                    Roughness = .22f
                });
                ushort jewelGem = b.AddShape(new OrganShape
                {
                    Name = "heddlelace_jewel_gem",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .48 * Math.Sin(Math.PI * t)),
                    ColorAdaxial = PlantShapes.Srgb(.84, .06, .18),
                    ColorAbaxial = PlantShapes.Srgb(.42, .02, .09),
                    Roughness = .16f
                });
                ushort ochrea = MakeSheathShape(b, "heddlelace_ochrea", PlantShapes.Srgb(.42, .48, .24), PlantShapes.Srgb(.32, .38, .18), .74f);

                b[crown].P1 = Vec3.Up * (h * .018);
                b[crown].R0 = r * .012;
                b[crown].R1 = r * .008;
                b[crown].Flags |= OrganFlags.Continuous;
                for (int bIdx = 0; bIdx < 6; bIdx++)
                {
                    double ba = rotation + bIdx * Math.Tau / 6 + b.Range(-.20, .20);
                    var bd = PlantMath.Horizontal(ba);
                    int foot = UprightOffset(b, crown, rotation, bIdx, 6, .09);
                    int pet = b.AddAxis(foot, 1, Vec3.Up + bd * .72, r * b.Range(.14, .22), bd * .12, r * .0035, r * .0015, 1, Tissue.Green, 0, .20);
                    b.AddFlat(pet, .90, PlantMath.SafeNormal(bd * .85 + Vec3.Up * .35, Vec3.Up), r * b.Range(.22, .28), r * b.Range(.12, .16),
                        .0003, OrganType.Leaflet, frondShape, 2, .05, .18);
                }
                var sway = PlantMath.Horizontal(rotation + b.Range(0, Math.Tau));
                int stem = b.AddAxis(crown, 1, Vec3.Up + sway * .06, h * .68,
                    sway * b.Range(.45, .85) + PlantMath.Horizontal(rotation + 2.0) * b.Range(-.45, .45),
                    r * .009, r * .003, 1, Tissue.Green, 0, .4, OrganFlags.Continuous);
                b[stem].P0 = b[crown].P1;
                b[stem].R0 = b[crown].R1;
                b[stem].P1 = b[stem].P0 + (b[stem].T0 + b[stem].T1) * .5;
                AddBasalSheaths(b, stem, .02, rotation, 3, h * .10, r * .020, ochrea, 2, .04);

                // Acute upward-angled petioles (35-50 deg) with sheathing ochrea collars.
                for (int j = 0; j < 6; j++)
                {
                    double a = rotation + j * 2.4;
                    double t = .10 + j * .095;
                    var d = PlantMath.Horizontal(a);
                    b.AddFlat(stem, t, PlantMath.SafeNormal(b.TangentAt(stem, t) + d * .25, Vec3.Up), h * .045, r * .014, .0004, OrganType.Leaf, ochrea, 2, .08 + j * .03, .16);
                    int rachis = b.AddAxis(stem, t, PlantMath.SafeNormal(d + Vec3.Up * b.Range(.85, 1.25), Vec3.Up),
                        r * .28 * b.Range(.85, 1.15), d * .25 + Vec3.Down * b.Range(.08, .22), r * .003, r * .001, 2, Tissue.Green, .1, .25);
                    for (int k = 0; k < 2; k++)
                    {
                        var fdir = PlantMath.SafeNormal(d * .6 + PlantMath.Horizontal(a + (k == 0 ? .85 : -.85)) + Vec3.Up * .20, d);
                        b.AddFlat(rachis, .35 + k * .45, fdir, r * b.Range(.18, .25), r * b.Range(.10, .14), .0003, OrganType.Leaflet, frondShape, 3, .2, .18);
                    }
                }

                for (int j = 0; j < 4; j++)
                {
                    double a = rotation + j * 2.4;
                    var d = PlantMath.Horizontal(a);
                    int branch = b.AddAxis(stem, .48 + j * .13 + b.Range(-.03, .03), d * .7 + Vec3.Up,
                        h * (.21 + j * .045) + b.Range(-.03, .03),
                        PlantMath.Horizontal(a + 1.6) * b.Range(-.45, .45) + d * b.Range(-.15, .35) + Vec3.Down * b.Range(0, .15),
                        r * .0042, r * .0020, 2, Tissue.Green, .4, .25);

                    var branchAxis = PlantMath.SafeNormal(b.TangentAt(branch, 1) * .55 + Vec3.Up * .65, Vec3.Up);
                    var uAxis = PlantMath.Perpendicular(branchAxis);
                    var vAxis = branchAxis.Cross(uAxis).Normalized();

                    const int rays = 12;
                    var rayIndices = new int[rays];
                    var rayMids = new Vec3[rays];
                    var rayTips = new Vec3[rays];
                    for (int k = 0; k < rays; k++)
                    {
                        double rAngle = a + k * Math.Tau / rays;
                        var radial = (uAxis * Math.Cos(rAngle) + vAxis * Math.Sin(rAngle)).Normalized();
                        var rayDir = PlantMath.SafeNormal(radial * .74 + branchAxis * .68, branchAxis);
                        double rayLen = r * b.Range(.18, .24);
                        int umbel = b.AddAxis(branch, 1, rayDir, rayLen,
                            branchAxis * .55 - radial * .20, r * .0026, r * .0011, 3, Tissue.Green, .52, .20);
                        rayIndices[k] = umbel;
                        rayMids[k] = AxisPoint(b, umbel, .60);
                        rayTips[k] = AxisPoint(b, umbel, .94);
                        b.AddFlat(umbel, .86, PlantMath.SafeNormal(radial * .45 + branchAxis * .88, branchAxis),
                            r * b.Range(.075, .105), r * b.Range(.055, .078), .0004, OrganType.Flower, umbelCard, 4, .62, .16);
                    }
                    // Concave geometric filigree cross-threads ("heddle" loom wheel).
                    for (int k = 0; k < rays; k++)
                    {
                        int next = (k + 1) % rays;
                        var midSpan = rayMids[next] - rayMids[k];
                        if (midSpan.Length > 1e-5)
                        {
                            int s1 = b.AddAxis(rayIndices[k], .60, midSpan / midSpan.Length, midSpan.Length, Vec3.Zero,
                                r * .0016, r * .0010, 4, Tissue.PaleFungal, .56, .16, OrganFlags.Basal);
                            b[s1].P0 = rayMids[k];
                            b[s1].P1 = rayMids[next];
                        }
                        var tipSpan = rayTips[next] - rayTips[k];
                        if (tipSpan.Length > 1e-5)
                        {
                            int s2 = b.AddAxis(rayIndices[k], .94, tipSpan / tipSpan.Length, tipSpan.Length, Vec3.Zero,
                                r * .0016, r * .0010, 4, Tissue.PaleFungal, .58, .16, OrganFlags.Basal);
                            b[s2].P0 = rayTips[k];
                            b[s2].P1 = rayTips[next];
                        }
                    }
                    // Single deep ruby-garnet sterile central "weaver's jewel" floret at the wheel hub.
                    int jewelPed = b.AddAxis(branch, 1, branchAxis, h * .026, Vec3.Zero, r * .0024, r * .0014, 3, Tissue.Green, .58, .16);
                    b.AddFlat(jewelPed, 1, branchAxis, h * .030, r * .028, .0005, OrganType.Flower, jewelCup, 4, .65, .15);
                    b.AddFlat(jewelPed, 1, branchAxis, h * .018, r * .016, .0005, OrganType.Flower, jewelGem, 4, .67, .15);
                }
                return true;
            }

            if (s.Id == "paddlerib")
            {
                // §3.5 FANTASTICAL UPGRADE: raised ivory-jade parallel keel ribs embossed along blade undersides
                // + dense upright spikes of periwinkle-blue nectar florets with golden guide-spots (and airy whorls).
                ushort nectarFloret = b.AddShape(new OrganShape
                {
                    Name = "paddlerib_nectar_floret",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Cup,
                    LobeCount = 3,
                    LobeDepth = .42f,
                    RimCurl = .22f,
                    ShellThickness = .010f,
                    WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Sin(Math.PI * t * .55)),
                    ColorAdaxial = PlantShapes.Srgb(.44, .54, .94),
                    ColorAbaxial = PlantShapes.Srgb(.30, .38, .76),
                    Roughness = .36f,
                    Transmission = .35f
                });
                ushort goldenEye = b.AddShape(new OrganShape
                {
                    Name = "paddlerib_golden_eye",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .45 * Math.Sin(Math.PI * t)),
                    ColorAdaxial = PlantShapes.Srgb(.98, .80, .14),
                    ColorAbaxial = PlantShapes.Srgb(.84, .62, .10),
                    Roughness = .32f
                });
                ushort collar = MakeSheathShape(b, "paddlerib_basal_collar", PlantShapes.Srgb(.34, .48, .22), PlantShapes.Srgb(.26, .38, .16), .72f);
                ushort keelRib = b.AddShape(new OrganShape
                {
                    Name = "paddlerib_keel_rib",
                    Type = OrganType.Flower,
                    SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * (1.0 - .68 * t)),
                    ColorAdaxial = PlantShapes.Srgb(.76, .84, .68),
                    ColorAbaxial = PlantShapes.Srgb(.60, .70, .54),
                    Roughness = .52f
                });
                ushort wingBase = b.AddShape(new OrganShape
                {
                    Name = "paddlerib_winged_base",
                    Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina,
                    WidthProfile = PlantShapes.Profile(t => Math.Pow(t, .65)),
                    MidribCurl = .20f,
                    CrossCurl = .02f,
                    ColorAdaxial = PlantShapes.Srgb(.24, .44, .20),
                    ColorAbaxial = PlantShapes.Srgb(.32, .46, .24),
                    Thickness = .0004f,
                    Roughness = LeafRough(s.Id)
                });

                AddBasalSheaths(b, crown, .5, rotation, 5, h * .14, r * .026, collar, 1, .03);
                for (int i = 0; i < 9; i++)
                {
                    double a = rotation + i * 2.399963229728653 + b.Range(-.15, .15);
                    var d = PlantMath.Horizontal(a);
                    int foot = UprightOffset(b, crown, rotation, i, 9, .10);
                    int pet = b.AddAxis(foot, 1, Vec3.Up + d * .60, h * b.Range(.26, .48),
                        d * b.Range(.12, .45) - Vec3.Up * b.Range(0, .10), r * .007, r * .002, 1, Tissue.Green, 0, .3);
                    var bladeDir = PlantMath.SafeNormal(Vec3.Up * b.Range(.55, 1.0) + d * b.Range(.45, .9), Vec3.Up);
                    b.AddFlat(pet, .74, bladeDir, h * .045, r * .042, .0004, OrganType.Leaf, wingBase, 2, .10, .20);
                    double bladeLen = h * b.Range(.20, .30);
                    double bladeHalfW = r * b.Range(.18, .22);
                    int bladeIdx = b.AddFlat(pet, 1, bladeDir, bladeLen, bladeHalfW, .0005, OrganType.Leaf, p.Leaf, 2, .12, .25);
                    var bladeUp = b[bladeIdx].Up;
                    var bladeSide = PlantMath.SafeNormal(bladeUp.Cross(bladeDir), PlantMath.Perpendicular(bladeDir));
                    // 5 raised ivory-jade parallel keel ribs embossed along the obovate blade underside.
                    for (int rib = -2; rib <= 2; rib++)
                    {
                        double frac = rib / 2.0;
                        double latOff = frac * bladeHalfW * .34;
                        double tStart = .04 + .10 * Math.Abs(frac);
                        double tEnd = .92 - .08 * Math.Abs(frac);
                        double zStart = Math.Sin(.08 * tStart) / .08 * bladeLen;
                        double yStart = -(1.0 - Math.Cos(.08 * tStart)) / .08 * bladeLen;
                        double zEnd = Math.Sin(.08 * tEnd) / .08 * bladeLen;
                        double yEnd = -(1.0 - Math.Cos(.08 * tEnd)) / .08 * bladeLen;
                        double cup = .025 * Math.Pow(.34 * Math.Abs(frac), 2) * 3.0 * bladeLen;
                        var ribStart = b[bladeIdx].P0 + bladeDir * zStart + bladeSide * latOff + bladeUp * (yStart + cup - r * .0024);
                        var ribEnd = b[bladeIdx].P0 + bladeDir * zEnd + bladeSide * latOff + bladeUp * (yEnd + cup - r * .0020);
                        var ribSpan = ribEnd - ribStart;
                        if (ribSpan.Length > 1e-5)
                        {
                            var ribDir = ribSpan / ribSpan.Length;
                            int keel = b.AddFlat(pet, 1, ribDir, ribSpan.Length, r * (rib == 0 ? .0058 : .0044), .0004,
                                OrganType.Flower, keelRib, 2, .14, .22, OrganFlags.Basal);
                            b[keel].P0 = ribStart;
                            b[keel].P1 = ribEnd;
                            b[keel].Up = bladeUp;
                            b[keel].AttachedTo = bladeIdx;
                        }
                    }
                }

                // Central spike + 2 upright secondary spikes + airy lower whorls.
                int scape = b.AddAxis(crown, 1, Vec3.Up + PlantMath.Horizontal(rotation) * .10, h * .90,
                    PlantMath.Horizontal(rotation + 1.3) * .22, r * .0085, r * .0025, 1, Tissue.Green, .2, .45);

                void PopulateSpike(int axisId, double tStart, double tEnd, int count, double baseAz, double scale)
                {
                    for (int f = 0; f < count; f++)
                    {
                        double u = count <= 1 ? 0.5 : f / (double)(count - 1);
                        double t = tStart + (tEnd - tStart) * u;
                        double fa = baseAz + f * 2.3999632;
                        var fdir = PlantMath.SafeNormal(PlantMath.Horizontal(fa) * .85 + Vec3.Up * .55, Vec3.Up);
                        double flScale = scale * (1.0 - .28 * u);
                        int fl = b.AddFlat(axisId, t, fdir, h * .044 * flScale, r * .040 * flScale, .0006,
                            OrganType.Flower, nectarFloret, 3, .62 + u * .12, .16);
                        int eye = b.AddFlat(axisId, t, fdir, h * .020 * flScale, r * .014 * flScale, .0005,
                            OrganType.Flower, goldenEye, 3, .64 + u * .12, .16);
                        b[eye].P0 = b[fl].P0 + fdir * (h * .014 * flScale);
                        b[eye].P1 = b[eye].P0 + fdir * (h * .020 * flScale);
                    }
                }

                PopulateSpike(scape, .60, .98, 12, rotation, 1.0);

                for (int sp = 0; sp < 2; sp++)
                {
                    double sa = rotation + sp * 2.8 + .5;
                    var sd = PlantMath.Horizontal(sa);
                    int subSpike = b.AddAxis(scape, .40 + sp * .12, Vec3.Up * .85 + sd * .45,
                        h * (.46 - sp * .06), Vec3.Up * .30 - sd * .15, r * .0050, r * .0016, 2, Tissue.Green, .38, .25);
                    PopulateSpike(subSpike, .38, .96, 9, sa, .85);
                }

                for (int tier = 0; tier < 3; tier++)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        double a = rotation + k * Math.Tau / 5 + tier * .4 + b.Range(-.28, .28);
                        var d = PlantMath.Horizontal(a);
                        int branch = b.AddAxis(scape, Math.Clamp(.32 + tier * .14 + b.Range(-.03, .03), .28, .72),
                            d + Vec3.Up * b.Range(.35, .65), r * (.30 - tier * .05) * b.Range(.8, 1.1),
                            Vec3.Up * .12, r * .0024, r * .0008, 2, Tissue.Green, .48, .2);
                        var fdir = PlantMath.SafeNormal(d * .65 + Vec3.Up * .75, Vec3.Up);
                        int fl = b.AddFlat(branch, .92, fdir, h * .038, r * .034, .0005, OrganType.Flower, nectarFloret, 3, .65, .15);
                        int eye = b.AddFlat(branch, .92, fdir, h * .018, r * .012, .0004, OrganType.Flower, goldenEye, 3, .67, .15);
                        b[eye].P0 = b[fl].P0 + fdir * (h * .012);
                        b[eye].P1 = b[eye].P0 + fdir * (h * .018);
                    }
                }
                return true;
            }

            return false;
        }
    }
}
