using System;
using System.Linq;
using Vivarium.Sim.Content;

namespace Vivarium.Sim.Repr.Plant;

public sealed class Sheet14GeometrySelfTest : IReprSelfTest
{
    public string Name => "plant.sheet14Geometry";
    public string? Run()
    {
        foreach (ulong seed in new ulong[] { 7, 31, 804584441 })
        {
            foreach (string id in new[] { "pearl_cushion_moss", "pinequilt_moss" })
            {
                var plan = CryptogamGraphSpecies.Create(new FloraSpeciesDef { Id=id, Height=.1, RadiusAtMax=.3 })!.PlanFor(seed,1);
                int matId = Array.FindIndex(plan.Shapes, s => s.Name == id + "_colony_understory");
                var mat = plan.Items.Where(o => o.ShapeId == matId && o.IsFlat).ToArray();
                if (mat.Length < 42 || mat.Min(o => o.Emerge) > .2 || mat.Max(o => o.Emerge) > .3)
                    return id + ": continuous moss understory must establish early";
            }
            var gen = HerbGraphSpecies.Create(new FloraSpeciesDef { Id="pondstars", Height=.1, RadiusAtMax=.5 })!;
            var planStars = gen.PlanFor(seed,1);
            if (planStars.Shapes.Any(s => s.SurfaceForm == OrganSurfaceForm.Star))
                return "pondstars must replace Star polygons with Lamina rosette blades";
            var leaves = planStars.Items.Where(o => o.Type == OrganType.Leaf && planStars.Shapes[o.ShapeId].SurfaceForm == OrganSurfaceForm.Lamina).ToArray();
            if (leaves.Length < 70)
                return "pondstars must have multi-whorl Lamina rosettes (>= 70 blades)";
            if (leaves.Select(o => o.Parent).Distinct().Count() < 5)
                return "pondstars must have at least 5 distinct rosette parent hubs";
            if (leaves.Any(o => planStars.Shapes[o.ShapeId].TipNotchDepth < 0.05f))
                return "pondstars blades must carry a distinct apical notch";
            if (leaves.Any(o => o.P0.Y < 0 || o.P1.Y < 0 || Math.Abs((o.P1-o.P0).Normalized().Y) > .25 || o.Up.Normalized().Y < .85))
                return "pondstars leaflets must float horizontally";
            foreach (double age in new[] { .35, .7, 1.0 })
            {
                var plant=gen.Create(seed,1); gen.Grow(plant,age,1,null);
                if (plant.Organs.Where(o => o.Type == OrganType.Leaf).Any(o => o.Start.Y < 0 || o.End.Y < 0))
                    return "pondstars leaf organs must remain above water/ground plane";
                foreach (int detail in new[] { 0, 1, 2 })
                {
                    var assembly=PlantCompiler.Compile(plant,detail);
                    var shapeMeshes=plant.Shapes.Select(s => PlantCompiler.BuildShapeMesh(s,detail)).ToArray();
                    var flat=PlantCompiler.Flatten(plant,assembly,shapeMeshes);
                    if (flat.VertexCount == 0 || Enumerable.Range(0,flat.VertexCount).Any(v => flat.Position(v).Y < -0.001))
                        return "pondstars assembly must remain above water/ground plane";
                    var leafInstances = assembly.Instances.Where(i => plant.Shapes[i.ShapeId].SurfaceForm == OrganSurfaceForm.Lamina).ToArray();
                    if (leafInstances.Length == 0) return "pondstars leaflets must be visible throughout growth";
                    foreach (var shapeId in leafInstances.Select(i => i.ShapeId).Distinct())
                    {
                        var mesh=shapeMeshes[shapeId];
                        if (mesh.VertexCount == 0 || mesh.TriangleCount == 0 ||
                            Enumerable.Range(0,mesh.VertexCount).Any(v => !mesh.Position(v).IsFinite || !mesh.NormalAt(v).IsFinite))
                            return "pondstars Lamina surfaces must remain complete and finite at every LOD";
                    }
                }
            }
            var pitcher = HerbGraphSpecies.Create(new FloraSpeciesDef { Id="pitcher_plant", Height=1, RadiusAtMax=.5 })!.PlanFor(seed,1);
            foreach (var shape in pitcher.Shapes.Where(s => s.Name.StartsWith("pitcher_plant_curved_vessel_")))
                foreach (int detail in new[] { 0, 1, 2 })
                {
                    var mesh=PlantCompiler.BuildShapeMesh(shape,detail);
                    if (!mesh.UV2.Where((_,i) => i%2==1).Any(v => v == -2) || !mesh.UV2.Where((_,i) => i%2==1).Any(v => v == -3))
                        return "pitcher outer and inner walls must reach the live pitcher material";
                }
            var cinderGen = HerbGraphSpecies.Create(new FloraSpeciesDef { Id="cinderberry", Height=.1, RadiusAtMax=.3 })!;
            var cinderPlant = cinderGen.Create(seed, 1);
            cinderGen.Grow(cinderPlant, 1.0, 1.0, null);
            int fruitShape = Array.FindIndex(cinderPlant.Shapes, s => s.Name == "cinderberry_ember_fruit");
            int calyxShape = Array.FindIndex(cinderPlant.Shapes, s => s.Name == "cinderberry_calyx");
            if (fruitShape < 0 || calyxShape < 0) return "cinderberry must define fruit and calyx shapes";
            int fruitCount = 0;
            foreach (var o in cinderPlant.Organs)
            {
                if (o.ShapeId != fruitShape && o.ShapeId != calyxShape) continue;
                if (o.Parent < 0) return "cinderberry fruit/calyx must have a pedicel parent";
                var ped = cinderPlant.Organs[o.Parent];
                if ((o.Start - ped.End).Length > 0.001)
                    return $"cinderberry {cinderPlant.Shapes[o.ShapeId].Name} detached from pedicel end by {(o.Start - ped.End).Length * 1000:F2} mm";
                if (o.ShapeId == fruitShape)
                {
                    fruitCount++;
                    if (o.End.Y < 0) return $"cinderberry fruit tip dips below ground: {o.End.Y:F4}";
                }
            }
            if (fruitCount == 0) return "cinderberry must produce ember fruits at maturity";
        }
        return null;
    }
}
