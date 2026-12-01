using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicMidge(MeshData m)
    {
        // Fantastical needle-firefly: sleek pronotal shield hood over tucked head,
        // 1.75x elongated 8-segment tapered needle abdomen ending in a 3-segment
        // opal-iridescent / spectrum-pulsing lantern (region 9), bronze elytral
        // wing-cases (region 6, role 2) over longer iridescent hindwings (region 5, role 2),
        // pectinate sensory antennae, and 6 slender 4-segment legs.

        // Tucked head capsule & short mouthparts
        BodySegment(m, new Vec3(0.205, 0.114, 0), new Vec3(0.044, 0.038, 0.046), 12, 18,
            (a, b) => Region(0.92, b, 1), pitch: -0.22);
        BodySegment(m, new Vec3(0.240, 0.094, 0), new Vec3(0.018, 0.014, 0.016), 6, 10,
            (a, b) => Region(0.97, b, 7), pitch: -0.4);

        // Sleek pronotal shield hood + compact mesothorax (replaces humped dipteran scutum)
        BodySegment(m, new Vec3(0.135, 0.128, 0), new Vec3(0.095, 0.032, 0.066), 14, 22,
            (a, b) => Region(0.72, b, Math.Cos(b * Math.Tau) < -0.45 ? 3 : 1), pitch: -0.06);
        BodySegment(m, new Vec3(0.025, 0.118, 0), new Vec3(0.085, 0.038, 0.050), 12, 20,
            (a, b) => Region(0.60, b, Math.Cos(b * Math.Tau) < -0.45 ? 3 : 1));

        // 1.75x elongated 8-segment needle abdomen; terminal 3 segments form the lantern organ (region 9)
        for (int s = 0; s < 8; s++)
        {
            double t = s / 7.0;
            double x = -0.045 - t * 0.480;
            double y = 0.116 - 0.010 * Math.Sin(Math.PI * t) - t * 0.012;
            double r = 0.025 * (0.80 + 0.28 * Math.Sin(Math.PI * Math.Pow(t, 0.65))) * (1.0 - 0.50 * t);
            int reg = s >= 5 ? 9 : 1;
            BodySegment(m, new Vec3(x, y, 0), new Vec3(0.046, r * 0.88, r), 10, 16,
                (a, b) => Region(0.45 - t * 0.40, b, reg), pitch: -0.04 * t);
        }

        foreach (double side in new[] { -1.0, 1.0 })
        {
            // Compound eyes tucked under pronotal margin
            BodySegment(m, new Vec3(0.215, 0.122, 0.038 * side), new Vec3(0.024, 0.026, 0.020), 10, 16,
                (a, b) => Region(0.95, b, 2));

            // Pectinate (feathery comb) 5-station antennae (role 3)
            var antRoot = new Vec3(0.238, 0.125, 0.020 * side);
            var antPath = new[]
            {
                antRoot,
                antRoot + new Vec3(0.045, 0.022, 0.025 * side),
                antRoot + new Vec3(0.105, 0.034, 0.055 * side),
                antRoot + new Vec3(0.165, 0.028, 0.082 * side),
                antRoot + new Vec3(0.215, 0.012, 0.098 * side),
            };
            DetailedTube(m, antRoot, antPath, new[] { 0.0050, 0.0040, 0.0030, 0.0020, 0.0008 }, role: 3, sides: 6);
            for (int k = 1; k <= 7; k++)
            {
                double u = k / 8.0;
                double st = u * (antPath.Length - 1);
                int seg = Math.Min(antPath.Length - 2, (int)st);
                var p = FaunaCurvePoint(antPath, seg, st - seg);
                double combLen = 0.024 * Math.Sin(Math.PI * (0.15 + 0.75 * u));
                foreach (double dir in new[] { -1.0, 1.0 })
                    DetailedTube(m, antRoot, new[] { p, p + new Vec3(-0.008, 0.006, dir * combLen * side) },
                        new[] { 0.0018, 0.0005 }, role: 3, sides: 6);
            }

            // Short translucent bronze-tinted elytral wing-cases (region 6, role 2)
            ElytronCase(new Vec3(0.085, 0.145, 0.032 * side), side);

            // Longer iridescent hindwings (region 5, role 2)
            MidgeWing(new Vec3(0.045, 0.140, 0.030 * side), side);

            // 3 pairs of slender 4-segment legs seated cleanly under slender thorax
            for (int leg = 0; leg < 3; leg++)
            {
                double x = 0.100 - leg * 0.060;
                double sweep = (1 - leg) * 0.050;
                var root = new Vec3(x, 0.090, 0.036 * side);
                var knee = new Vec3(x + sweep * 0.5, 0.112, 0.112 * side);
                var ankle = new Vec3(x + sweep * 0.9 - 0.03, 0.042, 0.172 * side);
                var foot = new Vec3(x + sweep * 1.1 - 0.06, 0.005, 0.210 * side);
                DetailedTube(m, root, new[] { root, knee, ankle, foot },
                    new[] { 0.0075, 0.0052, 0.0034, 0.0014 }, sides: 6);
            }
        }
        m.RecomputeNormals();

        void ElytronCase(Vec3 root, double side)
        {
            const int around = 24, radial = 6;
            int first = m.VertexCount;
            for (int ring = 0; ring <= radial; ring++)
            {
                double f = ring / (double)radial;
                for (int k = 0; k <= around; k++)
                {
                    double a = k / (double)around * Math.Tau;
                    double u = 0.5 * (1.0 - Math.Cos(a));
                    double chord = Math.Sin(a) * (0.042 * Math.Sin(Math.PI * Math.Pow(u, 0.65)));
                    double x = (-0.23 * u + chord * 0.35) * f;
                    double z = (0.062 * u + chord * 0.45) * f * side;
                    double y = (0.018 * Math.Sin(Math.PI * f) + 0.006 * Math.Sin(a)) * f;
                    var off = new Vec3(x, y, z);
                    m.AddVertex(root + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, k / (double)around, 6, 2);
                }
            }
            for (int ring = 0; ring < radial; ring++)
                for (int k = 0; k < around; k++)
                {
                    int a = first + ring * (around + 1) + k, b = a + around + 1;
                    m.AddTriangle(a, b, a + 1);
                    m.AddTriangle(a + 1, b, b + 1);
                }
        }

        void MidgeWing(Vec3 root, double side)
        {
            const int around = 30, radial = 9;
            int first = m.VertexCount;
            for (int ring = 0; ring <= radial; ring++)
            {
                double f = ring / (double)radial;
                for (int k = 0; k <= around; k++)
                {
                    double a = k / (double)around * Math.Tau;
                    // Longer iridescent hindwing swept cleanly aft
                    double u = 0.5 * (1.0 - Math.Cos(a));
                    double chord = Math.Sin(a) * (0.095 * (0.4 + 0.6 * Math.Sin(Math.PI * Math.Pow(u, 0.7))));
                    double span = u * 0.44;
                    double x = (-0.26 * u + chord) * f;
                    double z = span * f * side;
                    double y = (0.018 * Math.Sin(Math.PI * f) + 0.006 * Math.Sin(a)) * f;
                    var off = new Vec3(x, y, z);
                    m.AddVertex(root + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, k / (double)around, 5, 2);
                }
            }
            for (int ring = 0; ring < radial; ring++)
                for (int k = 0; k < around; k++)
                {
                    int a = first + ring * (around + 1) + k, b = a + around + 1;
                    m.AddTriangle(a, b, a + 1);
                    m.AddTriangle(a + 1, b, b + 1);
                }
        }
    }
}
