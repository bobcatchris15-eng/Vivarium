using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    // All subsidiary geometry carries the same root as its parent appendage. This also
    // keeps the attachment intact under inherited morphs, hinge motion and body bending.
    private static void AttachSpan(MeshData m, int first, Vec3 root, double role, bool distal = false)
    {
        for (int i = first; i < m.VertexCount; i++)
        {
            var off = m.Position(i) - root;
            m.SetColor(i, off.X, off.Y, off.Z, 1);
            if (distal || role != 1) m.UV2[i * 2 + 1] = (float)(role == 1 ? 1.25 : role);
        }
    }

    private static void DetailedTube(MeshData m, Vec3 root, Vec3[] path, double[] radii,
        int region = 4, double role = 1, bool distal = false, int sides = 8)
    {
        var points = new List<Vec3>(); var widths = new List<double>();
        for (int k = 0; k < path.Length - 1; k++)
        {
            for (int j = 0; j < 3; j++)
            {
                double t = j / 3.0;
                points.Add(FaunaCurvePoint(path, k, t));
                widths.Add(MathD.Lerp(radii[k], radii[k + 1], t));
            }
        }
        points.Add(path[^1]); widths.Add(radii[^1]);
        int first = m.VertexCount;
        Appendage(m, points, widths, sides, region, role);
        AttachSpan(m, first, root, role, distal);
        if (role == 1 && !distal && (path[0] - root).LengthSq < 1e-10 && path.Length >= 3)
            RegisterFaunaJoint(m, first, sides, path);
    }

    private static Vec3 FaunaCurvePoint(Vec3[] path, int segment, double t)
    {
        var a = path[Math.Max(0, segment - 1)]; var b = path[segment];
        var c = path[segment + 1]; var d = path[Math.Min(path.Length - 1, segment + 2)];
        double tt = t * t, ttt = tt * t;
        return (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * tt
            + (-a + b * 3 - c * 3 + d) * ttt) * 0.5;
    }

    private static void SensoryEye(MeshData m, Vec3 centre, Vec3 radii, Vec3 root)
    {
        int first = m.VertexCount;
        BodySegment(m, centre, radii, 8, 12, (a, b) => Region(a, b, 2));
        AttachSpan(m, first, root, 3);
    }

    private static void Triops(MeshData m)
    {
        // Thin horseshoe shield with scalloped trilobite-like posterior notch & genal spines,
        // raised median crystal-amber dorsal ocellus (region 8, role 4), and continuous rounded rim.
        int shieldStart = m.VertexCount;
        BodySegment(m, new Vec3(0.135, 0.105, 0), new Vec3(0.34, 0.095, 0.28), 24, 36,
            (a, b) => (Body, 0, a, b, 5, 4));
        for (int i = shieldStart; i < m.VertexCount; i++)
        {
            var p = m.Position(i);
            // Excavate a shallow horseshoe notch along the posterior midline to reveal the abdomen
            if (p.X < 0.0)
            {
                double lateral = Math.Abs(p.Z) / 0.28;
                double notch = Math.Exp(-lateral * lateral * 3.5);
                m.Positions[i * 3] += (float)(0.095 * notch * Math.Clamp(-p.X / 0.20, 0.0, 1.0));
            }
        }
        BodySegment(m, new Vec3(0.11, 0.035, 0), new Vec3(0.27, 0.026, 0.225), 14, 24,
            (a, b) => Region(a, b, 3));
        // Enlarged raised median crystal-amber dorsal ocellus ("third eye" lens, region 8, role 4)
        BodySegment(m, new Vec3(0.308, 0.194, 0), new Vec3(0.018, 0.013, 0.018), 10, 16,
            (a, b) => (Body, 0, a, b, 8, 4));
        var rim = new List<Vec3>();
        for (int k = 0; k <= 72; k++)
        {
            double a = Math.Tau * k / 72;
            double x = 0.135 + 0.335 * Math.Cos(a);
            double z = 0.278 * Math.Sin(a);
            if (x < 0.0)
            {
                double lateral = Math.Abs(z) / 0.278;
                x += 0.092 * Math.Exp(-lateral * lateral * 3.5) * Math.Clamp(-x / 0.20, 0.0, 1.0);
            }
            rim.Add(new Vec3(x, 0.105, z));
        }
        Primitives.Tube(m, rim, rim.Select(_ => 0.0055).ToArray(), 6,
            (i, v) => (Body, 0, i / 72.0, v, 5, 4));
        // Dorsal median keel along the horseshoe shield
        var keel = new List<Vec3>();
        for (int k = 0; k <= 12; k++)
        {
            double t = k / 12.0;
            double x = 0.28 - t * 0.32;
            double u = (x - 0.135) / 0.34;
            double y = 0.105 + 0.095 * Math.Sqrt(Math.Max(0.01, 1.0 - u * u)) + 0.004;
            keel.Add(new Vec3(x, y, 0));
        }
        Primitives.Tube(m, keel, keel.Select((_, idx) => 0.009 * Math.Sin(Math.PI * (0.1 + 0.8 * idx / 12.0))).ToArray(), 6,
            (i, v) => (Body, 0, i / 12.0, v, 5, 4));
        // Sweeping trilobite-like genal spines & scalloped posterior marginal lobes (region 5, role 4)
        foreach (double side in new[] { -1.0, 1.0 })
        {
            Primitives.Tube(m, new[]
            {
                new Vec3(-0.02, 0.103, 0.242 * side),
                new Vec3(-0.16, 0.099, 0.292 * side),
                new Vec3(-0.27, 0.094, 0.312 * side),
                new Vec3(-0.36, 0.088, 0.305 * side),
            }, new[] { 0.020, 0.014, 0.008, 0.0025 }, 8, (i, v) => (Body, 0, i / 3.0, v, 5, 4));
            foreach (var lobe in new[] { (-0.11, 0.105, 0.195), (-0.13, 0.104, 0.130) })
            {
                Primitives.Tube(m, new[]
                {
                    new Vec3(lobe.Item1 + 0.03, lobe.Item2, lobe.Item3 * side),
                    new Vec3(lobe.Item1 - 0.04, lobe.Item2 - 0.003, (lobe.Item3 + 0.012) * side)
                }, new[] { 0.011, 0.002 }, 6, (i, v) => (Body, 0, i, v, 5, 4));
            }
        }
        for (int k = 0; k < 15; k++)
        {
            double t = k / 14.0, x = -0.13 - t * 0.40, r = 0.082 - t * 0.036;
            BodySegment(m, new Vec3(x, 0.070, 0), new Vec3(0.024, r * 0.55, r), 8, 16,
                (a, b) => Region(0.4 - t * 0.4, b, 1));
        }
        foreach (double side in new[] { -1.0, 1.0 })
        {
            // Paired eyes sit near the midline rather than on stalks.
            BodySegment(m, new Vec3(0.275, 0.190, 0.038 * side), new Vec3(0.022, 0.009, 0.016), 10, 16,
                (a, b) => (Body, 0, a, b, 2, 4));
            var tail = new Vec3(-0.53, 0.065, 0.021 * side);
            DetailedTube(m, tail, new[] { tail, tail + new Vec3(-0.14, 0.005, 0.020 * side),
                tail + new Vec3(-0.37, -0.015, 0.055 * side) }, new[] { 0.013, 0.008, 0.002 }, role: 3);
            for (int k = 0; k < 16; k++)
            {
                double x = 0.29 - k * 0.047, reach = 0.20 - k * 0.006;
                var root = new Vec3(x, 0.042, 0.070 * side);
                var end = new Vec3(x - 0.035, 0.009, reach * side);
                DetailedTube(m, root, new[] { root, new Vec3(x - 0.015, 0.015, reach * 0.7 * side), end },
                    new[] { 0.009, 0.012, 0.004 }, sides: 6);
                // Leaf-like swimming lobes and fine marginal filaments share that leg's root.
                int first = m.VertexCount;
                BodySegment(m, end + new Vec3(-0.012, 0.003, 0), new Vec3(0.023, 0.006, 0.020), 5, 8,
                    (a, b) => Region(a, b, 4));
                AttachSpan(m, first, root, 1, distal: true);
                for (int j = 0; j < 3; j++)
                {
                    var p = end + new Vec3(-0.022 + j * 0.014, 0, 0.013 * side);
                    DetailedTube(m, root, new[] { p, p + new Vec3(-0.012, 0, 0.025 * side) },
                        new[] { 0.002, 0.0007 }, distal: true, sides: 4);
                }
            }
            var antenna = new Vec3(0.30, 0.04, 0.10 * side);
            DetailedTube(m, antenna, new[] { antenna, antenna + new Vec3(0.14, 0, 0.20 * side),
                antenna + new Vec3(0.19, 0.025, 0.33 * side) }, new[] { 0.006, 0.004, 0.001 }, role: 3);
        }
        m.RecomputeNormals();
    }

    private static void Millipede(MeshData m)
    {
        // Continuous flexible inner trunk tube so high turn_bend never exposes intersegmental gaps
        var corePath = new List<Vec3>();
        var coreRadii = new List<double>();
        for (int k = 0; k <= 24; k++)
        {
            double t = k / 24.0;
            double x = 0.43 - t * 0.90;
            double r = 0.044 * (0.72 + 0.28 * Math.Sin(Math.PI * t));
            corePath.Add(new Vec3(x, 0.084, 0));
            coreRadii.Add(r);
        }
        Primitives.Tube(m, corePath, coreRadii, 16, (i, v) => Region(1 - i / 24.0, v, 3), Vec3.Up);
        // Rounded anal telson cap
        BodySegment(m, new Vec3(-0.465, 0.084, 0), new Vec3(0.036, 0.038, 0.038), 10, 16,
            (a, b) => Region(0.02, b, 1));

        const int rings = 20;
        for (int k = 0; k < rings; k++)
        {
            double t = k / (double)(rings - 1), x = 0.405 - t * 0.86;
            double r = 0.058 * (0.72 + 0.28 * Math.Sin(Math.PI * t));
            int ringStart = m.VertexCount;
            Primitives.Tube(m, new[] { new Vec3(x + 0.024, 0.084, 0), new Vec3(x, 0.084, 0),
                new Vec3(x - 0.024, 0.084, 0) }, new[] { r * 0.94, r * 1.03, r * 0.94 }, 24,
                (i, v) => Region(1 - i / 2.0, v, 1));
            // Flare lateral keeled paranota (side-plates) on each diplosegment ring
            for (int i = ringStart; i < m.VertexCount; i++)
            {
                var p = m.Position(i);
                double dy = p.Y - 0.084;
                double dz = p.Z;
                double lat = Math.Abs(dz) / Math.Max(0.01, r);
                double axial = 1.0 - Math.Min(1.0, Math.Abs(p.X - x) / 0.025);
                double keelBand = Math.Exp(-Math.Pow((dy - 0.007 * r / 0.058) / (0.36 * r), 2))
                    * Math.Pow(lat, 1.5) * (0.45 + 0.55 * axial);
                m.Positions[i * 3 + 2] += (float)(Math.Sign(dz) * r * 0.40 * keelBand);
                m.Positions[i * 3 + 1] += (float)(0.008 * keelBand);
            }
            if (k == 0) continue; // Collum behind the head has no legs.
            int pairs = k < 4 ? 1 : 2;
            for (int pair = 0; pair < pairs; pair++) foreach (double side in new[] { -1.0, 1.0 })
            {
                var root = new Vec3(x + (pair - (pairs - 1) * 0.5) * 0.019, 0.053, r * 0.72 * side);
                DetailedTube(m, root, new[] { root, root + new Vec3(-0.012, -0.008, 0.056 * side),
                    root + new Vec3(0.010, -0.044, 0.084 * side), root + new Vec3(0.025, -0.050, 0.096 * side) },
                    new[] { 0.007, 0.005, 0.003, 0.0015 }, sides: 6);
            }
        }
        BodySegment(m, new Vec3(0.475, 0.084, 0), new Vec3(0.071, 0.053, 0.064), 16, 24,
            (a, b) => Region(a, b, 1));
        foreach (double side in new[] { -1.0, 1.0 })
        {
            BodySegment(m, new Vec3(0.497, 0.101, 0.058 * side), new Vec3(0.015, 0.012, 0.007), 8, 12,
                (a, b) => Region(a, b, 2));
            var root = new Vec3(0.52, 0.079, 0.034 * side);
            DetailedTube(m, root, new[] { root, root + new Vec3(0.04, 0.018, 0.044 * side),
                root + new Vec3(0.086, 0.025, 0.057 * side), root + new Vec3(0.12, 0.010, 0.05 * side) },
                new[] { 0.009, 0.007, 0.006, 0.003 }, role: 3);
        }
        m.RecomputeNormals();
    }

    private static void AquaticLarva(MeshData m)
    {
        // Predatory aquatic nymph: broad thorax, continuous segmented tapered abdomen,
        // laterally wrapped eyes, visible folded raptorial labial hinge-mask with twin amber hooks,
        // leaf-ribbed dorsal wing pads, six legs, and 3 curved caudal gill lamellae.
        var abPath = new List<Vec3>();
        var abRadii = new List<double>();
        const int abSamples = 45;
        for (int k = 0; k <= abSamples; k++)
        {
            double t = k / (double)abSamples;
            double seg = 1.0 - 0.08 * Math.Pow(0.5 + 0.5 * Math.Cos(t * Math.Tau * 9.0), 4.0);
            double r = 0.066 * (1.0 - 0.65 * t) * seg;
            abPath.Add(new Vec3(0.06 - t * 0.52, 0.088, 0));
            abRadii.Add(r);
        }
        int abFirst = m.VertexCount;
        Primitives.Tube(m, abPath, abRadii, 18, (i, v) => Region(0.65 - 0.55 * i / abSamples, v, 1), Vec3.Up);
        for (int i = abFirst; i < m.VertexCount; i++)
            m.Positions[i * 3 + 1] = (float)(0.088 + (m.Position(i).Y - 0.088) * 0.80);

        BodySegment(m, new Vec3(0.19, 0.105, 0), new Vec3(0.14, 0.072, 0.087), 16, 24,
            (a, b) => Region(a, b, 1));
        BodySegment(m, new Vec3(0.365, 0.115, 0), new Vec3(0.105, 0.053, 0.106), 18, 28,
            (a, b) => Region(a, b, 1));
        // Visible folded raptorial labial hinge-mask (prementum arm + spooned chin shield, region 7)
        Primitives.Tube(m, new[]
        {
            new Vec3(0.320, 0.068, 0),
            new Vec3(0.415, 0.058, 0),
            new Vec3(0.472, 0.084, 0)
        }, new[] { 0.022, 0.020, 0.026 }, 10, (i, v) => Region(0.75, v, 7));
        BodySegment(m, new Vec3(0.460, 0.084, 0), new Vec3(0.036, 0.017, 0.060), 12, 18,
            (a, b) => Region(a, b, 7), pitch: 0.25);
        foreach (double side in new[] { -1.0, 1.0 })
        {
            // Twin curved amber raptorial palpal hooks on the folded jaw mask (region 8)
            Primitives.Tube(m, new[]
            {
                new Vec3(0.464, 0.088, 0.050 * side),
                new Vec3(0.494, 0.097, 0.026 * side),
                new Vec3(0.486, 0.103, 0.005 * side)
            }, new[] { 0.009, 0.006, 0.0018 }, 8, (i, v) => Region(i / 2.0, v, 8));
            // Flattened compound eyes wrapped laterally around the anterolateral head corners
            BodySegment(m, new Vec3(0.392, 0.128, 0.088 * side), new Vec3(0.042, 0.022, 0.026), 12, 18,
                (a, b) => Region(a, b, 2), pitch: -0.15);
            // Leaf-ribbed dorsal developing wing pads + median costal rib (region 5)
            BodySegment(m, new Vec3(0.11, 0.154, 0.054 * side), new Vec3(0.106, 0.016, 0.036), 12, 18,
                (a, b) => Region(a, b, 5), pitch: -0.08);
            Primitives.Tube(m, new[]
            {
                new Vec3(0.20, 0.163, 0.042 * side),
                new Vec3(0.11, 0.171, 0.054 * side),
                new Vec3(0.01, 0.158, 0.064 * side)
            }, new[] { 0.004, 0.005, 0.002 }, 6, (i, v) => Region(i / 2.0, v, 5));
            var antenna = new Vec3(0.43, 0.145, 0.033 * side);
            DetailedTube(m, antenna, new[] { antenna, antenna + new Vec3(0.075, 0.015, 0.035 * side),
                antenna + new Vec3(0.12, 0.035, 0.045 * side) }, new[] { 0.005, 0.003, 0.001 }, role: 3);
            for (int k = 0; k < 3; k++)
            {
                var root = new Vec3(0.265 - k * 0.090, 0.092, 0.069 * side);
                DetailedTube(m, root, new[] { root, root + new Vec3(0.025, 0.027, 0.063 * side),
                    root + new Vec3(0.075 - k * 0.045, -0.070, 0.14 * side),
                    root + new Vec3(0.11 - k * 0.055, -0.085, 0.18 * side) },
                    new[] { 0.014, 0.012, 0.006, 0.0025 });
            }
        }
        // 3 subdivided curved caudal gill lamellae (region 5, role 2)
        foreach (double side in new[] { -1.0, 0.0, 1.0 })
        {
            var root = new Vec3(-0.46, 0.090, 0.012 * side);
            int first = m.VertexCount;
            const int rSteps = 6, sSteps = 6;
            for (int r = 0; r <= rSteps; r++)
            {
                double f = r / (double)rSteps;
                for (int s = 0; s <= sSteps; s++)
                {
                    double u = s / (double)sSteps * 2.0 - 1.0;
                    double lx = -f * 0.225;
                    double w = 0.038 * Math.Sin(Math.PI * Math.Pow(f, 0.65));
                    double ly = side == 0 ? u * w * 1.15 : 0.010 * Math.Sin(Math.PI * f);
                    double lz = side == 0 ? 0.004 * Math.Sin(Math.PI * f) : side * f * 0.13 + u * w;
                    var off = new Vec3(lx, ly, lz);
                    m.AddVertex(root + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, s / (double)sSteps, 5, 2);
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
        m.RecomputeNormals();
    }

    private static void Snail(MeshData m)
    {
        // Single continuous lofted gastropod foot with a flat sole and ruffled pale-celadon pedal skirt.
        double[][] footProfile =
        {
            new[] {  0.465, 0.008, 0.010 },
            new[] {  0.425, 0.068, 0.078 },
            new[] {  0.340, 0.088, 0.108 },
            new[] {  0.220, 0.096, 0.118 },
            new[] {  0.060, 0.102, 0.122 },
            new[] { -0.100, 0.094, 0.110 },
            new[] { -0.250, 0.072, 0.082 },
            new[] { -0.375, 0.040, 0.044 },
            new[] { -0.455, 0.012, 0.014 },
            new[] { -0.485, 0.0015, 0.002 }
        };
        var footRings = new List<double[]>();
        for (int k = 0; k < footProfile.Length - 1; k++)
            for (int j = 0; j < 4; j++)
            {
                double t = j / 4.0;
                var a = footProfile[Math.Max(0, k - 1)]; var b = footProfile[k];
                var c = footProfile[k + 1]; var d = footProfile[Math.Min(footProfile.Length - 1, k + 2)];
                var row = new double[3];
                for (int n = 0; n < 3; n++)
                    row[n] = 0.5 * (2 * b[n] + (-a[n] + c[n]) * t
                        + (2 * a[n] - 5 * b[n] + 4 * c[n] - d[n]) * t * t
                        + (-a[n] + 3 * b[n] - 3 * c[n] + d[n]) * t * t * t);
                row[1] = Math.Max(0.001, row[1]);
                row[2] = Math.Max(0.002, row[2]);
                footRings.Add(row);
            }
        footRings.Add(footProfile[^1]);
        const int footSides = 36;
        int footStart = m.VertexCount;
        for (int i = 0; i < footRings.Count; i++)
            for (int j = 0; j <= footSides; j++)
            {
                var row = footRings[i];
                double angle = Math.Tau * j / footSides;
                double vertical = Math.Pow((Math.Sin(angle) + 1.0) * 0.5, 0.78);
                double pleat = vertical < 0.22 ? 1.0 + 0.075 * Math.Sin(row[0] * 68.0) * (1.0 - vertical / 0.22) : 1.0;
                double width = row[1] * (1.0 + 0.26 * (1.0 - vertical)) * pleat;
                var p = new Vec3(row[0], 0.002 + row[2] * vertical, width * Math.Cos(angle));
                int reg = vertical < 0.22 ? 3 : 1;
                m.AddVertex(p, Vec3.Up, Body, 0, (p.X + 0.485) / 0.950, (double)j / footSides, reg, 0);
            }
        for (int i = 0; i < footRings.Count - 1; i++)
            for (int j = 0; j < footSides; j++)
            {
                int a = footStart + i * (footSides + 1) + j, b = a + footSides + 1;
                m.Indices.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        foreach (int i in new[] { 0, footRings.Count - 1 })
        {
            int centre = m.VertexCount;
            var row = footRings[i];
            m.AddVertex(new Vec3(row[0], 0.002 + row[2] * 0.5, 0), Vec3.Up, Body, 0, i == 0 ? 1 : 0, 0.5, 1, 0);
            for (int j = 0; j < footSides; j++)
            {
                int a = footStart + i * (footSides + 1) + j;
                m.Indices.AddRange(i == 0 ? new[] { centre, a + 1, a } : new[] { centre, a, a + 1 });
            }
        }
        // Planispiral freshwater shell: growing tube in the XY plane, visible from both flanks.
        var path = new List<Vec3>(); var radii = new List<double>();
        const int samples = 176;
        for (int k = 0; k <= samples; k++)
        {
            double t = k / (double)samples, a = -0.65 + t * Math.Tau * 2.65;
            double r = 0.020 * Math.Exp(t * 2.22);
            path.Add(new Vec3(-0.09 + r * Math.Cos(a), 0.200 + r * Math.Sin(a), 0));
            radii.Add(0.010 + 0.060 * t * t);
        }
        int first = m.VertexCount;
        Primitives.Tube(m, path, radii, 24, (i, v) => (Body, 0, i / (double)samples, v, 5, 4), new Vec3(0, 0, 1));
        // Tube cross-section is slightly compressed into a ramshorn-like disc.
        for (int i = first; i < m.VertexCount; i++)
        {
            m.Positions[i * 3 + 2] *= 0.85f;
            var n = new Vec3(m.Normals[i*3],m.Normals[i*3+1],m.Normals[i*3+2]/0.85).Normalized();
            m.Normals[i*3]=(float)n.X;m.Normals[i*3+1]=(float)n.Y;m.Normals[i*3+2]=(float)n.Z;
        }
        var aperture = path[^1];
        BodySegment(m, aperture, new Vec3(0.040, 0.040, 0.044), 12, 18,
            (a, b) => (Body, 0, a, b, 7, 4));
        foreach (double side in new[] { -1.0, 1.0 })
        {
            var root = new Vec3(0.39, 0.11, 0.047 * side);
            var tip = new Vec3(0.565, 0.222, 0.133 * side);
            DetailedTube(m, root, new[] { root, root + new Vec3(0.093, 0.10, 0.068 * side), tip },
                new[] { 0.011, 0.006, 0.0024 }, region: 1, role: 3);
            // Golden-tipped optic tentacle bulbs (region 8, role 3)
            int tipFirst = m.VertexCount;
            BodySegment(m, tip, new Vec3(0.007, 0.006, 0.007), 6, 10, (a, b) => Region(a, b, 8));
            AttachSpan(m, tipFirst, root, 3);
            // Aquatic snail eyes sit at the bases of the tentacles, not on their tips.
            SensoryEye(m, root + new Vec3(0.020, 0.005, 0.012 * side), new Vec3(0.008, 0.007, 0.006), root);
            var lip = new Vec3(0.435, 0.043, 0.044 * side);
            DetailedTube(m, lip, new[] { lip, lip + new Vec3(0.06, 0.005, 0.019 * side) },
                new[] { 0.011, 0.004 }, region: 1, role: 3);
        }
        m.RecomputeNormals();
    }

    private static void Moth(MeshData m)
    {
        BodySegment(m, new Vec3(0.09, 0.13, 0), new Vec3(0.15, 0.074, 0.070), 18, 24,
            (a, b) => Region(a, b, 1));
        BodySegment(m, new Vec3(0.285, 0.135, 0), new Vec3(0.068, 0.057, 0.065), 14, 24,
            (a, b) => Region(a, b, 1));
        for (int k = 0; k < 8; k++)
        {
            double t = k / 7.0, r = 0.056 * (1 - 0.5 * t);
            BodySegment(m, new Vec3(-0.055 - t * 0.30, 0.115, 0), new Vec3(0.032, r, r), 10, 16,
                (a, b) => Region(0.40 - t * 0.30, b, 1));
        }
        foreach (double side in new[] { -1.0, 1.0 })
        {
            BodySegment(m, new Vec3(0.304, 0.145, 0.058 * side), new Vec3(0.027, 0.029, 0.016), 12, 20,
                (a, b) => Region(a, b, 2));
            Wing(new Vec3(0.105, 0.163, 0.054 * side), side, true);
            Wing(new Vec3(-0.005, 0.147, 0.048 * side), side, false);
            var root = new Vec3(0.32, 0.173, 0.030 * side);
            var tip = root + new Vec3(0.23, 0.082, 0.13 * side);
            var shaft = new[] { root, root + new Vec3(0.10, 0.055, 0.06 * side), tip };
            DetailedTube(m, root, shaft,
                new[] { 0.006, 0.004, 0.001 }, role: 3, sides: 6);
            for (int k = 1; k < 13; k++)
            {
                double t = k / 13.0;
                // Attach to the actual tessellated shaft, not its endpoint chord.
                double sample = t * 6;
                int lo = (int)Math.Floor(sample), hi = Math.Min(6, lo + 1);
                Vec3 At(int index) => index == 6 ? tip : FaunaCurvePoint(shaft, index / 3, (index % 3) / 3.0);
                var p = Vec3.Lerp(At(lo), At(hi), sample - lo);
                foreach (double direction in new[] { -1.0, 1.0 })
                    DetailedTube(m, root, new[] { p, p + new Vec3(-0.015 * direction, 0.004, 0.030 * direction * side * Math.Sin(Math.PI * t)) },
                        new[] { 0.002, 0.0006 }, role: 3, sides: 4);
            }
            for (int k = 0; k < 3; k++)
            {
                var leg = new Vec3(0.18 - k * 0.08, 0.088, 0.046 * side);
                DetailedTube(m, leg, new[] { leg, leg + new Vec3(0.045 - k * 0.045, -0.014, 0.05 * side),
                    leg + new Vec3(0.09 - k * 0.060, -0.065, 0.09 * side),
                    leg + new Vec3(0.12 - k * 0.065, -0.08, 0.13 * side) }, new[] { 0.009, 0.007, 0.004, 0.0015 }, sides: 6);
            }
        }
        // Fine thoracic pile changes the silhouette without an expensive transparent fur material.
        var rng = Rng.Keyed(713, "fauna.moth.pile", 0);
        for (int k = 0; k < 150; k++)
        {
            double x = rng.Range(-0.04, 0.22), a = rng.Range(-1.6, 1.6);
            double r = Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 0.09) / 0.15, 2)));
            var p = new Vec3(x, 0.13 + 0.073 * r * Math.Cos(a), 0.070 * r * Math.Sin(a));
            var d = new Vec3(-0.008, 0.013 * Math.Cos(a), 0.013 * Math.Sin(a));
            Primitives.Tube(m, new[] { p, p + d }, new[] { 0.0017, 0.00025 }, 4, (i, v) => Region(i, v, 6));
        }
        m.RecomputeNormals();

        void Wing(Vec3 root, double side, bool fore)
        {
            // Subdivided, curved membranes swept aft from mesothorax with trailing hindwing luna-veil tails.
            const int around = 72, radial = 12;
            int first = m.VertexCount;
            for (int ring = 0; ring <= radial; ring++) for (int k = 0; k <= around; k++)
            {
                double a = k / (double)around * Math.Tau, f = ring / (double)radial;
                double u = 0.5 * (1.0 - Math.Cos(a));
                double tail = !fore ? Math.Exp(-Math.Pow((a - Math.PI * 1.60) / 0.20, 2)) : 0.0;
                double z = u * (fore ? 0.62 : 0.45) + 0.045 * tail;
                double x = (fore ? -0.19 : -0.30) * u + Math.Sin(a) * (fore ? 0.155 : 0.135) - 0.24 * tail * f;
                double scallop = 1.0 - 0.032 * Math.Pow(Math.Sin(a * 6), 2);
                double y = 0.012 * Math.Sin(Math.PI * f) - (fore ? 0 : 0.007 * f) + 0.014 * Math.Sin(Math.PI * f) * tail;
                var off = new Vec3(x * f * scallop, y, z * f * side * scallop);
                m.AddVertex(root + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, k / (double)around, fore ? 5 : 8, 2);
            }
            for (int ring = 0; ring < radial; ring++) for (int k = 0; k < around; k++)
            {
                int a = first + ring * (around + 1) + k, b = a + around + 1;
                m.AddTriangle(a, b, a + 1); m.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
