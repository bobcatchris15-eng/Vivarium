using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicSpringtail(MeshData m)
    {
        // High-resolution entomobryid collembolan: smooth sculpted head with
        // lateral ocellar patches, 4-segment elbowed antennae, 3 thoracic + 6
        // abdominal tergite rings, ventral collophore, 6 DetailedTube IK legs,
        // and folded jumping furcula (role 5).

        // Sculpted head capsule & clypeus
        BodySegment(m, new Vec3(0.36, 0.165, 0), new Vec3(0.095, 0.085, 0.080), 12, 18,
            (a, b) => Region(0.90, b, 1), pitch: -0.22);
        BodySegment(m, new Vec3(0.43, 0.105, 0), new Vec3(0.040, 0.032, 0.032), 8, 12,
            (a, b) => Region(0.96, b, 1), pitch: -0.45);

        // 3 thoracic segments (T1..T3)
        BodySegment(m, new Vec3(0.24, 0.165, 0), new Vec3(0.044, 0.082, 0.085), 8, 16, (a, b) => Region(0.78, b, 1));
        BodySegment(m, new Vec3(0.15, 0.172, 0), new Vec3(0.050, 0.090, 0.092), 8, 16, (a, b) => Region(0.70, b, 1));
        BodySegment(m, new Vec3(0.05, 0.170, 0), new Vec3(0.052, 0.090, 0.092), 8, 16, (a, b) => Region(0.62, b, 1));

        // 6 abdominal segments (A1..A6)
        (double X, double Y, double RX, double RY, double RZ, double U)[] ab =
        {
            (-0.05, 0.165, 0.050, 0.086, 0.088, 0.54),
            (-0.14, 0.160, 0.048, 0.082, 0.082, 0.46),
            (-0.22, 0.152, 0.046, 0.076, 0.075, 0.38),
            (-0.29, 0.142, 0.044, 0.068, 0.065, 0.30),
            (-0.36, 0.130, 0.040, 0.058, 0.052, 0.22),
            (-0.42, 0.115, 0.034, 0.042, 0.038, 0.14),
        };
        foreach (var s in ab)
            BodySegment(m, new Vec3(s.X, s.Y, 0), new Vec3(s.RX, s.RY, s.RZ), 8, 16, (a, b) => Region(s.U, b, 1));

        // Ventral sternum & collophore tube
        BodySegment(m, new Vec3(-0.06, 0.082, 0), new Vec3(0.36, 0.030, 0.062), 8, 14, (a, b) => Region(0.50, b, 3));
        BodySegment(m, new Vec3(-0.03, 0.045, 0), new Vec3(0.022, 0.028, 0.018), 6, 10, (a, b) => Region(0.50, b, 3));

        foreach (double z in new[] { -1.0, 1.0 })
        {
            // Lateral ocellar eye patches
            BodySegment(m, new Vec3(0.38, 0.195, 0.062 * z), new Vec3(0.022, 0.017, 0.014), 8, 12,
                (a, b) => Region(0.98, b, 2));

            // 4-segmented elbowed antennae (role 3)
            var antSocket = new Vec3(0.42, 0.18, 0.045 * z);
            var ant1 = antSocket + new Vec3(0.07, 0.025, 0.040 * z);
            var ant2 = ant1 + new Vec3(0.08, 0.010, 0.060 * z);
            var ant3 = ant2 + new Vec3(0.09, -0.018, 0.035 * z);
            var ant4 = ant3 + new Vec3(0.09, -0.035, 0.015 * z);
            DetailedTube(m, antSocket, new[] { antSocket, ant1, ant2, ant3, ant4 },
                new[] { 0.015, 0.012, 0.009, 0.006, 0.003 }, role: 3, sides: 8);

            // 3 pairs of DetailedTube jointed legs (registers real 2-link knee IK!)
            for (int leg = 0; leg < 3; leg++)
            {
                double legX = 0.24 - leg * 0.095;
                double sweep = (leg - 1) * -0.018;
                var pCoxa = new Vec3(legX, 0.088, 0.052 * z);
                var pFemur = new Vec3(legX + sweep * 0.3, 0.092, 0.088 * z);
                var pTibia = new Vec3(legX + sweep * 0.7, 0.055, 0.125 * z);
                var pClaw = new Vec3(legX + sweep * 1.4, 0.004, 0.160 * z);
                DetailedTube(m, pCoxa, new[] { pCoxa, pFemur, pTibia, pClaw },
                    new[] { 0.014, 0.012, 0.008, 0.0035 }, sides: 8);
                DetailedTube(m, pCoxa, new[] { pClaw, pClaw + new Vec3(0.008, -0.002, 0.012 * z) },
                    new[] { 0.003, 0.0008 }, distal: true, sides: 6);
            }
        }

        // Folded jumping fork (furcula: manubrium + paired dentes + hooked mucro, role 5)
        var manuAttach = new Vec3(-0.31, 0.068, 0);
        DetailedTube(m, manuAttach, new[] { manuAttach, new Vec3(-0.22, 0.042, 0), new Vec3(-0.14, 0.026, 0) },
            new[] { 0.015, 0.012, 0.009 }, role: 5, sides: 8);
        foreach (double z in new[] { -1.0, 1.0 })
        {
            var densAttach = new Vec3(-0.14, 0.026, 0.009 * z);
            DetailedTube(m, densAttach, new[]
            {
                densAttach,
                new Vec3(-0.07, 0.022, 0.022 * z),
                new Vec3( 0.00, 0.022, 0.024 * z),
                new Vec3( 0.026, 0.028, 0.018 * z)
            }, new[] { 0.009, 0.007, 0.005, 0.0025 }, role: 5, sides: 6);
        }

        double lift = 0.002 - m.Bounds().Min.Y;
        for (int i = 0; i < m.VertexCount; i++) m.Positions[i * 3 + 1] += (float)lift;
        m.RecomputeNormals();
    }
}
