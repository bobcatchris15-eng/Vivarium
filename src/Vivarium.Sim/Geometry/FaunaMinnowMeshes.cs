using Vivarium.Sim.Core;

namespace Vivarium.Sim.Geometry;

public static partial class OrganismMeshes
{
    private static void CinematicMinnow(MeshData m)
    {
        // Translucent freshwater minnow/rasbora: smooth 36-ring fusiform body,
        // lateral compression, opercular gill ridge, upturned mouth seam,
        // layered iris/pupil/cornea eyes, and subdivided rayed translucent fins.

        const int rings = 36, sides = 24;
        int bodyStart = m.VertexCount;
        for (int i = 0; i <= rings; i++)
        {
            double t = i / (double)rings;
            double x = 0.43 - t * 0.80;
            // Fusiform profile: rounded snout, deep mid-torso at t~0.32, slender caudal peduncle
            double r = 0.108 * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.72)), 0.82) + 0.004;
            if (t > 0.75) r = Math.Max(r, 0.022 * (1.0 - (t - 0.75) * 1.4));
            double centerY = 0.14 + 0.008 * Math.Sin(Math.PI * t);
            for (int j = 0; j <= sides; j++)
            {
                double a = Math.Tau * j / sides;
                double sy = Math.Sin(a), cz = Math.Cos(a);
                // Slightly flatter belly, arched dorsal ridge, lateral compression
                double yScale = sy < 0 ? 0.90 : 1.05;
                double zScale = 0.62 * (1.0 - 0.12 * Math.Abs(sy));
                // Subtle opercular gill-cover flare near t ~ 0.24
                double gill = Math.Exp(-Math.Pow((t - 0.24) / 0.032, 2)) * (1.0 - Math.Abs(sy)) * 0.006;
                var p = new Vec3(x, centerY + r * yScale * sy, (r * zScale + gill) * cz);
                int reg = sy < -0.35 ? 3 : 1;
                m.AddVertex(p, Vec3.Up, Body, 0, 1.0 - t, j / (double)sides, reg, 0);
            }
        }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = bodyStart + i * (sides + 1) + j, b = a + sides + 1;
                m.AddTriangle(a, b, a + 1);
                m.AddTriangle(a + 1, b, b + 1);
            }
        foreach (int i in new[] { 0, rings })
        {
            int centre = m.VertexCount;
            double t = i / (double)rings;
            double x = 0.43 - t * 0.80;
            m.AddVertex(new Vec3(x, 0.14, 0), Vec3.Up, Body, 0, i == 0 ? 1 : 0, 0.5, 1, 0);
            for (int j = 0; j < sides; j++)
            {
                int a = bodyStart + i * (sides + 1) + j;
                m.AddTriangle(centre, i == 0 ? a + 1 : a, i == 0 ? a : a + 1);
            }
        }

        // Upturned mouth seam (region 7)
        var mouth = new List<Vec3>();
        for (int k = 0; k <= 16; k++)
        {
            double s = -1.0 + 2.0 * k / 16.0;
            mouth.Add(new Vec3(0.415 - 0.028 * s * s, 0.142 - 0.008 * Math.Abs(s), 0.022 * s));
        }
        Primitives.Tube(m, mouth, mouth.Select(_ => 0.0022).ToArray(), 6, (i, v) => Region(0.98, v, 7));

        // Layered eyes: dark limbal cup (2), metallic iris (5), glossy central pupil (6)
        foreach (double side in new[] { -1.0, 1.0 })
        {
            BodySegment(m, new Vec3(0.325, 0.162, 0.044 * side), new Vec3(0.027, 0.027, 0.010), 8, 16,
                (a, b) => Region(0.95, b, 2));
            BodySegment(m, new Vec3(0.325, 0.162, 0.045 * side), new Vec3(0.024, 0.024, 0.011), 10, 18,
                (a, b) => Region(0.95, b, 5));
            BodySegment(m, new Vec3(0.326, 0.162, 0.0535 * side), new Vec3(0.012, 0.012, 0.0055), 8, 14,
                (a, b) => Region(0.95, b, 6));
        }

        // Subdivided rayed translucent fins (role 2, region 5)
        // 1. Forked caudal fin with flowing upper & lower ribbon-pennants
        AddFinGrid(new Vec3(-0.37, 0.14, 0), 10, 14, (f, v) =>
        {
            double s = v * 2.0 - 1.0; // -1..1 bottom to top
            double fork = 1.0 - 0.42 * Math.Exp(-s * s * 6.0);
            double lobeRibbon = Math.Pow(Math.Abs(s), 2.2) * f * f;
            double x = -f * (0.21 * fork) - 0.16 * lobeRibbon;
            double y = s * (0.020 + 0.105 * f) + Math.Sign(s) * (s > 0 ? 0.028 : 0.011) * lobeRibbon;
            double z = 0.006 * Math.Sin(Math.PI * f) * s;
            return new Vec3(x, y, z);
        });

        // 2. Swept dorsal fin with extended anterior ribbon-pennant
        AddFinGrid(new Vec3(-0.02, 0.228, 0), 9, 10, (f, v) =>
        {
            double pennant = Math.Pow(1.0 - v, 2.2) * f * f;
            double x = (1.0 - v) * 0.075 - v * 0.065 - f * 0.055 - 0.18 * pennant;
            double y = f * (0.095 * (1.0 - 0.45 * v)) + 0.058 * pennant;
            return new Vec3(x, y, 0);
        });

        // 3. Anal fin
        AddFinGrid(new Vec3(-0.14, 0.068, 0), 5, 7, (f, v) =>
        {
            double x = (1.0 - v) * 0.050 - v * 0.045 - f * 0.042;
            double y = -f * (0.065 * (1.0 - 0.50 * v));
            return new Vec3(x, y, 0);
        });

        // 4. Paired pectoral & pelvic fins
        foreach (double side in new[] { -1.0, 1.0 })
        {
            AddFinGrid(new Vec3(0.20, 0.105, 0.052 * side), 5, 6, (f, v) =>
            {
                double x = -f * (0.095 + 0.025 * v);
                double y = -f * (0.022 + 0.032 * v);
                double z = f * (0.072 * (1.0 - 0.25 * v)) * side;
                return new Vec3(x, y, z);
            });
            AddFinGrid(new Vec3(0.02, 0.062, 0.028 * side), 4, 5, (f, v) =>
            {
                double x = -f * (0.068 + 0.015 * v);
                double y = -f * (0.035 + 0.010 * v);
                double z = f * 0.034 * side;
                return new Vec3(x, y, z);
            });
        }

        m.RecomputeNormals();

        void AddFinGrid(Vec3 root, int radial, int spanSegs, Func<double, double, Vec3> offsetFn)
        {
            int first = m.VertexCount;
            for (int r = 0; r <= radial; r++)
            {
                double f = r / (double)radial;
                for (int s = 0; s <= spanSegs; s++)
                {
                    double v = s / (double)spanSegs;
                    var off = offsetFn(f, v);
                    m.AddVertex(root + off, Vec3.Up, off.X, off.Y, off.Z, 1, f, v, 5, 2);
                }
            }
            for (int r = 0; r < radial; r++)
                for (int s = 0; s < spanSegs; s++)
                {
                    int a = first + r * (spanSegs + 1) + s, b = a + spanSegs + 1;
                    m.AddTriangle(a, b, a + 1);
                    m.AddTriangle(a + 1, b, b + 1);
                }
        }
    }
}
