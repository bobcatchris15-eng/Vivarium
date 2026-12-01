using System;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

public static partial class HerbGraphSpecies
{
    private sealed partial class Generator
    {
        private ushort AddFolCardShape(PlanBuilder b, string suffix, OrganSurfaceForm form,
            OrganType type = OrganType.Leaf, Vec3? colorAdaxial = null, Vec3? colorAbaxial = null,
            float? roughness = null, float? midribCurl = null, float? crossCurl = null, float wax = 0f)
        {
            bool blade = s.Form == "grass" || (s.Form == "whorl" && s.Width < .05);
            float defMidrib = blade ? .18f : s.Form == "fern" ? .008f : s.Form == "rosette" ? .12f : .08f;
            float defCross = blade ? .0005f : s.Form == "fern" ? .008f : .025f;
            return b.AddShape(new OrganShape
            {
                Name = s.Id + suffix,
                Type = type,
                SurfaceForm = form,
                MidribCurl = midribCurl ?? defMidrib,
                CrossCurl = crossCurl ?? defCross,
                ColorAdaxial = colorAdaxial ?? PlantShapes.Srgb(.22, .43, .20),
                ColorAbaxial = colorAbaxial ?? PlantShapes.Srgb(.32, .46, .25),
                Thickness = .0006f,
                Roughness = roughness ?? LeafRough(s.Id),
                Wax = wax,
            });
        }

        private ushort AddRosetteTierCard(PlanBuilder b, string suffix, OrganType type = OrganType.Leaf,
            Vec3? colorAdaxial = null, Vec3? colorAbaxial = null, float? roughness = null,
            float? midribCurl = null, float? crossCurl = null, float wax = 0f)
            => AddFolCardShape(b, suffix, OrganSurfaceForm.RosetteTierCard, type, colorAdaxial, colorAbaxial, roughness, midribCurl, crossCurl, wax);

        private ushort AddShootCard(PlanBuilder b, string suffix, OrganType type = OrganType.Leaf)
            => AddFolCardShape(b, suffix, OrganSurfaceForm.ShootCard, type);

        private ushort AddFrondCard(PlanBuilder b, string suffix, OrganType type = OrganType.Leaf)
            => AddFolCardShape(b, suffix, OrganSurfaceForm.FrondCard, type);

        private ushort AddClusterHeadCard(PlanBuilder b, string suffix, OrganType type = OrganType.Flower,
            Vec3? colorAdaxial = null, Vec3? colorAbaxial = null, float? roughness = null)
            => AddFolCardShape(b, suffix, OrganSurfaceForm.ClusterHeadCard, type, colorAdaxial, colorAbaxial, roughness);

