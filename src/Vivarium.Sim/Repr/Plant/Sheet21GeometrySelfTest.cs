using System;
using System.Linq;
using Vivarium.Sim.Content;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

public sealed class Sheet21GeometrySelfTest : IReprSelfTest
{
    public string Name => "plant.sheet21Geometry";
    public string? Run()
    {
        foreach (ulong seed in new ulong[] { 7, 91, 804584441 })
        {
            foreach (string id in new[] { "velvetweave_moss", "wispthread_moss" })
            {
                var p = CryptogamGraphSpecies.Create(new FloraSpeciesDef { Id=id, Height=1, RadiusAtMax=1 })!.PlanFor(seed,1);
                var mat=p.Items.Where(o => o.IsFlat && p.Shapes[o.ShapeId].Name==id+"_colony_understory").ToArray();
                if (mat.Length<40 || mat.Count(o => o.Emerge<.2)<40) return id+" needs an early overlapping mat";
            }
            var blade=HerbGraphSpecies.Create(new FloraSpeciesDef { Id="veilblade", Height=1, RadiusAtMax=1 })!;
            var bp=blade.PlanFor(seed,1);
            var blades=bp.Items.Where(o => o.IsBlade && bp.Shapes[o.ShapeId].Name=="veilblade_basal_blade").ToArray();
            var heads=bp.Items.Where(o => o.IsFlat && bp.Shapes[o.ShapeId].Name=="veilblade_seed").ToArray();
            if (blades.Length<24 || blades.Select(o => o.Parent).Distinct().Count()<12 || heads.Length<12) return "veilblade requires distributed blades and tall seedheads";
            if (heads.Min(o => o.P0.Y) <= blades.Max(o => o.P1.Y)) return "veilblade seedheads must rise above the blades";
            var fern=HerbGraphSpecies.Create(new FloraSpeciesDef { Id="veilfern", Height=1, RadiusAtMax=1 })!;
            var fp=fern.PlanFor(seed,1);
            var fernShape=fp.Shapes.FirstOrDefault(s => s.Name=="veilfern_pinna");
            var pinnae=fp.Items.Where(o => o.IsBlade && fp.Shapes[o.ShapeId].Name=="veilfern_pinna").ToArray();
            if (fernShape==null || fernShape.SurfaceForm!=OrganSurfaceForm.FrondCard || pinnae.Length<60 || pinnae.Select(o => o.Parent).Distinct().Count()<24 || pinnae.Any(o => 2*o.R0/(o.P1-o.P0).Length>.22)) return "veilfern needs lacy FrondCard curtains along arching rachises";
            var widow=HerbGraphSpecies.Create(new FloraSpeciesDef { Id="widowspire", Height=1, RadiusAtMax=1 })!;
            var wp=widow.PlanFor(seed,1);
            var curls=wp.Items.Where(o => o.IsAxis && o.Order==2 && (o.Flags & OrganFlags.Continuous)!=0).ToArray();
            if (curls.Length<6 || curls.Any(o => wp.Items[o.Parent].R0 < wp.Items[o.Parent].R1*4 || o.R1>=o.R0 || (o.P0-wp.Items[o.Parent].P1).Length>1e-7)) return "widowspire stems need sharply tapered bases and curled tips";
            var paddle=HerbGraphSpecies.Create(new FloraSpeciesDef { Id="paddlerib", Height=.45, RadiusAtMax=.28 })!;
            var pp=paddle.PlanFor(seed,1);
            var pLeaves=pp.Items.Where(o => o.IsBlade && pp.Shapes[o.ShapeId].Name=="paddlerib_leaf").ToArray();
            var pKeels=pp.Items.Where(o => o.IsFlat && pp.Shapes[o.ShapeId].Name=="paddlerib_keel_rib").ToArray();
            if (pLeaves.Length!=9 || pKeels.Length!=45) return "paddlerib requires 9 blades and 45 keel ribs";
            foreach (var pl in pLeaves)
            {
                var lHoriz=PlantMath.SafeNormal(new Vec3(pl.T0.X,0,pl.T0.Z),Vec3.Right);
                var ribs=pKeels.Where(k => k.AttachedTo==pl.Gen).ToArray();
                if (ribs.Length!=5) return "paddlerib leaf missing 5 attached keel ribs";
                foreach (var rk in ribs)
                {
                    var kHoriz=PlantMath.SafeNormal(new Vec3(rk.T0.X,0,rk.T0.Z),Vec3.Right);
                    if (Math.Acos(Math.Clamp(lHoriz.Dot(kHoriz),-1,1))*180/Math.PI>.01) return "paddlerib keel rib yaw drifted from leaf";
                    if (Math.Acos(Math.Clamp(rk.Up.Dot(pl.Up),-1,1))*180/Math.PI>.01) return "paddlerib keel rib Up drifted from leaf";
                }
            }
            var butter=HerbGraphSpecies.Create(new FloraSpeciesDef { Id="butterglint", Height=.25, RadiusAtMax=.18 })!;
            var bgp=butter.PlanFor(seed,1);
            var bChevs=bgp.Items.Where(o => o.IsFlat && bgp.Shapes[o.ShapeId].Name=="butterglint_watermark_chevron").ToArray();
            if (bChevs.Length!=30) return "butterglint requires 30 watermark chevrons";
            foreach (var ch in bChevs)
            {
                if (ch.AttachedTo<0 || ch.AttachedTo>=bgp.Items.Count) return "butterglint chevron missing host lobe";
                var host=bgp.Items[ch.AttachedTo];
                if (Math.Acos(Math.Clamp(ch.T0.Dot(host.T0),-1,1))*180/Math.PI>.01) return "butterglint chevron drifted from host lobe";
                if (Math.Acos(Math.Clamp(ch.Up.Dot(host.Up),-1,1))*180/Math.PI>.01) return "butterglint chevron Up drifted from host lobe";
            }
            var bLobes=bgp.Items.Where(o => o.IsBlade && bgp.Shapes[o.ShapeId].Name=="butterglint_palmate_lobe").ToArray();
            var bRoots=bLobes.Where(o => o.AttachedTo<0).ToArray();
            if (bLobes.Length!=50 || bRoots.Length!=10) return "butterglint requires 10 central and 40 lateral palmate lobes";
            double[] expectedAngles={ 0.49, 1.01 };
            foreach (var root in bRoots)
            {
                var rHoriz=PlantMath.SafeNormal(new Vec3(root.T0.X,0,root.T0.Z),Vec3.Right);
                var latLobes=bLobes.Where(o => o.AttachedTo==root.Gen).ToArray();
                if (latLobes.Length!=4) return "butterglint palmate fan missing 4 attached lateral lobes";
                foreach (var lat in latLobes)
                {
                    if (lat.Gen<=root.Gen) return "butterglint lateral lobe sorted before central anchor lobe";
                    var cHoriz=PlantMath.SafeNormal(new Vec3(lat.T0.X,0,lat.T0.Z),Vec3.Right);
                    double ang=Math.Acos(Math.Clamp(rHoriz.Dot(cHoriz),-1,1));
                    if (expectedAngles.Min(e => Math.Abs(ang-e)*180/Math.PI)>.01) return "butterglint lateral lobe angle drifted from central lobe";
                }
            }
            foreach (double age in new[] { .35, .7, 1.0 }) foreach (int lod in new[] { 0, 1, 2 })
                foreach (var gen in new[] { blade, fern, widow, paddle, butter, CryptogamGraphSpecies.Create(new FloraSpeciesDef { Id="velvetweave_moss",Height=1,RadiusAtMax=1 })!, CryptogamGraphSpecies.Create(new FloraSpeciesDef { Id="wispthread_moss",Height=1,RadiusAtMax=1 })! })
                {
                    var plant=gen.Create(seed,1); gen.Grow(plant,age,1,null);
                    var a=PlantCompiler.Compile(plant,lod);
                    if (a.Wood.Positions.Any(v => !float.IsFinite(v))) return "non-finite sheet 21 assembly";
                }
        }
        {
            var pb = new PlanBuilder(101, 1);
            ushort lobeShape = pb.AddShape(new OrganShape { Name = "isolated_lobe", Type = OrganType.Leaf, SurfaceForm = OrganSurfaceForm.Lamina, WidthProfile = new[] { 0f, 1f, 0f } });
            int crown = pb.AddAxis(-1, 0, Vec3.Up, .01, Vec3.Zero, .01, .008, 0, Tissue.Green, 0, .12);
            int pet = pb.AddAxis(crown, 1, Vec3.Up + Vec3.Right * .65, .05, Vec3.Right * .15, .001, .0005, 1, Tissue.Green, 0, .22);
            double[] lobeAngles = { -1.01, -.49, 0.0, .49, 1.01 };
            double[] lobeScales = { .68, .88, 1.0, .88, .68 };
            int[] lobeIds = new int[5];
            for (int lb = 0; lb < 5; lb++)
            {
                var ld = PlantMath.Horizontal(lobeAngles[lb]);
                var ldir = PlantMath.SafeNormal(ld * .85 + Vec3.Up * (.48 + .10 * (1 - Math.Abs(lb - 2) * .4)), Vec3.Up);
                lobeIds[lb] = pb.AddFlat(pet, .92, ldir, .04 * lobeScales[lb], .014 * lobeScales[lb], .0004, OrganType.Leaf, lobeShape, 2, .05 + .001 * Math.Abs(lb - 2), .20);
            }
            for (int lb = 0; lb < 5; lb++)
                if (lb != 2) pb[lobeIds[lb]].AttachedTo = lobeIds[2];
            var iso = pb.Finish("butterglint_isolated");
            var isoRoot = iso.Items.Single(o => o.IsBlade && o.AttachedTo < 0);
            var rootHoriz = PlantMath.SafeNormal(new Vec3(isoRoot.T0.X, 0, isoRoot.T0.Z), Vec3.Right);
            if (Math.Acos(Math.Clamp(Vec3.Right.Dot(rootHoriz), -1, 1)) * 180 / Math.PI > .01)
                return "isolated butterglint palmate leaf self-twisted off petiole";
        }
        return null;
    }
}
