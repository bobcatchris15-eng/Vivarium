using System;
using System.Linq;
using Vivarium.Sim.Content;
using Vivarium.Sim.Core;
using Vivarium.Sim.Geometry;

namespace Vivarium.Sim.Repr.Plant;

public sealed class Sheet18GeometrySelfTest : IReprSelfTest
{
    public string Name => "plant.sheet18Geometry";
    public string? Run()
    {
        foreach (ulong seed in new ulong[] { 7, 91, 804584441 })
        {
            var gen = CryptogamGraphSpecies.Create(new FloraSpeciesDef { Id = "starsplit", Height = 1, RadiusAtMax = 1 })!;
            var plan = gen.PlanFor(seed, 1);
            var rays = plan.Items.Where(o => o.Type == OrganType.Flower && plan.Shapes[o.ShapeId].Name == "starsplit_ray").ToArray();
            var sacs = plan.Items.Where(o => o.Type == OrganType.Flower && plan.Shapes[o.ShapeId].Name == "starsplit_spore_sac").ToArray();
            var peristomes = plan.Items.Where(o => o.Type == OrganType.Flower && plan.Shapes[o.ShapeId].Name == "starsplit_peristome").ToArray();
            if (rays.Length is < 6 or > 8) return "starsplit needs 6-8 recurved exoperidium star rays";
            if (sacs.Length != 1 || peristomes.Length != 1) return "starsplit needs one exposed central spore sac and peristome";

            var rayShape = plan.Shapes[rays[0].ShapeId];
            if (rayShape.SurfaceForm != OrganSurfaceForm.SucculentBlade || rayShape.MidribCurl >= -0.3f)
                return "starsplit rays must use downward-recurved SucculentBlade lobes";
            if (sacs[0].P1.Y <= rays.Average(r => r.P0.Y) + 0.5)
                return "starsplit spore sac must sit exposed above the star collar";

            foreach (int lod in new[] { 0, 1, 2 })
            {
                foreach (var s in plan.Shapes)
                {
                    var mesh = PlantCompiler.BuildShapeMesh(s, lod);
                    if (mesh.VertexCount == 0 || mesh.TriangleCount == 0 ||
                        mesh.Positions.Any(v => !float.IsFinite(v)) || mesh.Normals.Any(v => !float.IsFinite(v)))
                        return $"invalid starsplit shape '{s.Name}' at LOD {lod}";
                }
                foreach (double age in new[] { .35, .7, 1.0 })
                {
                    var plant = gen.Create(seed, 1);
                    gen.Grow(plant, age, 1, null);
                    var assembly = PlantCompiler.Compile(plant, lod);
                    if (assembly.Wood.Positions.Any(v => !float.IsFinite(v))) return "invalid starsplit assembly";
                    if (plant.LocalBounds.Min.Y > 0.01) return "starsplit must remain grounded";
                }
            }
        }
        return null;
    }
}