        private bool TryLowHabit(PlanBuilder b, int crown, double rotation, HabitPalette p)
        {
            bool runner=s.Id is "brooklace" or "cinderberry" or "coinrunner" or "glassfinger" or "mooncoin" or "trifold";
            bool colony=s.Id is "blue_sundew" or "brightknot" or "cragset" or "pondstars" or "siltstars" or "sunstone_rosette";
            bool other=s.Id is "blackneedle" or "bogfringe" or "burlmantle" or "glasslily" or "hushclover"
                or "marshkettle" or "mirrorleaf" or "mistviolet" or "prismstar" or "starbulb"
                or "starveil" or "tankbloom" or "tidebell";
            if(!runner && !colony && !other) return false;

            if (s.Id == "pondstars")
            {
                // Multi-whorl water-starwort rosettes of obovate/spatulate notched Lamina blades
                // floating flat on the meniscus above curved buoyant stems.
                var lamProfile = PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.65)), 0.72) * (0.45 + 0.75 * t), 17);
                ushort innerLeaf = b.AddShape(new OrganShape {
                    Name = "pondstars_inner_leaf", Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina, WidthProfile = lamProfile,
                    TipNotchDepth = 0.08f, TipNotchWidth = 0.14f, MidribCurl = 0.04f, CrossCurl = 0.01f,
                    ColorAdaxial = PlantShapes.Srgb(.36, .62, .24),
                    ColorAbaxial = PlantShapes.Srgb(.24, .44, .18), Thickness = 0.0003f, Wax = .45f, Roughness = .28f
                });
                ushort outerLeaf = b.AddShape(new OrganShape {
                    Name = "pondstars_outer_leaf", Type = OrganType.Leaf,
                    SurfaceForm = OrganSurfaceForm.Lamina, WidthProfile = lamProfile,
                    TipNotchDepth = 0.08f, TipNotchWidth = 0.14f, MidribCurl = 0.04f, CrossCurl = 0.01f,
                    ColorAdaxial = PlantShapes.Srgb(.42, .48, .22),
                    ColorAbaxial = PlantShapes.Srgb(.48, .26, .18), Thickness = 0.0003f, Wax = .45f, Roughness = .28f
                });
                const int rosetteCount = 6;
                b[crown].P1 = Vec3.Up * .010;
                for (int rIdx = 0; rIdx < rosetteCount; rIdx++)
                {
                    int hub;
                    if (rIdx == 0)
                    {
                        double hubY = b.Range(.009, .013);
                        hub = b.AddAxis(crown, 0.85, Vec3.Up, hubY - 0.004, Vec3.Zero,
                            r * .0022, r * .0014, 1, Tissue.Green, .01, .08);
                        b[hub].P0 = new Vec3(0, 0.004, 0);
                        b[hub].P1 = new Vec3(0, hubY, 0);
                    }
                    else
                    {
                        double az = rotation + (rIdx - 1) * 2.399963229728653 + b.Range(-.15, .15);
                        var radial = PlantMath.Horizontal(az);
                        var side = PlantMath.Horizontal(az + Math.PI * 0.5);
                        double dist = r * (.30 + .42 * Math.Sqrt(rIdx / 5.0));
                        double hubY = b.Range(.009, .013);
                        hub = b.AddAxis(crown, .35 + .10 * rIdx, radial, dist, Vec3.Up * .20,
                            r * .0022, r * .0014, 1, Tissue.Green, .01, .08);
                        b[hub].P0 = new Vec3(0, 0.004, 0);
                        b[hub].P1 = radial * dist + Vec3.Up * hubY;
                        b[hub].T0 = PlantMath.SafeNormal(radial * .92 + Vec3.Up * .24 + side * b.Range(-.12, .12), radial) * dist;
                        b[hub].T1 = PlantMath.SafeNormal(radial * .98 + Vec3.Up * .04 + side * b.Range(-.08, .08), radial) * dist;
                    }
                    int leafCount = 14 + (rIdx % 3) * 2;
                    for (int j = 0; j < leafCount; j++)
                    {
                        double u = j / (double)(leafCount - 1);
                        double leafAz = rotation + rIdx * 1.15 + j * 2.399963229728653 + b.Range(-.06, .06);
                        bool inner = u >= 0.55;
                        double len = inner ? r * b.Range(.07, .11) : r * b.Range(.11, .16);
                        double halfW = len * 0.42;
                        var dir = PlantMath.Horizontal(leafAz) + Vec3.Up * (0.02 + 0.08 * u);
                        int lf = b.AddFlat(hub, 1, dir, len, halfW, .0002, OrganType.Leaf,
                            inner ? innerLeaf : outerLeaf, 2, .08 + rIdx * .01 + j * .002, .20);
                        double minLeafStartY = Math.Max(0.008, 0.005 + len * 0.03);
                        if (b[lf].P0.Y < minLeafStartY)
                        {
                            double lift = minLeafStartY - b[lf].P0.Y;
                            b[lf].P0 += Vec3.Up * lift;
                            b[lf].P1 += Vec3.Up * lift;
                        }
                    }
                }
                return true;
            }

            if(other)
            {
                bool aquatic=s.Id is "bogfringe" or "glasslily" or "mirrorleaf";
                bool compound=s.Id is "bogfringe" or "hushclover";
                bool big=s.Id is "blackneedle" or "burlmantle";
                bool central=s.Id is "starbulb" or "tankbloom";
                int nodes=s.Id switch { "glasslily" => 9, "mirrorleaf" => 8, "bogfringe" => 7,
                    "hushclover" => 6, "starveil" => 5, "marshkettle" => 4, "mistviolet" => 5,
                    "prismstar" => 4, "tidebell" => 5, "blackneedle" => 1, "burlmantle" => 1, _ => 1 };
                ushort tube=0;
                ushort[] tubes=Array.Empty<ushort>();
                ushort tidebellCalyx=0;
                if(s.Id=="tidebell")
                {
                    // Three rim/age variants of the luminous bell; the shared prefix keeps
                    // the emission marker, water pose and self-test matching all of them.
                    tubes=new ushort[3];
                    for(int v=0;v<3;v++)
                        tubes[v]=b.AddShape(new OrganShape { Name=v==0?"tidebell_luminous_bell":"tidebell_luminous_bell_"+v, Type=OrganType.Flower,
                            SurfaceForm=OrganSurfaceForm.Cup,
                            // Narrow throat, belly swell, then a flared lip with 6 longitudinal ribs.
                            WidthProfile=PlantShapes.Profile(t => .07+.30*Math.Pow(t,.8)+.17*Math.Pow(Math.Max(0,(t-.62)/.38),1.6)),
                            ShellThickness=.012f, RimCurl=.50f-.12f*v, LobeCount=6, LobeDepth=.14f+.03f*v,
                            RadialAsymmetry=.20f, EdgeWave=.06f+.02f*v, EdgeWaveFreq=6, ColorAdaxial=PlantShapes.Srgb(.92,.76,.46),
                            ColorAbaxial=PlantShapes.Srgb(0.68,0.468,0.256), Roughness=.38f });
                    tube=tubes[0];
                    tidebellCalyx=b.AddShape(new OrganShape { Name="tidebell_calyx", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Cup, WidthProfile=PlantShapes.Profile(t => .14+.36*t),
                        LobeCount=5, LobeDepth=.35f, ShellThickness=.012f, RimCurl=.18f,
                        ColorAdaxial=PlantShapes.Srgb(.22,.44,.26), ColorAbaxial=PlantShapes.Srgb(.18,.36,.22), Roughness=.42f });
                }
                ushort thistleBract=0, thistleFloret=0;
                ushort blackneedleStemWing=0, blackneedleInvolucre=0, blackneedleAmethyst=0;
                if(s.Id=="blackneedle")
                {
                    thistleBract=b.AddShape(new OrganShape { Name=s.Id+"_head_bract", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.15-.65*t), 17),
                        MidribCurl=.18f, CrossCurl=.03f, Serration=.18f, SerrationFreq=4f,
                        ColorAdaxial=PlantShapes.Srgb(.36,.38,.18), ColorAbaxial=PlantShapes.Srgb(.24,.32,.15), Thickness=.0008f, Roughness=.66f });
                    thistleFloret=b.AddShape(new OrganShape { Name=s.Id+"_violet_floret", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Star, LobeCount=5, LobeDepth=.52f, RimCurl=.22f,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        ColorAdaxial=PlantShapes.Srgb(.56,.24,.56), ColorAbaxial=PlantShapes.Srgb(.38,.16,.38), Roughness=.52f });
                    blackneedleStemWing=b.AddShape(new OrganShape { Name="blackneedle_stem_wing", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.45), 17),
                        Serration=.55f, SerrationFreq=8f, MidribCurl=.06f, CrossCurl=.08f,
                        ColorAdaxial=PlantShapes.Srgb(.22,.40,.18), ColorAbaxial=PlantShapes.Srgb(.28,.42,.22), Thickness=.0006f, Roughness=.62f });
                    blackneedleInvolucre=b.AddShape(new OrganShape { Name="blackneedle_involucre", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Cup, WidthProfile=PlantShapes.Profile(t => .16+.34*Math.Sin(Math.PI*t*.65), 17),
                        RadialPitDepth=.18f, LobeCount=8, LobeDepth=.12f, ShellThickness=.018f, RimCurl=-.16f,
                        ColorAdaxial=PlantShapes.Srgb(.34,.32,.16), ColorAbaxial=PlantShapes.Srgb(.24,.28,.14), Roughness=.66f });
                    blackneedleAmethyst=b.AddShape(new OrganShape { Name="blackneedle_amethyst_brush", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => .32*Math.Pow(Math.Sin(Math.PI*t),.45)*(.45+.85*t), 17),
                        MidribCurl=.22f, CrossCurl=.14f,
                        ColorAdaxial=PlantShapes.Srgb(.52,.18,.82), ColorAbaxial=PlantShapes.Srgb(.38,.12,.64), Thickness=.0004f, Roughness=.42f });
                }
                ushort compoundShootCard=compound ? AddShootCard(b,"_shoot_card",OrganType.Leaflet) : (ushort)0;
                ushort bogFringedPetal=0, bogCoronaFringe=0, bogStamenBoss=0;
                if(s.Id=="bogfringe")
                {
                    bogFringedPetal=b.AddShape(new OrganShape { Name="bogfringe_fringed_petal", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(.75+.55*t), 17),
                        Serration=.65f, SerrationFreq=9f, MidribCurl=.28f, CrossCurl=-.14f, EdgeWave=.12f, EdgeWaveFreq=9f,
                        ColorAdaxial=PlantShapes.Srgb(.98,.97,.95), ColorAbaxial=PlantShapes.Srgb(.90,.78,.84), Thickness=.0004f, Roughness=.45f });
                    bogCoronaFringe=b.AddShape(new OrganShape { Name="bogfringe_corona_fringe", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.50)*(.65+.65*t), 17),
                        Serration=.72f, SerrationFreq=11f, MidribCurl=.18f, CrossCurl=-.08f, EdgeWave=.10f, EdgeWaveFreq=11f,
                        ColorAdaxial=PlantShapes.Srgb(.99,.98,.96), ColorAbaxial=PlantShapes.Srgb(.92,.84,.88), Thickness=.0003f, Roughness=.42f });
                    bogStamenBoss=b.AddShape(new OrganShape { Name="bogfringe_stamen_boss", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .45*Math.Sin(Math.PI*t)),
                        ColorAdaxial=PlantShapes.Srgb(.96,.82,.22), ColorAbaxial=PlantShapes.Srgb(.84,.68,.16), Roughness=.36f });
                }
                ushort starveilLobe=0, starveilFlower=0;
                if(s.Id=="starveil")
                {
                    starveilLobe=b.AddShape(new OrganShape { Name="starveil_palmate_lobe", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.15-.35*t), 17),
                        Serration=.22f, SerrationFreq=6f, MidribCurl=.14f, CrossCurl=.03f,
                        ColorAdaxial=PlantShapes.Srgb(.20,.44,.18), ColorAbaxial=PlantShapes.Srgb(.30,.48,.24), Thickness=.0005f, Roughness=LeafRough("starveil") });
                    starveilFlower=b.AddShape(new OrganShape { Name="starveil_mist_flower", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Star, LobeCount=5, LobeDepth=.56f, RimCurl=.14f,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        ColorAdaxial=PlantShapes.Srgb(.97,.95,.99), ColorAbaxial=PlantShapes.Srgb(.76,.66,.90), Transmission=.35f, Roughness=.40f });
                }
                ushort tidebellLeaflet=s.Id=="tidebell" ? b.AddShape(new OrganShape {
                    Name="tidebell_thick_leaflet", Type=OrganType.Leaflet, SurfaceForm=OrganSurfaceForm.SucculentBlade,
                    WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.6)*(1.10-.30*t), 17),
                    MidribCurl=.14f, CrossCurl=.05f, Wax=.45f, Thickness=.004f,
                    ColorAdaxial=PlantShapes.Srgb(.20,.44,.32), ColorAbaxial=PlantShapes.Srgb(.28,.48,.36), Roughness=.36f
                }) : (ushort)0;
                ushort marshClusterLeaf=s.Id=="marshkettle"
                    ? AddRosetteTierCard(b,"_cluster_leaf",OrganType.Leaf,midribCurl:.05f,crossCurl:.015f,wax:.55f)
                    : (ushort)0;
                ushort rosetteTierCard=s.Id is "burlmantle" or "starbulb"
                    ? AddRosetteTierCard(b,"_rosette_card")
                    : (ushort)0;
                // Species-specific 3D flower/leaf shapes for marshkettle, mistviolet, glasslily, mirrorleaf, hushclover, tankbloom
                ushort kettleCup=s.Id=="marshkettle" ? b.AddShape(new OrganShape { Name="marshkettle_kettle_cup", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Cup, LobeCount=0,
                    WidthProfile=PlantShapes.Profile(t => .16+.34*Math.Pow(Math.Sin(Math.PI*Math.Clamp(t*.85,0,1)),.58)*(1.0-.28*Math.Pow(Math.Max(0,(t-.72)/.28),1.4)), 17),
                    ShellThickness=.024f, RimCurl=-.25f, RadialAsymmetry=.12f, Wax=.45f,
                    ColorAdaxial=PlantShapes.Srgb(.94,.62,.14), ColorAbaxial=PlantShapes.Srgb(.64,.36,.08), Roughness=.18f }) : (ushort)0;
                ushort kettleSepal=s.Id=="marshkettle" ? b.AddShape(new OrganShape { Name="marshkettle_calyx", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.6)*(1.1-.4*t)),
                    MidribCurl=.16f, CrossCurl=.03f, ColorAdaxial=PlantShapes.Srgb(.24,.46,.20), ColorAbaxial=PlantShapes.Srgb(.20,.38,.18),
                    Thickness=.0006f, Roughness=.42f }) : (ushort)0;
                ushort kettleNectarDisc=s.Id=="marshkettle" ? b.AddShape(new OrganShape { Name="marshkettle_nectar_disc", Type=OrganType.Fruit,
                    SurfaceForm=OrganSurfaceForm.Disc, WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                    ShellThickness=.008f, ColorAdaxial=PlantShapes.Srgb(.98,.92,.62), ColorAbaxial=PlantShapes.Srgb(.90,.82,.45), Roughness=.04f }) : (ushort)0;
                ushort mistCordateLeaf=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_cordate_leaf", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.12-.35*t), 17),
                    BasalLobeLength=.22f, MidribCurl=.08f, CrossCurl=.04f,
                    ColorAdaxial=PlantShapes.Srgb(.24,.46,.24), ColorAbaxial=PlantShapes.Srgb(.34,.50,.32), Thickness=.0005f, Roughness=.52f }) : (ushort)0;
                ushort violetPetal=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_petal", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)),
                    MidribCurl=.26f, CrossCurl=.04f, ColorAdaxial=PlantShapes.Srgb(.66,.48,.88), ColorAbaxial=PlantShapes.Srgb(.48,.32,.72),
                    Thickness=.0004f, Roughness=.50f }) : (ushort)0;
                ushort violetLipPetal=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_lip_petal", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.48)*(.75+.55*t), 17),
                    MidribCurl=.32f, CrossCurl=.06f, ColorAdaxial=PlantShapes.Srgb(.92,.88,.98), ColorAbaxial=PlantShapes.Srgb(.52,.36,.78),
                    Thickness=.0004f, Roughness=.46f }) : (ushort)0;
                ushort violetSpur=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_nectary_spur", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .45*(1.0-.82*t)),
                    ColorAdaxial=PlantShapes.Srgb(.48,.32,.74), ColorAbaxial=PlantShapes.Srgb(.38,.24,.60), Roughness=.48f }) : (ushort)0;
                ushort violetGuide=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_nectar_guide", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => .22*Math.Sin(Math.PI*t)),
                    ColorAdaxial=PlantShapes.Srgb(.98,.86,.26), ColorAbaxial=PlantShapes.Srgb(.94,.76,.18), Thickness=.0003f, Roughness=.36f }) : (ushort)0;
                ushort violetCenter=s.Id=="mistviolet" ? b.AddShape(new OrganShape { Name="mistviolet_center", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .45*Math.Sin(Math.PI*t)),
                    ColorAdaxial=PlantShapes.Srgb(.95,.82,.28), ColorAbaxial=PlantShapes.Srgb(.82,.68,.20), Roughness=.45f }) : (ushort)0;
                ushort glassCup=s.Id is "glasslily" or "mirrorleaf" or "hushclover" ? b.AddShape(new OrganShape {
                    Name=s.Id+"_cup_bloom", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Cup,
                    WidthProfile=PlantShapes.Profile(t => .14+.36*Math.Pow(t,.65)),
                    LobeCount=s.Id=="glasslily" ? 6 : 5,
                    LobeDepth=s.Id=="hushclover" ? .35f : .26f,
                    ShellThickness=.010f, RimCurl=s.Id=="hushclover" ? .28f : .20f,
                    Transmission=s.Id=="glasslily" ? .35f : .24f,
                    ColorAdaxial=s.Id=="mirrorleaf" ? PlantShapes.Srgb(.96,.84,.36) : s.Id=="hushclover" ? PlantShapes.Srgb(.96,.95,.98) : PlantShapes.Srgb(.96,.96,.94),
                    ColorAbaxial=s.Id=="mirrorleaf" ? PlantShapes.Srgb(.78,.68,.26) : PlantShapes.Srgb(.86,.84,.88),
                    Roughness=s.Id=="glasslily" ? .20f : s.Id=="mirrorleaf" ? .24f : .40f }) : (ushort)0;
                ushort glasslilyPad=0, glasslilyInnerCup=0, glasslilyStamen=0;
                if(s.Id=="glasslily")
                {
                    glasslilyPad=b.AddShape(new OrganShape { Name="glasslily_rimmed_pad", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Disc, WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        RadialAsymmetry=.14f, RimCurl=.14f, CrossCurl=.06f, ShellThickness=.024f, Wax=.80f,
                        ColorAdaxial=PlantShapes.Srgb(.18,.38,.20), ColorAbaxial=PlantShapes.Srgb(.46,.16,.18), Roughness=.16f });
                    glasslilyInnerCup=b.AddShape(new OrganShape { Name="glasslily_inner_cup", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Cup, WidthProfile=PlantShapes.Profile(t => .12+.36*Math.Pow(t,.7)),
                        LobeCount=8, LobeDepth=.32f, ShellThickness=.008f, RimCurl=.16f, Transmission=.42f,
                        ColorAdaxial=PlantShapes.Srgb(.98,.86,.90), ColorAbaxial=PlantShapes.Srgb(.92,.74,.82), Roughness=.22f });
                    glasslilyStamen=b.AddShape(new OrganShape { Name="glasslily_stamen_crown", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Cup, WidthProfile=PlantShapes.Profile(t => .10+.30*Math.Pow(t,.8)),
                        LobeCount=12, LobeDepth=.40f, ShellThickness=.006f, RimCurl=-.10f,
                        ColorAdaxial=PlantShapes.Srgb(.98,.84,.22), ColorAbaxial=PlantShapes.Srgb(.88,.70,.14), Roughness=.28f });
                }
                int network=crown;
                ushort mirrorPad=0;
                if(s.Id=="mirrorleaf")
                    mirrorPad=b.AddShape(new OrganShape { Name="mirrorleaf_undulate_pad", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Disc, WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        LobeCount=9, LobeDepth=.075f, RadialAsymmetry=.16f, Wax=.75f,
                        ColorAdaxial=PlantShapes.Srgb(.19,.38,.20), ColorAbaxial=PlantShapes.Srgb(.31,.31,.17), Roughness=.18f });
                if(nodes==1)
                {
                    b[crown].P1=Vec3.Up*Math.Clamp(h*.015,.003,.010);
                    b[crown].R0=r*.040; b[crown].R1=r*.026;
                }
                for(int n=0;n<nodes;n++)
                {
                    double a=rotation+n*2.399963229728653;
                    var d=PlantMath.Horizontal(a);
                    if(s.Id is "glasslily" or "mirrorleaf")
                    {
                        // Spread pads horizontally across a floating rosette/raft (no origin pileup!).
                        double padDist=r*(.22+.60*Math.Sqrt((n+.5)/nodes));
                        double padY=.003+.0012*n;
                        int anchor=b.AddAxis(crown,0,d,padDist,Vec3.Zero,r*.004,r*.003,1,Tissue.Green,.01,.12,OrganFlags.Hidden);
                        b[anchor].P0=new Vec3(0,padY,0);
                        b[anchor].P1=d*padDist+Vec3.Up*padY;
                        int padNode=b.AddAxis(anchor,1,Vec3.Up,.002,Vec3.Zero,r*.005,r*.003,2,Tissue.Green,.02,.12,OrganFlags.Hidden|OrganFlags.Basal);
                        double padScale=(s.Id=="glasslily" ? b.Range(.75,1.15) : 1.05-.055*n)*b.Range(.92,1.08);
                        var padDir=PlantMath.SafeNormal(Vec3.Up+d*b.Range(.03,.10),Vec3.Up);
                        double padR=r*(s.Id=="glasslily" ? b.Range(.16,.24) : b.Range(.18,.26))*padScale;
                        double padLen=s.Id=="glasslily" ? 0.025 : Math.Max(.002,h*.012);
                        b.AddFlat(padNode,1,padDir,padLen,padR,.0004,
                            OrganType.Leaf,s.Id=="mirrorleaf" ? mirrorPad : glasslilyPad,3,.18,.25);
                        if(n==1 || (s.Id=="mirrorleaf" && n==4))
                        {
                            int scape=b.AddAxis(padNode,1,Vec3.Up+d*.05,h*(s.Id=="glasslily" ? .58 : .32),d*.06,
                                r*.006,r*.0025,3,Tissue.Green,.3,.25);
                            b.AddFlat(scape,1,Vec3.Up+d*.08,h*.11,r*.10,.001,OrganType.Flower,glassCup,4,.6,.2);
                            if(s.Id=="glasslily")
                            {
                                b.AddFlat(scape,1,Vec3.Up+d*.08,h*.095,r*.072,.0008,OrganType.Flower,glasslilyInnerCup,4,.62,.2);
                                b.AddFlat(scape,1,Vec3.Up+d*.08,h*.065,r*.036,.0006,OrganType.Flower,glasslilyStamen,4,.64,.2);
                            }
                        }
                        continue;
                    }
                    else if(n>0)
                    {
                        double step=s.Id=="bogfringe" ? .36 : s.Id=="starveil" ? .11 : .18;
                        network=b.AddAxis(network,network==crown ? 0 : 1,d,r*step*b.Range(.78,1.18),PlantMath.Horizontal(a+Math.PI/2)*b.Range(-.25,.25),r*.005,r*.004,
                            1,Tissue.Green,.01,.12,OrganFlags.Hidden);
                        if(s.Id is "bogfringe" or "marshkettle" or "mistviolet" or "starveil")
                        {
                            b[network].P0=new Vec3(b[network].P0.X,.002,b[network].P0.Z);
                            b[network].P1=new Vec3(b[network].P1.X,.002,b[network].P1.Z);
                        }
                    }
                    double nodeR=s.Id=="marshkettle" ? .022 : s.Id=="tidebell" ? .022 : .015;
                    int node=nodes==1 ? crown : b.AddAxis(network,network==crown ? 0 : 1,Vec3.Up,
                        s.Id=="bogfringe" ? .003
                        : s.Id=="tidebell" ? Math.Clamp(h*.014,.003,.008)
                        : Math.Clamp(h*.012,.002,.006),
                        Vec3.Zero,r*nodeR,r*nodeR*.75,
                        2,Tissue.Green,.02,.12,(aquatic || s.Id is "bogfringe" or "tidebell" or "marshkettle" or "mistviolet" or "prismstar" or "starveil" ? OrganFlags.Hidden : OrganFlags.None)|OrganFlags.Basal);
                    if(s.Id=="starveil")
                    {
                        int shoots=n<2 ? 3 : 2;
                        for(int j=0;j<shoots;j++)
                        {
                            double az=a+j*Math.Tau/shoots+b.Range(-.35,.35);
                            var ray=PlantMath.Horizontal(az);
                            var side=PlantMath.Horizontal(az+Math.PI/2);
                            double stalkLen=h*b.Range(.24,.38);
                            int stalk=b.AddAxis(node,.55+.40*(j/(double)shoots),Vec3.Up*b.Range(.55,.95)+ray*.52,
                                stalkLen,side*b.Range(-.25,.25)+Vec3.Down*.08,r*.0035,r*.0016,3,Tissue.Green,.08,.2);
                            var tip=b[stalk].P1;
                            var pTan=b.TangentAt(stalk,1);
                            for(int k=-2;k<=2;k++)
                            {
                                var lobeDir=PlantMath.SafeNormal(PlantMath.Rotate(ray+Vec3.Up*.08,Vec3.Up,k*0.52),ray);
                                double lobeLen=r*(.20-.025*Math.Abs(k))*b.Range(.88,1.12);
                                double halfW=lobeLen*(.34-.03*Math.Abs(k));
                                int lf=b.AddFlat(stalk,1,lobeDir,lobeLen,halfW,.0004,OrganType.Leaf,starveilLobe,4,.18+Math.Abs(k)*.01,.2);
                                b[lf].P0=tip-pTan*0.004;
                                b[lf].P1=b[lf].P0+lobeDir*lobeLen;
                            }
                        }
                        if(n<=3)
                        {
                            var flDir=PlantMath.SafeNormal(Vec3.Up+d*b.Range(.12,.35),Vec3.Up);
                            int scape=b.AddAxis(node,.92,flDir,h*b.Range(.46,.74),d*b.Range(.10,.24),r*.004,r*.0015,3,Tissue.Green,.30,.25);
                            int pedCount=n%2==0 ? 3 : 2;
                            for(int fIdx=0;fIdx<pedCount;fIdx++)
                            {
                                double fAz=a+fIdx*Math.Tau/pedCount+b.Range(-.3,.3);
                                var fRay=PlantMath.Horizontal(fAz);
                                int ped=b.AddAxis(scape,.72+.28*(fIdx/Math.Max(1.0,pedCount-1.0)),Vec3.Up+fRay*.55,
                                    h*b.Range(.10,.18),fRay*.08,r*.0022,r*.0010,4,Tissue.Green,.48,.2);
                                var bloomDir=PlantMath.SafeNormal(Vec3.Up*.85+fRay*.45,Vec3.Up);
                                b.AddFlat(ped,1,bloomDir,h*.022,r*b.Range(.065,.085),.0006,OrganType.Flower,starveilFlower,5,.60,.2);
                            }
                        }
                        continue;
                    }
                    if(compound)
                    {
                        bool isBog=s.Id=="bogfringe", isHush=s.Id=="hushclover";
                        int shoots=isBog ? 2 : 3;
                        double nodeScale=isHush ? 1.08-.09*n : 1.0;
                        for(int j=0;j<shoots;j++)
                        {
                            double az=a+j*Math.Tau/shoots+b.Range(-.35,.35); var ray=PlantMath.Horizontal(az);
                            double lift=isBog ? b.Range(.28,.55) : b.Range(.45,.95);
                            double stalkLen=isBog ? r*b.Range(.16,.28) : h*.26*b.Range(.72,1.22)*nodeScale;
                            int stalk=b.AddAxis(node,isBog ? 1 : .55+.40*(j/(double)shoots),Vec3.Up*lift+ray*(isBog ? .85 : .55),
                                stalkLen,ray*b.Range(-.15,.25),r*.0035,r*.0015,3,Tissue.Green,.08,.2);
                            double leafLen=r*(isBog ? .22 : .18*b.Range(.82,1.18))*1.12;
                            var leafDir=PlantMath.Horizontal(az+(isBog ? 0 : b.Range(-.2,.2)))+Vec3.Up*(isBog ? b.Range(.08,.24) : b.Range(.06,.22));
                            b.AddFlat(stalk,1,leafDir,leafLen,leafLen*.72,.0005,OrganType.Leaflet,compoundShootCard,4,.2,.2);
                        }
                        if(n%2==0 && !isBog)
                        {
                            var flDir=PlantMath.SafeNormal(Vec3.Up+d*b.Range(.15,.42),Vec3.Up);
                            int scape=b.AddAxis(node,.92,flDir,h*b.Range(.36,.72),d*b.Range(.08,.25)+(isHush ? Vec3.Down*.15 : Vec3.Zero),
                                r*.004,r*.0015,3,Tissue.Green,.3,.25);
                            var bloomDir=isHush ? PlantMath.SafeNormal(d*.65+Vec3.Up*.55,d) : PlantMath.SafeNormal(Vec3.Up+d*.35,Vec3.Up);
                            b.AddFlat(scape,1,bloomDir,h*(isHush ? .055 : .025),r*.075,.0008,OrganType.Flower,glassCup,4,.6,.2);
                        }
                        if(isBog && n%2==0)
                        {
                            int scape=b.AddAxis(node,1,Vec3.Up+d*.15,h*b.Range(.55,.82),d*.10,r*.004,r*.0014,3,Tissue.Green,.3,.25);
                            for(int fIdx=0;fIdx<3;fIdx++)
                            {
                                double fT=.65+fIdx*.17;
                                double fAz=a+fIdx*2.1;
                                var fRay=PlantMath.Horizontal(fAz);
                                int ped=b.AddAxis(scape,fT,Vec3.Up*.8+fRay*.6,h*.10,fRay*.04,r*.0022,r*.0010,4,Tissue.Green,.45+fIdx*.03,.20);
                                var flDir=PlantMath.SafeNormal(Vec3.Up*.85+fRay*.35,Vec3.Up);
                                for(int k=0;k<5;k++)
                                {
                                    var pDir=PlantMath.SafeNormal(flDir*.35+PlantMath.Horizontal(fAz+k*Math.Tau/5)*.90,flDir);
                                    b.AddFlat(ped,1,pDir,r*.055,r*.026,.0004,OrganType.Flower,bogFringedPetal,5,.56,.2);
                                    var cDir=PlantMath.SafeNormal(flDir*.65+PlantMath.Horizontal(fAz+k*Math.Tau/5+Math.PI/5)*.72,flDir);
                                    b.AddFlat(ped,1,cDir,r*.038,r*.018,.0003,OrganType.Flower,bogCoronaFringe,5,.58,.2);
                                }
                                b.AddFlat(ped,1,flDir,h*.032,r*.010,.0006,OrganType.Flower,bogStamenBoss,5,.60,.2);
                            }
                        }
                        continue;
                    }
                    if(s.Id=="tidebell")
                    {
                        // Leaf-bearing rachises remain rooted while independent flower scapes
                        // extend to the water surface in the live presentation pose.
                        for(int j=0;j<4;j++)
                        {
                            double az=a+j*Math.Tau/4+b.Range(-.25,.25);
                            var ray=PlantMath.Horizontal(az);
                            var side=PlantMath.Horizontal(az+Math.PI/2);
                            int rachis=b.AddAxis(node,1,ray+Vec3.Up*b.Range(.22,.46),r*b.Range(.30,.46),
                                Vec3.Up*.08+side*b.Range(-.06,.06),r*.0045,r*.0015,3,Tissue.Green,.04,.25);
                            b.AddFlat(rachis,.38,b.TangentAt(rachis,.38)+side*.18+Vec3.Up*.08,r*.24,r*.11,.003,OrganType.Leaflet,tidebellLeaflet,4,.12,.2);
                            b.AddFlat(rachis,.80,b.TangentAt(rachis,.80)-side*.18+Vec3.Up*.10,r*.22,r*.10,.003,OrganType.Leaflet,tidebellLeaflet,4,.18,.2);
                        }
                        // Unequal, organically varied curved petioles with calyx collars.
                        int bells=n%2==0 ? 3 : 2;
                        for(int j=0;j<bells;j++)
                        {
                            double spread=a+j*Math.Tau/bells+b.Range(-.55,.55);
                            var arc=PlantMath.Horizontal(spread);
                            double stemLen=h*b.Range(.16,.34);
                            double rBase=r*b.Range(.009,.015);
                            int stem=b.AddAxis(node,.75,Vec3.Up+arc*b.Range(.15,.35),stemLen,arc*.55,
                                rBase,rBase*.60,3,Tissue.Green,.14,.24,OrganFlags.Continuous);
                            b[stem].T0=PlantMath.SafeNormal(Vec3.Up*1.1+arc*b.Range(.16,.32),Vec3.Up)*stemLen;
                            b[stem].T1=PlantMath.SafeNormal(Vec3.Up*.65+arc*.75,Vec3.Up)*stemLen;
                            double scapeLen=h*b.Range(.16,.36);
                            int scape=b.AddAxis(stem,1,b.TangentAt(stem,1),scapeLen,
                                arc*.70+Vec3.Down*b.Range(.60,.95),rBase*.60,rBase*.36,4,Tissue.Green,.24,.26,OrganFlags.Continuous);
                            b[scape].P0=b[stem].P1;
                            b[scape].R0=b[stem].R1;
                            b[scape].T0=PlantMath.SafeNormal(b[stem].T1,Vec3.Up)*scapeLen;
                            b[scape].T1=PlantMath.SafeNormal(arc*.85+Vec3.Down*b.Range(.50,.85),arc)*scapeLen;
                            b[scape].P1=b[scape].P0+(b[scape].T0+b[scape].T1)*.5;
                            double age=b.Range(.72,1.0);
                            var side=PlantMath.Horizontal(spread+Math.PI/2);
                            var bellDir=PlantMath.SafeNormal(b.TangentAt(scape,1)*.45+Vec3.Down*.85+arc*b.Range(-.1,.35)+side*b.Range(-.22,.22),Vec3.Down);
                            b.AddFlat(scape,.95,bellDir,h*.032,r*.045,.001,OrganType.Leaf,tidebellCalyx,4,.38,.20);
                            b.AddFlat(scape,1,bellDir,
                                h*.12*age,r*b.Range(.095,.130)*age,.0005,OrganType.Flower,tubes.Length>0?tubes[(n+j)%3]:tube,4,.40,.25);
                        }
                        continue;
                    }
                    if(s.Id is "marshkettle" or "mistviolet")
                    {
                        bool violet=s.Id=="mistviolet";
                        for(int j=0;j<3;j++)
                        {
                            double az=a+j*Math.Tau/3+b.Range(-.35,.35);
                            var ray=PlantMath.Horizontal(az);
                            double rise=j==2 ? b.Range(.38,.56) : b.Range(.12,.26);
                            double leafLen=r*(j==2 ? b.Range(.26,.34) : b.Range(.38,.48));
                            b.AddFlat(node,.25+.28*j,ray+Vec3.Up*rise,
                                leafLen,leafLen*(violet ? .68 : .64),.0006,OrganType.Leaf,violet ? mistCordateLeaf : (j==0 ? marshClusterLeaf : p.Leaf),4,.15+j*.04,.25);
                        }
                        for(int j=0;j<2;j++)
                        {
                            double flAz=a+j*Math.PI+b.Range(-.30,.30);
                            var ray=PlantMath.Horizontal(flAz);
                            var side=PlantMath.Horizontal(flAz+Math.PI/2);
                            if(violet)
                            {
                                double stalkLen=h*b.Range(.38,.58);
                                int scape0=b.AddAxis(node,.88,Vec3.Up+ray*.35,stalkLen,
                                    ray*.22+side*b.Range(-.10,.10),r*.008,r*.0045,3,Tissue.Green,.28,.22,OrganFlags.Continuous);
                                double hookLen=h*.10;
                                var nodDir=PlantMath.SafeNormal(ray*.72+Vec3.Down*.68,ray);
                                int hook=b.AddAxis(scape0,1,b.TangentAt(scape0,1),hookLen,Vec3.Zero,
                                    r*.0045,r*.0025,4,Tissue.Green,.46,.18,OrganFlags.Continuous);
                                b[hook].P0=b[scape0].P1;
                                b[hook].R0=b[scape0].R1;
                                b[hook].T0=PlantMath.SafeNormal(b[scape0].T1,Vec3.Up)*hookLen;
                                b[hook].T1=nodDir*hookLen;
                                b[hook].P1=b[hook].P0+(b[hook].T0+b[hook].T1)*.5;
                                var flDir=nodDir;
                                var flUp=PlantMath.SafeNormal(Vec3.Up-flDir*Vec3.Up.Dot(flDir),Vec3.Up);
                                var flSide=flDir.Cross(flUp);
                                foreach(double ang in new[]{-.65,.65,-1.65,1.65})
                                {
                                    var pDir=PlantMath.SafeNormal(flDir*.45+(flUp*Math.Cos(ang)+flSide*Math.Sin(ang))*.85,flDir);
                                    b.AddFlat(hook,1,pDir,h*.042,r*.024,.0004,OrganType.Flower,violetPetal,5,.60,.2);
                                    b.AddFlat(hook,.95,pDir-flDir*.25,h*.020,r*.011,.0004,OrganType.Leaf,mistCordateLeaf,5,.55,.2);
                                }
                                var lipDir=PlantMath.SafeNormal(flDir*.45-flUp*.85,flDir);
                                b.AddFlat(hook,1,lipDir,h*.055,r*.034,.0004,OrganType.Flower,violetLipPetal,5,.60,.2);
                                for(int gIdx=-1;gIdx<=1;gIdx++)
                                {
                                    var gDir=PlantMath.SafeNormal(lipDir+flSide*(gIdx*.22)+flDir*.12,lipDir);
                                    b.AddFlat(hook,1,gDir,h*.026,r*.006,.0003,OrganType.Flower,violetGuide,5,.64,.16);
                                }
                                b.AddFlat(hook,1,PlantMath.SafeNormal(-flDir*.90+flUp*.25,-flDir),h*.036,r*.011,.0005,OrganType.Flower,violetSpur,5,.60,.2);
                                b.AddFlat(hook,1,flDir,h*.018,r*.014,.001,OrganType.Flower,violetCenter,5,.65,.2);
                            }
                            else
                            {
                                double scapeLen=h*b.Range(.34,.56);
                                int scape=b.AddAxis(node,.88,ray*.88+Vec3.Up*.22,scapeLen,
                                    Vec3.Up*.75+side*b.Range(-.14,.14),r*.014,r*.008,3,Tissue.Green,.3,.25);
                                b[scape].P0=new Vec3(b[scape].P0.X,.003,b[scape].P0.Z);
                                b[scape].T0=PlantMath.SafeNormal(ray*.92+Vec3.Up*.18,ray)*scapeLen;
                                b[scape].T1=PlantMath.SafeNormal(Vec3.Up*.90+ray*.30+side*b.Range(-.12,.12),Vec3.Up)*scapeLen;
                                b[scape].P1=b[scape].P0+(b[scape].T0+b[scape].T1)*.5;
                                var flDir=PlantMath.SafeNormal(Vec3.Up*.85+ray*.25,Vec3.Up);
                                for(int k=0;k<5;k++)
                                    b.AddFlat(scape,.95,PlantMath.Horizontal(flAz+k*Math.Tau/5)*.85+Vec3.Up*.35,h*.032,r*.018,.0005,OrganType.Leaf,kettleSepal,4,.55,.2);
                                b.AddFlat(scape,1,flDir,h*b.Range(.10,.14),r*b.Range(.09,.12),.001,OrganType.Flower,kettleCup,4,.6,.2);
                                int nectar=b.AddFlat(scape,1,flDir,.004,r*.055,.0005,OrganType.Fruit,kettleNectarDisc,4,.64,.18);
                                b[nectar].P0=b[scape].P1+flDir*(h*.055);
                                b[nectar].P1=b[nectar].P0+flDir*.004;
                            }
                        }
                        continue;
                    }
                    ushort burlLeaf=p.Leaf;
                    if(s.Id=="burlmantle")
                        burlLeaf=b.AddShape(new OrganShape { Name="burlmantle_spear_frond", Type=OrganType.Leaf,
                            SurfaceForm=OrganSurfaceForm.Lamina,
                            WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Max(0,Math.Sin(Math.PI*t)),.85)*(1.12-.42*t),17),
                            MidribCurl=.12f, CrossCurl=.025f, EdgeWave=.025f, EdgeWaveFreq=3f,
                            ColorAdaxial=PlantShapes.Srgb(.22,.43,.20), ColorAbaxial=PlantShapes.Srgb(.32,.46,.25), Thickness=.0006f, Roughness=LeafRough("burlmantle")});
                    if(s.Id=="blackneedle")
                    {
                        b[crown].Flags |= OrganFlags.Hidden;
                        // Multi-whorl grounded spiny rosette: outer flush, middle rising, inner filling the core.
                        int[] whorlCounts = { 8, 6, 5 };
                        for(int w=0;w<3;w++) for(int j=0;j<whorlCounts[w];j++)
                        {
                            double leafAz=a+w*.42+j*(Math.Tau/whorlCounts[w])+b.Range(-.16,.16);
                            var ray=PlantMath.Horizontal(leafAz);
                            double rise=w==0 ? b.Range(.06,.16) : w==1 ? b.Range(.30,.46) : b.Range(.68,.95);
                            double attachFrac=w==0 ? .18 : w==1 ? .45 : .78;
                            double leafLen=r*(w==0 ? b.Range(.56,.72) : w==1 ? b.Range(.42,.54) : b.Range(.26,.36));
                            double halfW=r*(w==0 ? b.Range(.13,.16) : w==1 ? b.Range(.10,.13) : b.Range(.075,.10));
                            int leafFlat=b.AddFlat(node,attachFrac,ray+Vec3.Up*rise,leafLen,halfW,.0006,
                                OrganType.Leaf,p.Leaf,4,.10+w*.04,.28);
                            var lo=b[leafFlat];
                            var bladeDir=PlantMath.SafeNormal(lo.P1-lo.P0,ray);
                            var bladeUp=PlantMath.SafeNormal(lo.Up-bladeDir*lo.Up.Dot(bladeDir),Vec3.Up);
                            var bladeSide=bladeUp.Cross(bladeDir);
                            double curlK=.12;
                            if(w<2)
                            {
                                foreach(double t in new[]{.35,.60,.82}) for(int sign=-1;sign<=1;sign+=2)
                                {
                                    double lw=Math.Min(1.0,LeafWidth("blackneedle",t,false)/.72);
                                    double angle=curlK*t;
                                    var spineRoot=lo.P0+bladeDir*(leafLen*Math.Sin(angle)/curlK)-bladeUp*(leafLen*(1-Math.Cos(angle))/curlK)+bladeSide*(sign*halfW*lw*.76);
                                    var spineDir=PlantMath.SafeNormal(bladeSide*sign+bladeDir*.45+bladeUp*.10,bladeSide*sign);
                                    int spine=b.AddAxis(node,attachFrac,spineDir,r*.038,bladeUp*.05,r*.0032,.0002,5,Tissue.Wood,.2,.2,OrganFlags.GlossyBlack|OrganFlags.Basal);
                                    var sp=b[spine];
                                    sp.P0=spineRoot; sp.P1=spineRoot+spineDir*(r*.038);
                                    sp.T0=spineDir*(r*.038); sp.T1=PlantMath.SafeNormal(spineDir+bladeUp*.05,spineDir)*(r*.038);
                                }
                            }
                            double tipAng=curlK*.96;
                            var tipPt=lo.P0+bladeDir*(leafLen*Math.Sin(tipAng)/curlK)-bladeUp*(leafLen*(1-Math.Cos(tipAng))/curlK)-bladeDir*(leafLen*.025);
                            var tipDir=PlantMath.SafeNormal(bladeDir*Math.Cos(tipAng)-bladeUp*Math.Sin(tipAng)+bladeUp*.06,bladeDir);
                            int tipSpine=b.AddAxis(node,attachFrac,tipDir,r*.044,bladeUp*.04,r*.0035,.0002,5,Tissue.Wood,.2,.2,OrganFlags.GlossyBlack|OrganFlags.Basal);
                            var tsp=b[tipSpine];
                            tsp.P0=tipPt; tsp.P1=tipPt+tipDir*(r*.044); tsp.T0=tsp.T1=tipDir*(r*.044);
                        }
                    }
                    else if(s.Id=="burlmantle")
                    {
                        b[crown].Flags |= OrganFlags.Hidden;
                        int[] whorlCounts = { 6, 5, 4 };
                        for(int w=0;w<3;w++) for(int j=0;j<whorlCounts[w];j++)
                        {
                            double leafAz=a+w*.52+j*(Math.Tau/whorlCounts[w])+b.Range(-.18,.18);
                            var ray=PlantMath.Horizontal(leafAz);
                            double rise=w==0 ? b.Range(.08,.20) : w==1 ? b.Range(.28,.44) : b.Range(.58,.84);
                            double leafLen=r*(w==0 ? b.Range(.72,.88) : w==1 ? b.Range(.54,.68) : b.Range(.36,.46));
                            double halfW=r*(w==0 ? b.Range(.30,.38) : w==1 ? b.Range(.24,.30) : b.Range(.16,.22));
                            b.AddFlat(node,.18+.30*w,ray+Vec3.Up*rise,leafLen,halfW,.0007,
                                OrganType.Leaf,burlLeaf,4,.10+w*.04,.28);
                        }
                    }
                    else if(s.Id=="tankbloom")
                    {
                        // Honor leaf=thick: overlapping 3D channelled SucculentBlade bromeliad leaves forming a tight water-holding tank.
                        ushort tankLeaf=b.AddShape(new OrganShape { Name="tankbloom_thick_leaf", Type=OrganType.Leaf,
                            SurfaceForm=OrganSurfaceForm.SucculentBlade,
                            WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.38)*(1-.35*t), 17),
                            MidribCurl=.16f, CrossCurl=.06f, Wax=.45f, Thickness=.005f,
                            ColorAdaxial=PlantShapes.Srgb(.24,.44,.28), ColorAbaxial=PlantShapes.Srgb(.34,.48,.32), Roughness=.36f });
                        const int tankCount=20;
                        for(int j=0;j<tankCount;j++)
                        {
                            double u=j/(double)(tankCount-1);
                            double leafAz=a+j*2.399963229728653+b.Range(-.06,.06);
                            var ray=PlantMath.Horizontal(leafAz);
                            double rise=.12+1.25*Math.Pow(u,1.15);
                            double leafLen=r*(.86-.40*u)*b.Range(.92,1.08);
                            double halfW=r*(.16-.04*u);
                            b.AddFlat(node,.10+.80*u,ray+Vec3.Up*rise,leafLen,halfW,.004,
                                OrganType.Leaf,tankLeaf,4,.06+.22*u,.28);
                        }
                    }
                    else if(s.Id=="starbulb")
                    {
                        b[crown].Flags |= OrganFlags.Hidden;
                        int[] whorlCounts = { 7, 5, 4 };
                        for(int w=0;w<3;w++) for(int j=0;j<whorlCounts[w];j++)
                        {
                            double leafAz=a+w*.45+j*(Math.Tau/whorlCounts[w])+b.Range(-.15,.15);
                            var ray=PlantMath.Horizontal(leafAz);
                            double rise=w==0 ? b.Range(.06,.16) : w==1 ? b.Range(.28,.45) : b.Range(.62,.88);
                            double leafLen=r*(w==0 ? b.Range(.70,.88) : w==1 ? b.Range(.52,.66) : b.Range(.32,.44));
                            double halfW=r*(w==0 ? b.Range(.075,.095) : w==1 ? b.Range(.06,.08) : b.Range(.045,.06));
                            b.AddFlat(node,.15+.32*w,ray+Vec3.Up*rise,leafLen,halfW,.0006,
                                OrganType.Leaf,p.Leaf,4,.10+w*.04,.26);
                        }
                    }
                    else if(s.Id=="prismstar")
                    {
                        ushort glaucousLeaf=b.AddShape(new OrganShape { Name="prismstar_glaucous_leaf", Type=OrganType.Leaf,
                            SurfaceForm=OrganSurfaceForm.Lamina,
                            WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.5)*(1.1-.4*t), 17),
                            MidribCurl=.10f, CrossCurl=.03f, Wax=.45f,
                            ColorAdaxial=PlantShapes.Srgb(.26,.48,.38), ColorAbaxial=PlantShapes.Srgb(.34,.52,.44), Thickness=.0006f, Roughness=.48f });
                        for(int j=0;j<7;j++)
                        {
                            double leafAz=a+j*Math.Tau/7+b.Range(-.18,.18);
                            var ray=PlantMath.Horizontal(leafAz);
                            double rise=j<4 ? b.Range(.12,.26) : b.Range(.38,.64);
                            double leafLen=r*(j<4 ? b.Range(.38,.50) : b.Range(.28,.38));
                            b.AddFlat(node,.22+.11*j,ray+Vec3.Up*rise,leafLen,leafLen*.38,.0006,
                                OrganType.Leaf,glaucousLeaf,4,.12+j*.02,.28);
                        }
                    }
                    if(s.Id=="prismstar")
                    {
                        var lean=PlantMath.Horizontal(a+b.Range(-.4,.4));
                        var side=PlantMath.Horizontal(a+Math.PI/2);
                        int scape=b.AddAxis(node,.90,Vec3.Up+lean*.14,h*b.Range(.48,.66),lean*.22+side*.10,r*.009,r*.004,3,Tissue.Green,.3,.26);
                        ushort prismPetal=b.AddShape(new OrganShape { Name="prismstar_star_petal", Type=OrganType.Flower,
                            SurfaceForm=OrganSurfaceForm.Star, LobeCount=7, LobeDepth=.58f, RimCurl=.12f,
                            WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                            ColorAdaxial=PlantShapes.Srgb(.94,.96,1.0), ColorAbaxial=PlantShapes.Srgb(.88,.80,.96), Roughness=.22f });
                        ushort prismCorona=b.AddShape(new OrganShape { Name="prismstar_stamen_corona", Type=OrganType.Flower,
                            SurfaceForm=OrganSurfaceForm.Star, LobeCount=7, LobeDepth=.45f, RimCurl=.22f,
                            WidthProfile=PlantShapes.Profile(t => .45*Math.Sin(Math.PI*t)),
                            ColorAdaxial=PlantShapes.Srgb(.98,.92,.86), ColorAbaxial=PlantShapes.Srgb(.88,.76,.94), Roughness=.22f });
                        ushort prismBract=b.AddShape(new OrganShape { Name="prismstar_bract", Type=OrganType.Leaf,
                            SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.1-.4*t)),
                            ColorAdaxial=PlantShapes.Srgb(.28,.48,.36), ColorAbaxial=PlantShapes.Srgb(.34,.50,.40), Thickness=.0005f, Roughness=.48f });
                        for(int k=0;k<5;k++)
                            b.AddFlat(scape,.94,PlantMath.Horizontal(a+k*Math.Tau/5)+Vec3.Up*.35,r*.14,r*.045,.0004,OrganType.Leaf,prismBract,4,.50,.2);
                        for(int k=0;k<2;k++)
                        {
                            var flRay=PlantMath.Horizontal(a+k*Math.PI);
                            int ped=b.AddAxis(scape,.96,Vec3.Up+flRay*.35,h*.06,flRay*.04,r*.0025,r*.0012,4,Tissue.Green,.55,.2);
                            var flDir=PlantMath.SafeNormal(Vec3.Up+flRay*.3,Vec3.Up);
                            b.AddFlat(ped,1,flDir,h*.028,r*.07,.0006,OrganType.Flower,prismPetal,4,.62,.2);
                            b.AddFlat(ped,1,flDir,h*.018,r*.028,.0005,OrganType.Flower,prismCorona,4,.64,.2);
                        }
                    }
                    else if(central || big)
                    {
                        var lean=PlantMath.Horizontal(a+b.Range(0,Math.Tau));
                        var side=PlantMath.Horizontal(a+Math.PI/2);
                        int scape=s.Id=="starbulb"
                            ? b.AddAxis(node,.90,Vec3.Up+lean*.12,h*.88,lean*.38+side*.10,r*.018,r*.008,3,Tissue.Green,.3,.3)
                            : s.Id=="blackneedle"
                            ? b.AddAxis(node,.90,Vec3.Up+lean*.10,h*.90,lean*.28+side*.12,r*.018,r*.007,3,Tissue.Green,.3,.32)
                            : s.Id=="burlmantle"
                            ? b.AddAxis(node,.90,Vec3.Up+lean*.10,h*.52,lean*.22+side*.08,r*.028,r*.014,3,Tissue.Green,.3,.3)
                            : b.AddAxis(node,.90,Vec3.Up+lean*.05,h*.82,lean*.10,r*.018,r*.007,3,Tissue.Green,.3,.3);
                        if(s.Id=="blackneedle")
                        {
                            for(int cb=0;cb<4;cb++)
                            {
                                double wT=.18+cb*.18;
                                double wAz=a+cb*Math.PI*.5;
                                var wRay=PlantMath.Horizontal(wAz);
                                int wing=b.AddFlat(scape,wT,Vec3.Up*.88+wRay*.45,h*.14,r*.038,.0006,OrganType.Leaf,blackneedleStemWing,4,.35,.2);
                                var wMid=(b[wing].P0+b[wing].P1)*.5;
                                var spDir=PlantMath.SafeNormal(wRay+Vec3.Up*.35,wRay);
                                int sp=b.AddAxis(scape,wT,spDir,r*.030,Vec3.Zero,r*.0028,.0002,5,Tissue.Wood,.38,.18,OrganFlags.GlossyBlack|OrganFlags.Basal);
                                b[sp].P0=wMid+wRay*(r*.018); b[sp].P1=b[sp].P0+spDir*(r*.030);
                                b[sp].T0=b[sp].T1=spDir*(r*.030);
                            }
                            for(int head=0;head<2;head++)
                            {
                                var hd=PlantMath.Horizontal(a+head*Math.PI);
                                int ped=b.AddAxis(scape,head==0 ? .58 : 1,Vec3.Up+hd*(head==0 ? .75 : .12),
                                    h*(head==0 ? .12 : .08),head==0 ? -Vec3.Up*.02 : Vec3.Zero,r*.0065,r*.0035,4,Tissue.Green,.48,.22);
                                var invDir=PlantMath.SafeNormal(Vec3.Up+hd*.18,Vec3.Up);
                                b.AddFlat(ped,.55,invDir,h*.055,r*.085,.001,OrganType.Leaf,blackneedleInvolucre,4,.50,.2);
                                for(int k=0;k<12;k++)
                                {
                                    var collar=PlantMath.Horizontal(a+k*Math.Tau/12+head*.7);
                                    int br=b.AddFlat(ped,.28,collar+Vec3.Up*.72,r*.12,r*.030,.0006,OrganType.Leaf,thistleBract,4,.5,.2);
                                    if(k%2==0)
                                    {
                                        var spDir=PlantMath.SafeNormal(collar*.85+Vec3.Up*.45,collar);
                                        int sp=b.AddAxis(ped,.28,spDir,r*.028,Vec3.Zero,r*.0024,.0002,5,Tissue.Wood,.52,.18,OrganFlags.GlossyBlack|OrganFlags.Basal);
                                        b[sp].P0=b[br].P1; b[sp].P1=b[sp].P0+spDir*(r*.028);
                                        b[sp].T0=b[sp].T1=spDir*(r*.028);
                                    }
                                }
                                for(int k=0;k<20;k++)
                                {
                                    double yFrac=Math.Sqrt((k+.5)/20.0);
                                    double fAz=a+head*.7+k*2.399963229728653;
                                    var ray=PlantMath.SafeNormal(PlantMath.Horizontal(fAz)*yFrac*.65+Vec3.Up*(1.0-.25*yFrac),Vec3.Up);
                                    double fLen=r*b.Range(.075,.105);
                                    int fl=b.AddFlat(ped,.82,ray,fLen,r*.014,.0004,OrganType.Flower,blackneedleAmethyst,4,.6,.2);
                                    b[fl].P0=b[ped].P1+ray*(r*.018);
                                    b[fl].P1=b[fl].P0+ray*fLen;
                                }
                            }
                        }
                        else if(s.Id=="starbulb")
                        {
                            ushort starBract=b.AddShape(new OrganShape { Name="starbulb_involucre_bract", Type=OrganType.Leaf,
                                SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.6)*(1.1-.5*t)),
                                MidribCurl=.18f, ColorAdaxial=PlantShapes.Srgb(.74,.70,.62), ColorAbaxial=PlantShapes.Srgb(.62,.58,.50), Thickness=.0004f, Roughness=.66f });
                            for(int k=0;k<4;k++)
                                b.AddFlat(scape,.96,PlantMath.Horizontal(a+k*Math.Tau/4)+Vec3.Down*.25,r*.12,r*.045,.0004,OrganType.Leaf,starBract,4,.52,.2);
                            ushort[] florets = {
                                b.AddShape(new OrganShape { Name="starbulb_floret_lilac", Type=OrganType.Flower,
                                    SurfaceForm=OrganSurfaceForm.Star, LobeCount=6, LobeDepth=.56f, RimCurl=.15f,
                                    WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                                    ColorAdaxial=PlantShapes.Srgb(.68,.54,.88), ColorAbaxial=PlantShapes.Srgb(.52,.40,.72), Roughness=.38f, Transmission=.25f }),
                                b.AddShape(new OrganShape { Name="starbulb_floret_silver", Type=OrganType.Flower,
                                    SurfaceForm=OrganSurfaceForm.Star, LobeCount=6, LobeDepth=.56f, RimCurl=.15f,
                                    WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                                    ColorAdaxial=PlantShapes.Srgb(.84,.78,.96), ColorAbaxial=PlantShapes.Srgb(.68,.62,.82), Roughness=.36f, Transmission=.28f })
                            };
                            const int umbelCount=12;
                            for(int k=0;k<umbelCount;k++)
                            {
                                double y=1-2*(k+.5)/umbelCount, az=a+k*2.399963229728653;
                                var ray=PlantMath.SafeNormal(PlantMath.Horizontal(az)*Math.Sqrt(Math.Max(0,1-y*y))+Vec3.Up*y,Vec3.Up);
                                int ped=b.AddAxis(scape,1,ray,r*b.Range(.09,.13),Vec3.Zero,r*.0025,r*.0012,4,Tissue.Green,.52,.2);
                                b.AddFlat(ped,1,ray,h*.028,r*.052,.0005,OrganType.Flower,florets[k%2],4,.60+k*.01,.2);
                            }
                        }
                        else if(s.Id=="tankbloom")
                        {
                            ushort sheathBract=b.AddShape(new OrganShape { Name="tankbloom_stem_bract", Type=OrganType.Leaf,
                                SurfaceForm=OrganSurfaceForm.SucculentBlade,
                                WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.1-.45*t)),
                                MidribCurl=.12f, CrossCurl=.04f, Wax=.40f, Thickness=.003f,
                                ColorAdaxial=PlantShapes.Srgb(.32,.48,.30), ColorAbaxial=PlantShapes.Srgb(.45,.42,.32), Roughness=.40f });
                            ushort tankFloret=b.AddShape(new OrganShape { Name="tankbloom_tubular_floret", Type=OrganType.Flower,
                                SurfaceForm=OrganSurfaceForm.Cup, LobeCount=5, LobeDepth=.25f, RimCurl=.22f, ShellThickness=.008f,
                                WidthProfile=PlantShapes.Profile(t => .10+.22*Math.Pow(t,.7)),
                                ColorAdaxial=PlantShapes.Srgb(.48,.34,.82), ColorAbaxial=PlantShapes.Srgb(.36,.24,.68), Roughness=.35f });
                            for(int sb=0;sb<3;sb++)
                                b.AddFlat(scape,.25+sb*.24,PlantMath.Horizontal(a+sb*2.1)+Vec3.Up*.85,r*.18,r*.055,.002,OrganType.Leaf,sheathBract,4,.35,.2);
                            int spike=b.AddAxis(scape,1,Vec3.Up+lean*.06,h*.28,lean*.05,r*.012,r*.004,4,Tissue.Green,.5,.3);
                            for(int w=0;w<9;w++)
                            {
                                double t=Math.Clamp(.08+w*.105,.05,.96), az=a+w*2.399963229728653+b.Range(-.15,.15);
                                var ray=PlantMath.Horizontal(az)+Vec3.Up*(.55+t*.55);
                                b.AddFlat(spike,t,ray,h*(.12-.045*t),r*(.09-.03*t),.001,
                                    OrganType.Flower,p.Scarlet,5,.55+w*.015,.2);
                                if(w%2==0)
                                    b.AddFlat(spike,t,PlantMath.Horizontal(az+.3)+Vec3.Up*(.75+t*.4),h*.045,r*.028,.0005,
                                        OrganType.Flower,tankFloret,5,.60+w*.015,.2);
                            }
                        }
                        else if(s.Id=="burlmantle")
                        {
                            ushort knobbyBurl=b.AddShape(new OrganShape { Name="burlmantle_fibrous_burl", Type=OrganType.Fruit,
                                SurfaceForm=OrganSurfaceForm.Revolved,
                                WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.52)),
                                RadialPitDepth=.35f, LobeCount=8, LobeDepth=.12f, RadialAsymmetry=.15f,
                                ColorAdaxial=PlantShapes.Srgb(.54,.46,.24), ColorAbaxial=PlantShapes.Srgb(.36,.32,.16), Roughness=.86f });
                            ushort violetBract=b.AddShape(new OrganShape { Name="burlmantle_violet_bract", Type=OrganType.Flower,
                                SurfaceForm=OrganSurfaceForm.Lamina,
                                WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.1-.55*t), 17),
                                MidribCurl=.24f, CrossCurl=.05f,
                                ColorAdaxial=PlantShapes.Srgb(.42,.24,.54), ColorAbaxial=PlantShapes.Srgb(.58,.36,.20), Thickness=.0006f, Roughness=.24f });
                            for(int cb=0;cb<9;cb++)
                            {
                                double bT=.14+cb*.09;
                                var bRay=PlantMath.Horizontal(a+cb*2.399963229728653);
                                b.AddFlat(scape,bT,bRay*.5+Vec3.Up*1.4,r*(.20-.01*cb),r*.045,.0005,OrganType.Leaf,burlLeaf,4,.35+cb*.01,.2);
                            }
                            for(int k=0;k<9;k++)
                            {
                                var collar=PlantMath.Horizontal(a+k*Math.Tau/9+.3);
                                b.AddFlat(scape,.95,collar+Vec3.Up*.55,r*.17,r*.038,.0006,OrganType.Flower,violetBract,4,.55,.2);
                            }
                            b.AddFlat(scape,1,Vec3.Up+lean*.15,h*.115,r*.095,.001,OrganType.Fruit,knobbyBurl,4,.6,.2);
                        }
                        else b.AddFlat(scape,1,Vec3.Up,h*.12,r*.1,.001,OrganType.Flower,p.Flower,4,.6,.2);
                    }
                }
                return true;
            }

            if(runner)
            {
                // Each runner is a continuous, segmented ground-level axis. Its nodes
                // support leaves or ramets; they are not independent radial shoots.
                int paths=s.Id=="glassfinger" ? 10 : s.Id=="coinrunner" ? 8 : s.Id is "brooklace" or "mooncoin" ? 7 : s.Id=="trifold" ? 6 : s.Id=="cinderberry" ? 5 : 2;
                ushort succulent=s.Id=="glassfinger" ? b.AddShape(new OrganShape { Name="glassfinger_fleshy_finger", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.85)),.55)*(1-.18*t), 17),
                    MidribCurl=.10f, Wax=.40f, ColorAdaxial=PlantShapes.Srgb(.52,.68,.65), ColorAbaxial=PlantShapes.Srgb(.37,.55,.51),
                    Roughness=.24f, Transmission=.38f }) : p.Leaf;
                int segments=s.Id is "brooklace" or "glassfinger" or "mooncoin" ? 6 : s.Id=="cinderberry" ? 5 : 4;
                int stolon=crown;
                var brookStolons=new int[4];
                if(s.Id=="brooklace")
                {
                    double stAz=rotation+Math.PI*.5;
                    int prevSt=crown;
                    double stSegLen=r*.19;
                    for(int si=0;si<4;si++)
                    {
                        var stFwd=PlantMath.Horizontal(stAz+(si%2==0?.18:-.18));
                        var stSide=PlantMath.Horizontal(stAz+Math.PI*.5);
                        double sBend=(si%2==0?1:-1)*.38;
                        int seg=b.AddAxis(prevSt,si==0?0:1,stFwd,stSegLen,stSide*sBend,r*.007,r*.005,
                            1,Tissue.Green,.005+si*.012,.14,OrganFlags.Continuous);
                        if(si==0) b[seg].P0=Vec3.Up*.002;
                        else
                        {
                            b[prevSt].Flags|=OrganFlags.Continuous;
                            b[seg].P0=b[prevSt].P1;
                            b[seg].R0=b[prevSt].R1;
                        }
                        b[seg].T0=PlantMath.SafeNormal(stFwd+stSide*sBend,stFwd)*stSegLen;
                        b[seg].T1=PlantMath.SafeNormal(stFwd-stSide*sBend,stFwd)*stSegLen;
                        b[seg].P1=b[seg].P0+(b[seg].T0+b[seg].T1)*.5;
                        b[seg].P1=new Vec3(b[seg].P1.X,.002,b[seg].P1.Z);
                        brookStolons[si]=seg;
                        prevSt=seg;
                    }
                    stolon=brookStolons[0];
                }
                ushort runnerShootCard=s.Id is "brooklace" or "mooncoin"
                    ? AddFolCardShape(b,"_shoot_card",OrganSurfaceForm.ShootCard,OrganType.Leaf,
                        colorAdaxial:s.Id=="mooncoin" ? PlantShapes.Srgb(.52,.62,.56) : null,
                        colorAbaxial:s.Id=="mooncoin" ? PlantShapes.Srgb(.42,.50,.48) : null,
                        roughness:s.Id=="mooncoin" ? .58f : .20f,
                        wax:s.Id=="mooncoin" ? .65f : .58f)
                    : (ushort)0;
                ushort brookFloret=s.Id=="brooklace" ? b.AddShape(new OrganShape { Name="brooklace_floret", Type=OrganType.Flower,
                    SurfaceForm=OrganSurfaceForm.Star, LobeCount=4, LobeDepth=.58f,
                    WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                    ColorAdaxial=PlantShapes.Srgb(.97,.97,.98), ColorAbaxial=PlantShapes.Srgb(.86,.90,.92), Roughness=.28f }) : (ushort)0;
                ushort berryCalyx=s.Id=="cinderberry" ? b.AddShape(new OrganShape { Name="cinderberry_calyx", Type=OrganType.Leaf,
                    SurfaceForm=OrganSurfaceForm.Star, LobeCount=5, LobeDepth=.50f,
                    ColorAdaxial=PlantShapes.Srgb(.22,.44,.18), ColorAbaxial=PlantShapes.Srgb(.18,.36,.15), Roughness=.52f }) : (ushort)0;
                ushort cinderLeaflet=0, emberFruit=0, cinderAchene=0;
                if(s.Id=="cinderberry")
                {
                    cinderLeaflet=b.AddShape(new OrganShape { Name="cinderberry_leaflet", Type=OrganType.Leaflet,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.65)*(.7+.5*t), 17),
                        Serration=.24f, SerrationFreq=7f, MidribCurl=.14f, CrossCurl=.09f, EdgeWave=.04f, EdgeWaveFreq=5f,
                        ColorAdaxial=PlantShapes.Srgb(.24,.34,.16), ColorAbaxial=PlantShapes.Srgb(.36,.24,.18), Thickness=.0005f, Roughness=.58f });
                    emberFruit=b.AddShape(new OrganShape { Name="cinderberry_ember_fruit", Type=OrganType.Fruit,
                        SurfaceForm=OrganSurfaceForm.Revolved,
                        WidthProfile=PlantShapes.Profile(t => .48*Math.Sin(Math.PI*Math.Pow(t,.68))*(1.15-.30*t), 17),
                        RadialPitDepth=.24f, ColorAdaxial=PlantShapes.Srgb(.94,.16,.08), ColorAbaxial=PlantShapes.Srgb(.62,.08,.06), Roughness=.16f });
                    cinderAchene=b.AddShape(new OrganShape { Name="cinderberry_achene", Type=OrganType.Fruit,
                        SurfaceForm=OrganSurfaceForm.Revolved,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        ColorAdaxial=PlantShapes.Srgb(.98,.80,.18), ColorAbaxial=PlantShapes.Srgb(.88,.68,.12), Roughness=.22f });
                }
                ushort coinLeaf=0, copperBell=0;
                if(s.Id=="coinrunner")
                {
                    coinLeaf=b.AddShape(new OrganShape { Name="coinrunner_coin_leaf", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.42), 17),
                        CrossCurl=.18f, MidribCurl=.04f, Wax=.40f,
                        ColorAdaxial=PlantShapes.Srgb(.58,.68,.18), ColorAbaxial=PlantShapes.Srgb(.42,.52,.16), Thickness=.0005f, Roughness=.34f });
                    copperBell=b.AddShape(new OrganShape { Name="coinrunner_copper_bell", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Cup,
                        WidthProfile=PlantShapes.Profile(t => .16+.34*Math.Pow(t,.65), 17),
                        LobeCount=5, LobeDepth=.22f, RimCurl=.20f, ShellThickness=.015f,
                        ColorAdaxial=PlantShapes.Srgb(.88,.48,.16), ColorAbaxial=PlantShapes.Srgb(.64,.30,.10), Roughness=.22f });
                }
                ushort trifoldHeart=0, trifoldBell=0;
                if(s.Id=="trifold")
                {
                    trifoldHeart=b.AddShape(new OrganShape { Name="trifold_heart_leaflet", Type=OrganType.Leaflet,
                        SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.78)),.58)*(.35+.95*t), 17),
                        TipNotchDepth=.28f, TipNotchWidth=.34f, CrossCurl=.32f, MidribCurl=.08f,
                        ColorAdaxial=PlantShapes.Srgb(.22,.46,.20), ColorAbaxial=PlantShapes.Srgb(.30,.46,.25), Thickness=.0005f, Roughness=LeafRough("trifold") });
                    trifoldBell=b.AddShape(new OrganShape { Name="trifold_porcelain_bell", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Cup, LobeCount=5, LobeDepth=.34f, RimCurl=.26f, ShellThickness=.010f, Transmission=.48f,
                        WidthProfile=PlantShapes.Profile(t => .14+.36*Math.Pow(t,.65), 17),
                        ColorAdaxial=PlantShapes.Srgb(.98,.93,.95), ColorAbaxial=PlantShapes.Srgb(.88,.54,.68), Roughness=.32f });
                }
                var gfHost=new int[6]; var gfAngle=new double[4];
                for(int path=0;path<paths;path++)
                {
                    double a=rotation+path*Math.Tau/paths+b.Range(-.25,.25);
                    int previous=crown; double attachT=1;
                    if(s.Id=="brooklace")
                    {
                        int segIdx=Math.Min(3,path*4/paths);
                        previous=brookStolons[segIdx]; attachT=.35+.50*(path%2);
                        a=rotation+path*Math.Tau/paths+b.Range(-.55,.55);
                    }
                    else if(s.Id=="coinrunner")
                        a=rotation+path*Math.Tau/paths+b.Range(-.48,.48);
                    else if(s.Id=="glassfinger")
                    {
                        a=rotation+path*Math.Tau/paths+b.Range(-.42,.42);
                        if(path>=4)
                        {
                            int host=(path-4)%4;
                            previous=gfHost[host]; attachT=b.Range(.35,.72);
                            a=gfAngle[host]+((path%2==0)?.85:-.85)+b.Range(-.35,.35);
                        }
                    }
                    double pScale=s.Id=="glassfinger" ? (path<4 ? b.Range(.95,1.22) : b.Range(.45,.72)) : 1.0;
                    int segs=s.Id=="glassfinger" ? (path<4 ? 6 : 3) : segments;
                    for(int j=0;j<segs;j++)
                    {
                        a+=s.Id is "cinderberry" or "trifold" ? b.Range(-.38,.38) : b.Range(-.62,.62);
                        var forward=PlantMath.Horizontal(a);
                        var side=PlantMath.Horizontal(a+Math.PI/2);
                        double rise0=s.Id=="glassfinger" ? 0.0 : s.Id is "cinderberry" or "trifold" or "brooklace" or "coinrunner" or "mooncoin" ? b.Range(-.002,.006) : b.Range(-.004,.012);
                        double bendAmt=s.Id=="trifold" ? .45 : s.Id=="cinderberry" ? .28 : .22;
                        double segLen=s.Id=="brooklace" ? r*.14 : s.Id=="coinrunner" ? r*b.Range(.12,.24) : r*.19*b.Range(.78,1.22)*(s.Id=="glassfinger" ? pScale : 1);
                        double r0=s.Id=="glassfinger" ? r*.011 : r*.008;
                        double r1=s.Id=="glassfinger" ? r*.008 : r*.006;
                        int stem=b.AddAxis(previous,j==0 ? attachT : 1,forward+Vec3.Up*rise0,segLen,
                            side*b.Range(-bendAmt,bendAmt),r0,r1,1,s.Id=="cinderberry" ? Tissue.Bark : Tissue.Green,.02+j*.035,.16);
                        {
                            var prev=b[previous]; var cur=b[stem];
                            if(j==0)
                                cur.P0=PlantMath.Hermite(prev.P0,prev.T0,prev.P1,prev.T1,attachT);
                            else
                            {
                                prev.Flags|=OrganFlags.Continuous;
                                cur.Flags|=OrganFlags.Continuous;
                                cur.P0=prev.P1;
                                cur.R0=prev.R1;
                            }
                            if(s.Id=="cinderberry")
                            {
                                double sBend=(j%2==0 ? 1 : -1)*b.Range(.32,.52);
                                cur.P0=new Vec3(cur.P0.X,.0015,cur.P0.Z);
                                cur.P1=cur.P0+forward*(segLen*.88);
                                cur.P1=new Vec3(cur.P1.X,.0015,cur.P1.Z);
                                cur.T0=PlantMath.SafeNormal(forward+side*sBend,forward)*segLen;
                                cur.T1=PlantMath.SafeNormal(forward-side*sBend,forward)*segLen;
                            }
                            else if(s.Id=="trifold")
                            {
                                double tBend=(j%2==0 ? 1 : -1)*b.Range(.28,.45);
                                cur.P0=new Vec3(cur.P0.X,.002,cur.P0.Z);
                                cur.P1=cur.P0+forward*(segLen*.90);
                                cur.P1=new Vec3(cur.P1.X,.002,cur.P1.Z);
                                cur.T0=PlantMath.SafeNormal(forward+side*tBend,forward)*segLen;
                                cur.T1=PlantMath.SafeNormal(forward-side*tBend,forward)*segLen;
                            }
                            else
                            {
                                double minY = .002;
                                double maxY = s.Id=="glassfinger" ? .002 : .010;
                                cur.P0=new Vec3(cur.P0.X,Math.Clamp(cur.P0.Y,minY,maxY),cur.P0.Z);
                                cur.P1=cur.P0+(cur.T0+cur.T1)*.5;
                                cur.P1=new Vec3(cur.P1.X,Math.Clamp(cur.P1.Y,minY,maxY),cur.P1.Z);
                            }
                        }
                        if(s.Id=="glassfinger" && path<4 && j==1)
                        {
                            gfHost[path]=stem; gfAngle[path]=a;
                        }
                        if(s.Id is "cinderberry" or "trifold")
                        {
                            // Grounded nodal rooting collar + organically curved petiole.
                            b.AddAxis(stem,.88,Vec3.Down,.004,Vec3.Zero,r*.007,r*.004,2,Tissue.Bark,.10,.15,OrganFlags.Basal);
                            int stalk=b.AddAxis(stem,b.Range(.75,.96),
                                Vec3.Up*b.Range(.65,1.0)+side*b.Range(-.45,.45)+forward*b.Range(-.28,.28),
                                s.Id=="trifold" ? Math.Max(.012,h*b.Range(.03,.11)) : h*.26*b.Range(.78,1.22),
                                side*b.Range(-.30,.30)+forward*b.Range(-.22,.22),r*.004,r*.0018,2,Tissue.Green,.12,.2);
                            if(s.Id=="trifold")
                            {
                                for(int k=-1;k<=1;k++)
                                {
                                    double laz=a+k*.92+b.Range(-.20,.20);
                                    var ldir=PlantMath.Horizontal(laz)+Vec3.Up*b.Range(-.06,.24);
                                    var lside=PlantMath.Horizontal(laz+Math.PI/2);
                                    int lf=b.AddFlat(stalk,1,ldir,r*.17*b.Range(.85,1.15),r*s.Width*.52,
                                        .0005,OrganType.Leaflet,trifoldHeart,3,.25,.2);
                                    b[lf].Up=PlantMath.SafeNormal(Vec3.Up+lside*b.Range(-.32,.32),Vec3.Up);
                                }
                                if(path%2==0 && j%2==1)
                                {
                                    int ped=b.AddAxis(stem,.82,Vec3.Up*.85+side*.25,h*b.Range(.55,.82),side*.35+Vec3.Down*.28,r*.0025,r*.0010,2,Tissue.Green,.38,.20);
                                    var bellDir=PlantMath.SafeNormal(b.TangentAt(ped,1)*.5+Vec3.Down*.7,Vec3.Down);
                                    b.AddFlat(ped,1,bellDir,h*.14,r*.038,.0006,OrganType.Flower,trifoldBell,3,.52,.20);
                                }
                            }
                            else
                            {
                                for(int k=-1;k<=1;k++)
                                {
                                    double laz=a+k*.95+b.Range(-.16,.16);
                                    var ldir=PlantMath.SafeNormal(PlantMath.Horizontal(laz)+Vec3.Up*b.Range(.04,.22),forward);
                                    double leafLen=r*(k==0 ? .17 : .14)*b.Range(.88,1.14);
                                    int lf=b.AddFlat(stalk,1,ldir,leafLen,leafLen*.48,.0005,OrganType.Leaflet,cinderLeaflet,3,.25+Math.Abs(k)*.01,.2);
                                    b[lf].P0=b[stalk].P1;
                                    b[lf].P1=b[lf].P0+ldir*leafLen;
                                }
                            }
                            if(s.Id=="cinderberry" && j%2==1)
                            {
                                int ped=b.AddAxis(stem,b.Range(.55,.95),side*.65+Vec3.Up*b.Range(.80,1.10),h*b.Range(.22,.28),Vec3.Down*.15,r*.003,r*.0012,2,Tissue.Green,.4,.2);
                                double berryLen=h*.11, berryRad=r*.045;
                                var berryDir=PlantMath.SafeNormal(Vec3.Down+side*.25,Vec3.Down);
                                double minPedEndY=Math.Max(.002,r*.025)-berryDir.Y*berryLen;
                                if(b[ped].P1.Y < minPedEndY)
                                {
                                    b[ped].P1=new Vec3(b[ped].P1.X,minPedEndY,b[ped].P1.Z);
                                    var pedChord=b[ped].P1-b[ped].P0;
                                    double chordLen=Math.Max(1e-4,pedChord.Length);
                                    b[ped].T0=PlantMath.SafeNormal(b[ped].T0+Vec3.Up*.25,pedChord)*chordLen;
                                    b[ped].T1=PlantMath.SafeNormal(pedChord+Vec3.Down*.10,pedChord)*chordLen;
                                }
                                var calDir=-berryDir;
                                int cal=b.AddFlat(ped,1,calDir,h*.02,r*.028,.0005,OrganType.Leaf,berryCalyx,3,.58,.2);
                                b[cal].P0=b[ped].P1;
                                b[cal].P1=b[cal].P0+calDir*(h*.02);
                                int fr=b.AddFlat(ped,1,berryDir,berryLen,berryRad,.001,OrganType.Fruit,emberFruit,3,.6,.2);
                                b[fr].P0=b[ped].P1;
                                b[fr].P1=b[fr].P0+berryDir*berryLen;
                                var bMid=(b[fr].P0+b[fr].P1)*.5;
                                for(int sIdx=0;sIdx<6;sIdx++)
                                {
                                    double sAz=a+sIdx*Math.Tau/6+j*.5;
                                    var sRad=PlantMath.Horizontal(sAz);
                                    double yOff=((sIdx%2==0) ? .18 : -.18)*berryLen;
                                    int ach=b.AddFlat(ped,1,sRad,h*.012,r*.005,.0004,OrganType.Fruit,cinderAchene,4,.64,.18);
                                    b[ach].P0=bMid+sRad*(berryRad*.85)+Vec3.Up*yOff;
                                    b[ach].P1=b[ach].P0+sRad*(h*.012);
                                }
                            }
                        }
                        else if(s.Id=="glassfinger")
                        {
                            for(int sign=-1;sign<=1;sign+=2)
                            {
                                double at=Math.Clamp(.8+b.Range(-.13,.13),.08,.96);
                                var d=(j%2==1 ? forward*sign : side*sign)+forward*.35+Vec3.Up*b.Range(.20,.45);
                                double length=r*.18*b.Range(.72,1.24)*pScale;
                                b.AddFlat(stem,at,d,length,r*s.Width*.25*b.Range(.9,1.12),.0005,OrganType.Leaf,succulent,2,.12+j*.03,.18);
                            }
                        }
                        else if(s.Id=="coinrunner")
                        {
                            for(int sign=-1;sign<=1;sign+=2)
                            {
                                var leafOut=PlantMath.SafeNormal(side*sign+forward*.22,side*sign);
                                var d=leafOut+Vec3.Up*b.Range(.05,.14);
                                double length=r*.15*b.Range(.85,1.15);
                                b.AddFlat(stem,.85,d,length,length*.48,.0005,OrganType.Leaf,coinLeaf,2,.12+j*.03,.18);
                            }
                            if(j%2==1)
                            {
                                int bellCount=(path+j)%2==0 ? 2 : 1;
                                for(int bIdx=0;bIdx<bellCount;bIdx++)
                                {
                                    int bSign=bIdx==0 ? 1 : -1;
                                    int ped=b.AddAxis(stem,.85,Vec3.Up+side*bSign*.28,h*.16,side*bSign*.04,r*.0028,r*.0014,3,Tissue.Green,.35+j*.03,.18);
                                    b.AddFlat(ped,1,PlantMath.SafeNormal(Vec3.Up+side*bSign*.25,Vec3.Up),h*.24,r*.032,.0006,OrganType.Flower,copperBell,4,.45+j*.03,.18);
                                }
                            }
                            if(j==segs-1)
                            {
                                double length=r*.13*b.Range(.85,1.15);
                                b.AddFlat(stem,.97,forward+Vec3.Up*.08,length,length*.48,.0005,OrganType.Leaf,coinLeaf,2,.15+j*.03,.18);
                            }
                        }
                        else
                        {
                            int sign=((path+j)%2==0) ? 1 : -1;
                            var leafOut=PlantMath.SafeNormal(side*sign+forward*.25,side*sign);
                            var d=leafOut+Vec3.Up*b.Range(.03,.12);
                            double length=r*.23*b.Range(.85,1.15);
                            int lf=b.AddFlat(stem,.85,d,length,length*.65,.0005,OrganType.Leaf,runnerShootCard,2,.12+j*.03,.18);
                            if(s.Id=="brooklace")
                            {
                                // Offset card root slightly to the side of the stolon so the 3D tube does not skewer it.
                                b[lf].P0+=leafOut*(r*.008);
                                b[lf].P1+=leafOut*(r*.008);
                                if(path%2==0 && j%2==1)
                                {
                                    int raceme=b.AddAxis(stem,.85,Vec3.Up+side*.12,h*b.Range(.35,.52),side*.06,r*.0028,r*.0012,3,Tissue.Green,.35,.20);
                                    for(int fIdx=0;fIdx<3;fIdx++)
                                    {
                                        var fDir=PlantMath.SafeNormal(Vec3.Up*.65+PlantMath.Horizontal(a+fIdx*2.3999632)*.75,Vec3.Up);
                                        b.AddFlat(raceme,.55+fIdx*.22,fDir,h*.045,r*.042,.0004,OrganType.Flower,brookFloret,4,.48+fIdx*.02,.18);
                                    }
                                }
                            }
                        }
                        if((s.Id is "coinrunner" or "brooklace" or "mooncoin") && (j==1 || j==3))
                        {
                            double branchAngle=a+(path%2==0 ? .85 : -.85)+b.Range(-.40,.40);
                            var branchForward=PlantMath.Horizontal(branchAngle);
                            var branchSide=PlantMath.Horizontal(branchAngle+Math.PI/2);
                            int branch=stem;
                            int branchSegs=j==1 ? 3 : 2;
                            double coinScale=b.Range(.72,1.08)*(j==1 ? 1.0 : .84);
                            for(int k=0;k<branchSegs;k++)
                            {
                                branch=b.AddAxis(branch,k==0 ? .85 : 1,branchForward+Vec3.Up*b.Range(-.002,.005),r*.16*b.Range(.8,1.2),
                                    branchSide*b.Range(-.15,.15),r*.0065,r*.0045,2,Tissue.Green,.12+k*.04,.16);
                                b[branch].P1=new Vec3(b[branch].P1.X,Math.Clamp(b[branch].P1.Y,.002,.009),b[branch].P1.Z);
                                if(s.Id=="coinrunner")
                                {
                                    for(int sign=-1;sign<=1;sign+=2)
                                    {
                                        var bOut=PlantMath.SafeNormal(branchSide*sign+branchForward*.2,branchSide*sign);
                                        double length=r*.14*coinScale*b.Range(.85,1.15);
                                        b.AddFlat(branch,.85,bOut+Vec3.Up*b.Range(.05,.12),length,length*.48,.0005,OrganType.Leaf,coinLeaf,3,.2+k*.03,.18);
                                    }
                                    if(k==1)
                                    {
                                        int bSign=(path+k)%2==0 ? 1 : -1;
                                        int ped=b.AddAxis(branch,.85,Vec3.Up+branchSide*bSign*.25,h*.14,branchSide*bSign*.03,r*.0024,r*.0012,4,Tissue.Green,.38,.18);
                                        b.AddFlat(ped,1,PlantMath.SafeNormal(Vec3.Up+branchSide*bSign*.22,Vec3.Up),h*.20,r*.028,.0005,OrganType.Flower,copperBell,5,.48,.18);
                                    }
                                    if(k==branchSegs-1)
                                    {
                                        double length=r*.12*coinScale;
                                        b.AddFlat(branch,.97,branchForward+Vec3.Up*.08,length,length*.48,.0005,OrganType.Leaf,coinLeaf,3,.22+k*.03,.18);
                                    }
                                }
                                else
                                {
                                    int sign=((path+j+k)%2==0) ? 1 : -1;
                                    var bOut=PlantMath.SafeNormal(branchSide*sign+branchForward*.2,branchSide*sign);
                                    double length=r*.23*coinScale*b.Range(.85,1.15);
                                    int lf=b.AddFlat(branch,.85,bOut+Vec3.Up*b.Range(.03,.10),
                                        length,length*.65,.0005,OrganType.Leaf,runnerShootCard,3,.2+k*.03,.18);
                                    if(s.Id=="brooklace") { b[lf].P0+=bOut*(r*.007); b[lf].P1+=bOut*(r*.007); }
                                }
                            }
                        }
                        previous=stem;
                    }
                }
                return true;
            }

            if(s.Id is "brightknot" or "cragset" or "siltstars" or "sunstone_rosette")
            {
                bool bright=s.Id=="brightknot", crag=s.Id=="cragset", silt=s.Id=="siltstars";
                ushort fleshy=0, brightFlower=0;
                if(bright)
                {
                    fleshy=b.AddShape(new OrganShape { Name=s.Id+"_fleshy_leaf", Type=OrganType.Leaf,
                        SurfaceForm=OrganSurfaceForm.SucculentBlade, MidribCurl=.25f, CrossCurl=.18f,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Pow(Math.Sin(Math.PI*t),.55)*(1.1-.2*t), 17),
                        Wax=.45f, ColorAdaxial=PlantShapes.Srgb(.48,.60,.30), ColorAbaxial=PlantShapes.Srgb(.76,.34,.22), Roughness=.36f });
                    brightFlower=b.AddShape(new OrganShape { Name="brightknot_cyme_star", Type=OrganType.Flower,
                        SurfaceForm=OrganSurfaceForm.Star, LobeCount=5, LobeDepth=.62f,
                        WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                        ColorAdaxial=PlantShapes.Srgb(.98,.88,.18), ColorAbaxial=PlantShapes.Srgb(.82,.68,.12), Roughness=.35f });
                }
                int count=bright ? 11 : crag ? 3 : silt ? 9 : 5;
                ushort siltOld=0;
                if(silt)
                    siltOld=b.AddShape(new OrganShape { Name="siltstars_leaf_age", Type=OrganType.Leaf, SurfaceForm=OrganSurfaceForm.Lamina,
                        WidthProfile=PlantShapes.Profile(t => LeafWidth(s.Id,t,false), 17), MidribCurl=.04f, CrossCurl=.005f, Wax=.40f,
                        ColorAdaxial=PlantShapes.Srgb(.33,.48,.29), ColorAbaxial=PlantShapes.Srgb(.40,.50,.32), Thickness=.0005f, Roughness=.26f });
                var nodes=new int[count];
                b[crown].P1=Vec3.Up*.003;
                nodes[0]=crown;
                for(int n=0;n<count;n++)
                {
                    double angle=rotation+n*2.399963229728653;
                    var outward=PlantMath.Horizontal(angle);
                    if(n>0)
                    {
                        int parent=bright || silt ? nodes[(n-1)/2] : crown;
                        double spacing=(bright ? .25 : silt ? .30 : crag ? .31 : .54)*b.Range(.82,1.18);
                        int connector=b.AddAxis(parent,0,outward,r*spacing,Vec3.Zero,
                            bright ? r*.010 : silt ? r*.004 : r*.005,
                            bright ? r*.007 : silt ? r*.0025 : r*.003,
                            1,bright ? Tissue.Wood : Tissue.Green,.01,.12,(bright || silt) ? OrganFlags.None : OrganFlags.Hidden);
                        double connY=bright || silt ? .003 : .0015;
                        b[connector].P0=new Vec3(b[parent].P0.X,connY,b[parent].P0.Z);
                        b[connector].P1=new Vec3(b[connector].P0.X+b[connector].T0.X,connY,b[connector].P0.Z+b[connector].T0.Z);
                        nodes[n]=b.AddAxis(connector,1,Vec3.Up,.0025,Vec3.Zero,
                            r*.008,r*.006,2,Tissue.Green,.04,.12,OrganFlags.Hidden|OrganFlags.Basal);
                    }
                    int node=nodes[n];
                    if(bright)
                    {
                        double nodeScale=1.0-.042*Math.Min(n,8);
                        for(int shoot=0;shoot<3;shoot++)
                        {
                            double az=angle+shoot*Math.Tau/3+b.Range(-.30,.30);
                            var ray=PlantMath.Horizontal(az);
                            int stem=b.AddAxis(node,1,ray*.45+Vec3.Up,r*b.Range(.10,.18)*nodeScale,ray*.12,
                                r*.012,r*.006,3,Tissue.Green,.04,.2);
                            for(int k=0;k<5;k++)
                            {
                                var leafDir=PlantMath.Horizontal(az+k*2.39996)*.7+Vec3.Up*(.4+k*.12);
                                b.AddFlat(stem,.15+k*.19,leafDir,r*b.Range(.085,.16)*nodeScale,r*b.Range(.038,.060)*nodeScale,.001,
                                    OrganType.Leaf,fleshy,4,.1+k*.02,.2);
                            }
                        }
                        if(n<4)
                        {
                            int ped=b.AddAxis(node,1,Vec3.Up+outward*.25,h*b.Range(.32,.48),outward*.10,
                                r*.006,r*.003,3,Tissue.Green,.35,.20);
                            for(int fIdx=0;fIdx<2;fIdx++)
                            {
                                var fRay=PlantMath.Horizontal(angle+(fIdx==0 ? .6 : -.6));
                                int fork=b.AddAxis(ped,fIdx==0 ? .75 : 1.0,Vec3.Up+fRay*.55,h*.18,fRay*.06,
                                    r*.003,r*.0016,4,Tissue.Green,.48,.18);
                                b.AddFlat(fork,1,Vec3.Up+fRay*.25,h*.05,r*.045,.0005,OrganType.Flower,brightFlower,5,.60,.18);
                            }
                        }
                    }
                    else if(silt)
                    {
                        double siltScale=(1.12-.42*Math.Sqrt(n/(double)count))*b.Range(.92,1.08);
                        int siltLeaves=5+n%3;
                        for(int i=0;i<siltLeaves;i++)
                        {
                            var ray=PlantMath.Horizontal(angle+i*Math.Tau/siltLeaves+b.Range(-.12,.12));
                            b.AddFlat(node,1,ray+Vec3.Up*b.Range(.04,.20),r*b.Range(.19,.27)*siltScale,r*.025*(i%2==0 ? 1 : .86),.0005,
                                OrganType.Leaf,n%3==1 && i%2==0 ? siltOld : p.Leaf,3,.1+i*.01,.24);
                        }
                    }
                    else
                    {
                        // Golden-angle rosette packing preserving OrganSurfaceForm.SucculentBlade.
                        double scale = (crag ? (n == 0 ? 1.0 : .68) : (n == 0 ? 1.0 : .44)) * b.Range(.86, 1.10);
                        int totalLeaves = crag ? (n == 0 ? 22 : 16) : (n == 0 ? 26 : 18);
                        double coreRise = Math.Max(.002, h * .045);
                        int center = b.AddAxis(node, 1, Vec3.Up, coreRise, Vec3.Zero,
                            r * .007, r * .004, 3, Tissue.Green, .03, .14, OrganFlags.Hidden);
                        for (int i = 0; i < totalLeaves; i++)
                        {
                            double u = i / Math.Max(1.0, totalLeaves - 1.0);
                            double az = angle + i * 2.399963229728653 + b.Range(-.045, .045);
                            var ray = PlantMath.Horizontal(az);
                            double attachT = Math.Clamp(.12 + .86 * u, .05, 1.0);
                            double baseRise = crag ? (.05 + 1.05 * Math.Pow(u, 1.25)) : (.10 + 1.25 * Math.Pow(u, 1.20));
                            double len = r * scale * (crag ? (.46 - .24 * Math.Pow(u, 1.05)) : (.56 - .30 * Math.Pow(u, 1.05))) * b.Range(.92, 1.08);
                            double halfW = r * s.Width * scale * (crag ? .86 : 1.0) * (1.0 - .22 * u);
                            b.AddFlat(center, attachT, ray + Vec3.Up * baseRise, len,
                                halfW, .005, OrganType.Leaf, p.Leaf, 4, .05 + .35 * u, .24);
                        }
                        if (crag && n == 0)
                        {
                            for (int j = 0; j < 8; j++)
                            {
                                var skirt = PlantMath.Horizontal(angle + j * Math.Tau / 8 + b.Range(-.18, .18));
                                b.AddFlat(crown, .45, skirt + Vec3.Down * .07, r * b.Range(.30, .42), r * s.Width * .8 * b.Range(.85, 1.1), .004,
                                    OrganType.Leaf, p.Leaf, 4, .05 + j * .01, .3);
                            }
                        }
                        if (!crag && n == 0)
                        {
                            // Fleshy succulent bracted inflorescence stalk & buds (no hairpin-and-kite sprout).
                            ushort scapeBract = b.AddShape(new OrganShape { Name="sunstone_scape_bract", Type=OrganType.Leaf,
                                SurfaceForm=OrganSurfaceForm.SucculentBlade,
                                WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.1-.4*t)),
                                MidribCurl=.12f, CrossCurl=.04f, Wax=.55f, Thickness=.004f,
                                ColorAdaxial=PlantShapes.Srgb(.48,.50,.36), ColorAbaxial=PlantShapes.Srgb(.74,.38,.24), Roughness=.46f });
                            ushort succBud = b.AddShape(new OrganShape { Name="sunstone_succulent_bud", Type=OrganType.Flower,
                                SurfaceForm=OrganSurfaceForm.Cup, LobeCount=5, LobeDepth=.24f, RimCurl=.10f, ShellThickness=.014f,
                                WidthProfile=PlantShapes.Profile(t => .14+.32*Math.Sin(Math.PI*t*.65)),
                                ColorAdaxial=PlantShapes.Srgb(.88,.54,.30), ColorAbaxial=PlantShapes.Srgb(.72,.34,.22), Roughness=.40f });
                            var lean=PlantMath.Horizontal(angle+.5);
                            int scape = b.AddAxis(node, 1, Vec3.Up+lean*.12, h*.58, lean*.18, r*.012, r*.006,
                                3, Tissue.Green, .35, .25);
                            for (int sb = 0; sb < 4; sb++)
                                b.AddFlat(scape, .22 + sb * .18, PlantMath.Horizontal(angle + sb * 2.39996) * .6 + Vec3.Up * .8, r * .10, r * .045, .003, OrganType.Leaf, scapeBract, 4, .42, .2);
                            for (int k = 0; k < 4; k++)
                            {
                                var ray = PlantMath.Horizontal(angle + k * Math.Tau / 4);
                                int ped = b.AddAxis(scape, .92, ray * .4 + Vec3.Up, r * .04, ray * .02, r * .004, r * .0025,
                                    4, Tissue.Green, .55, .2);
                                b.AddFlat(ped, 1, Vec3.Up + ray * .28, h * .045, r * .032, .001, OrganType.Flower, succBud, 5, .65, .2);
                            }
                        }
                    }
                }
                return true;
            }

            // Compact rosettes repeat at distinct offsets along a concealed substrate connector.
            // blue_sundew retains Order == 2 shoot subtrees compiling at LOD 2 to <= 2000 tris.
            int ramets=s.Id=="blue_sundew" ? 4 : 2;
            b[crown].P1=Vec3.Up*.003;
            int chain=crown;
            ushort sundewBlade=s.Id=="blue_sundew" ? b.AddShape(new OrganShape { Name="blue_sundew_cupped_blade", Type=OrganType.Leaf,
                SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(Math.Sin(Math.PI*t),.55)*(1.05-.25*t), 17),
                MidribCurl=.08f, CrossCurl=.08f, Wax=.30f, Thickness=.0025f,
                ColorAdaxial=PlantShapes.Srgb(.26,.46,.32), ColorAbaxial=PlantShapes.Srgb(.22,.36,.28), Roughness=.35f }) : p.Leaf;
            ushort sundewTrap=s.Id=="blue_sundew" ? b.AddShape(new OrganShape { Name="blue_sundew_curled_trap", Type=OrganType.Leaf,
                SurfaceForm=OrganSurfaceForm.Lamina, WidthProfile=PlantShapes.Profile(t => Math.Pow(t,.45)*Math.Pow(Math.Sin(Math.PI*Math.Pow(t,.72)),.45), 17),
                MidribCurl=.28f, CrossCurl=.22f, Wax=.45f, Thickness=.0015f,
                ColorAdaxial=PlantShapes.Srgb(.46,.16,.24), ColorAbaxial=PlantShapes.Srgb(.22,.38,.28), Roughness=.26f }) : p.Leaf;
            ushort sundewMucilage=s.Id=="blue_sundew" ? b.AddShape(new OrganShape { Name="blue_sundew_mucilage_drop", Type=OrganType.Fruit,
                SurfaceForm=OrganSurfaceForm.Revolved, WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                ColorAdaxial=PlantShapes.Srgb(.45,.88,.96), ColorAbaxial=PlantShapes.Srgb(.35,.74,.88), Roughness=.04f, Transmission=.85f }) : p.Club;
            ushort sundewBlossom=s.Id=="blue_sundew" ? b.AddShape(new OrganShape { Name="blue_sundew_blossom", Type=OrganType.Flower,
                SurfaceForm=OrganSurfaceForm.Star, LobeCount=5, LobeDepth=.55f,
                WidthProfile=PlantShapes.Profile(t => .5*Math.Sin(Math.PI*t)),
                ColorAdaxial=PlantShapes.Srgb(.96,.88,.94), ColorAbaxial=PlantShapes.Srgb(.84,.68,.78), Roughness=.36f }) : (ushort)0;
            for(int n=0;n<ramets;n++)
            {
                double angle=rotation+n*2.399963229728653;
                var outward=PlantMath.Horizontal(angle);
                if(n>0)
                {
                    chain=b.AddAxis(chain,chain==crown ? 0 : 1,outward,r*.21,Vec3.Zero,
                        r*.004,r*.003,1,Tissue.Green,.01,.12,OrganFlags.Hidden);
                    b[chain].P0=new Vec3(b[chain].P0.X,.0015,b[chain].P0.Z);
                    b[chain].P1=new Vec3(b[chain].P0.X+b[chain].T0.X,.0015,b[chain].P0.Z+b[chain].T0.Z);
                }
                int node=n==0 ? crown : b.AddAxis(chain,1,Vec3.Up,.0025,Vec3.Zero,r*.008,r*.006,
                    2,Tissue.Green,.04,.12,OrganFlags.Hidden|OrganFlags.Basal);
                if(s.Id=="blue_sundew")
                {
                    const int basalLeaves=7;
                    for(int i=0;i<basalLeaves;i++)
                    {
                        double a=angle+i*Math.Tau/basalLeaves+b.Range(-.22,.22);
                        var d=PlantMath.Horizontal(a);
                        double leafScale=.75+.35*b.Range(0,1);
                        double rise=b.Range(.04,.18);
                        double len=r*.22*leafScale;
                        b.AddFlat(node,1,d+Vec3.Up*rise,len,r*s.Width*.58*leafScale,.002,OrganType.Leaf,sundewBlade,3,.1+i*.005,.24);
                    }
                    const int trapCount=5;
                    for(int tIdx=0;tIdx<trapCount;tIdx++)
                    {
                        double ta=angle+tIdx*Math.Tau/trapCount+b.Range(-.25,.25);
                        var td=PlantMath.Horizontal(ta);
                        var across=PlantMath.Horizontal(ta+Math.PI/2);
                        double trapLen=r*b.Range(.15,.21);
                        var trapDir=PlantMath.SafeNormal(td*.85+Vec3.Up*b.Range(.25,.55),Vec3.Up);
                        int trapAxis=b.AddAxis(node,1,trapDir,trapLen,Vec3.Up*.05,r*.0020,r*.0010,3,Tissue.Green,.18,.18);
                        b.AddFlat(trapAxis,0,trapDir,trapLen,r*s.Width*.46,.0012,OrganType.Leaf,sundewTrap,3,.18,.22);
                        for(int pair=0;pair<5;pair++) for(int sign=-1;sign<=1;sign+=2)
                        {
                            double along=.32+pair*.14;
                            var reach=PlantMath.SafeNormal(across*sign*1.1+trapDir*.42+Vec3.Up*.38,across*sign);
                            int hair=b.AddAxis(trapAxis,along,reach,r*.042*b.Range(.85,1.15),Vec3.Up*.22,r*.0006,r*.00018,4,Tissue.Bark,.28,.12);
                            b.AddFlat(hair,1,b.TangentAt(hair,1),r*.011,r*.007,.0002,OrganType.Fruit,sundewMucilage,5,.4,.15);
                        }
                    }
                    if(n==0)
                    {
                        double scapeAz=angle+.6;
                        var sHoriz=PlantMath.Horizontal(scapeAz);
                        int scape0=b.AddAxis(node,1,Vec3.Up+sHoriz*.10,h*.95,sHoriz*.18,r*.0024,r*.0018,3,Tissue.Green,.34,.22,OrganFlags.Continuous);
                        b.AddFlat(scape0,.95,PlantMath.SafeNormal(Vec3.Up+sHoriz*.5,Vec3.Up),h*.08,r*.024,.0004,OrganType.Flower,sundewBlossom,4,.56,.18);
                        int prevSeg=scape0;
                        double segLen=h*.24;
                        for(int seg=1;seg<=3;seg++)
                        {
                            double theta0=(seg-1)*(Math.PI*240.0/180.0/3.0);
                            double theta1=seg*(Math.PI*240.0/180.0/3.0);
                            var t0Dir=PlantMath.SafeNormal(Vec3.Up*Math.Cos(theta0)+sHoriz*Math.Sin(theta0),Vec3.Up);
                            var t1Dir=PlantMath.SafeNormal(Vec3.Up*Math.Cos(theta1)+sHoriz*Math.Sin(theta1),sHoriz);
                            double rSeg1=r*(.0018-seg*.00025);
                            int nextSeg=b.AddAxis(prevSeg,1,t0Dir,segLen,Vec3.Zero,b[prevSeg].R1,rSeg1,3,Tissue.Green,.40+seg*.04,.18,OrganFlags.Continuous);
                            b[nextSeg].P0=b[prevSeg].P1;
                            b[nextSeg].R0=b[prevSeg].R1;
                            b[nextSeg].T0=PlantMath.SafeNormal(b[prevSeg].T1,t0Dir)*segLen;
                            b[nextSeg].T1=t1Dir*segLen;
                            b[nextSeg].P1=b[nextSeg].P0+(b[nextSeg].T0+b[nextSeg].T1)*.5;
                            var fDir=PlantMath.SafeNormal(t1Dir*.4+Vec3.Up*.6+PlantMath.Horizontal(scapeAz+seg*1.2)*.4,Vec3.Up);
                            b.AddFlat(nextSeg,.85,fDir,h*.08,r*.024,.0004,OrganType.Flower,sundewBlossom,4,.58+seg*.03,.18);
                            prevSeg=nextSeg;
                        }
                    }
                }
                else
                {
                    int leaves=14;
                    for(int i=0;i<leaves;i++)
                    {
                        double a=angle+i*Math.Tau/leaves+b.Range(-.20,.20);
                        var d=PlantMath.Horizontal(a);
                        b.AddFlat(node,1,d+Vec3.Up*.08,r*.23,r*s.Width*.65,.0006,OrganType.Leaf,p.Leaf,3,.1+i*.005,.24);
                    }
                }
            }
            return true;
        }
    }
}
