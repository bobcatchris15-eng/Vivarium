using System;
using System.Collections.Generic;
using System.Linq;
using Vivarium.Sim.Content;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

/// <summary>Individually authored colony forms. Positions and growth gates are deterministic per plant.</summary>
public static class CryptogamGraphSpecies
{
    // Fungi: dry caps .6-.75, moist/translucent/slimy low; moss .85-.95 (wet/silky lower); lichen .86-.97. Stems/branches slightly drier than caps.
    private static float CryptoRough(string id, string part)
    {
        float cap = id switch
        {
            "ashcomb" => .68f, "barrowbole" => .64f, "bonecup" => .34f, "candlecoral" => .36f, "cradlecup" => .84f, "dewbonnet" => .28f,
            "duskpuff" => .84f, "emberfan_fungus" => .78f, "ghostbonnet" => .28f, "glass_antlers" => .16f, "rain_jelly" => .12f,
            "reekhorn" => .22f, "carrion_bell" => .24f, "starsplit" => .72f,
            "bogglass_moss" => .22f, "capstar_moss" => .84f, "embercup" => .82f, "floodlace_moss" => .28f, "pearl_cushion_moss" => .88f,
            "pinequilt_moss" => .86f, "quillfeather_moss" => .86f, "rustbellow_moss" => .82f, "silkgleam_moss" => .34f, "slickmantle" => .16f,
            "starmoss" => .86f, "stoneknot_moss" => .94f, "velvetweave_moss" => .92f, "wispthread_moss" => .82f,
            "antlerlace_lichen" => .92f, "ashfingers_lichen" => .92f, "hagshair_lichen" => .92f, "moonshell_lichen" => .88f,
            "ruffle_lichen" => .92f, "embercrust_lichen" => .95f, "sunscald_lichen" => .93f, _ => .72f
        };
        bool fungus = id is "ashcomb" or "barrowbole" or "bonecup" or "candlecoral" or "cradlecup" or "dewbonnet" or "duskpuff" or "emberfan_fungus"
            or "ghostbonnet" or "glass_antlers" or "rain_jelly" or "reekhorn" or "carrion_bell" or "starsplit";
        return fungus && part != "_cap" && id != "rain_jelly" ? cap + .08f : cap;
    }

    private enum Form { Cap, Bell, Cup, Shelf, Puff, Coral, Jelly, Star, Feather, Foliose, Crust, Pendant }

    private sealed record Entry(string Id, string Counterpart, string Family, string Silhouette, string Habit, bool Attached,
        Form Form, int Count, double Spread, double Height, double Radius);

    private static readonly Entry[] Entries = {
        new("antlerlace_lichen", "Cladonia rangiferina", "lichen", "fruticose", "Dry branching lichen of open lean ground and stable mineral surfaces.", true, Form.Coral, 18, 0.52, 0.075, 0.13),
        new("ashcomb", "Morchella esculenta", "fungus", "ashcomb", "Spring honeycomb of hardwood shade.", false, Form.Cap, 5, 0.86, 0.16, 0.09),
        new("ashfingers_lichen", "Thamnolia vermicularis", "lichen", "ashfingers_lichen", "Pale branching lichen of dry heath.", true, Form.Coral, 24, 0.42, 0.048, 0.13),
        new("barrowbole", "Boletus edulis", "fungus", "barrowbole", "Stout bolete of rich soil.", false, Form.Cap, 5, 1.05, 0.14, 0.14),
        new("bogglass_moss", "Sphagnum capillifolium", "moss", "capitula", "Water-holding bog moss of saturated nutrient-poor ground.", true, Form.Star, 84, 0.82, 0.055, 0.2),
        new("bonecup", "Peziza vesiculosa", "fungus", "bonecup_fungus", "Wood-decaying cup fungus of damp, shaded litter.", true, Form.Cup, 14, 1.08, 0.075, 0.16),
        new("candlecoral", "Ramaria formosa", "fungus", "candlecoral", "Upright coral fungus of buried wood.", false, Form.Coral, 10, 0.58, 0.11, 0.12),
        new("capstar_moss", "Polytrichum commune", "moss", "capstar_moss", "Star-leaved tall moss ripening gold spore-capsules.", true, Form.Star, 62, 0.82, 0.15, 0.19),
        new("carrion_bell", "Phallus impudicus", "fungus", "carrion_bell", "Short-lived dramatic stinkhorn analogue that erupts from rich litter and rapidly returns to detritus.", false, Form.Bell, 4, 0.72, 0.28, 0.19),
        new("cradlecup", "Crucibulum laeve", "fungus", "cradlecup", "Tiny nest fungus of wet wood.", true, Form.Cup, 11, 0.88, 0.025, 0.06),
        new("dewbonnet", "Mycena galericulata", "fungus", "mushroom_cluster", "Small litter decomposer of humid nutrient-rich ground.", false, Form.Cap, 12, 0.82, 0.07, 0.1),
        new("duskpuff", "Lycoperdon perlatum", "fungus", "duskpuff", "Squat papery spore-puff of rich humus.", false, Form.Puff, 9, 1.05, 0.09, 0.08),
        new("embercrust_lichen", "Rhizocarpon geographicum", "lichen", "crust", "Slow crust-forming pioneer of stable bare mineral surfaces.", true, Form.Crust, 72, 0.68, 0.004, 0.16),
        new("embercup", "Atrichum undulatum", "moss", "embercup_moss", "Cushion moss of damp stone and rotten wood, ripening lit spore cups.", true, Form.Star, 64, 0.68, 0.12, 0.19),
        new("emberfan_fungus", "Trametes versicolor", "fungus", "bracket", "Persistent bracket decomposer of dead wood.", true, Form.Shelf, 9, 0.9, 0.12, 0.14),
        new("floodlace_moss", "Plagiomnium undulatum", "moss", "carpet", "Wet-bank moss of saturated soil just above standing water.", true, Form.Feather, 72, 0.82, 0.032, 0.28),
        new("ghostbonnet", "Mycena chlorophos", "fungus", "mushroom_cluster", "Bioluminescent detritus-feeding fungus of damp, shaded litter.", false, Form.Cap, 14, 0.72, 0.12, 0.1),
        new("glass_antlers", "Xylaria hypoxylon", "fungus", "glass_antlers", "Persistent translucent branching wood fungus.", true, Form.Coral, 9, 0.82, 0.14, 0.24),
        new("hagshair_lichen", "Usnea barbata", "lichen", "hagshair_lichen", "Hanging fruticose lichen of humid air.", true, Form.Pendant, 22, 0.45, 0.085, 0.13),
        new("moonshell_lichen", "Parmelia sulcata", "lichen", "moonshell_lichen", "Pale foliose lichen of shaded bark.", true, Form.Foliose, 28, 0.68, 0.012, 0.13),
        new("pearl_cushion_moss", "Leucobryum glaucum", "moss", "cushion", "Compact mound-forming moss of bright mineral surfaces.", true, Form.Star, 76, 0.58, 0.065, 0.14),
        new("pinequilt_moss", "Pleurozium schreberi", "moss", "pinequilt_moss", "Tufted acid-litter moss of dry needle-fall shade.", true, Form.Feather, 68, 0.68, 0.042, 0.34),
        new("quillfeather_moss", "Hylocomium splendens", "moss", "quillfeather_moss", "Prostrate shade moss whose fronds lie like fallen quills.", true, Form.Feather, 74, 0.85, 0.05, 0.34),
        new("rain_jelly", "Tremella mesenterica", "fungus", "rain_jelly", "Moisture-responsive jelly fungus that swells dramatically after rain and shrinks in dry spells.", true, Form.Jelly, 14, 0.82, 0.08, 0.24),
        new("reekhorn", "Phallus indusiatus", "fungus", "reekhorn", "Tall carrion-scented spike of wet litter.", false, Form.Bell, 5, 0.78, 0.22, 0.09),
        new("ruffle_lichen", "Flavoparmelia caperata", "lichen", "foliose", "Leafy lichen of weathered bark, rock and older surfaces.", true, Form.Foliose, 32, 0.78, 0.012, 0.13),
        new("rustbellow_moss", "Sphagnum magellanicum", "moss", "rustbellow_moss", "Acid-hummock moss of saturated peat.", true, Form.Star, 84, 0.78, 0.055, 0.2),
        new("silkgleam_moss", "Brachythecium rutabulum", "moss", "silkgleam_moss", "Sunlit bank moss with a silken sheen.", true, Form.Feather, 84, 0.72, 0.038, 0.28),
        new("slickmantle", "Pellia epiphylla", "moss", "slickmantle", "Thallose mat of dripping rock and bark.", true, Form.Foliose, 40, 0.78, 0.028, 0.28),
        new("starmoss", "Schistostega pennata", "moss", "carpet", "Bioluminescent low moss cushion for cool, moist ground.", true, Form.Star, 96, 0.68, 0.042, 0.16),
        new("starsplit", "Geastrum triplex", "fungus", "starsplit", "Star-crowned puffball of open soil.", false, Form.Puff, 2, 0.7, 0.06, 0.1),
        new("stoneknot_moss", "Grimmia pulvinata", "moss", "stoneknot_moss", "Drought-hardened pincushion of bare stone.", true, Form.Star, 84, 0.50, 0.032, 0.14),
        new("sunscald_lichen", "Xanthoria parietina", "lichen", "sunscald_lichen", "Radiant crust of sun-baked stone.", true, Form.Crust, 76, 0.76, 0.006, 0.16),
        new("velvetweave_moss", "Hypnum cupressiforme", "moss", "carpet", "Low mat-forming moss of humid soil and old wood.", true, Form.Feather, 92, 0.62, 0.028, 0.34),
        new("wispthread_moss", "Amblystegium serpens", "moss", "wispthread_moss", "Wispy thread moss of wet shaded timber.", true, Form.Feather, 78, 0.58, 0.032, 0.34),
    };

    public static IReadOnlyList<GraphSpeciesInfo> Species { get; } = Array.AsReadOnly(
        Entries.Select(e => new GraphSpeciesInfo(e.Id, e.Family, e.Silhouette, e.Habit, e.Attached)).ToArray());

    public static PlanGenerator? Create(FloraSpeciesDef species)
    {
        var e = Array.Find(Entries, x => x.Id == species.Id);
        return e == null ? null : new Colony(e, species);
    }

    private sealed class Colony : PlanGenerator
    {
        private readonly Entry e;
        private readonly double h, r;
        private readonly double[] primary, secondary;

        public Colony(Entry entry, FloraSpeciesDef species)
        {
            e = entry;
            primary = species.Color;
            secondary = species.Color2;
            h = species.Height > 0 ? species.Height : e.Height;
            r = species.RadiusAtMax > 0 ? species.RadiusAtMax : e.Radius;
        }

        public override string SpeciesId => e.Id;

