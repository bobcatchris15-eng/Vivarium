using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicShrimp(MeshData m)
    {
        // Translucent freshwater glass/ember shrimp: contoured cephalothorax carapace
        // with serrated rostrum, 6 overlapping arched abdominal pleura plates,
        // 5-blade fanned uropod/telson tail fan, stalked eyes, sweeping antennules
        // and long antennae, 5 pairs of jointed pereiopods (front 2 chelate), and
        // 5 pairs of swimming pleopods.

        // Cephalothorax carapace + ventral sternum
        BodySegment(m, new Vec3(0.18, 0.195, 0), new Vec3(0.215, 0.105, 0.088), 16, 24,
            (a, b) => Region(0.84 - a * 0.24, b, Math.Cos(b * Math.Tau) < -0.45 ? 3 : 1), pitch: 0.06);

        // Longer upward-swept serrated glass rostrum horn
        var rostrum = new[]
        {
            new Vec3(0.36, 0.245, 0),
            new Vec3(0.45, 0.265, 0),
            new Vec3(0.54, 0.285, 0),
            new Vec3(0.62, 0.305, 0)
        };
        Primitives.Tube(m, rostrum, new[] { 0.018, 0.012, 0.006, 0.002 }, 6, (i, v) => Region(0.95, v, 1));
        for (int d = 0; d < 5; d++)
        {
            double u = 0.16 + d * 0.17;
            var baseP = new Vec3(0.36 + u * 0.26, 0.245 + u * 0.060 + 0.009 * (1.0 - u * 0.7), 0);
            Primitives.Tube(m, new[] { baseP, baseP + new Vec3(0.013, 0.014, 0) }, new[] { 0.0038, 0.0007 }, 6,
                (i, v) => Region(0.96, v, 1));
        }

        // 6 overlapping arched abdominal segments
        for (int s = 0; s < 6; s++)
        {
            double t = s / 5.0;
            double x = -0.02 - t * 0.41;
            double y = 0.195 - t * t * 0.088;
            double r = 0.088 * (1.0 - t * 0.54);
            BodySegment(m, new Vec3(x, y, 0), new Vec3(0.068 * (1.0 - t * 0.15), r, r * 0.84), 10, 18,
                (a, b) => Region(0.55 - t * 0.45, b, Math.Cos(b * Math.Tau) < -0.5 ? 3 : 1), pitch: -0.08 - t * 0.55);
        }

        // 5-blade tail fan (telson + 4 uropods, role 2, region 5)
        var tailRoot = new Vec3(-0.46, 0.105, 0);
        foreach (double fanAngle in new[] { -0.68, -0.34, 0.0, 0.34, 0.68 })
        {
            double len = fanAngle == 0.0 ? 0.155 : 0.145;
            double wid = fanAngle == 0.0 ? 0.024 : 0.032;
            double ca = Math.Cos(fanAngle), sa = Math.Sin(fanAngle);
            int first = m.VertexCount;
            const int rSteps = 4, sSteps = 4;
            for (int r = 0; r <= rSteps; r++)
            {
                double f = r / (double)rSteps;
                for (int s = 0; s <= sSteps; s++)
                {
                    double u = s / (double)sSteps * 2.0 - 1.0;
                    double lx = -f * len;
                    double lz = u * wid * Math.Sin(Math.PI * (0.2 + 0.75 * f));
                    double ly = -0.020 * f;
                    var off = new Vec3(lx * ca - lz * sa, ly, lx * sa + lz * ca);
                    m.AddVertex(tailRoot + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, s / (double)sSteps, 5, 2);
                }
            }
            for (int r = 0; r < rSteps; r++)
                for (int s = 0; s < sSteps; s++)
                {
                    int a = first + r * (sSteps + 1) + s, b = a + sSteps + 1;
                    m.AddTriangle(a, b, a + 1);
                    m.AddTriangle(a + 1, b, b + 1);
                }
        }

        foreach (double side in new[] { -1.0, 1.0 })
        {
            // Stalked compound eyes
            var eyeRoot = new Vec3(0.36, 0.225, 0.032 * side);
            var eyeCenter = new Vec3(0.395, 0.248, 0.062 * side);
            DetailedTube(m, eyeRoot, new[] { eyeRoot, eyeCenter }, new[] { 0.012, 0.010 }, region: 1, role: 3, sides: 6);
            SensoryEye(m, eyeCenter, new Vec3(0.024, 0.022, 0.022), eyeRoot);

            // Short sweeping antennules (biramous feelers)
            var antuleRoot = new Vec3(0.40, 0.215, 0.028 * side);
            DetailedTube(m, antuleRoot, new[]
            {
                antuleRoot,
                antuleRoot + new Vec3(0.12, 0.04, 0.04 * side),
                antuleRoot + new Vec3(0.26, 0.06, 0.08 * side)
            }, new[] { 0.008, 0.005, 0.0018 }, role: 3, sides: 5);

            // Long graceful curved antennae
            var antRoot = new Vec3(0.39, 0.195, 0.042 * side);
            DetailedTube(m, antRoot, new[]
            {
                antRoot,
                new Vec3(0.56, 0.24, 0.12 * side),
                new Vec3(0.76, 0.25, 0.24 * side),
                new Vec3(0.98, 0.20, 0.34 * side),
                new Vec3(1.18, 0.12, 0.40 * side)
            }, new[] { 0.009, 0.0065, 0.0045, 0.0028, 0.0012 }, role: 3, sides: 6);

            // 5 pairs of jointed walking pereiopods (first 2 pairs with chelae)
            for (int leg = 0; leg < 5; leg++)
            {
                double x = 0.29 - leg * 0.068;
                var root = new Vec3(x, 0.115, 0.048 * side);
                var knee = new Vec3(x + 0.045 - leg * 0.01, 0.065, 0.115 * side);
                var foot = new Vec3(x + 0.075 - leg * 0.02, 0.005, 0.145 * side);
                DetailedTube(m, root, new[] { root, knee, foot }, new[] { 0.010, 0.007, 0.0035 }, sides: 6);
                if (leg < 2)
                {
                    // Delicate pincer tips sharing pereiopod root
                    DetailedTube(m, root, new[] { foot, foot + new Vec3(0.025, 0.004, 0.006 * side) },
                        new[] { 0.0035, 0.0012 }, distal: true, sides: 4);
                    DetailedTube(m, root, new[] { foot, foot + new Vec3(0.022, -0.002, -0.004 * side) },
                        new[] { 0.0030, 0.0010 }, distal: true, sides: 4);
                }
            }

            // 5 pairs of swimming pleopods under abdominal segments
            for (int p = 0; p < 5; p++)
            {
                double t = p / 4.0;
                double x = -0.04 - t * 0.28;
                double y = 0.125 - t * t * 0.055;
                var root = new Vec3(x, y, 0.032 * side);
                DetailedTube(m, root, new[]
                {
                    root,
                    root + new Vec3(-0.02, -0.034, 0.018 * side),
                    root + new Vec3(-0.04, -0.058, 0.026 * side)
                }, new[] { 0.007, 0.005, 0.0018 }, sides: 5);
            }
        }
        m.RecomputeNormals();
    }
}
