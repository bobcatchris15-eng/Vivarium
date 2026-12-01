using Vivarium.Sim.Content;
using Vivarium.Sim.Core;
using Vivarium.Sim.Flora;

namespace Vivarium.Sim.Repr.Plant;

/// <summary>Deterministic post-life pose of a plant's original organ graph.</summary>
public static class DeadPlantPose
{
    public static double Decay(DeadPlantStage stage, double progress)
    {
        double p = MathD.Clamp01(progress);
        return stage switch
        {
            DeadPlantStage.StandingDead => .01 + .51 * p,
            DeadPlantStage.Collapsing => .52 + .16 * p,
            DeadPlantStage.Fallen => .68 + .17 * p,
            _ => .85 + .15 * p
        };
    }

    public static double LeafRetention(FloraSpeciesDef species, double decay)
    {
        // Trees shed foliage early, while soft plants retain dry, folded blades as they fall.
        double end = species.IsTree ? .58 : species.IsShrub && !species.Tags.Contains("herbaceous") ? .80 : 1.12;
        return 1 - PlantMath.Smooth((decay - .12) / (end - .12));
    }

    public static double Lean(DeadPlantStage stage, double progress, double groundPitch)
    {
        double p = MathD.Clamp01(progress);
        double landed = 1.49 - Math.Clamp(groundPitch, -.07, .34);
        return stage switch
        {
            DeadPlantStage.StandingDead => .10 * PlantMath.Smooth(p),
            DeadPlantStage.Collapsing => MathD.Lerp(.10, landed, PlantMath.Smooth(p)),
            _ => landed
        };
    }

    public static double HeightAboveGroundScale(DeadPlantStage stage, double progress)
    {
        return stage switch
        {
            DeadPlantStage.StandingDead => 1,
            DeadPlantStage.Collapsing => MathD.Lerp(1, .36, PlantMath.Smooth((progress - .65) / .35)),
            DeadPlantStage.Fallen => .36,
            _ => MathD.Lerp(.36, .20, PlantMath.Smooth(progress))
        };
    }

    public static void Apply(PlantDescriptor plant, FloraSpeciesDef species, DeadPlantStage stage,
        double progress, double heading, double groundPitch)
    {
        double decay = Decay(stage, progress);
        double retention = LeafRetention(species, decay);
        double tilt = Lean(stage, progress, groundPitch);
        double settle = HeightAboveGroundScale(stage, progress);
        double grade = Math.Tan(Math.Clamp(groundPitch, -.07, .34));
        // Rotate toward the same world heading regardless of the living plant's yaw.
        var fall = PlantMath.Horizontal(heading + plant.Yaw);
        var hinge = Vec3.Up.Cross(fall);

        Vec3 Bend(Vec3 v)
        {
            var rotated = PlantMath.Rotate(v, hinge, tilt);
            // After impact, branches sag toward the sampled support plane while the root pivot
            // and all stem junctions stay in the same frame.
            double floor = rotated.Dot(fall) * grade;
            return new Vec3(rotated.X, MathD.Lerp(floor, rotated.Y, settle), rotated.Z);
        }

        var shed = new bool[plant.Organs.Length];
        for (int i = 0; i < plant.Organs.Length; i++)
        {
            var organ = plant.Organs[i];
            double sample = (organ.Seed & 0xffff) / 65536.0;
            bool leaf = organ.Type is OrganType.Leaf or OrganType.Leaflet;
            bool reproductive = organ.Type is OrganType.Flower or OrganType.Fruit;
            bool fineBranch = organ.Parent >= 0 && (organ.Type == OrganType.Petiole
                || (organ.Type == OrganType.Axis && organ.Order >= 2 && organ.RadiusStart < .012f));
            // Keep major axes and let dry fine shoots disappear with their descendants.
            shed[i] = (organ.Parent >= 0 && shed[organ.Parent])
                || (leaf && sample >= retention)
                || (reproductive && decay > .06 + .13 * sample)
                || (fineBranch && decay > .84 + .16 * sample);
            organ.Flags |= OrganFlags.Dead;
            if (shed[i]) organ.Flags |= OrganFlags.Hidden;
            if (leaf && !shed[i])
            {
                var blade = organ.End - organ.Start;
                var lateral = PlantMath.SafeNormal(organ.Up.Cross(blade), PlantMath.Perpendicular(organ.Up));
                double wilt = PlantMath.Smooth(decay / .57) * (.65 + .55 * sample);
                var curled = PlantMath.Rotate(blade, lateral, wilt) * (1 - .20 * wilt);
                organ.End = organ.Start + curled;
                organ.Up = PlantMath.Rotate(organ.Up, lateral, wilt);
                organ.RadiusStart *= (float)(1 - .40 * wilt);
            }
            organ.Start = Bend(organ.Start);
            organ.End = Bend(organ.End);
            organ.StartTangent = Bend(organ.StartTangent);
            organ.EndTangent = Bend(organ.EndTangent);
            organ.Up = PlantMath.SafeNormal(Bend(organ.Up), Vec3.Up);
            organ.Health = 0;
            plant.Organs[i] = organ;
        }
        plant.Decay = (float)decay;
        PlanGenerator.Summarize(plant);
    }
}