        protected override void Design(PlanBuilder b)
        {
            bool moss = e.Family == "moss", lichen = e.Family == "lichen";
            bool defaultFungus = e.Family == "fungus" && primary[0] == .3 && primary[1] == .6 && primary[2] == .2;
            var green = defaultFungus ? PlantShapes.Srgb(.66, .49, .34) : PlantShapes.Srgb(primary[0], primary[1], primary[2]);
            var accent = defaultFungus ? PlantShapes.Srgb(.78, .68, .55) : PlantShapes.Srgb(secondary[0], secondary[1], secondary[2]);

            if (e.Id == "ghostbonnet")
            {
                green = PlantShapes.Srgb(.84, .91, .94);
                accent = PlantShapes.Srgb(.74, .84, .89);
            }
            if (e.Id == "duskpuff")
            {
                green = PlantShapes.Srgb(.64, .44, .66);
                accent = PlantShapes.Srgb(.42, .24, .46);
            }
            if (e.Id == "antlerlace_lichen")
            {
                green = PlantShapes.Srgb(.76, .82, .77);
                accent = PlantShapes.Srgb(.52, .58, .54);
            }
            if (e.Id == "ashfingers_lichen")
            {
                green = PlantShapes.Srgb(.84, .84, .79);
                accent = PlantShapes.Srgb(.54, .56, .50);
            }
            if (e.Id == "hagshair_lichen")
            {
                green = PlantShapes.Srgb(.64, .68, .58);
                accent = PlantShapes.Srgb(.48, .52, .44);
            }
            if (e.Id == "moonshell_lichen")
            {
                green = PlantShapes.Srgb(.84, .87, .85);
                accent = PlantShapes.Srgb(.24, .20, .17);
            }
            if (e.Id == "candlecoral")
            {
                green = PlantShapes.Srgb(.90, .82, .64);
                accent = PlantShapes.Srgb(.92, .48, .36);
            }
            if (e.Id == "glass_antlers")
            {
                green = PlantShapes.Srgb(.82, .90, .94);
                accent = PlantShapes.Srgb(.70, .78, .82);
            }
            if (e.Id == "capstar_moss")
            {
                green = PlantShapes.Srgb(.14, .34, .28);
                accent = PlantShapes.Srgb(.88, .72, .28);
            }
            if (e.Id == "embercup")
            {
                green = PlantShapes.Srgb(.24, .44, .16);
                accent = PlantShapes.Srgb(.92, .30, .08);
            }
            if (e.Id == "bogglass_moss")
            {
                green = PlantShapes.Srgb(.42, .64, .38);
                accent = PlantShapes.Srgb(.74, .44, .36);
            }
            if (e.Id == "pearl_cushion_moss")
            {
                green = PlantShapes.Srgb(.62, .76, .66);
                accent = PlantShapes.Srgb(.92, .95, .90);
            }
            if (e.Id == "pinequilt_moss")
            {
                green = PlantShapes.Srgb(.52, .54, .24);
                accent = PlantShapes.Srgb(.38, .36, .16);
            }
            if (e.Id == "quillfeather_moss")
            {
                green = PlantShapes.Srgb(.42, .58, .22);
                accent = PlantShapes.Srgb(.28, .42, .16);
            }
            if (e.Id == "floodlace_moss")
            {
                green = PlantShapes.Srgb(.22, .48, .24);
                accent = PlantShapes.Srgb(.14, .34, .18);
            }
            if (e.Id == "rustbellow_moss")
            {
                green = PlantShapes.Srgb(.58, .34, .18);
                accent = PlantShapes.Srgb(.82, .42, .16);
            }
            if (e.Id == "silkgleam_moss")
            {
                green = PlantShapes.Srgb(.62, .62, .22);
                accent = PlantShapes.Srgb(.44, .46, .16);
            }
            if (e.Id == "stoneknot_moss")
            {
                green = PlantShapes.Srgb(.22, .26, .18);
                accent = PlantShapes.Srgb(.88, .90, .92);
            }
            if (e.Id == "velvetweave_moss")
            {
                green = PlantShapes.Srgb(.24, .38, .14);
                accent = PlantShapes.Srgb(.64, .14, .14);
            }
            if (e.Id == "wispthread_moss")
            {
                green = PlantShapes.Srgb(.48, .58, .22);
                accent = PlantShapes.Srgb(.86, .58, .18);
            }
            if (e.Id == "slickmantle")
            {
                green = PlantShapes.Srgb(.36, .45, .22);
                accent = PlantShapes.Srgb(.22, .29, .14);
            }
            if (e.Id == "sunscald_lichen")
            {
                green = PlantShapes.Srgb(.92, .58, .12);
                accent = PlantShapes.Srgb(.62, .34, .11);
            }
            if (e.Id == "ruffle_lichen")
            {
                green = PlantShapes.Srgb(.74, .82, .76);
                accent = PlantShapes.Srgb(.16, .15, .12);
            }

            Tissue colonyTissue = e.Id is "antlerlace_lichen" or "ashfingers_lichen" or "ghostbonnet" or "glass_antlers"
                    or "barrowbole" or "dewbonnet" or "bonecup" or "ashcomb" or "cradlecup"
                ? Tissue.PaleFungal
                : moss || lichen ? Tissue.Green : Tissue.Fungal;

            ushort Shape(string name, OrganSurfaceForm form, int lobes = 0) => b.AddShape(new OrganShape {
                Name = e.Id + name,
                Type = OrganType.Flower,
                SurfaceForm = form,
                WidthProfile = PlantShapes.Profile(t =>
                    e.Id == "ghostbonnet" && name == "_cap" ? .5 * Math.Pow(Math.Max(0, 1 - Math.Pow(t, 3.2)), .5) :
                    e.Id == "ashcomb" && name == "_cap" ? .08 + .42 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .72))), .62) * (1.0 - .30 * t) :
                    name == "_cap" && e.Id is "reekhorn" or "carrion_bell" ? .5 * Math.Pow(Math.Max(0, 1 - t), .55) * (.72 + .28 * Math.Sin(Math.PI * t)) :
                    name == "_cap" && e.Id == "rustbellow_moss" ? .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .65))), .55) * (1.0 - .35 * t) :
                    name == "_cap" && e.Id == "pearl_cushion_moss" ? .5 * Math.Sqrt(Math.Max(0, Math.Sin(Math.PI * t))) :
                    name == "_cap" && e.Id == "capstar_moss" ? .48 * Math.Pow(Math.Max(0, 1 - t), .65) :
                    name == "_cap" && e.Id == "embercup" ? .5 * Math.Pow(Math.Max(0, 1 - t * t), .42) :
                    name == "_needle" && e.Id == "silkgleam_moss" ? .46 * Math.Pow(Math.Max(0, 1 - t), .70) * Math.Pow(Math.Sin(Math.PI * t), .25) :
                    name == "_needle" && e.Id == "quillfeather_moss" ? .42 * Math.Pow(Math.Max(0, 1 - .7 * t), .55) * Math.Pow(Math.Sin(Math.PI * t), .35) :
                    name == "_needle" && e.Id is "bogglass_moss" or "rustbellow_moss" ? .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .75))), .8) :
                    name == "_blade" && e.Id == "slickmantle" ? .46 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .85))), .45) * (1 + .25 * t) :
                    name == "_blade" && e.Id == "moonshell_lichen" ? .48 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .82))), .45) * (1 + .18 * t) :
                    name == "_blade" && e.Id == "ruffle_lichen" ? .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 1.35))), .55) :
                    name == "_blade" && e.Id == "hagshair_lichen" ? .26 * Math.Pow(Math.Max(0, 1 - .75 * t), .6) :
                    name == "_blade" && e.Id == "sunscald_lichen" ? .38 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .75))), .45) :
                    form switch {
                        OrganSurfaceForm.MushroomCap or OrganSurfaceForm.Shelf => .5 * Math.Sqrt(Math.Max(0, 1 - t * t)),
                        OrganSurfaceForm.Cup when e.Id == "cradlecup" => .11 + .39 * Math.Pow(t, .58),
                        OrganSurfaceForm.Cup when e.Id == "bonecup" => .09 + .41 * Math.Sin(.5 * Math.PI * Math.Pow(t, .72)),
                        OrganSurfaceForm.Cup or OrganSurfaceForm.Trumpet => .12 + .38 * Math.Pow(t, .7),
                        OrganSurfaceForm.Needle => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .4),
                        OrganSurfaceForm.Disc or OrganSurfaceForm.Star => .5 * Math.Sin(Math.PI * t),
                        _ => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .65)
                    }),
                RadialPitDepth = e.Id == "ashcomb" && name == "_cap" ? .14f
                    : e.Id == "cradlecup" && name == "_cap" ? .12f
                    : e.Id is "reekhorn" or "carrion_bell" && name == "_cap" ? .18f : 0,
                RadialLattice = (e.Id == "ashcomb" || e.Id == "carrion_bell") && name == "_cap",
                LobeCount = e.Id == "ghostbonnet" && name == "_cap" ? 14
                    : e.Id == "ashcomb" && name == "_cap" ? 0
                    : e.Id == "carrion_bell" && name == "_cap" ? 5
                    : e.Id == "bonecup" && name == "_cap" ? 8
                    : e.Id == "cradlecup" && name == "_cap" ? 12
                    : e.Id == "barrowbole" && name == "_cap" ? 7
                    : e.Id == "capstar_moss" && name == "_cap" ? 12
                    : e.Id == "embercup" && name == "_cap" ? 9
                    : e.Id == "embercrust_lichen" && name == "_disc" ? 6
                    : name == "_cap" && e.Form is Form.Cap or Form.Bell or Form.Cup or Form.Shelf ? 0 : lobes,
                LobeDepth = e.Id == "ghostbonnet" && name == "_cap" ? .045f
                    : e.Id == "bonecup" && name == "_cap" ? .12f
                    : e.Id == "cradlecup" && name == "_cap" ? .06f
                    : e.Id == "barrowbole" && name == "_cap" ? .065f
                    : e.Id == "capstar_moss" && name == "_cap" ? .30f
                    : e.Id == "embercup" && name == "_cap" ? .12f
                    : e.Id == "carrion_bell" && name == "_cap" ? .08f
                    : e.Id == "embercrust_lichen" && name == "_disc" ? .16f : .10f,
                RimCurl = e.Id == "moonshell_lichen" ? -.22f
                    : e.Id == "capstar_moss" && name == "_cap" ? -.18f
                    : e.Id == "embercup" && name == "_cap" ? .24f
                    : e.Id == "cradlecup" && name == "_cap" ? .32f
                    : e.Form == Form.Cup ? .24f : .10f,
                MidribCurl = e.Id == "starmoss" && name == "_needle" ? .25f
                    : e.Id == "quillfeather_moss" && name == "_needle" ? .68f
                    : e.Id == "silkgleam_moss" && name == "_needle" ? .28f
                    : e.Id == "wispthread_moss" && name == "_needle" ? .65f
                    : e.Id == "moonshell_lichen" && name == "_blade" ? -.18f
                    : e.Id == "ruffle_lichen" && name == "_blade" ? -.24f
                    : e.Id == "rain_jelly" && name == "_cap" ? -.32f
                    : e.Id == "hagshair_lichen" && name == "_blade" ? .45f : 0f,
                CrossCurl = e.Id == "slickmantle" && name == "_blade" ? -.06f
                    : e.Id == "moonshell_lichen" && name == "_blade" ? .32f
                    : e.Id == "sunscald_lichen" && name == "_blade" ? .14f
                    : e.Id == "rain_jelly" && name == "_cap" ? .28f
                    : e.Id == "ruffle_lichen" && name == "_blade" ? .46f : 0f,
                TipNotchDepth = e.Id == "slickmantle" && name == "_blade" ? .22f : 0f,
                Twist = e.Id == "hagshair_lichen" && name == "_blade" ? 1.8f
                    : e.Id == "wispthread_moss" && name == "_needle" ? 1.4f : 0f,
                TwistDepth = e.Id == "hagshair_lichen" && name == "_blade" ? .16f : 1f,
                EdgeWave = e.Id == "rain_jelly" ? .36f
                    : e.Id == "ruffle_lichen" ? .38f
                    : e.Id == "hagshair_lichen" ? .16f
                    : e.Id == "slickmantle" ? .12f
                    : e.Id == "moonshell_lichen" ? .16f
                    : e.Id == "sunscald_lichen" ? .12f
                    : e.Form == Form.Foliose ? .18f : .08f,
                EdgeWaveFreq = e.Id == "rain_jelly" ? 5 : e.Id == "ruffle_lichen" ? 9 : e.Id == "moonshell_lichen" ? 7 : 6,
                ShellThickness = e.Id == "ashcomb" && name == "_cap" ? .028f
                    : e.Id == "carrion_bell" && name == "_cap" ? .032f
                    : e.Id == "cradlecup" && name == "_cap" ? .022f
                    : e.Id == "slickmantle" ? .012f
                    : e.Id == "embercrust_lichen" ? .010f : .015f,
                RadialAsymmetry = e.Id == "ashcomb" && name == "_cap" ? .16f
                    : e.Id == "barrowbole" && name == "_cap" ? .16f
                    : e.Id == "rustbellow_moss" && name == "_cap" ? .30f
                    : name == "_cap" ? e.Form switch {
                        Form.Cup => .14f, Form.Shelf => .16f, Form.Cap => .10f, Form.Bell => .08f,
                        Form.Puff or Form.Jelly => .18f, _ => 0f }
                    : e.Id is "moonshell_lichen" or "embercrust_lichen" ? .22f : 0f,
                ColorAdaxial = e.Id == "reekhorn" && name == "_cap" ? PlantShapes.Srgb(0.32, 0.147, 0.107)
                    : e.Id == "carrion_bell" && name == "_cap" ? PlantShapes.Srgb(.48, .12, .14)
                    : e.Id == "ashcomb" && name == "_cap" ? PlantShapes.Srgb(.76, .70, .58)
                    : e.Id == "cradlecup" && name == "_cap" ? PlantShapes.Srgb(.62, .38, .18)
                    : e.Id == "bonecup" && name == "_cap" ? PlantShapes.Srgb(.88, .84, .78)
                    : e.Id == "capstar_moss" && name == "_cap" ? accent
                    : e.Id == "embercup" && name == "_cap" ? accent
                    : e.Id == "rustbellow_moss" && name == "_cap" ? accent
                    : e.Id == "pearl_cushion_moss" && name == "_cap" ? accent
                    : e.Id == "embercrust_lichen" && name == "_cap" ? PlantShapes.Srgb(.16, .14, .13)
                    : e.Id == "sunscald_lichen" && name == "_cap" ? PlantShapes.Srgb(.54, .24, .06)
                    : e.Id == "ruffle_lichen" && name == "_cap" ? PlantShapes.Srgb(.68, .66, .58)
                    : e.Id == "sunscald_lichen" && name == "_blade" ? green
                    : e.Id == "bogglass_moss" ? green * 1.12
                    : e.Id == "pearl_cushion_moss" ? green * 1.14 + new Vec3(1, 1, 1) * .06
                    : e.Id is "quillfeather_moss" or "silkgleam_moss" ? green * 1.12 : green,
                ColorAbaxial = e.Id == "reekhorn" && name == "_cap" ? PlantShapes.Srgb(0.22, 0.106, 0.074)
                    : e.Id == "carrion_bell" && name == "_cap" ? PlantShapes.Srgb(.32, .08, .09)
                    : e.Id == "ashcomb" && name == "_cap" ? PlantShapes.Srgb(.45, .40, .34)
                    : e.Id == "cradlecup" && name == "_cap" ? PlantShapes.Srgb(.86, .80, .68)
                    : e.Id == "barrowbole" && name == "_cap" ? PlantShapes.Srgb(.86, .81, .64)
                    : e.Id == "dewbonnet" && name == "_cap" ? PlantShapes.Srgb(.78, .76, .70)
                    : e.Id == "bonecup" && name == "_cap" ? PlantShapes.Srgb(.58, .12, .14)
                    : e.Id == "capstar_moss" && name == "_cap" ? PlantShapes.Srgb(.62, .44, .14)
                    : e.Id == "embercup" && name == "_cap" ? PlantShapes.Srgb(.96, .58, .12)
                    : e.Id == "rustbellow_moss" && name == "_cap" ? PlantShapes.Srgb(.52, .22, .08)
                    : e.Id == "pearl_cushion_moss" && name == "_cap" ? PlantShapes.Srgb(.68, .78, .72)
                    : e.Id == "embercrust_lichen" && name == "_cap" ? PlantShapes.Srgb(.12, .11, .10)
                    : e.Id == "sunscald_lichen" && name == "_cap" ? PlantShapes.Srgb(.86, .34, .05)
                    : e.Id == "ruffle_lichen" && name == "_cap" ? PlantShapes.Srgb(.44, .18, .08)
                    : e.Id == "ruffle_lichen" && name == "_blade" ? accent
                    : e.Id == "sunscald_lichen" && name == "_blade" ? PlantShapes.Srgb(.58, .30, .08)
                    : e.Id == "starmoss" ? PlantShapes.Srgb(.38, .18, .10)
                    : e.Id == "pinequilt_moss" ? accent
                    : moss ? green * .55 : accent,
                Roughness = name == "_cap" && e.Id == "pearl_cushion_moss" ? .14f
                    : name == "_cap" && e.Id == "rustbellow_moss" ? .34f
                    : name == "_cap" && e.Id is "capstar_moss" ? .78f
                    : name == "_cap" && e.Id is "embercup" ? .38f
                    : name == "_cap" && e.Id == "bonecup" ? .34f
                    : name == "_cap" && e.Id == "ruffle_lichen" ? .38f
                    : name == "_cap" && e.Id == "cradlecup" ? .86f : CryptoRough(e.Id, name),
                Transmission = e.Id == "rain_jelly" ? .78f
                    : e.Id == "glass_antlers" ? .72f
                    : e.Id == "ghostbonnet" ? .72f
                    : e.Id == "embercup" && name == "_cap" ? .60f
                    : e.Id == "bogglass_moss" ? .52f
                    : e.Id == "floodlace_moss" ? .54f
                    : e.Id == "pearl_cushion_moss" && name == "_cap" ? .48f : .3f
            });

            // Reekhorn lace veil and carrion_bell skirts / volva
            ushort veil = e.Id == "reekhorn" ? b.AddShape(new OrganShape {
                Name = e.Id + "_veil", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .13 + .47 * Math.Pow(t, .55)),
                LobeCount = 9, LobeDepth = .12f, RimCurl = .10f, ShellThickness = .006f,
                RadialLattice = true, ColorAdaxial = PlantShapes.Srgb(.86, .84, .76), ColorAbaxial = PlantShapes.Srgb(.74, .70, .62),
                Roughness = .62f, Transmission = .48f
            }) : (ushort)0;

            ushort skirt = e.Id == "carrion_bell" ? b.AddShape(new OrganShape {
                Name = "carrion_bell_skirt", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .16 + .38 * Math.Pow(t, .62)),
                LobeCount = 11, LobeDepth = .12f, RimCurl = .18f, EdgeWave = .18f, EdgeWaveFreq = 8,
                ColorAdaxial = accent, ColorAbaxial = accent,
                Roughness = .76f, Transmission = .42f
            }) : (ushort)0;
            ushort skirtFold = e.Id == "carrion_bell" ? b.AddShape(new OrganShape {
                Name = "carrion_bell_skirt_fold", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .14 + .32 * Math.Pow(t, .50)),
                LobeCount = 9, LobeDepth = .18f, RimCurl = .24f, EdgeWave = .16f, EdgeWaveFreq = 7,
                ColorAdaxial = accent, ColorAbaxial = accent,
                Roughness = .76f, Transmission = .42f
            }) : (ushort)0;
            ushort carrionGleba = e.Id == "carrion_bell" ? b.AddShape(new OrganShape {
                Name = "carrion_bell_gleba", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, 1 - t), .55) * (.72 + .28 * Math.Sin(Math.PI * t))),
                ColorAdaxial = PlantShapes.Srgb(.18, .22, .09), ColorAbaxial = PlantShapes.Srgb(.12, .14, .06),
                Roughness = .16f, Transmission = .08f
            }) : (ushort)0;
            ushort volva = e.Id is "carrion_bell" or "reekhorn" ? b.AddShape(new OrganShape {
                Name = e.Id + "_volva", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .16 + .32 * Math.Sin(.55 * Math.PI * Math.Pow(t, .7))),
                LobeCount = 4, LobeDepth = .16f, RimCurl = .18f, RadialAsymmetry = .12f,
                ColorAdaxial = PlantShapes.Srgb(.76, .72, .64), ColorAbaxial = PlantShapes.Srgb(.62, .56, .48),
                Roughness = .74f, Transmission = .15f
            }) : (ushort)0;

            // S3: slickmantle & moonshell_lichen now use thin Lamina (not thick Shelf marshmallows/jellybeans)
            ushort blade = Shape("_blade", OrganSurfaceForm.Lamina);
            ushort needle = Shape("_needle", OrganSurfaceForm.Needle);

            // Lenticular obsidian-silver peridiole coins for cradlecup
            ushort egg = e.Id == "cradlecup" ? b.AddShape(new OrganShape {
                Name = "cradlecup_egg", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .45)),
                ColorAdaxial = PlantShapes.Srgb(.14, .15, .18), ColorAbaxial = PlantShapes.Srgb(.38, .40, .44),
                Roughness = .16f, Transmission = .08f
            }) : Shape("_egg", OrganSurfaceForm.Revolved);

            // Ashcomb inner charcoal-ash core
            ushort ashcombCore = e.Id == "ashcomb" ? b.AddShape(new OrganShape {
                Name = "ashcomb_core", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .48 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .72))), .58) * (1.0 - .28 * t)),
                RadialPitDepth = .20f, RadialAsymmetry = .14f,
                ColorAdaxial = PlantShapes.Srgb(.20, .18, .16), ColorAbaxial = PlantShapes.Srgb(.14, .12, .11),
                Roughness = .84f, Transmission = .04f
            }) : (ushort)0;

            // Barrowbole bulbous reticulated bone-cream stipe sleeve
            ushort barrowBulb = e.Id == "barrowbole" ? b.AddShape(new OrganShape {
                Name = "barrowbole_stipe_bulb", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .26 + .24 * Math.Sin(Math.PI * Math.Pow(t, .52))),
                RadialPitDepth = .06f, RadialAsymmetry = .08f,
                ColorAdaxial = PlantShapes.Srgb(.86, .81, .69), ColorAbaxial = PlantShapes.Srgb(.74, .68, .56),
                Roughness = .74f, Transmission = .06f
            }) : (ushort)0;

            // Bonecup mirror-glossy obsidian-wine liquid meniscus disc
            ushort bonecupMeniscus = e.Id == "bonecup" ? b.AddShape(new OrganShape {
                Name = "bonecup_meniscus", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Lamina,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.06, .015, .025), ColorAbaxial = PlantShapes.Srgb(.04, .01, .02),
                Roughness = .03f, Transmission = .08f
            }) : (ushort)0;

            // Dewbonnet non-emissive margin dew-beads & basal mycelial fuzz
            ushort dewBead = e.Id == "dewbonnet" ? b.AddShape(new OrganShape {
                Name = "dewbonnet_dewbead", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.90, .94, .96), ColorAbaxial = PlantShapes.Srgb(.76, .82, .86),
                Roughness = .04f, Transmission = .88f
            }) : (ushort)0;
            ushort dewFuzz = e.Id == "dewbonnet" ? b.AddShape(new OrganShape {
                Name = "dewbonnet_fuzz", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Needle,
                WidthProfile = PlantShapes.Profile(t => .35 * (1 - t)),
                ColorAdaxial = PlantShapes.Srgb(.88, .86, .80), ColorAbaxial = PlantShapes.Srgb(.78, .75, .68),
                Roughness = .84f, Transmission = .35f
            }) : (ushort)0;

            // Candlecoral lower warm-cream & upper translucent rose-amber candelabrum tips
            ushort coralTine = e.Id is "candlecoral" or "glass_antlers" ? b.AddShape(new OrganShape {
                Name = e.Id + "_tine", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .48 * Math.Pow(Math.Max(0, 1 - .78 * t), .55) * Math.Pow(Math.Sin(Math.PI * Math.Min(.92, t + .08)), .22)),
                MidribCurl = e.Id == "candlecoral" ? .44f : .44f, RadialAsymmetry = .08f,
                ColorAdaxial = green, ColorAbaxial = accent,
                Roughness = CryptoRough(e.Id, "_cap"), Transmission = e.Id == "glass_antlers" ? .65f : .42f
            }) : (ushort)0;
            ushort coralTip = e.Id == "candlecoral" ? b.AddShape(new OrganShape {
                Name = "candlecoral_tip", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .44 * Math.Pow(Math.Max(0, 1 - .82 * t), .52) * Math.Pow(Math.Sin(Math.PI * Math.Min(.92, t + .08)), .22)),
                MidribCurl = .58f, RadialAsymmetry = .06f,
                ColorAdaxial = PlantShapes.Srgb(.92, .48, .36), ColorAbaxial = PlantShapes.Srgb(.88, .58, .32),
                Roughness = .32f, Transmission = .58f
            }) : (ushort)0;

            // Ashfingers lichen: cylindrical podetia, toothed pixie-cup goblets, sealing-wax scarlet apothecia beads
            ushort podetia = e.Id == "ashfingers_lichen" ? b.AddShape(new OrganShape {
                Name = "ashfingers_lichen_podetia", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .22 + .26 * Math.Sin(Math.PI * Math.Pow(t, .65))),
                MidribCurl = .24f, RadialAsymmetry = .10f,
                ColorAdaxial = green, ColorAbaxial = accent, Roughness = .92f, Transmission = .10f
            }) : (ushort)0;
            ushort pixieCup = e.Id == "ashfingers_lichen" ? b.AddShape(new OrganShape {
                Name = "ashfingers_pixie_cup", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .14 + .36 * Math.Pow(t, .68)),
                LobeCount = 9, LobeDepth = .24f, RimCurl = .18f, ShellThickness = .018f,
                ColorAdaxial = green, ColorAbaxial = accent, Roughness = .90f, Transmission = .10f
            }) : (ushort)0;
            ushort scarletBead = e.Id == "ashfingers_lichen" ? b.AddShape(new OrganShape {
                Name = "ashfingers_scarlet_bead", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.86, .12, .10), ColorAbaxial = PlantShapes.Srgb(.64, .08, .06),
                Roughness = .38f, Transmission = .12f
            }) : (ushort)0;

            // Antlerlace lichen tiny chestnut apothecium tips
            ushort antlerTip = e.Id == "antlerlace_lichen" ? b.AddShape(new OrganShape {
                Name = "antlerlace_apothecium", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.42, .22, .12), ColorAbaxial = PlantShapes.Srgb(.30, .15, .08),
                Roughness = .58f, Transmission = .06f
            }) : (ushort)0;

            // Hagshair lichen spoke-ringed discoid apothecia
            ushort hagApothecium = e.Id == "hagshair_lichen" ? b.AddShape(new OrganShape {
                Name = "hagshair_apothecium", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .15 + .35 * Math.Pow(t, .55)),
                LobeCount = 12, LobeDepth = .28f, RimCurl = .16f, ShellThickness = .014f,
                ColorAdaxial = PlantShapes.Srgb(.74, .76, .66), ColorAbaxial = PlantShapes.Srgb(.58, .56, .44),
                Roughness = .76f, Transmission = .12f
            }) : (ushort)0;

            // Bryophyte specialized sporophyte / gemma shapes
            ushort bogCapsule = e.Id == "bogglass_moss" ? b.AddShape(new OrganShape {
                Name = "bogglass_capsule", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.34, .16, .08), ColorAbaxial = PlantShapes.Srgb(.22, .10, .05),
                Roughness = .24f, Transmission = .10f
            }) : (ushort)0;
            ushort bogCrown = e.Id == "bogglass_moss" ? b.AddShape(new OrganShape {
                Name = "bogglass_crown_needle", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Needle,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, .75))), .75)),
                ColorAdaxial = accent, ColorAbaxial = green * .72,
                Roughness = .22f, Transmission = .52f
            }) : (ushort)0;
            ushort capBox = e.Id == "capstar_moss" ? b.AddShape(new OrganShape {
                Name = "capstar_box", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                WidthProfile = PlantShapes.Profile(t => .18 + .32 * Math.Pow(t, .6)),
                LobeCount = 4, LobeDepth = .22f, RimCurl = .10f,
                ColorAdaxial = PlantShapes.Srgb(.68, .48, .18), ColorAbaxial = PlantShapes.Srgb(.48, .32, .12),
                Roughness = .54f, Transmission = .10f
            }) : (ushort)0;
            ushort emberUrn = e.Id == "embercup" ? b.AddShape(new OrganShape {
                Name = "embercup_urn", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .42 * Math.Sin(Math.PI * t)),
                ColorAdaxial = PlantShapes.Srgb(.78, .58, .14), ColorAbaxial = PlantShapes.Srgb(.58, .40, .10),
                Roughness = .36f, Transmission = .20f
            }) : (ushort)0;
            ushort slickGemma = e.Id == "slickmantle" ? b.AddShape(new OrganShape {
                Name = "slickmantle_gemma", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Lamina,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = PlantShapes.Srgb(.22, .62, .24), ColorAbaxial = PlantShapes.Srgb(.16, .46, .18),
                Roughness = .16f, Transmission = .40f
            }) : (ushort)0;
            ushort slickUmbrella = e.Id == "slickmantle" ? b.AddShape(new OrganShape {
                Name = "slickmantle_umbrella", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.MushroomCap,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - t * t))),
                LobeCount = 7, LobeDepth = .32f, RimCurl = -.12f,
                ColorAdaxial = PlantShapes.Srgb(.38, .54, .22), ColorAbaxial = PlantShapes.Srgb(.24, .36, .16),
                Roughness = .22f, Transmission = .35f
            }) : (ushort)0;
            ushort stoneHair = e.Id == "stoneknot_moss" ? b.AddShape(new OrganShape {
                Name = "stoneknot_hairpoint", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Needle,
                WidthProfile = PlantShapes.Profile(t => .35 * (1 - .8 * t)),
                ColorAdaxial = accent, ColorAbaxial = PlantShapes.Srgb(.72, .74, .76),
                Roughness = .55f, Transmission = .35f
            }) : (ushort)0;
            ushort velvetCapsule = e.Id == "velvetweave_moss" ? b.AddShape(new OrganShape {
                Name = "velvetweave_capsule", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .48 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 1.4))), .65)),
                ColorAdaxial = accent, ColorAbaxial = PlantShapes.Srgb(.42, .08, .08),
                Roughness = .16f, Transmission = .42f
            }) : (ushort)0;
            ushort wispGemma = e.Id == "wispthread_moss" ? b.AddShape(new OrganShape {
                Name = "wispthread_gemma", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                ColorAdaxial = accent, ColorAbaxial = PlantShapes.Srgb(.64, .40, .12),
                Roughness = .18f, Transmission = .45f
            }) : (ushort)0;

            // Crustose lichen plates (sunscald burnt-sienna/ochre, embercrust angular sulfur-gold/rust)
            ushort crustPlate = e.Id is "embercrust_lichen" or "sunscald_lichen" ? b.AddShape(new OrganShape {
                Name = e.Id + "_plate", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Disc,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sin(Math.PI * t)),
                LobeCount = 6, LobeDepth = .16f, ShellThickness = .012f, RadialAsymmetry = .24f,
                ColorAdaxial = e.Id == "sunscald_lichen" ? PlantShapes.Srgb(.62, .34, .11) : PlantShapes.Srgb(.84, .76, .22),
                ColorAbaxial = e.Id == "sunscald_lichen" ? PlantShapes.Srgb(.38, .20, .07) : PlantShapes.Srgb(.44, .36, .10),
                Roughness = .95f, Transmission = .05f
            }) : (ushort)0;
            ushort emberRustPlate = e.Id == "embercrust_lichen" ? b.AddShape(new OrganShape {
                Name = "embercrust_rust_plate", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Disc,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sin(Math.PI * t)),
                LobeCount = 5, LobeDepth = .18f, ShellThickness = .012f, RadialAsymmetry = .26f,
                ColorAdaxial = PlantShapes.Srgb(.80, .46, .14), ColorAbaxial = PlantShapes.Srgb(.42, .22, .06),
                Roughness = .95f, Transmission = .05f
            }) : (ushort)0;
            ushort emberProthallus = e.Id == "embercrust_lichen" ? b.AddShape(new OrganShape {
                Name = "embercrust_prothallus", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Disc,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sin(Math.PI * t)),
                LobeCount = 7, LobeDepth = .12f, ShellThickness = .006f, RadialAsymmetry = .20f,
                ColorAdaxial = PlantShapes.Srgb(.12, .12, .13), ColorAbaxial = PlantShapes.Srgb(.08, .08, .09),
                Roughness = .96f, Transmission = .02f
            }) : (ushort)0;

            ushort ruffleCrevice = e.Id == "ruffle_lichen" ? b.AddShape(new OrganShape {
                Name = "ruffle_lichen_crevice", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Lamina,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 1.35))), .55)),
                MidribCurl = -.18f, CrossCurl = .48f, EdgeWave = .38f, EdgeWaveFreq = 9,
                ColorAdaxial = PlantShapes.Srgb(.36, .42, .38), ColorAbaxial = PlantShapes.Srgb(.14, .13, .10),
                Roughness = .94f, Transmission = .08f
            }) : (ushort)0;

            ushort cap = Shape("_cap", e.Form switch {
                Form.Cap => e.Id == "ashcomb" ? OrganSurfaceForm.Cup : OrganSurfaceForm.MushroomCap,
                Form.Bell => OrganSurfaceForm.MushroomCap,
                Form.Cup => OrganSurfaceForm.Cup,
                Form.Shelf => OrganSurfaceForm.Shelf,
                Form.Puff => OrganSurfaceForm.Revolved,
                Form.Jelly => OrganSurfaceForm.Lamina,
                Form.Star when e.Id is "capstar_moss" or "embercup" => OrganSurfaceForm.MushroomCap,
                Form.Star when e.Id is "rustbellow_moss" or "pearl_cushion_moss" => OrganSurfaceForm.Revolved,
                Form.Crust or Form.Foliose => OrganSurfaceForm.Cup,
                _ => OrganSurfaceForm.Lamina
            }, e.Form == Form.Jelly ? 7 : 5);

            ushort capYoung = e.Id == "barrowbole" ? b.AddShape(new OrganShape {
                Name = "barrowbole_cap_young", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.MushroomCap,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, 1 - Math.Pow(t, 1.55)), .58)),
                RadialAsymmetry = .12f, RimCurl = .08f, Roughness = .42f, Transmission = .25f,
                ColorAdaxial = green, ColorAbaxial = PlantShapes.Srgb(.86, .81, .64)
            }) : cap;

            ushort capOpen = e.Id == "dewbonnet" ? b.AddShape(new OrganShape {
                Name = "dewbonnet_cap_open", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.MushroomCap,
                WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(t, 2.6))) * (.94 + .12 * Math.Pow(t, 3))),
                LobeCount = 9, LobeDepth = .07f, RadialAsymmetry = .10f, RimCurl = .16f,
                Roughness = .28f, Transmission = .42f, ColorAdaxial = green, ColorAbaxial = PlantShapes.Srgb(.78, .76, .70)
            }) : cap;

            int root = b.AddAxis(-1, 0, Vec3.Up, Math.Max(.001, h * .025), Vec3.Zero,
                Math.Max(.0003, r * .018), Math.Max(.0002, r * .014), 0, colonyTissue, 0, e.Family == "fungus" ? .04 : .1, OrganFlags.Hidden);
            double phase = b.Range(0, Math.Tau);

            if (e.Id == "duskpuff")
            {
                // Textured warm bone-ivory mycelial basal pad (S1).
                ushort padShape = b.AddShape(new OrganShape {
                    Name = "duskpuff_mycelial_pad", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Shelf,
                    WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .45)),
                    RadialAsymmetry = .18f, ColorAdaxial = PlantShapes.Srgb(.84, .80, .72), ColorAbaxial = PlantShapes.Srgb(.62, .58, .50),
                    Roughness = .88f, Transmission = .04f
                });
                ushort craterShape = b.AddShape(new OrganShape {
                    Name = "duskpuff_crater", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                    WidthProfile = PlantShapes.Profile(t => .18 + .32 * Math.Pow(t, .6)),
                    LobeCount = 7, LobeDepth = .45f, RimCurl = .24f,
                    ColorAdaxial = PlantShapes.Srgb(.44, .25, .48), ColorAbaxial = PlantShapes.Srgb(.22, .14, .26),
                    Roughness = .86f, Transmission = .04f
                });
                for (int p = 0; p < 3; p++)
                {
                    var pa = PlantMath.Horizontal(phase + p * 2.1 + b.Range(-.3, .3));
                    int pAxis = b.AddAxis(root, .2, pa, Math.Max(.001, r * .18), Vec3.Zero, .0002, .0001, 1, Tissue.PaleFungal, .01, .08, OrganFlags.Hidden);
                    b.AddFlat(pAxis, .95, pa + Vec3.Up * .06, r * b.Range(.32, .48), r * b.Range(.24, .34), .0002, OrganType.Flower, padShape, 2, .04, .18);
                }
                var placedPuffs = new List<(Vec3 Pos, double Rad)>(9);
                for (int i = 0; i < 9; i++)
                {
                    double a = phase + i * 2.399963229728653 + b.Range(-.22, .22);
                    var radial = PlantMath.Horizontal(a);
                    var tangent = PlantMath.Horizontal(a + Math.PI / 2);
                    bool young = i % 3 == 2;
                    double distance = i == 0 ? 0 : r * (i % 3 == 0 ? b.Range(.46, .70) : b.Range(.76, 1.14));
                    double shoulder = b.Range(-.06, .08), shade = b.Range(.88, 1.12);
                    float asym = (float)b.Range(.12, .25);
                    double width = r * (young ? b.Range(.10, .17) : b.Range(.22, .34));
                    double height = h * (young ? b.Range(.22, .42) : b.Range(.48, .92));
                    var pos = radial * distance;
                    for (int iter = 0; iter < 16; iter++)
                    {
                        bool moved = false;
                        for (int prev = 0; prev < placedPuffs.Count; prev++)
                        {
                            var delta = pos - placedPuffs[prev].Pos;
                            double minDist = (width + placedPuffs[prev].Rad) * 1.12;
                            double dist = delta.Length;
                            if (dist < minDist)
                            {
                                var pushDir = dist > 1e-6 ? delta / dist : PlantMath.Horizontal(a + prev * 1.1);
                                pos += pushDir * (minDist - dist);
                                moved = true;
                            }
                        }
                        if (!moved) break;
                    }
                    placedPuffs.Add((pos, width));
                    distance = pos.Length;
                    if (distance > 1e-6) radial = pos / distance;
                    int anchor = b.AddAxis(root, .2, radial, Math.Max(.001, distance), Vec3.Zero,
                        .0002, .0001, 1, Tissue.PaleFungal, .01, .1, OrganFlags.Hidden);
                    ushort puff = b.AddShape(new OrganShape {
                        Name = "duskpuff_body_" + i, Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                        WidthProfile = PlantShapes.Profile(t =>
                            (.22 + .30 * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, .72)), .65)) *
                            (1 + shoulder * Math.Sin(Math.PI * t) * Math.Sin(3 * Math.PI * t)) +
                            (t > .88 ? .05 * Math.Sin((t - .88) / .12 * Math.PI) : 0)),
                        RadialPitDepth = .16f, LobeCount = 9, LobeDepth = .06f,
                        RadialAsymmetry = asym, RimCurl = 0, Roughness = .84f, Transmission = .06f,
                        ColorAdaxial = green * shade, ColorAbaxial = accent
                    });
                    var bodyDir = PlantMath.SafeNormal(Vec3.Up + radial * b.Range(-.22, .22) + tangent * b.Range(-.16, .16), Vec3.Up);
                    int bodyIdx = b.AddFlat(anchor, .95, bodyDir, height, width,
                        .0003, OrganType.Flower, puff, 2, .10 + i * .018, .32);
                    b[bodyIdx].P0 = new Vec3(pos.X, 0, pos.Z);
                    b[bodyIdx].P1 = b[bodyIdx].P0 + b[bodyIdx].T0 * height;
                    if (!young)
                    {
                        int crIdx = b.AddFlat(anchor, .96, bodyDir, height * .16, width * .32,
                            .0002, OrganType.Flower, craterShape, 3, .22 + i * .018, .24);
                        b[crIdx].P0 = b[bodyIdx].P0 + b[bodyIdx].T0 * (height * .86);
                        b[crIdx].P1 = b[crIdx].P0 + b[crIdx].T0 * (height * .16);
                    }
                }
                return;
            }

            if (e.Id == "emberfan_fungus")
            {
                // Concentric velvety rust-to-saffron-gold margin bands + pale cream porous undersides.
                for (int i = 0; i < 9; i++)
                {
                    double y = h * (.02 + .085 * i + b.Range(-.022, .028)), x = r * b.Range(-.22, .22);
                    int rise = b.AddAxis(root, 0, Vec3.Up, Math.Max(.001, y), Vec3.Zero,
                        .0002, .0001, 1, Tissue.Fungal, .02, .12, OrganFlags.Hidden);
                    int anchor = b.AddAxis(rise, 1, x < 0 ? -Vec3.Right : Vec3.Right,
                        Math.Max(.001, Math.Abs(x)), Vec3.Zero, .0001, .00008, 2, Tissue.Fungal,
                        .03, .1, OrganFlags.Hidden);
                    bool small = i % 3 == 2;
                    Vec3 bandTone = i % 2 == 0
                        ? PlantShapes.Srgb(.70, .24, .10) * b.Range(.90, 1.08)
                        : PlantShapes.Srgb(.90, .52, .14) * b.Range(.92, 1.08);
                    ushort fan = b.AddShape(new OrganShape {
                        Name = "emberfan_bracket_" + i, Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Shelf,
                        WidthProfile = PlantShapes.Profile(t => .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .42)),
                        LobeCount = 0, RadialAsymmetry = (float)b.Range(.12, .26),
                        ColorAdaxial = bandTone, ColorAbaxial = PlantShapes.Srgb(.95, .88, .66),
                        Roughness = .78f, Transmission = .06f, ShellThickness = .024f
                    });
                    double bearing = b.Range(-.44, .44);
                    double lenScale = small ? b.Range(.35, .58) : b.Range(.55, 1.12);
                    double widScale = small ? b.Range(.28, .48) : b.Range(.40, .88);
                    b.AddFlat(anchor, .98, Vec3.Forward * Math.Cos(bearing) + Vec3.Right * Math.Sin(bearing), r * lenScale,
                        r * widScale, .0004, OrganType.Flower, fan, 3, .10 + i * .030, .27);
                }
                return;
            }

            if (e.Id == "starsplit")
            {
                // 7 thick recurved fleshy tan star-rays arched downward onto soil lifting a plump,
                // exposed papery-ash endoperidium puff-sac crowned by a fringed conical peristome mouth.
                ushort rayShape = b.AddShape(new OrganShape {
                    Name = "starsplit_ray", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.SucculentBlade,
                    WidthProfile = PlantShapes.Profile(t => .48 * Math.Sin(Math.PI * Math.Pow(t, .62)) * (1.0 - .22 * t)),
                    MidribCurl = -1.15f, CrossCurl = .24f,
                    ColorAdaxial = PlantShapes.Srgb(.76, .64, .50), ColorAbaxial = PlantShapes.Srgb(.48, .28, .18),
                    Roughness = .72f, Transmission = .05f
                });
                ushort collarShape = b.AddShape(new OrganShape {
                    Name = "starsplit_collar", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .32 + .18 * Math.Sin(Math.PI * Math.Pow(t, .6))),
                    RadialAsymmetry = .14f, ColorAdaxial = PlantShapes.Srgb(.62, .48, .36), ColorAbaxial = PlantShapes.Srgb(.44, .32, .22),
                    Roughness = .76f, Transmission = .04f
                });
                ushort sac = b.AddShape(new OrganShape {
                    Name = "starsplit_spore_sac", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .5 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2)))),
                    RadialAsymmetry = .08f, ColorAdaxial = PlantShapes.Srgb(.78, .75, .70), ColorAbaxial = PlantShapes.Srgb(.52, .48, .44),
                    Roughness = .82f, Transmission = .04f
                });
                ushort peristome = b.AddShape(new OrganShape {
                    Name = "starsplit_peristome", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Cup,
                    WidthProfile = PlantShapes.Profile(t => .44 * (1 - .75 * t)),
                    LobeCount = 14, LobeDepth = .35f, RimCurl = .14f,
                    ColorAdaxial = PlantShapes.Srgb(.68, .64, .58), ColorAbaxial = PlantShapes.Srgb(.34, .30, .26),
                    Roughness = .84f, Transmission = .04f
                });
                ushort bud = b.AddShape(new OrganShape {
                    Name = "starsplit_bud", Type = OrganType.Flower, SurfaceForm = OrganSurfaceForm.Revolved,
                    WidthProfile = PlantShapes.Profile(t => .48 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1, 2))) * (1 - .15 * t)),
                    RadialAsymmetry = .12f, ColorAdaxial = PlantShapes.Srgb(.78, .75, .69), ColorAbaxial = PlantShapes.Srgb(.58, .54, .48),
                    Roughness = .76f, Transmission = .04f
                });

                int collarIdx = b.AddFlat(root, 0, Vec3.Up, h * .24, r * .28, .0003, OrganType.Flower, collarShape, 1, .02, .22);
                b[collarIdx].P0 = new Vec3(0, 0.001, 0);
                b[collarIdx].P1 = b[collarIdx].P0 + Vec3.Up * (h * .24);

                const int rayCount = 7;
                for (int k = 0; k < rayCount; k++)
                {
                    double a = phase + k * Math.Tau / rayCount + b.Range(-.14, .14);
                    var rDir = PlantMath.Horizontal(a);
                    var launch = PlantMath.SafeNormal(rDir * .92 + Vec3.Up * .38, Vec3.Up);
                    double rLen = r * b.Range(.68, .86);
                    int rayIdx = b.AddFlat(root, 0, launch, rLen, r * b.Range(.16, .22), .0003, OrganType.Flower, rayShape, 1, .04 + k * .01, .28);
                    b[rayIdx].P0 = rDir * (r * .14) + Vec3.Up * (h * .16);
                    b[rayIdx].P1 = b[rayIdx].P0 + b[rayIdx].T0 * rLen;
                }

                // Plump exposed papery-ash endoperidium puff-sac rising cleanly above the star collar.
                int sacFlat = b.AddFlat(root, 0, Vec3.Up, h * .95, r * .36, .0003, OrganType.Flower, sac, 1, .10, .28);
                b[sacFlat].P0 = new Vec3(0, h * .16, 0);
                b[sacFlat].P1 = b[sacFlat].P0 + Vec3.Up * (h * .95);

                // Fringed conical peristome mouth at the puff-sac apex.
                int periFlat = b.AddFlat(root, 0, Vec3.Up, h * .16, r * .13, .0002, OrganType.Flower, peristome, 2, .22, .20);
                b[periFlat].P0 = new Vec3(0, h * 1.04, 0);
                b[periFlat].P1 = b[periFlat].P0 + Vec3.Up * (h * .16);

                // 2 smaller satellite buds on grounded pale mycelial anchors.
                for (int k = 0; k < 2; k++)
                {
                    var bDir = PlantMath.Horizontal(phase + 1.8 + k * 2.5);
                    double dist = r * (.84 + .18 * k);
                    int bAnchor = b.AddAxis(root, .2, bDir, dist, Vec3.Zero, .0002, .0001, 1, Tissue.PaleFungal, .04, .1, OrganFlags.Hidden);
                    int bFlat = b.AddFlat(bAnchor, .95, PlantMath.SafeNormal(Vec3.Up + bDir * .10, Vec3.Up), h * (.46 + .16 * k), r * (.24 + .06 * k), .0002, OrganType.Flower, bud, 2, .16 + k * .06, .26);
                    b[bFlat].P0 = bDir * dist;
                    b[bFlat].P1 = b[bFlat].P0 + b[bFlat].T0 * (h * (.46 + .16 * k));
                }
                return;
            }

            if (e.Id == "hagshair_lichen")
            {
                // S3: Arched weathered deadwood bark snag (y = 0.14..0.20 m) with 22 pendulous,
                // dichotomously forked pale grey-sage Usnea beard strands draping downward + eyelash apothecia.
                double snagH = Math.Max(h * 1.85, 0.18);
                int snagBase = b.AddAxis(root, .5, PlantMath.SafeNormal(Vec3.Up * .96 + PlantMath.Horizontal(phase) * .24, Vec3.Up),
                    snagH * .76, PlantMath.Horizontal(phase) * .28, r * .095, r * .065, 1, Tissue.Bark, .02, .16,
                    OrganFlags.Basal | OrganFlags.Continuous);
                int snagArch = b.AddAxis(snagBase, 1, b.TangentAt(snagBase, 1), snagH * .72,
                    PlantMath.Horizontal(phase) * .72 - Vec3.Up * .22, r * .065, r * .032, 1, Tissue.Bark, .08, .18,
                    OrganFlags.Basal | OrganFlags.Continuous);
                b[snagBase].AxisGnarling = .35f;
                b[snagArch].AxisGnarling = .35f;
                {
                    var prev = b[snagBase]; var cur = b[snagArch];
                    double len = cur.T0.Length;
                    cur.P0 = prev.P1; cur.R0 = prev.R1;
                    cur.T0 = PlantMath.SafeNormal(prev.T1, Vec3.Up) * len;
                    cur.P1 = cur.P0 + (cur.T0 + cur.T1) * .5;
                }
                for (int i = 0; i < e.Count; i++)
                {
                    bool onArch = i >= 4;
                    int host = onArch ? snagArch : snagBase;
                    double t = onArch ? .08 + .86 * (i - 4) / Math.Max(1.0, e.Count - 5) : .78 + .20 * i / 3.0;
                    double az = phase + i * 2.399963229728653;
                    var outDir = PlantMath.Horizontal(az);
                    int bundle = b.AddAxis(host, t, outDir * .20 + Vec3.Down * .96, Math.Max(.004, snagH * .03), Vec3.Zero,
                        .0004, .00025, 2, Tissue.PaleFungal, .14 + i * .005, .14, OrganFlags.Hidden);
                    for (int j = 0; j < 3; j++)
                    {
                        var strandDir = PlantMath.SafeNormal(Vec3.Down + PlantMath.Horizontal(az + j * 1.9 + b.Range(-.35, .35)) * b.Range(.06, .22), Vec3.Down);
                        double sLen = snagH * b.Range(.34, .56) * (j == 0 ? 1.0 : .78);
                        b.AddFlat(bundle, .3 + j * .25, strandDir, sLen, Math.Max(.0010, sLen * .036), .00014,
                            OrganType.Flower, blade, 3, .18 + i * .006, .24);
                    }
                    if (i % 3 == 0)
                    {
                        var discDir = PlantMath.SafeNormal(Vec3.Down * .75 + outDir * .65, Vec3.Down);
                        b.AddFlat(bundle, .92, discDir, r * .045, r * .058, .00014, OrganType.Flower, hagApothecium, 3, .28, .20);
                    }
                }
                AddCryptogamColonyUnderstory(b, root, Tissue.Bark, phase, green, accent, needle);
                return;
            }

            // Shared irregular mycelial cushion at the base of coral fungi (S1 warm bone-ivory, low & subtle for glass_antlers).
            if (e.Id is "candlecoral" or "glass_antlers")
            {
                bool isGlass = e.Id == "glass_antlers";
                for (int c = 0; c < 3; c++)
                {
                    var ca = PlantMath.Horizontal(phase + c * 2.1 + b.Range(-.3, .3));
                    int caAxis = b.AddAxis(root, .2, ca, Math.Max(.001, r * (isGlass ? .10 : .14)), Vec3.Zero, .0002, .0001, 1, Tissue.PaleFungal, .02, .08, OrganFlags.Hidden);
                    b.AddFlat(caAxis, .95, Vec3.Up + ca * .15, h * (isGlass ? .025 : b.Range(.06, .10)), r * (isGlass ? .11 : b.Range(.12, .18)), .0002, OrganType.Flower, egg, 2, .06, .18);
                }
            }

            var placedFungi = new List<(Vec3 Pos, double Rad)>(e.Count);
            double flowAngle = phase + .35;
            for (int i = 0; i < e.Count; i++)
            {
                double az = phase + i * 2.399963229728653 + b.Range(-.22, .22) + .22 * Math.Sin(i * 1.71 + phase);
                var radial = PlantMath.Horizontal(az);
                double distance = r * e.Spread * Math.Sqrt((i + .5) / e.Count) * b.Range(.82, 1.02) * (1 + .12 * Math.Sin(i * 2.37 + phase * .6));
                if (e.Id == "barrowbole" && i > 0) distance = Math.Max(distance, r * .46);
                if (e.Id is "pearl_cushion_moss" or "stoneknot_moss" or "velvetweave_moss" or "rustbellow_moss")
                    distance = r * e.Spread * Math.Sqrt((i + .5) / e.Count) * b.Range(.86, 1.00);
                else if (moss || lichen)
                    distance *= .86 + .14 * Math.Cos(2 * (az - phase)) + .08 * Math.Sin(3 * (az - phase) + .8);

                double variation = e.Id == "ghostbonnet" && i % 5 == 0 ? b.Range(.38, .58) : b.Range(.72, 1.15);
                variation *= 1 + .18 * Math.Sin(i * 1.91 + phase);
                if (e.Id == "barrowbole") variation *= i < 2 ? b.Range(.48, .70) : b.Range(.88, 1.18);
                if (e.Id == "ashcomb") variation *= i == 0 ? .45 : .68 + .13 * i;
                else if (e.Id == "reekhorn") variation *= i == 0 ? .48 : .66 + .14 * i;
                else if (e.Id == "carrion_bell") variation *= i == 0 ? .52 : .78 + .12 * i;
                else if (e.Id == "dewbonnet") variation *= .52 + .13 * (i % 5);
                else if (e.Id is "bonecup" or "cradlecup") variation *= i % 4 == 0 ? b.Range(.45, .65) : b.Range(.78, 1.24);
                else if (e.Id is "candlecoral" or "glass_antlers") variation *= i % 3 == 0 ? b.Range(.45, .68) : b.Range(.78, 1.28);
                else if (e.Id == "rain_jelly") variation *= i % 3 == 0 ? b.Range(.48, .72) : b.Range(.80, 1.25);

                if (e.Id is "ashcomb" or "barrowbole" or "bonecup" or "cradlecup" or "dewbonnet" or "duskpuff" or "reekhorn")
                {
                    double myRad = e.Id switch {
                        "ashcomb" => r * .25 * variation,
                        "barrowbole" => r * .36 * variation,
                        "bonecup" => r * .185 * variation,
                        "cradlecup" => r * .165 * variation,
                        "dewbonnet" => r * .195 * variation,
                        "duskpuff" => r * .36 * variation,
                        "reekhorn" => r * .26 * variation,
                        _ => 0,
                    };
                    var pos = radial * distance;
                    for (int iter = 0; iter < 12; iter++)
                    {
                        bool moved = false;
                        for (int prev = 0; prev < placedFungi.Count; prev++)
                        {
                            var delta = pos - placedFungi[prev].Pos;
                            double minDist = (myRad + placedFungi[prev].Rad) * 1.12;
                            double dist = delta.Length;
                            if (dist < minDist)
                            {
                                var pushDir = dist > 1e-6 ? delta / dist : PlantMath.Horizontal(az + prev * 1.1);
                                pos += pushDir * (minDist - dist);
                                moved = true;
                            }
                        }
                        if (!moved) break;
                    }
                    distance = Math.Max(.001, pos.Length);
                    if (distance > 1e-6)
                    {
                        radial = pos / distance;
                        az = Math.Atan2(radial.Z, radial.X);
                    }
                    placedFungi.Add((pos, myRad));
                }

                int runner = b.AddAxis(root, .8, radial + Vec3.Up * (e.Id == "embercrust_lichen" ? .001 : .025), Math.Max(.001, distance), Vec3.Zero,
                    Math.Max(.00015, r * .009), Math.Max(.0001, r * .006), 1, colonyTissue, .03, e.Family == "fungus" ? .08 : .24, OrganFlags.Hidden);

                double normDist = Math.Clamp(distance / Math.Max(.001, r * e.Spread), 0, 1);
                if (e.Id == "pearl_cushion_moss")
                    variation *= 1.40 - .85 * Math.Pow(normDist, 1.6);
                else if (e.Id == "stoneknot_moss")
                    variation *= (.68 + .32 * Math.Sin(az * 3 + phase)) * (1.25 - .65 * Math.Pow(normDist, 1.5));
                else if (moss)
                    variation *= 1.28 - .55 * normDist;

                var tangent = PlantMath.Horizontal(az + Math.PI / 2);
                double lean = b.Range(-.24, .24);
                var dir = e.Id == "pearl_cushion_moss" ? Vec3.Up + radial * (.08 + .55 * normDist) + tangent * (lean * .5)
                    : e.Id == "quillfeather_moss" ? Vec3.Up * .38 + radial * .92 + tangent * lean
                    : e.Id == "floodlace_moss" ? PlantMath.Horizontal(flowAngle + b.Range(-.25, .25)) * 1.45 + Vec3.Up * .18
                    : e.Id == "pinequilt_moss" ? radial * .88 + Vec3.Up * .48 + tangent * lean
                    : e.Id == "silkgleam_moss" ? PlantMath.Horizontal(phase + .25 * Math.Sin(az * 2) + b.Range(-.20, .20)) * 1.40 + Vec3.Up * .26
                    : e.Id == "embercup" ? Vec3.Up * .72 + radial * .55 + tangent * lean
                    : e.Id == "capstar_moss" ? Vec3.Up + radial * .14 + tangent * (lean * .5)
                    : Vec3.Up + radial * (e.Form == Form.Feather ? 1.5 : .18) + tangent * lean;

                double shootHeight = h * variation * (e.Form switch {
                    Form.Star when e.Id == "embercup" => .32,
                    Form.Star when e.Id == "capstar_moss" => .72,
                    Form.Star when e.Id == "rustbellow_moss" => .52,
                    Form.Star when e.Id == "starmoss" => .48,
                    Form.Star when e.Id == "stoneknot_moss" => .65,
                    Form.Feather when e.Id == "quillfeather_moss" => .72,
                    Form.Feather => .65,
                    Form.Cup => e.Id == "cradlecup" ? .025 : e.Id == "bonecup" ? .035 : .12,
                    Form.Shelf => .22,
                    Form.Puff => .025,
                    Form.Jelly => .020,
                    Form.Cap when e.Id == "barrowbole" => .46,
                    Form.Bell when e.Id == "carrion_bell" => .48,
                    Form.Crust => .42,
                    _ => .78
                });

                double shootRadius = e.Family == "fungus" ? r * (e.Form switch {
                    Form.Cap => e.Id == "barrowbole" ? .26 : e.Id == "ashcomb" ? .078 : .024,
                    Form.Bell => e.Id == "reekhorn" ? .12 : .14,
                    Form.Cup => e.Id == "cradlecup" ? .065 : e.Id == "bonecup" ? .032 : .028,
                    Form.Shelf => .05, Form.Puff => .085, Form.Coral => .042, Form.Jelly => .040, _ => .02
                }) : e.Id == "antlerlace_lichen" ? .0022
                    : e.Id == "wispthread_moss" ? Math.Max(.0004, r * .0022)
                    : Math.Max(.00014, r * .006);

                // S1: Shrunk & sunk warm bone-ivory mycelial basal collars (no cyan bulbs).
                if (e.Family == "fungus" && e.Id is not ("candlecoral" or "glass_antlers" or "rain_jelly"))
                {
                    Tissue collarTissue = e.Id is "dewbonnet" or "ghostbonnet" or "bonecup" or "ashcomb" or "cradlecup" or "barrowbole" or "reekhorn" or "carrion_bell"
                        ? Tissue.PaleFungal : Tissue.Fungal;
                    double cLen = Math.Max(.0015, shootRadius * .68);
                    int collarIdx = b.AddAxis(runner, .94, Vec3.Up + radial * .06, cLen, radial * .04,
                        shootRadius * 1.15, shootRadius * .98, 1, collarTissue, .04, .08, OrganFlags.Basal);
                    b[collarIdx].P0 -= Vec3.Up * .003;
                    b[collarIdx].P1 = b[collarIdx].P0 + (b[collarIdx].T0 + b[collarIdx].T1) * .5;
                }
                if (e.Id is "carrion_bell" or "reekhorn")
                    b.AddFlat(runner, .94, Vec3.Up + radial * .06, Math.Max(.002, h * .16 * variation), shootRadius * 1.95,
                        .0002, OrganType.Flower, volva, 2, .05, .20);

                if (e.Id == "dewbonnet")
                {
                    // S1: Translucent white basal strigose mycelial hairs at stipe foot.
                    for (int fh = 0; fh < 5; fh++)
                    {
                        var fDir = PlantMath.SafeNormal(PlantMath.Horizontal(az + fh * Math.Tau / 5 + b.Range(-.2, .2)) + Vec3.Up * .32, Vec3.Up);
                        b.AddFlat(runner, .94, fDir, shootRadius * b.Range(.9, 1.5), shootRadius * .12, .00008, OrganType.Flower, dewFuzz, 2, .05, .10);
                    }
                }

                // S3: Antlerlace lichen — 3-order dichotomous 3D cylindrical AddAxis podetia antlers.
                if (e.Id == "antlerlace_lichen")
                {
                    int order2 = b.AddAxis(runner, .96, PlantMath.SafeNormal(Vec3.Up + radial * .24 + tangent * lean, Vec3.Up),
                        Math.Max(.006, h * .46 * variation), radial * .22 + tangent * lean, .0022, .0016, 2, Tissue.PaleFungal, .08, .20, OrganFlags.Basal);
                    for (int fork = 0; fork < 2; fork++)
                    {
                        double fSign = fork == 0 ? 1.0 : -1.0;
                        var fDir = PlantMath.SafeNormal(b.TangentAt(order2, 1) * .72 + tangent * (fSign * .46) + radial * .28 + Vec3.Up * .22, Vec3.Up);
                        int order3 = b.AddAxis(order2, .92, fDir, Math.Max(.005, h * .34 * variation), tangent * (fSign * .28) + radial * .18,
                            .0014, .0010, 3, Tissue.PaleFungal, .16, .18);
                        for (int tip = 0; tip < 2; tip++)
                        {
                            double tSign = tip == 0 ? 1.0 : -1.0;
                            var tDir = PlantMath.SafeNormal(b.TangentAt(order3, 1) * .70 + radial * (tSign * .42) + tangent * (fSign * .22) + Vec3.Up * .15, Vec3.Up);
                            int order4 = b.AddAxis(order3, .92, tDir, Math.Max(.004, h * .24 * variation), radial * (tSign * .24) - Vec3.Up * .12,
                                .0009, .0005, 4, Tissue.PaleFungal, .24, .16);
                            if ((i + fork + tip) % 2 == 0)
                                b.AddFlat(order4, .95, tDir, .0024, .0014, .0002, OrganType.Flower, antlerTip, 5, .32, .14);
                        }
                    }
                    continue;
                }

                // Embercrust lichen: tight rock-hugging dark prothallus + polygonal sulfur-gold/rust areoles (<= 4 mm).
                if (e.Id == "embercrust_lichen")
                {
                    if (i % 6 == 0)
                        b.AddFlat(runner, .92, Vec3.Up + radial * .02, Math.Max(.0005, h * .28), r * .19 * b.Range(.85, 1.15),
                            .0001, OrganType.Flower, emberProthallus, 2, .06, .18);
                    ushort areoleShape = i % 3 == 1 ? emberRustPlate : crustPlate;
                    b.AddFlat(runner, .95, Vec3.Up + radial * .04, Math.Max(.0006, h * .45), r * .088 * b.Range(.75, 1.18),
                        .00012, OrganType.Flower, areoleShape, 3, .12 + i * .002, .22);
                    if (i % 3 == 0)
                        b.AddFlat(runner, .98, Vec3.Up + radial * .06, Math.Max(.0006, h * .55), r * .016,
                            .0001, OrganType.Flower, cap, 3, .30, .18);
                    continue;
                }

                int shoot;
                if (e.Id == "ghostbonnet")
                {
                    const int segs = 4;
                    double segLen = Math.Max(.001, shootHeight) / segs;
                    double wavePhase = b.Range(0, Math.Tau);
                    var swayA = PlantMath.Horizontal(az + b.Range(-1.2, 1.2));
                    var swayB = PlantMath.Horizontal(az + Math.PI / 2 + b.Range(-.8, .8));
                    shoot = runner;
                    for (int k = 0; k < segs; k++)
                    {
                        double w0 = k + wavePhase;
                        var bend = swayA * (1.25 * Math.Sin(w0 * 2.1)) + swayB * (.8 * Math.Cos(w0 * 2.1 + .6)) + Vec3.Up * .15;
                        double ra = shootRadius * (1 - .38 * k / segs), rb2 = shootRadius * (1 - .38 * (k + 1) / segs);
                        int seg = b.AddAxis(shoot, k == 0 ? .96 : 1, k == 0 ? dir : b.TangentAt(shoot, 1), segLen,
                            bend, ra, rb2, 2, colonyTissue, .1 + k * .03, .04,
                            k == 0 ? OrganFlags.Basal : OrganFlags.Basal | OrganFlags.Continuous);
                        if (k > 0)
                        {
                            var prev = b[shoot]; var o = b[seg];
                            double len = o.T0.Length;
                            o.P0 = prev.P1; o.R0 = prev.R1;
                            o.T0 = PlantMath.SafeNormal(prev.T1, Vec3.Up) * len;
                            o.P1 = o.P0 + (o.T0 + o.T1) * .5;
                        }
                        shoot = seg;
                    }
                }
                else
                {
                    var shootBend = e.Id == "quillfeather_moss" ? -Vec3.Up * .32 + tangent * lean
                        : e.Id == "floodlace_moss" ? PlantMath.Horizontal(flowAngle + Math.PI * .5) * b.Range(-.35, .35) - Vec3.Up * .10
                        : e.Id == "pinequilt_moss" ? radial * .45 - Vec3.Up * .28 + tangent * (lean * .5)
                        : e.Form == Form.Feather ? tangent * b.Range(-.32, .32) + Vec3.Up * .13
                        : e.Id is "ashcomb" or "reekhorn" or "dewbonnet" ? radial * .22 + tangent * lean
                        : radial * .15 + tangent * lean;
                    Tissue shootTissue = e.Id == "pinequilt_moss" ? Tissue.Fungal : colonyTissue;
                    OrganFlags shootFlags = e.Id == "rain_jelly" ? OrganFlags.Hidden
                        : e.Family == "fungus" ? OrganFlags.Basal : OrganFlags.None;
                    shoot = b.AddAxis(runner, .96, dir, Math.Max(.001, shootHeight), shootBend,
                        shootRadius * (e.Family == "fungus" ? 1.12 : 1.0), shootRadius * (e.Id == "cradlecup" ? .90 : .62),
                        2, shootTissue, .1, e.Family == "fungus" ? .12 : .3, shootFlags);
                }

                // Barrowbole: bulbous reticulated bone-cream bolete stipe sheath.
                if (e.Id == "barrowbole")
                {
                    var bShoot = b[shoot];
                    double stipeLen = (bShoot.P1 - bShoot.P0).Length;
                    int bulbIdx = b.AddFlat(shoot, .02, PlantMath.SafeNormal(bShoot.P1 - bShoot.P0, Vec3.Up),
                        stipeLen * .96, shootRadius * 1.48, .0003, OrganType.Flower, barrowBulb, 3, .11, .22);
                    b[bulbIdx].P0 = bShoot.P0;
                    b[bulbIdx].P1 = bShoot.P0 + PlantMath.SafeNormal(bShoot.P1 - bShoot.P0, Vec3.Up) * (stipeLen * .96);
                }

                double delay = .15 + .1 * i / e.Count;
                if (e.Form is Form.Star or Form.Feather)
                {
                    // S2: Tripled fine micro-phyllid density while keeping shoot 0 subtree <= 32 organs
                    // and <= 2000 tris at detail == 2 for CoverageRenderer.Graph.cs.
                    int levels = e.Id switch {
                        "bogglass_moss" => 5,
                        "rustbellow_moss" => 4,
                        "starmoss" => 3,
                        "stoneknot_moss" => 4,
                        "capstar_moss" or "embercup" => 5,
                        "pearl_cushion_moss" => 5,
                        "quillfeather_moss" => 8,
                        "floodlace_moss" => 6,
                        "pinequilt_moss" => 5,
                        "silkgleam_moss" => 6,
                        "velvetweave_moss" or "wispthread_moss" => 5,
                        _ => e.Form == Form.Star ? 4 : 6
                    };
                    for (int j = 0; j < levels; j++)
                    {
                        double t = e.Id == "bogglass_moss" ? .28 + .66 * j / Math.Max(1, levels - 1.0)
                            : e.Id == "starmoss" ? .52 + .42 * j / Math.Max(1, levels - 1.0)
                            : .16 + .78 * j / Math.Max(1, levels - 1.0);
                        t = Math.Clamp(t + .035 * Math.Sin(i * 1.7 + j * 2.3 + phase), .12, .98);
                        int sides = e.Id switch {
                            "bogglass_moss" => j == levels - 1 ? 6 : 4,
                            "rustbellow_moss" => 5,
                            "starmoss" => 5,
                            "stoneknot_moss" => 5,
                            "capstar_moss" or "embercup" => 5,
                            "pearl_cushion_moss" => 5,
                            "floodlace_moss" or "silkgleam_moss" or "wispthread_moss" => 4,
                            "velvetweave_moss" => 5,
                            "pinequilt_moss" => 3,
                            "quillfeather_moss" => 2,
                            _ => e.Form == Form.Star ? 5 : 2
                        };
                        for (int q = 0; q < sides; q++)
                        {
                            double a = az + (e.Form == Form.Star ? q * Math.Tau / sides + j * .6 : q * Math.PI + Math.PI / 2) + b.Range(-.16, .16);
                            var leafdir = e.Id == "velvetweave_moss" ? PlantMath.Horizontal(a) * .42 + Vec3.Up * .88
                                : e.Id == "wispthread_moss" ? PlantMath.Horizontal(a) * .78 + Vec3.Up * .38
                                : e.Id == "floodlace_moss" ? PlantMath.SafeNormal(PlantMath.Horizontal(flowAngle) * .78 + PlantMath.Horizontal(flowAngle + (q % 2 == 0 ? 1.05 : -1.05)) * .62 + Vec3.Up * .14, Vec3.Up)
                                : e.Id == "silkgleam_moss" ? PlantMath.SafeNormal(PlantMath.Horizontal(phase + .25 * Math.Sin(az * 2)) * .88 + PlantMath.Horizontal(a) * .28 + Vec3.Up * .22, Vec3.Up)
                                : e.Id == "quillfeather_moss" ? PlantMath.SafeNormal(radial * .55 + tangent * (q == 0 ? 1 : -1) * .85 + Vec3.Up * .14, Vec3.Up)
                                : PlantMath.Horizontal(a) * .85 + Vec3.Up * (e.Form == Form.Star ? .42 : .16);
                            double taper = e.Id == "quillfeather_moss" ? (1.15 - .65 * t) * Math.Sin(Math.PI * Math.Clamp(t * .9 + .1, .1, .95)) : (1 - .32 * t);
                            double len = Math.Max(.001, h * (e.Id switch {
                                "bogglass_moss" => j >= levels - 2 ? .32 : .24,
                                "rustbellow_moss" => .30,
                                "stoneknot_moss" => .15,
                                "pearl_cushion_moss" => .17,
                                "capstar_moss" => .24,
                                "embercup" => .20,
                                "starmoss" => .32,
                                "quillfeather_moss" => .46,
                                _ => e.Form == Form.Star ? .32 : .48
                            }) * taper * b.Range(.82, 1.15));
                            double hw = e.Id is "wispthread_moss" ? len * .042
                                : e.Id is "capstar_moss" or "embercup" or "pearl_cushion_moss" or "stoneknot_moss" or "pinequilt_moss" ? len * .085
                                : len * .11;
                            double thk = e.Id == "wispthread_moss" ? .00020 : .00012;
                            ushort phyllidShape = e.Id == "bogglass_moss" && j >= levels - 2 ? bogCrown : needle;
                            b.AddFlat(shoot, t, leafdir, len, hw, thk, OrganType.Flower, phyllidShape, 3, delay, .18);
                        }
                    }

                    // Pinequilt moss: stair-stepped annual bipinnate olive-gold tier above the lower arch.
                    if (e.Id == "pinequilt_moss" && i > 0)
                    {
                        var tierDir = PlantMath.SafeNormal(radial * .92 + Vec3.Up * .32 + tangent * lean, Vec3.Up);
                        int tier = b.AddAxis(shoot, .68, tierDir, shootHeight * .82, radial * .25 - Vec3.Up * .16,
                            shootRadius * .75, shootRadius * .42, 3, Tissue.Fungal, .24, .22);
                        for (int pj = 0; pj < 5; pj++)
                        {
                            double pt = .20 + .72 * pj / 4.0;
                            for (int pq = 0; pq < 2; pq++)
                            {
                                var pDir = PlantMath.SafeNormal(tierDir * .5 + tangent * (pq == 0 ? 1 : -1) * .85 + Vec3.Up * .16, Vec3.Up);
                                double pLen = h * .34 * (1 - .35 * pt);
                                b.AddFlat(tier, pt, pDir, pLen, pLen * .12, .00012, OrganType.Flower, needle, 4, .30, .18);
                            }
                        }
                    }

                    // Stoneknot moss: silvery-white hyaline hair-points frosting upper shoot tips.
                    if (e.Id == "stoneknot_moss")
                    {
                        for (int hk = 0; hk < 6; hk++)
                        {
                            double ha = az + hk * Math.Tau / 6 + b.Range(-.2, .2);
                            var hDir = PlantMath.SafeNormal(PlantMath.Horizontal(ha) * .68 + Vec3.Up * .74, Vec3.Up);
                            double hLen = h * .28 * b.Range(.8, 1.2);
                            b.AddFlat(shoot, .86 + .02 * (hk % 2), hDir, hLen, hLen * .035, .00008, OrganType.Flower, stoneHair, 3, delay + .04, .16);
                        }
                    }

                    // Wispthread moss: tiny amber bead-gemmae along filaments.
                    if (e.Id == "wispthread_moss" && i % 4 == 0 && i > 0)
                        b.AddFlat(shoot, .88, Vec3.Up + radial * .2, h * .09, h * .075, .0001, OrganType.Flower, wispGemma, 3, .36, .16);

                    // Bogglass moss: tiny dark-chestnut spherical explode-capsules on short pale pseudopodia.
                    if (e.Id == "bogglass_moss" && i % 6 == 0 && i > 0)
                    {
                        int pseudo = b.AddAxis(shoot, .92, Vec3.Up + radial * .1, h * .38, radial * .12,
                            Math.Max(.0004, r * .002), Math.Max(.0003, r * .0014), 3, Tissue.PaleFungal, .32, .20);
                        b.AddFlat(pseudo, .95, Vec3.Up + radial * .08, h * .14, h * .12, .00012, OrganType.Flower, bogCapsule, 4, .42, .16);
                    }

                    // Capstar moss: shaggy golden-blond hairy calyptra wizard-caps draping 4-sided box capsules.
                    if (e.Id == "capstar_moss" && i % 3 == 0 && i > 0)
                    {
                        var setaBend = radial * .22 + tangent * b.Range(-.16, .16);
                        int seta = b.AddAxis(shoot, .95, Vec3.Up + radial * .08, h * .72, setaBend,
                            Math.Max(.0006, r * .0028), Math.Max(.0004, r * .0018), 3, Tissue.Fungal, .35, .25);
                        var capDir = PlantMath.SafeNormal(b.TangentAt(seta, 1) + radial * .25, Vec3.Up);
                        b.AddFlat(seta, .92, capDir, h * .10, h * .042, .00015, OrganType.Flower, capBox, 4, .48, .15);
                        b.AddFlat(seta, .96, capDir, h * .18, h * .078, .00015, OrganType.Flower, cap, 4, .52, .15);
                    }

                    // Embercup: broad orange-scarlet Splachnum parasol apophyses under tiny pointed hoods on tall ruby setae.
                    if (e.Id == "embercup" && i % 3 == 0 && i > 0)
                    {
                        var setaBend = radial * .18 + tangent * b.Range(-.14, .14);
                        int seta = b.AddAxis(shoot, .95, Vec3.Up + radial * .06, h * .82, setaBend,
                            Math.Max(.0006, r * .0028), Math.Max(.0004, r * .0018), 3, Tissue.Fungal, .35, .25);
                        var capDir = PlantMath.SafeNormal(b.TangentAt(seta, 1) + radial * .16, Vec3.Up);
                        b.AddFlat(seta, .90, capDir, h * .09, h * .145, .00015, OrganType.Flower, cap, 4, .48, .15);
                        b.AddFlat(seta, .96, capDir, h * .07, h * .038, .00012, OrganType.Flower, emberUrn, 4, .52, .14);
                    }

                    // Rustbellow moss: asymmetrical flattened copper-bellows spore capsules (tilted elf-shoes).
                    if (e.Id == "rustbellow_moss" && i % 3 == 0 && i > 0)
                    {
                        var setaBend = radial * .24 + tangent * b.Range(-.18, .18);
                        int seta = b.AddAxis(shoot, .92, Vec3.Up + radial * .12, h * .46, setaBend,
                            Math.Max(.0005, r * .0025), Math.Max(.0003, r * .0016), 3, Tissue.Fungal, .32, .22);
                        b.AddFlat(seta, .94, PlantMath.SafeNormal(Vec3.Up * .55 + radial * .85, Vec3.Up), h * .22, h * .090, .00015, OrganType.Flower, cap, 4, .45, .15);
                    }

                    // Pearl cushion moss: glistening spherical opalescent-pearl brood gemmae on short stalks.
                    if (e.Id == "pearl_cushion_moss" && i % 4 == 0 && i > 0)
                    {
                        int stalk = b.AddAxis(shoot, .92, Vec3.Up + radial * .08, h * .28, radial * .06,
                            Math.Max(.0004, r * .002), Math.Max(.0003, r * .0014), 3, Tissue.Green, .32, .18);
                        b.AddFlat(stalk, .95, Vec3.Up + radial * .1, h * .11, h * .085, .0001, OrganType.Flower, cap, 4, .40, .18);
                    }

                    // Velvetweave moss: nodding ruby-mahogany pyriform pendant capsules.
                    if (e.Id == "velvetweave_moss" && i % 4 == 0 && i > 0)
                    {
                        var setaBend = radial * .32 + Vec3.Up * .22;
                        int seta = b.AddAxis(shoot, .92, Vec3.Up + radial * .15, h * .85, setaBend,
                            Math.Max(.0005, r * .0024), Math.Max(.0003, r * .0015), 3, Tissue.Fungal, .34, .22);
                        var nodDir = PlantMath.SafeNormal(-Vec3.Up * .85 + radial * .45, -Vec3.Up);
                        b.AddFlat(seta, .95, nodDir, h * .22, h * .10, .00012, OrganType.Flower, velvetCapsule, 4, .48, .15);
                    }
                }
                else if (e.Form == Form.Coral)
                {
                    if (e.Id == "candlecoral")
                    {
                        // Extra dichotomous fork order (order 3 candelabrum tips) with translucent rose-amber wax blush.
                        for (int j = 0; j < 2; j++)
                        {
                            double branchAngle = az + (j == 0 ? 1.1 : -1.1) + b.Range(-.25, .25);
                            var branch = PlantMath.SafeNormal(PlantMath.Horizontal(branchAngle) * b.Range(.28, .48) + Vec3.Up * .88, Vec3.Up);
                            double forkLen = Math.Max(.004, h * .34 * variation);
                            int forkAxis = b.AddAxis(shoot, .55 + j * .28, branch, forkLen, branch * .15 + Vec3.Up * .12,
                                shootRadius * .68, shootRadius * .46, 3, Tissue.PaleFungal, delay, .22);
                            for (int tip = 0; tip < 2; tip++)
                            {
                                double tipAz = branchAngle + (tip == 0 ? .65 : -.65) + b.Range(-.18, .18);
                                var tipDir = PlantMath.SafeNormal(PlantMath.Horizontal(tipAz) * .35 + Vec3.Up * .92, Vec3.Up);
                                b.AddFlat(forkAxis, .88 + tip * .06, tipDir, Math.Max(.003, h * .28 * variation * b.Range(.85, 1.15)),
                                    shootRadius * .48, .0002, OrganType.Flower, coralTip, 4, delay + .06, .20);
                            }
                        }
                        b.AddFlat(shoot, .95, b.TangentAt(shoot, 1), Math.Max(.003, h * .30 * variation), shootRadius * .55, .0002,
                            OrganType.Flower, coralTip, 3, delay + .04, .22);
                    }
                    else if (e.Id == "glass_antlers")
                    {
                        for (int j = 0; j < 3; j++)
                        {
                            double branchAngle = az + j * 2.1 + b.Range(-.28, .28);
                            var branch = PlantMath.Horizontal(branchAngle) * b.Range(.22, .48) + Vec3.Up * .85;
                            double tineLen = Math.Max(.001, h * (.38 - j * .05) * variation * b.Range(.85, 1.2));
                            double tineW = shootRadius * b.Range(.55, .75);
                            b.AddFlat(shoot, Math.Clamp(.38 + j * .22, .25, .94), branch, tineLen, tineW, .0002,
                                OrganType.Flower, coralTine, 3, delay, .24);
                        }
                        b.AddFlat(shoot, .95, b.TangentAt(shoot, 1), Math.Max(.001, h * .28 * variation), shootRadius * .65, .0002,
                            OrganType.Flower, coralTine, 3, delay + .04, .22);
                    }
                    else if (e.Id == "ashfingers_lichen")
                    {
                        // Half podetia flare into toothed pixie-cup goblets studded with sealing-wax scarlet apothecia beads.
                        bool isCup = i % 2 == 0;
                        if (isCup)
                        {
                            double cupH = Math.Max(.004, h * b.Range(.65, .95));
                            double cupW = Math.Max(.003, r * b.Range(.065, .095));
                            var cupDir = PlantMath.SafeNormal(Vec3.Up + radial * b.Range(.05, .25), Vec3.Up);
                            int cupIdx = b.AddFlat(shoot, .90, cupDir, cupH, cupW, .0002, OrganType.Flower, pixieCup, 3, delay, .22);
                            var rimCenter = b[cupIdx].P0 + cupDir * (cupH * .96);
                            for (int s = 0; s < 5; s++)
                            {
                                double sa = az + s * Math.Tau / 5 + b.Range(-.15, .15);
                                var sPos = rimCenter + PlantMath.Horizontal(sa) * (cupW * .88);
                                int beadIdx = b.AddFlat(shoot, .95, PlantMath.SafeNormal(Vec3.Up + PlantMath.Horizontal(sa) * .35, Vec3.Up),
                                    r * .022, r * .020, .0001, OrganType.Flower, scarletBead, 4, delay + .06, .18);
                                b[beadIdx].P0 = sPos;
                                b[beadIdx].P1 = sPos + b[beadIdx].T0 * (r * .022);
                            }
                        }
                        else
                        {
                            for (int j = 0; j < 2; j++)
                            {
                                double branchAngle = az + j * 2.4 + b.Range(-.35, .35);
                                var branch = PlantMath.Horizontal(branchAngle) * b.Range(.25, .48) + Vec3.Up * .85;
                                double pLen = Math.Max(.002, h * b.Range(.55, .85));
                                int pIdx = b.AddFlat(shoot, .35 + j * .28, branch, pLen, Math.Max(.0015, r * .022), .0002, OrganType.Flower, podetia, 3, delay, .22);
                                int bIdx = b.AddFlat(shoot, .90, branch, r * .024, r * .022, .0001, OrganType.Flower, scarletBead, 4, delay + .06, .18);
                                b[bIdx].P0 = b[pIdx].P1;
                                b[bIdx].P1 = b[pIdx].P1 + b[pIdx].T0 * (r * .024);
                            }
                            double topLen = Math.Max(.002, h * b.Range(.65, .95));
                            var topDir = b.TangentAt(shoot, 1);
                            int topIdx = b.AddFlat(shoot, .92, topDir, topLen, Math.Max(.0018, r * .025), .0002, OrganType.Flower, podetia, 3, delay + .04, .22);
                            int topBead = b.AddFlat(shoot, .95, topDir, r * .026, r * .024, .0001, OrganType.Flower, scarletBead, 4, delay + .08, .18);
                            b[topBead].P0 = b[topIdx].P1;
                            b[topBead].P1 = b[topIdx].P1 + b[topIdx].T0 * (r * .026);
                        }
                    }
                }
                else if (e.Form is Form.Foliose or Form.Crust)
                {
                    if (e.Id == "sunscald_lichen")
                    {
                        // S3: Weathered burnt-sienna & saffron-ochre central areolate crust packed with
                        // deep-orange jam-tart apothecia discs radiating into pleated sunburst marginal lobes.
                        if (normDist >= .45)
                        {
                            for (int j = 0; j < 3; j++)
                            {
                                var d = PlantMath.Horizontal(az + (j - 1) * .24 + b.Range(-.10, .10)) + Vec3.Up * b.Range(.03, .10);
                                double len = r * .22 * b.Range(.82, 1.18);
                                b.AddFlat(shoot, .45, d, len, len * .22, .00015, OrganType.Flower, blade, 3, delay, .22);
                            }
                        }
                        else
                        {
                            b.AddFlat(shoot, .50, Vec3.Up + radial * .04, Math.Max(.001, h * .42), r * .095 * b.Range(.8, 1.2),
                                .0002, OrganType.Flower, crustPlate, 3, delay, .20);
                            if (i % 2 == 0)
                                b.AddFlat(shoot, .95, Vec3.Up + radial * .06, Math.Max(.001, h * .48), r * .024,
                                    .00012, OrganType.Flower, cap, 3, .30, .18);
                        }
                    }
                    else if (e.Id == "slickmantle")
                    {
                        // S3: Thin dichotomous Y-forked strap thalli hugging rock + chalice jade gemmae cups & archegoniophore umbrellas.
                        for (int j = 0; j < 3; j++)
                        {
                            var d = PlantMath.Horizontal(az + (j - 1) * .72 + b.Range(-.18, .18)) + Vec3.Up * b.Range(.02, .08);
                            double len = r * .26 * b.Range(.78, 1.15);
                            b.AddFlat(shoot, .42, d, len, len * .28, .00012, OrganType.Flower, blade, 3, delay, .24);
                        }
                        if (i % 4 == 0)
                        {
                            b.AddFlat(shoot, .72, Vec3.Up + radial * .05, .0035, .0040, .0001, OrganType.Flower, cap, 3, .28, .18);
                            b.AddFlat(shoot, .78, Vec3.Up + radial * .08, .0020, .0016, .00008, OrganType.Flower, slickGemma, 3, .32, .16);
                        }
                        if (i % 5 == 0 && i > 0)
                        {
                            int stalk = b.AddAxis(shoot, .85, Vec3.Up + radial * .08, h * .55, radial * .10,
                                .0008, .0005, 3, Tissue.Green, .34, .20);
                            b.AddFlat(stalk, .95, Vec3.Up, h * .12, r * .024, .00012, OrganType.Flower, slickUmbrella, 4, .44, .16);
                        }
                    }
                    else if (e.Id == "moonshell_lichen")
                    {
                        // S3: Thin overlapping concave shell-ear Lamina/Cup foliose lobes (chalk-pearl up, dark-umber under).
                        for (int j = 0; j < 4; j++)
                        {
                            double rise = b.Range(.08, .26);
                            var d = PlantMath.Horizontal(az + j * Math.Tau / 4 + b.Range(-.24, .24)) + Vec3.Up * rise;
                            double len = r * .24 * b.Range(.78, 1.18);
                            b.AddFlat(shoot, .45, d, len, len * .48, .00016, OrganType.Flower, blade, 3, delay, .25);
                        }
                        if (i % 5 == 0)
                            b.AddFlat(shoot, .85, Vec3.Up + radial * .12, Math.Max(.002, h * .65), r * .042, .00014, OrganType.Flower, cap, 3, .28, .20);
                    }
                    else
                    {
                        // ruffle_lichen: darkened inner crevices, powdery white sorediate ruffled margins, 4-5 central chestnut saucer apothecia.
                        for (int j = 0; j < 4; j++)
                        {
                            var d = PlantMath.Horizontal(az + j * Math.Tau / 4 + b.Range(-.24, .24)) + Vec3.Up * b.Range(.14, .44);
                            double len = r * .22 * b.Range(.78, 1.18);
                            ushort lobeShape = normDist < .42 && j % 2 == 0 ? ruffleCrevice : blade;
                            b.AddFlat(shoot, .45, d, len, len * .52, .00018, OrganType.Flower, lobeShape, 3, delay, .25);
                        }
                        if (normDist < .50 && i % 4 == 0)
                            b.AddFlat(shoot, .96, Vec3.Up + radial * .1, Math.Max(.001, h * .42), r * .030, .00012, OrganType.Flower, cap, 3, .32, .18);
                    }
                }
                else
                {
                    double width = r * (e.Form switch {
                        Form.Cap => e.Id == "ashcomb" ? .23 : e.Id == "barrowbole" ? .68 : e.Id == "dewbonnet" ? .18 : .23,
                        Form.Bell => .18,
                        Form.Cup => e.Id == "cradlecup" ? .155 : .165,
                        Form.Shelf => .32,
                        Form.Puff => .48,
                        Form.Jelly => .16,
                        _ => .2
                    });
                    double axial = h * (e.Form switch {
                        Form.Cap => e.Id == "ashcomb" ? .60 : e.Id == "barrowbole" ? .36 : e.Id == "ghostbonnet" ? .085 : .22,
                        Form.Bell => .28,
                        Form.Cup => e.Id == "cradlecup" ? .62 : .52,
                        Form.Shelf => .12,
                        Form.Puff => .48,
                        Form.Jelly => .48,
                        _ => .3
                    });
                    var d = e.Id == "reekhorn" ? b.TangentAt(shoot, .94)
                        : e.Id == "ghostbonnet" ? PlantMath.SafeNormal(b.TangentAt(shoot, .94) * .35 + Vec3.Up, Vec3.Up)
                        : e.Form == Form.Shelf ? radial + Vec3.Up * b.Range(.18, .42)
                        : e.Form == Form.Cap && e.Id == "barrowbole" ? Vec3.Up + radial * b.Range(-.22, .22) + tangent * b.Range(-.18, .18)
                        : e.Form == Form.Cup ? Vec3.Up + radial * (.22 * Math.Sin(i * 1.9 + phase)) + tangent * (.20 * Math.Cos(i * 1.3 + phase))
                        : e.Id == "carrion_bell" ? b.TangentAt(shoot, .94)
                        : Vec3.Up + radial * b.Range(-.16, .16) + tangent * b.Range(-.12, .12);
                    int headHost = shoot;
                    double headAt = e.Id is "dewbonnet" or "ashcomb" ? .88 : e.Id == "bonecup" ? .65 : .94;
                    if (e.Id == "reekhorn")
                    {
                        headHost = b.AddAxis(shoot, .94, d, h * .004, Vec3.Zero, .0001, .00008, 3, Tissue.Fungal, delay, .05, OrganFlags.Hidden);
                        var ro = b[shoot]; var rh = b[headHost];
                        rh.P0 = PlantMath.Hermite(ro.P0, ro.T0, ro.P1, ro.T1, .94);
                        rh.P1 = rh.P0 + (rh.T0 + rh.T1) * .5;
                        headAt = 1;
                    }
                    if (e.Id == "carrion_bell")
                    {
                        headHost = b.AddAxis(shoot, .94, d, h * .004, Vec3.Zero, .0001, .00008, 3, Tissue.Fungal, delay, .05, OrganFlags.Hidden);
                        var co = b[shoot]; var ch = b[headHost];
                        ch.P0 = PlantMath.Hermite(co.P0, co.T0, co.P1, co.T1, .94);
                        ch.P1 = ch.P0 + (ch.T0 + ch.T1) * .5;
                        headAt = 0;
                    }
                    axial *= 1 + .13 * Math.Sin(i * 2.11 + phase);
                    ushort headCap = e.Id == "barrowbole" && i < 2 ? capYoung : e.Id == "dewbonnet" && i % 3 == 1 ? capOpen : cap;
                    bool openBonnet = e.Id == "dewbonnet" && headCap == capOpen;
                    int cupHeadIdx = -1;
                    if (e.Id != "rain_jelly")
                    {
                        int headIdx = b.AddFlat(headHost, headAt, d, Math.Max(.001, axial * (openBonnet ? .78 : 1.0)),
                            width * variation * (openBonnet ? 1.14 : 1.0), .0003, OrganType.Flower, headCap, 3, delay, .28);
                        cupHeadIdx = headIdx;
                        if (e.Form is Form.Cap or Form.Cup && e.Id != "reekhorn" && e.Id != "carrion_bell")
                        {
                            var shootOrg = b[headHost];
                            var stemCenter = PlantMath.Hermite(shootOrg.P0, shootOrg.T0, shootOrg.P1, shootOrg.T1, headAt);
                            double capLen = (b[headIdx].P1 - b[headIdx].P0).Length;
                            var offset = e.Id == "barrowbole" ? radial * (shootRadius * .12) : Vec3.Zero;
                            b[headIdx].P0 = stemCenter + offset;
                            b[headIdx].P1 = b[headIdx].P0 + b[headIdx].T0 * capLen;
                        }
                    }

                    // Ashcomb: inner dark charcoal-ash pitted core visible through 3D smoky-ochre alveolar lattice.
                    if (e.Id == "ashcomb" && cupHeadIdx >= 0)
                    {
                        var capP0 = b[cupHeadIdx].P0;
                        var capDir = PlantMath.SafeNormal(b[cupHeadIdx].T0, Vec3.Up);
                        double capLen = (b[cupHeadIdx].P1 - capP0).Length;
                        int coreIdx = b.AddFlat(shoot, headAt, capDir, capLen * .92, width * variation * .84, .0003,
                            OrganType.Flower, ashcombCore, 3, delay, .26);
                        b[coreIdx].P0 = capP0 + capDir * (capLen * .04);
                        b[coreIdx].P1 = b[coreIdx].P0 + capDir * (capLen * .92);
                    }

                    // Bonecup: horizontal mirror-glossy obsidian-wine liquid meniscus disc inside every alabaster cup.
                    if (e.Id == "bonecup" && cupHeadIdx >= 0)
                    {
                        var cupBase = b[cupHeadIdx].P0;
                        var cupDir = PlantMath.SafeNormal(b[cupHeadIdx].T0, Vec3.Up);
                        double cupLen = (b[cupHeadIdx].P1 - cupBase).Length;
                        double cupW = width * variation;
                        var meniscusAxis = PlantMath.Horizontal(az);
                        double mRad = cupW * .78;
                        int mIdx = b.AddFlat(shoot, .95, meniscusAxis, mRad * 2.0, mRad, .0002,
                            OrganType.Flower, bonecupMeniscus, 4, delay + .08, .20);
                        var mCenter = cupBase + cupDir * (cupLen * .72);
                        b[mIdx].P0 = mCenter - meniscusAxis * mRad;
                        b[mIdx].P1 = mCenter + meniscusAxis * mRad;
                        b[mIdx].Up = cupDir;
                    }

                    // Dewbonnet: 2-3 tiny glistening hygrophanous margin dew-beads (non-emissive).
                    if (e.Id == "dewbonnet" && cupHeadIdx >= 0 && i % 2 == 0)
                    {
                        var capTop = b[cupHeadIdx].P0;
                        var capDir = PlantMath.SafeNormal(b[cupHeadIdx].T0, Vec3.Up);
                        double capW = width * variation * (openBonnet ? 1.14 : 1.0);
                        double capH = axial * (openBonnet ? .78 : 1.0);
                        int beadCount = 2 + (i % 2);
                        for (int bd = 0; bd < beadCount; bd++)
                        {
                            double ba = az + bd * Math.Tau / beadCount + b.Range(-.3, .3);
                            var rimPos = capTop + capDir * (capH * .08) + PlantMath.Horizontal(ba) * (capW * .94);
                            int bIdx = b.AddFlat(shoot, .96, -Vec3.Up, r * .022, r * .018, .0001,
                                OrganType.Flower, dewBead, 4, delay + .10, .14);
                            b[bIdx].P0 = rimPos;
                            b[bIdx].P1 = rimPos - Vec3.Up * (r * .022);
                        }
                    }

                    // Carrion bell: glossy dark olive-gleba interior core + skirts.
                    if (e.Id == "carrion_bell")
                    {
                        b.AddFlat(headHost, headAt, d, Math.Max(.001, axial * .90), width * variation * .76,
                            .0002, OrganType.Flower, carrionGleba, 3, delay, .26);
                        int skirtHost = b.AddAxis(shoot, .92, b.TangentAt(shoot, .92), h * .004, Vec3.Zero,
                            .0001, .00006, 3, Tissue.Fungal, delay, .05, OrganFlags.Hidden);
                        var so = b[shoot]; var ho = b[skirtHost];
                        ho.P0 = PlantMath.Hermite(so.P0, so.T0, so.P1, so.T1, .92);
                        ho.P1 = ho.P0 + (ho.T0 + ho.T1) * .5;
                        var hang = PlantMath.SafeNormal(-b.TangentAt(shoot, .94) + radial * .06, -Vec3.Up);
                        b.AddFlat(skirtHost, 0, hang, h * .22, r * .28 * variation, .00015, OrganType.Flower, skirt, 3, delay, .28);
                        b.AddFlat(skirtHost, 0, PlantMath.SafeNormal(hang + tangent * .14, -Vec3.Up),
                            h * .15, r * .22 * variation, .00015, OrganType.Flower, skirtFold, 3, delay, .30);
                    }

                    if (e.Id == "reekhorn")
                        b.AddFlat(headHost, headAt, PlantMath.SafeNormal(-b.TangentAt(shoot, .94) + radial * .10 * Math.Sin(i * 2.7 + phase), -Vec3.Up),
                            h * .32, r * .24 * variation * (1 + .18 * Math.Sin(i * 1.83 + phase)), .00015, OrganType.Flower, veil, 3, delay, .28);

                    if (e.Id == "rain_jelly")
                    {
                        for (int q = 0; q < 7; q++)
                        {
                            var fold = PlantMath.Horizontal(az + q * Math.Tau / 7 + b.Range(-.28, .28)) * b.Range(.35, .85) + Vec3.Up * b.Range(.45, .95);
                            b.AddFlat(shoot, .15, fold, h * b.Range(.42, .78) * variation, r * b.Range(.14, .22) * variation,
                                .0003, OrganType.Flower, cap, 3, .18 + q * .02, .25);
                        }
                    }

                    if (e.Id == "cradlecup" && cupHeadIdx >= 0)
                    {
                        var cupBase = b[cupHeadIdx].P0;
                        var cupDir = PlantMath.SafeNormal(b[cupHeadIdx].T0, Vec3.Up);
                        double cupLen = (b[cupHeadIdx].P1 - b[cupHeadIdx].P0).Length;
                        int eggs = 4 + (i % 3); // 4-6 glossy lenticular obsidian-silver peridiole coins
                        for (int q = 0; q < eggs; q++)
                        {
                            double ea = az + q * Math.Tau / eggs;
                            var eggOff = PlantMath.Horizontal(ea) * (r * .042 * variation);
                            var eggDir = PlantMath.SafeNormal(cupDir + PlantMath.Horizontal(ea) * .28, Vec3.Up);
                            var eggPos = cupBase + cupDir * (cupLen * (.34 + .032 * q)) + eggOff;
                            int eggIdx = b.AddFlat(shoot, .95, eggDir, r * .022, r * .048, .0002, OrganType.Flower, egg, 4, .4, .15);
                            b[eggIdx].P0 = eggPos;
                            b[eggIdx].P1 = eggPos + eggDir * (r * .022);
                            // Tiny pale funiculus cord tethering peridiole to inner cup wall.
                            var cordTarget = cupBase + cupDir * (cupLen * .24);
                            var cordDelta = eggPos - cordTarget;
                            double cordLen = Math.Max(.0008, cordDelta.Length);
                            int cordIdx = b.AddAxis(shoot, .90, PlantMath.SafeNormal(cordDelta, cupDir), cordLen, Vec3.Zero,
                                .0004, .0003, 4, Tissue.PaleFungal, .36, .14, OrganFlags.Basal);
                            b[cordIdx].P0 = cordTarget;
                            b[cordIdx].P1 = eggPos;
                        }
                    }
                }
            }

            if (moss || lichen)
                AddCryptogamColonyUnderstory(b, root, colonyTissue, phase, green, accent, needle);
        }

        // Catalog specimens need the low colony around their shoots. In the world,
        // CoverageRenderer builds the continuous terrain-following sheet separately and
        // extracts only an order-2 shoot subtree, so these root siblings are not doubled.
        private void AddCryptogamColonyUnderstory(PlanBuilder b, int root, Tissue tissue, double phase, Vec3 green, Vec3 accent, ushort wispShape)
        {
            bool moss = e.Family == "moss";
            bool fruticose = e.Id is "antlerlace_lichen" or "ashfingers_lichen";
            bool pendant = e.Form == Form.Pendant;
            bool crust = e.Form == Form.Crust;
            double extent = r * e.Spread * (moss ? .80 : crust ? .72 : pendant ? .18 : fruticose ? .32 : .64);

            // S2: Living-green convex cushions for bryophytes (0.72-0.88x green); substrate-matched
            // thin pads for lichens (S3).
            Vec3 matTop = e.Id == "bogglass_moss" ? green * .78
                : e.Id == "stoneknot_moss" ? green * .75
                : e.Id == "pearl_cushion_moss" ? green * .86
                : e.Id == "sunscald_lichen" ? PlantShapes.Srgb(.52, .30, .11)
                : e.Id == "embercrust_lichen" ? PlantShapes.Srgb(.18, .16, .14)
                : pendant ? PlantShapes.Srgb(.22, .18, .15)
                : fruticose ? green * .60
                : moss ? green * .80
                : green * .72;
            Vec3 matBottom = moss ? green * .48 : crust ? matTop * .72 : green * .42;

            // S2: Convex Shelf cushions for mosses (RimCurl = -0.35, RadialAsymmetry = 0.28);
            // flat thin Lamina lobes for lichens so they never become marshmallows.
            ushort mat = b.AddShape(new OrganShape {
                Name = e.Id + "_colony_understory",
                Type = OrganType.Flower,
                SurfaceForm = moss ? OrganSurfaceForm.Shelf : OrganSurfaceForm.Lamina,
                WidthProfile = PlantShapes.Profile(t => moss
                    ? .5 * Math.Sqrt(Math.Max(0, 1 - t * t))
                    : .5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * t)), .55)),
                RimCurl = moss ? -.35f : .06f,
                RadialAsymmetry = moss ? .28f : .14f,
                EdgeWave = moss ? .08f : .14f,
                EdgeWaveFreq = 6,
                CrossCurl = moss ? 0f : -.10f,
                ShellThickness = moss ? .014f : .008f,
                ColorAdaxial = matTop,
                ColorAbaxial = matBottom,
                Roughness = CryptoRough(e.Id, "_colony"),
                Transmission = moss ? .18f : .08f
            });

            // Keep >= 42 early understory organs for Sheet13/14/15/16/19/21 self-tests,
            // distributed across 0..extent via golden-angle phyllotaxis.
            int count = 46;
            for (int i = 0; i < count; i++)
            {
                double a = phase + i * 2.399963229728653 + .14 * Math.Sin(i * 1.71 + phase);
                var radial = PlantMath.Horizontal(a);
                double offset = extent * .68 * Math.Sqrt((i + .35) / count);
                int anchor = b.AddAxis(root, 0, radial, Math.Max(.0001, offset), Vec3.Zero, .00008, .00008, 1, tissue, .01, .04, OrganFlags.Hidden);
                double dirAz = a + .65 * Math.Sin(i * 2.31);
                double length = extent * (.30 + .12 * Math.Sin(i * 2.17));
                if (moss)
                {
                    double normR = Math.Clamp(offset / Math.Max(.001, extent), 0, 1);
                    double pillowH = Math.Max(.002, Math.Min(h * .42, extent * .16) * (1.15 - .45 * normR) * (.85 + .30 * Math.Sin(i * 1.93)));
                    double pillowW = extent * (.22 + .08 * Math.Sin(i * 2.17));
                    b.AddFlat(anchor, 1, Vec3.Up + radial * .10, pillowH, pillowW, .0001, OrganType.Flower, mat, 3, .08, .12);
                }
                else
                {
                    double halfW = length * .46;
                    b.AddFlat(anchor, 1, PlantMath.Horizontal(dirAz) + Vec3.Up * .010, Math.Max(.001, length), halfW,
                        .00008, OrganType.Flower, mat, 3, .08, .12);
                }
            }

            // Interior cushions/lobes overlap at the origin and close the center pinhole.
            for (int i = 0; i < 6; i++)
            {
                double a = phase + .7 + i * (Math.Tau / 6) + .2 * Math.Sin(i * 2.3 + phase);
                var radial = PlantMath.Horizontal(a);
                int centerAnchor = b.AddAxis(root, 0, -radial, Math.Max(.0001, extent * .18), Vec3.Zero, .00008, .00008, 1, tissue, .01, .03, OrganFlags.Hidden);
                if (moss)
                {
                    double pillowH = Math.Max(.002, Math.Min(h * .46, extent * .18));
                    b.AddFlat(centerAnchor, 1, Vec3.Up + radial * .06, pillowH, extent * .26, .0001, OrganType.Flower, mat, 3, .06, .12);
                }
                else
                {
                    b.AddFlat(centerAnchor, 1, radial + Vec3.Up * .010, Math.Max(.001, extent * .42),
                        extent * .22, .00008, OrganType.Flower, mat, 3, .06, .12);
                }
            }

            // Wispthread trails short curved peripheral bryophyte wisps.
            if (e.Id == "wispthread_moss")
                for (int i = 0; i < 6; i++)
                {
                    double a = phase + .35 + i * 1.05 + .32 * Math.Sin(i * 2.1 + phase);
                    var radial = PlantMath.Horizontal(a);
                    int wAnchor = b.AddAxis(root, 0, radial, Math.Max(.0001, extent * .65), Vec3.Zero, .00008, .00008, 1, tissue, .01, .04, OrganFlags.Hidden);
                    var wDir = PlantMath.Horizontal(a + .65 * (i % 2 == 0 ? 1 : -1)) + Vec3.Up * .008;
                    b.AddFlat(wAnchor, 1, wDir, Math.Max(.001, extent * .34), extent * .05, .00005, OrganType.Flower, wispShape, 4, .16, .16);
                }
        }
    }
}
