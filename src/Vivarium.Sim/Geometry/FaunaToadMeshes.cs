using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicToad(MeshData m, ulong visualSeed)
    {
        // Continuous sculpted amphibian head + trunk envelope (like CinematicSalamander),
        // with integrated brow ridges, parotoid glands, inflatable vocal throat sac (region 8),
        // mouth seam (region 7), golden-iris eyes (2/5/6), dermal warts, and DetailedTube
        // fore/hind limbs so RegisterFaunaJoint enables true two-link knee IK during crawl.

        // Continuous head-to-urostyle profile: (x, centerY, widthZ, heightY)
        double[][] profile =
        {
            new[] {  0.435, 0.168, 0.010, 0.008 },
            new[] {  0.405, 0.180, 0.115, 0.055 },
            new[] {  0.340, 0.200, 0.195, 0.095 },
            new[] {  0.240, 0.215, 0.232, 0.125 },
            new[] {  0.115, 0.210, 0.248, 0.150 },
            new[] { -0.040, 0.198, 0.262, 0.168 },
            new[] { -0.200, 0.185, 0.248, 0.162 },
            new[] { -0.320, 0.168, 0.190, 0.125 },
            new[] { -0.395, 0.145, 0.092, 0.068 },
            new[] { -0.435, 0.128, 0.010, 0.008 },
        };
        var rings = new List<double[]>();
        for (int k = 0; k < profile.Length - 1; k++)
            for (int j = 0; j < 4; j++)
            {
                double t = j / 4.0;
                var a = profile[Math.Max(0, k - 1)]; var b = profile[k];
                var c = profile[k + 1]; var d = profile[Math.Min(profile.Length - 1, k + 2)];
                var row = new double[4];
                for (int n = 0; n < 4; n++)
                    row[n] = 0.5 * (2 * b[n] + (-a[n] + c[n]) * t + (2 * a[n] - 5 * b[n] + 4 * c[n] - d[n]) * t * t
                        + (-a[n] + 3 * b[n] - 3 * c[n] + d[n]) * t * t * t);
                row[2] = Math.Max(0.004, row[2]); row[3] = Math.Max(0.004, row[3]);
                rings.Add(row);
            }
        rings.Add(profile[^1]);

        const int sides = 32;
        int start = m.VertexCount;
        for (int i = 0; i < rings.Count; i++)
            for (int j = 0; j <= sides; j++)
            {
                var row = rings[i];
                double a = Math.Tau * j / sides;
                double sa = Math.Sin(a), ca = Math.Cos(a);
                // Smooth C1 mandibular curve (replaces hard sa < 0 step/brim)
                double below = Math.Clamp((-sa + 0.18) / 0.36, 0.0, 1.0);
                double sBelow = below * below * (3.0 - 2.0 * below);
                double squashY = 1.0 - 0.16 * sBelow;
                var p = new Vec3(row[0], row[1] + row[3] * sa * squashY, row[2] * ca);
                // Integrated parotoid glands behind the eyes and cranial brow ridges
                double parotoid = 0.028 * Math.Exp(-Math.Pow((p.X - 0.085) / 0.095, 2) - Math.Pow((Math.Abs(p.Z) - 0.165) / 0.055, 2)) * Math.Max(0, sa);
                double urostyle = 0.015 * Math.Exp(-Math.Pow((p.X + 0.22) / 0.14, 2) - Math.Pow(p.Z / 0.045, 2)) * Math.Max(0, sa);
                p = new Vec3(p.X, p.Y + parotoid + urostyle, p.Z);
                int reg = sa < -0.50 ? 3 : 1;
                m.AddVertex(p, Vec3.Up, Body, 0, (p.X + 0.435) / 0.870, (double)j / sides, reg, 0);
            }
        for (int i = 0; i < rings.Count - 1; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = start + i * (sides + 1) + j, b = a + sides + 1;
                m.AddTriangle(a, b, a + 1);
                m.AddTriangle(a + 1, b, b + 1);
            }
        foreach (int i in new[] { 0, rings.Count - 1 })
        {
            int centre = m.VertexCount;
            var row = rings[i];
            m.AddVertex(new Vec3(row[0], row[1], 0), Vec3.Up, Body, 0, i == 0 ? 1 : 0, 0.5, 1, 0);
            for (int j = 0; j < sides; j++)
            {
                int a = start + i * (sides + 1) + j;
                m.AddTriangle(centre, i == 0 ? a + 1 : a, i == 0 ? a : a + 1);
            }
        }

        // Enlarged translucent bronze-amber vocal throat sac (region 8, independent respiration)
        BodySegment(m, new Vec3(0.195, 0.052, 0), new Vec3(0.135, 0.055, 0.138), 12, 20,
            (a, b) => Region(a, b, 8));

        // Flush mouth seam following the exact interpolated jaw ring contour at sa = -0.18
        var mouth = new List<Vec3>();
        const double mouthSa = -0.18;
        double mouthCa = Math.Sqrt(1.0 - mouthSa * mouthSa);
        double mouthBelow = Math.Clamp((-mouthSa + 0.18) / 0.36, 0.0, 1.0);
        double mouthSquash = 1.0 - 0.16 * (mouthBelow * mouthBelow * (3.0 - 2.0 * mouthBelow));
        for (int k = 12; k >= 1; k--)
        {
            var r = rings[k];
            mouth.Add(new Vec3(r[0] * 0.992, r[1] + r[3] * mouthSa * mouthSquash, -r[2] * mouthCa * 0.985));
        }
        {
            var r0 = rings[0];
            mouth.Add(new Vec3(r0[0] * 0.994, r0[1] + r0[3] * mouthSa * mouthSquash, 0));
        }
        for (int k = 1; k <= 12; k++)
        {
            var r = rings[k];
            mouth.Add(new Vec3(r[0] * 0.992, r[1] + r[3] * mouthSa * mouthSquash, r[2] * mouthCa * 0.985));
        }
        Primitives.Tube(m, mouth, mouth.Select(_ => 0.0024).ToArray(), 6, (i, v) => Region(i / (double)(mouth.Count - 1), v, 7));

        // Sculpted dorsal pebble-osteoderm bosses (region 1) embedded into the dorsum
        (double X, double Y, double Z, double RX, double RY, double RZ)[] osteoderms =
        {
            ( 0.030, 0.338, 0.095, 0.034, 0.017, 0.030),
            (-0.075, 0.341, 0.112, 0.038, 0.018, 0.034),
            (-0.175, 0.328, 0.102, 0.034, 0.016, 0.030),
            (-0.265, 0.304, 0.078, 0.028, 0.014, 0.025),
        };
        foreach (var o in osteoderms)
            foreach (double side in new[] { -1.0, 1.0 })
                BodySegment(m, new Vec3(o.X, o.Y, o.Z * side), new Vec3(o.RX, o.RY, o.RZ), 8, 12,
                    (a, b) => Region(a, b, 1));

        foreach (double side in new[] { -1.0, 1.0 })
        {
            // Brow ridges, recessed eye dome (2), golden iris (5), horizontal pupil (6), nostrils (7), tympanum (9)
            BodySegment(m, new Vec3(0.280, 0.295, 0.145 * side), new Vec3(0.080, 0.062, 0.062), 12, 18,
                (a, b) => Region(a, b, 1));
            BodySegment(m, new Vec3(0.298, 0.312, 0.178 * side), new Vec3(0.046, 0.038, 0.036), 12, 20,
                (a, b) => Region(a, b, 2));
            BodySegment(m, new Vec3(0.304, 0.314, 0.200 * side), new Vec3(0.036, 0.028, 0.014), 12, 20,
                (a, b) => Region(a, b, 5));
            BodySegment(m, new Vec3(0.305, 0.314, 0.212 * side), new Vec3(0.024, 0.006, 0.004), 10, 16,
                (a, b) => Region(a, b, 6));
            BodySegment(m, new Vec3(0.402, 0.240, 0.068 * side), new Vec3(0.008, 0.005, 0.009), 6, 10,
                (a, b) => Region(a, b, 7));
            BodySegment(m, new Vec3(0.205, 0.258, 0.216 * side), new Vec3(0.026, 0.024, 0.010), 8, 14,
                (a, b) => Region(a, b, 9));

            // Muscular hind & fore limbs built with DetailedTube (triggers RegisterFaunaJoint!)
            var hip = new Vec3(-0.20, 0.175, 0.175 * side);
            var hKnee = new Vec3(-0.34, 0.145, 0.305 * side);
            var hAnkle = new Vec3(-0.17, 0.032, 0.385 * side);
            DetailedTube(m, hip, new[] { hip, hKnee, new Vec3(-0.35, 0.075, 0.365 * side), hAnkle },
                new[] { 0.085, 0.095, 0.054, 0.025 }, sides: 12);

            var shoulder = new Vec3(0.145, 0.165, 0.172 * side);
            var elbow = new Vec3(0.155, 0.095, 0.250 * side);
            var wrist = new Vec3(0.305, 0.024, 0.280 * side);
            DetailedTube(m, shoulder, new[] { shoulder, elbow, wrist },
                new[] { 0.048, 0.040, 0.023 }, sides: 10);

            // Spread digits sharing parent limb root
            for (int digit = 0; digit < 5; digit++)
            {
                double spread = (digit - 2) * 0.023;
                double len = 0.105 - Math.Abs(digit - 2) * 0.020;
                DetailedTube(m, hip, new[]
                {
                    hAnkle,
                    hAnkle + new Vec3(0.045, -0.012, spread * side),
                    hAnkle + new Vec3(len, -0.019, spread * 1.8 * side)
                }, new[] { 0.013, 0.009, 0.004 }, distal: true, sides: 8);
            }
            for (int digit = 0; digit < 4; digit++)
            {
                double spread = (digit - 1.5) * 0.025;
                double len = 0.082 - Math.Abs(digit - 1.5) * 0.018;
                DetailedTube(m, shoulder, new[]
                {
                    wrist,
                    wrist + new Vec3(0.033, -0.010, spread * side),
                    wrist + new Vec3(len, -0.016, spread * 1.5 * side)
                }, new[] { 0.011, 0.007, 0.003 }, distal: true, sides: 8);
            }
        }

        // Organic dermal warts along dorsum & flanks
        var rng = Rng.Keyed(visualSeed, "fauna.toad.warts", 0);
        for (int i = 0; i < 65; i++)
        {
            double x = rng.Range(-0.34, 0.18), angle = rng.Range(-1.15, 1.15);
            double ring = Math.Sqrt(Math.Max(0, 1 - Math.Pow((x + 0.06) / 0.32, 2)));
            var c = new Vec3(x, 0.195 + 0.160 * ring * Math.Cos(angle), 0.248 * ring * Math.Sin(angle));
            double r = rng.Range(0.010, 0.020);
            BodySegment(m, c, new Vec3(r, r * 0.55, r), 5, 8, (a, b) => Region(a, b, 1));
        }

        double lift = 0.002 - m.Bounds().Min.Y;
        for (int i = 0; i < m.VertexCount; i++) m.Positions[i * 3 + 1] += (float)lift;
        m.RecomputeNormals();
    }
}
