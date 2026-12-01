using System;
using System.Collections.Generic;
using Vivarium.Sim.Core;
using Vivarium.Sim.Geometry;

namespace Vivarium.Sim.Repr.Plant;

/// <summary>One flat organ (leaf, leaflet, flower, fruit) placed by a row-major 3x4 plant-local transform.</summary>
public struct OrganInstance
{
    public ushort ShapeId;
    public float M00, M01, M02, M03, M10, M11, M12, M13, M20, M21, M22, M23;   // p' = M * (p, 1)
    public uint Seed;
    public float Maturity, Health;
}

public sealed class PlantAssembly
{
    public MeshData Wood = new();
    public OrganInstance[] Instances = Array.Empty<OrganInstance>();
    public int WoodTriangles;
    public long DescriptorBytes;
}

/// <summary>
/// CACHE_ASSEMBLY data path: organ graph -> wood mesh + instanced organ shapes. Pure data, no Godot.
///
/// VERTEX CONVENTIONS (followed by flora.gdshader):
///   * Wood (axes / petioles): UV.x = metres along the axis from its base (surface attachment),
///     UV.y = 0..1 around the circumference. UV2.x = 2 for woody tissue (bark), UV2.x = 0 for green stems,
///     UV2.y = 0 for all stems (non-foliage).
///   * Lamina (leaf, leaflet): UV.x = 0 base .. 1 tip along the midrib, UV.y = 0..1 across the blade,
///     UV2.y = 1 (foliage), UV2.x = 0 (adaxial/abaxial faces handled by the shader).
///   * Flower / fruit: UV2 = (1.45, 0.92) for bells and chalices (legacy glowbriar convention),
///     (0.75, 0) for glossy fruit, outside both leaf and bark shader bands.
///   * COLOR: sRGB-encoded. The shader linearises COLOR, so linear descriptor colours are encoded here.
///   * COLOR.a: shape-mesh vertices (lamina, bell, ellipsoid) carry OrganShape.Roughness as a = 0.55 + 0.44*roughness
///     (0.55..0.99); a >= 0.995 (wood tubes, legacy meshes) means "unset". Shaders decode (a-0.55)/0.44.
///   * Normals: tubes have analytic radial normals; laminae shade their actual cup/twist with endpoint fallbacks.
/// Instance transform: columns are X (= Up x Z, scaled by real half width / profile max), Y (= Up, orthogonal
/// to Z), Z (= dir * real length), translation = Start. Unit shape: base at origin, length 1 along +Z.
/// </summary>
public static partial class PlantCompiler
{
    public const double FlatLeafAreaFactor = 0.7;

    public static bool IsFlat(OrganType t) => t is OrganType.Leaf or OrganType.Leaflet or OrganType.Flower or OrganType.Fruit;

    public static double FlatArea(Organ o) => o.Type is OrganType.Leaf or OrganType.Leaflet
        ? 2.0 * o.RadiusStart * (o.End - o.Start).Length * FlatLeafAreaFactor
        : 0.0;

    /// <summary>Bytes of the descriptor as stored: 96 bytes per organ (float32 fields) plus shape tables.</summary>
    public static long DescriptorBytes(PlantDescriptor p)
    {
        long bytes = 96L * p.Organs.Length;
        foreach (var s in p.Shapes) bytes += 4L * s.WidthProfile.Length + 64;
        return bytes;
    }

    public static PlantAssembly Compile(PlantDescriptor p, int detail)
    {
        detail = Math.Clamp(detail, 0, 2);
        var a = new PlantAssembly();
        var inst = new List<OrganInstance>();
        // Reverse insertion preserves the original organ order for each parent.
        var firstChild = new int[p.Organs.Length];
        var nextChild = new int[p.Organs.Length];
        Array.Fill(firstChild, -1);
        for (int i = p.Organs.Length - 1; i >= 0; i--)
        {
            int parent = p.Organs[i].Parent;
            if (parent < 0) continue;
            nextChild[i] = firstChild[parent];
            firstChild[parent] = i;
        }
        bool[]? hasChild = null;
        if (detail == 2)
        {
            hasChild = new bool[p.Organs.Length];
            for (int i = 0; i < p.Organs.Length; i++) if (p.Organs[i].Parent >= 0) hasChild[p.Organs[i].Parent] = true;
        }
        Dictionary<int,AxisJoint>? joints=null;
        for (int i = 0; i < p.Organs.Length; i++)
        {
            var o = p.Organs[i];
            if ((o.Flags & OrganFlags.Hidden) != 0) continue;
            if (o.Type is OrganType.Axis or OrganType.Petiole)
            {
                // Detail 2: drop childless hair-thin twigs (< 1.5 mm); anything carrying an organ is kept.
                if (hasChild != null && o.Type == OrganType.Axis && o.RadiusStart < 0.0015f && !hasChild[i]) continue;
                if((o.Flags&OrganFlags.Continuous)!=0)joints??=new();
                SweepAxis(a.Wood, p, i, detail, firstChild, nextChild,joints);
            }
            else if (IsFlat(o.Type) && o.RadiusStart > 1e-6f && (o.End - o.Start).LengthSq > 1e-12)
            {
                inst.Add(MakeInstance(p, i));
            }
        }
        a.Instances = inst.ToArray();
        a.WoodTriangles = a.Wood.TriangleCount;
        a.DescriptorBytes = DescriptorBytes(p);
        ComputeAggregates(p);
        return a;
    }

    /// <summary>Shape mesh shared per species; built once per (shape, detail).</summary>
    public static MeshData BuildShapeMesh(OrganShape s, int detail)
    {
        detail = Math.Clamp(detail, 0, 2);
        if (s.Name == "rainshield_leaf") return BuildRainshieldBlade(s, detail);
        if (s.SurfaceForm.IsFolCard()) return BuildFolCard(s, detail);
        if(s.SurfaceForm == OrganSurfaceForm.Lamina) return BuildLamina(s,detail);
        if(s.SurfaceForm != OrganSurfaceForm.Auto) return BuildRadialSurface(s,detail);
        return s.Type switch
        {
            OrganType.Flower => BuildBell(s, detail, false),
            OrganType.Fruit => BuildBell(s, detail, true),
            _ => BuildLamina(s, detail),
        };
    }

    /// <summary>Bakes the wood and every instance into one mesh (tests and simple viewing).</summary>
    public static MeshData Flatten(PlantDescriptor p, PlantAssembly a, MeshData[] shapeMeshes)
    {
        var m = new MeshData();
        m.Append(a.Wood);
        foreach (var f in a.Instances)
        {
            var sm = shapeMeshes[f.ShapeId];
            int b0 = m.VertexCount;
            double[,] A =
            {
                { f.M00, f.M01, f.M02 }, { f.M10, f.M11, f.M12 }, { f.M20, f.M21, f.M22 },
            };
            var C = Cofactor(A);
            for (int v = 0; v < sm.VertexCount; v++)
            {
                var pv = sm.Position(v);
                var nv = sm.NormalAt(v);
                var q = new Vec3(
                    A[0, 0] * pv.X + A[0, 1] * pv.Y + A[0, 2] * pv.Z + f.M03,
                    A[1, 0] * pv.X + A[1, 1] * pv.Y + A[1, 2] * pv.Z + f.M13,
                    A[2, 0] * pv.X + A[2, 1] * pv.Y + A[2, 2] * pv.Z + f.M23);
                var n = PlantMath.SafeNormal(new Vec3(
                    C[0, 0] * nv.X + C[0, 1] * nv.Y + C[0, 2] * nv.Z,
                    C[1, 0] * nv.X + C[1, 1] * nv.Y + C[1, 2] * nv.Z,
                    C[2, 0] * nv.X + C[2, 1] * nv.Y + C[2, 2] * nv.Z), Vec3.Up);
                m.AddVertex(q, n, sm.Colors[v * 4], sm.Colors[v * 4 + 1], sm.Colors[v * 4 + 2], sm.Colors[v * 4 + 3],
                    sm.UV[v * 2], sm.UV[v * 2 + 1], sm.UV2[v * 2], sm.UV2[v * 2 + 1]);
            }
            foreach (int idx in sm.Indices) m.Indices.Add(b0 + idx);
        }
        return m;
    }

    // ------------------------------------------------------------------ instances

    private static OrganInstance MakeInstance(PlantDescriptor p, int i)
    {
        var o = p.Organs[i];
        var s = p.Shapes[o.ShapeId];
        var axis = o.End - o.Start;
        double len = axis.Length;
        var z = axis / len;
        var y = o.Up - z * o.Up.Dot(z);
        y = y.LengthSq > 1e-12 ? y.Normalized() : PlantMath.Perpendicular(z);
        var x = y.Cross(z);
        double rs = Math.Max(o.RadiusStart, 1e-6);
        double sx, sy;
        bool isLamina = s.SurfaceForm == OrganSurfaceForm.Lamina
            || (s.SurfaceForm == OrganSurfaceForm.Auto && s.Type is not (OrganType.Flower or OrganType.Fruit));
        bool isFolCard = s.SurfaceForm.IsFolCard();
        if (isFolCard)
        {
            sx = 2.0 * rs;
            sy = len;
        }
        else if (isLamina)
        {
            sx = rs / ProfileMax(s);
            sy = len;   // unit-shape Y (midrib arc, cupping, ridge) is in unit-length space, so it scales with length like Z
        }
        else
        {
            sx = sy = rs / 0.5;   // bell unit mouth radius is 0.5
        }
        var zl = z * len;
        double startY = s.Name.StartsWith("pondstars_star_", StringComparison.Ordinal)
            ? Math.Max(o.Start.Y, 0.009 + 0.025 * sy)
            : o.Start.Y;
        return new OrganInstance
        {
            ShapeId = o.ShapeId,
            M00 = (float)(x.X * sx), M01 = (float)(y.X * sy), M02 = (float)zl.X, M03 = (float)o.Start.X,
            M10 = (float)(x.Y * sx), M11 = (float)(y.Y * sy), M12 = (float)zl.Y, M13 = (float)startY,
            M20 = (float)(x.Z * sx), M21 = (float)(y.Z * sy), M22 = (float)zl.Z, M23 = (float)o.Start.Z,
            Seed = o.Seed, Maturity = o.Maturity, Health = o.Health,
        };
    }

    private static double[,] Cofactor(double[,] A)
    {
        var C = new double[3, 3];
        C[0, 0] = A[1, 1] * A[2, 2] - A[1, 2] * A[2, 1];
        C[0, 1] = -(A[1, 0] * A[2, 2] - A[1, 2] * A[2, 0]);
        C[0, 2] = A[1, 0] * A[2, 1] - A[1, 1] * A[2, 0];
        C[1, 0] = -(A[0, 1] * A[2, 2] - A[0, 2] * A[2, 1]);
        C[1, 1] = A[0, 0] * A[2, 2] - A[0, 2] * A[2, 0];
        C[1, 2] = -(A[0, 0] * A[2, 1] - A[0, 1] * A[2, 0]);
        C[2, 0] = A[0, 1] * A[1, 2] - A[0, 2] * A[1, 1];
        C[2, 1] = -(A[0, 0] * A[1, 2] - A[0, 2] * A[1, 0]);
        C[2, 2] = A[0, 0] * A[1, 1] - A[0, 1] * A[1, 0];
        return C;
    }

    // ------------------------------------------------------------------ wood

    private static double[] WoodRgb(Tissue tissue, ushort order) => tissue switch
    {
        Tissue.Fungal => new[] { 0.64, 0.55, 0.41 },
        Tissue.PaleFungal => new[] { 0.86, 0.83, 0.75 },
        Tissue.Green => new[] { 0.22, 0.36, 0.22 },
        Tissue.Bark => new[] { 0.28, 0.24, 0.20 },
        Tissue.RootBark => new[] { 0.30, 0.26, 0.20 },
        _ => order == 0 ? new[] { 0.30, 0.26, 0.20 } : new[] { 0.34, 0.29, 0.22 },
    };

    /// <summary>
    /// Sweeps one axis as a tube along its exposed Hermite curve. The base is sunk one parent radius back into the
    /// parent and flares to min(parentRadius, 1.6 * RadiusStart), blending back over about two radii. The tip is
    /// closed with a rounded cap.
    /// </summary>
    private sealed record AxisJoint(int[] Ring,Vec3 Frame,double Distance);
    private static void SweepAxis(MeshData m, PlantDescriptor p, int idx, int detail, int[] firstChild, int[] nextChild,Dictionary<int,AxisJoint>? joints)
    {
        var o = p.Organs[idx];
        var p0 = o.Start;
        var p1 = o.End;
        double len = (p1 - p0).Length;
        if (len < 1e-5 || o.RadiusStart <= 1e-6f) return;

        double rs = o.RadiusStart;
        bool continuous=(o.Flags&OrganFlags.Continuous)!=0;
        bool rainshield = p.SpeciesId == "rainshield";
        bool gnarled = o.AxisGnarling > 0 && (o.Flags & OrganFlags.Hollow) == 0;
        double gnarl = gnarled ? Math.Clamp(o.AxisGnarling, 0, 1) : 0;
        bool rootFlare = o.Parent < 0 && o.Tissue == Tissue.Wood && p.SpeciesId is
            ("banksorrow" or "cragparasol" or "greywatch" or "lacemantle" or "moonbark" or "shadebell" or "shiverleaf" or "vaultfern" or "witchberry" or "nutglade" or "lanternbrush" or "silverfelt");
        double flareLength = Math.Min(len*.32,rs*3.5);
        bool shapedRadius=continuous||o.AxisWaist>0;
        double re = Math.Max(o.RadiusEnd, 0.00025);
        double rParent = rs, flare = rs, dExt = 0;
        if (o.Parent >= 0)
        {
            var q = p.Organs[o.Parent];
            double u = q.Maturity > 1e-4f ? Math.Clamp(o.AttachT / q.Maturity, 0, 1) : 0;
            rParent = PlantMath.AxisRadius(q.RadiusStart,q.RadiusEnd,q.AxisWaist,u,q.Maturity);
            flare = (o.Flags & OrganFlags.Basal) != 0 ? rs : Math.Min(rParent, 1.6 * rs);
            dExt = (q.Flags & OrganFlags.Hollow) != 0 ? rParent * 0.32 : rParent;
        }
        if(continuous){dExt=0;flare=rs;}

        var t0 = o.StartTangent;
        var t1 = o.EndTangent;
        double t0len = t0.Length;
        double sMin = dExt > 0 && t0len > 1e-9 && rs >= 0.0015 && detail < 2 ? -Math.Min(0.5, dExt / t0len) : 0;
        // Radial sides from the axis radius in metres; length segments from curvature (not from length).
        int nRad = WoodSides(rs, detail);
        if(continuous)nRad=detail==0?20:detail==1?12:8;
        else if(gnarled)nRad=Math.Max(nRad, detail==0?20:detail==1?12:8);
        if (rainshield) nRad = Math.Max(nRad, detail == 0 ? 20 : detail == 1 ? 15 : 10);
        double maxBend = detail == 0 ? 12.0 : detail == 1 ? 24.0 : 45.0;
        double bend = TotalBendDeg(p0, t0, p1, t1);
        // Minimum 2 length segments for axes longer than 4 cm (8 cm at detail 1); short straight stubs and petioles use 1.
        int minSeg = detail == 2 ? 1 : len > (detail == 0 ? 0.04 : 0.08) ? 2 : 1;
        int nSeg = Math.Clamp((int)Math.Ceiling(bend / maxBend), minSeg, detail == 0 ? 24 : 12);
        if (rainshield) nSeg = Math.Max(nSeg, detail == 0 ? 12 : detail == 1 ? 8 : 5);
        if(continuous)nSeg=Math.Max(nSeg,6);
        if(gnarled)nSeg=Math.Max(nSeg, detail==0?24:detail==1?16:12);

        // Sample list: optional sink sample, then s = 0..1 (plus one flare sample near a thick parent junction).
        var sList = new List<double>();
        for (int k = 0; k <= nSeg; k++) sList.Add(k / (double)nSeg);
        // A child attaches to the exact curve, not the chord between arbitrary
        // tessellation rings. Put a parent ring at each emerged attachment so
        // stronger authored arches cannot leave branch bases floating.
        for (int childIndex = firstChild[idx]; childIndex >= 0; childIndex = nextChild[childIndex])
            if (o.Maturity > 1e-6f)
            {
                var child = p.Organs[childIndex];
                double attachment = child.AttachT / o.Maturity;
                if (attachment > 0 && attachment < 1 && !sList.Any(s => Math.Abs(s-attachment) < 1e-7)) sList.Add(attachment);
            }
        bool window = (o.Flags & (OrganFlags.Hollow | OrganFlags.HollowWindow)) == (OrganFlags.Hollow | OrganFlags.HollowWindow);
        if (window)
        {
            foreach (double edge in new[] { .20, .30, .40, .50, .60, .70, .78 })
                if (!sList.Any(s => Math.Abs(s - edge) < 1e-7)) sList.Add(edge);
        }
        if (rootFlare)
            foreach (double fraction in new[] { .30, .65, 1.0 })
            {
                double sample = fraction * flareLength / len;
                if (!sList.Any(v => Math.Abs(v-sample)<1e-7)) sList.Add(sample);
            }
        if(o.AxisWaist>0)
            for(int k=1;k<12;k++)
            {
                double s=k/12.0;
                if(!sList.Any(v=>Math.Abs(v-s)<1e-7))sList.Add(s);
            }
        sList.Sort();
        if (dExt > 0 && detail < 2 && rs >= 0.002 && len > 5 * rs)
        {
            double sf = Math.Min(0.5, 2.5 * rs / len);
            if (sf > 0.02 && sf < 0.9 / nSeg) sList.Add(sf);
            sList.Sort();
        }
        var samples = new List<(Vec3 P, Vec3 T, double R, double D)>();
        if (sMin < 0) AddSample(samples, p0, t0, p1, t1, sMin, rs, re, flare, len, true,o.AxisWaist,o.Maturity,continuous);
        foreach (double sv in sList) AddSample(samples, p0, t0, p1, t1, sv, rs, re, flare, len, false,o.AxisWaist,o.Maturity,continuous);
        // The submerged extension still has a real surface length. Giving both
        // rings D=0 collapses the bark UV and leaves a striped collar if exposed.
        if (gnarled && sMin < 0)
        {
            var sink = samples[0];
            samples[0] = (sink.P, sink.T, sink.R, -(samples[1].P-sink.P).Length);
        }
        var rgb = WoodRgb(o.Tissue, o.Order);
        bool woody = o.Tissue is Tissue.Wood or Tissue.Bark or Tissue.RootBark;
        double u2x = (o.Flags & OrganFlags.GlossyBlack) != 0 ? 4.0 : woody ? 2.0 : 0.0;
        var rings = new int[samples.Count][];
        bool hollow = (o.Flags & OrganFlags.Hollow) != 0;
        var innerRings = hollow ? new int[samples.Count][] : null;
        Vec3 nPrev = window ? PlantMath.SafeNormal(o.Up - samples[0].T * o.Up.Dot(samples[0].T), PlantMath.Perpendicular(samples[0].T)) : PlantMath.Perpendicular(samples[0].T);
        AxisJoint? previous=null;
        if(continuous&&o.Parent>=0&&joints!=null&&joints.TryGetValue(o.Parent,out var joint)
            &&joint.Ring.Length==nRad+1&&(p.Organs[o.Parent].End-o.Start).Length<1e-6
            &&Math.Abs(p.Organs[o.Parent].RadiusEnd-rs)<1e-6)
        { previous=joint;nPrev=joint.Frame; }
        double uvOffset=previous?.Distance??0;
        for (int k = 0; k < samples.Count; k++)
        {
            var sm = samples[k];
            var tN = sm.T;
            var nk = PlantMath.SafeNormal(nPrev - tN * nPrev.Dot(tN), PlantMath.Perpendicular(tN));
            nPrev = nk;
            var bk = tN.Cross(nk);
            double slope=0;
            if(shapedRadius)
            {
                var before=samples[Math.Max(0,k-1)];var after=samples[Math.Min(samples.Count-1,k+1)];
                slope=(after.R-before.R)/Math.Max(1e-8,(after.P-before.P).Length);
            }
            bool welded=k==0&&previous!=null;
            rings[k] = welded?previous!.Ring:new int[nRad + 1];
            for (int j = 0; j <= nRad; j++)
            {
                double th = WindowAngle(j, nRad, sm.D / len, window);
                var dv = nk * Math.Cos(th) + bk * Math.Sin(th);
                double designS=Math.Clamp(sm.D/len*o.Maturity,0,1);
                double factor=gnarled ? GnarlRadius(designS,th,o.Seed,gnarl) : 1;
                var normal=shapedRadius?PlantMath.SafeNormal(dv-tN*slope,dv):dv;
                if(gnarled)
                {
                    const double eps=1e-4;
                    double dTheta=(GnarlRadius(designS,th+eps,o.Seed,gnarl)-GnarlRadius(designS,th-eps,o.Seed,gnarl))/(2*eps);
                    double dAxis=(GnarlRadius(designS+eps,th,o.Seed,gnarl)-GnarlRadius(designS-eps,th,o.Seed,gnarl))/(2*eps)*o.Maturity/len;
                    var circum=-nk*Math.Sin(th)+bk*Math.Cos(th);
                    normal=PlantMath.SafeNormal(dv-circum*(dTheta/factor)-tN*(slope*factor+sm.R*dAxis),dv);
                }
                double striation = 1;
                if (rainshield)
                {
                    // Broad flutes catch the light and the living-stem shader adds finer fibers in the same UV frame.
                    double phase = 5 * th + .36 * Math.Sin(3 * designS + (o.Seed % 31) * .2);
                    factor = 1 + .055 * Math.Cos(phase);
                    var circum = -nk * Math.Sin(th) + bk * Math.Cos(th);
                    normal = PlantMath.SafeNormal(normal + circum * (.275 * Math.Sin(phase) / factor), dv);
                    striation = .93 + .07 * Math.Cos(phase);
                }
                if (rootFlare && sm.D < flareLength)
                {
                    double v = Math.Clamp(1-sm.D/flareLength,0,1);
                    double phase = th*3 + (o.Seed%127)*.05;
                    double shoulder = .60 + .25*Math.Cos(phase) + .12*Math.Sin(2*th);
                    factor += shoulder*v*v;
                    var around = -nk*Math.Sin(th)+bk*Math.Cos(th);
                    double radialSlope = (-.75*Math.Sin(phase)+.24*Math.Cos(2*th))*v*v;
                    normal = PlantMath.SafeNormal(normal-around*(radialSlope/factor)+tN*(2*sm.R*shoulder*v/flareLength),dv);
                }
                if(welded)
                {
                    int v=rings[k][j];normal=PlantMath.SafeNormal(m.NormalAt(v)+normal,normal);
                    m.Normals[v*3]=(float)normal.X;m.Normals[v*3+1]=(float)normal.Y;m.Normals[v*3+2]=(float)normal.Z;
                }
                else rings[k][j] = m.AddVertex(sm.P + dv * (sm.R * factor), normal, rgb[0] * striation, rgb[1] * striation, rgb[2] * striation, 1,
                    sm.D+uvOffset+(gnarled?GnarlUv(designS,th,o.Seed,gnarl)*len:0), j / (double)nRad, u2x, 0);
            }
            bool windowSpan = window && k > 0 && samples[k-1].D / len >= .20 - 1e-7 && sm.D / len <= .78 + 1e-7;
            if (k > 0)
            {
                if (windowSpan) StripWindow(m, rings[k - 1], rings[k]);
                else Strip(m, rings[k - 1], rings[k]);
            }
            if (hollow)
            {
                innerRings![k] = new int[nRad + 1];
                for (int j = 0; j <= nRad; j++)
                {
                    double th = WindowAngle(j, nRad, sm.D / len, window);
                    var dv = nk * Math.Cos(th) + bk * Math.Sin(th);
                    var normal=shapedRadius?PlantMath.SafeNormal(-dv+tN*(slope*.6),-dv):-dv;
                    innerRings[k][j] = m.AddVertex(sm.P + dv * (sm.R * .6), normal,
                        rgb[0] * .55, rgb[1] * .55, rgb[2] * .55, 1,
                        sm.D, j / (double)nRad, u2x, 0);
                }
                if (k > 0)
                {
                    if (windowSpan)
                    {
                        StripWindow(m, innerRings[k], innerRings[k - 1]);
                        // Close the two vertical cuts through the bark thickness.
                        foreach (int j in new[] { 1, nRad - 1 })
                        {
                            var radial = (m.Position(rings[k][j]) - sm.P).Normalized();
                            var towardMouth = PlantMath.SafeNormal(nk - radial * nk.Dot(radial), nk);
                            HollowEdge(m, rings[k-1][j], innerRings[k-1][j], rings[k][j], innerRings[k][j], towardMouth, rgb, u2x);
                        }
                    }
                    else Strip(m, innerRings[k], innerRings[k - 1]);
                }
                if (window && (Math.Abs(sm.D / len - .20) < 1e-7 || Math.Abs(sm.D / len - .78) < 1e-7))
                {
                    var desired = sm.D / len < .5 ? sm.T : -sm.T;
                    foreach (int j in new[] { 0, nRad - 1 })
                        HollowEdge(m, rings[k][j], innerRings[k][j], rings[k][j+1], innerRings[k][j+1], desired, rgb, u2x);
                }
            }
        }

        if (hollow)
        {
            var end = samples[^1];
            var endN = nPrev;
            var endB = end.T.Cross(endN);
            double roll = Math.Clamp(o.HollowRimRoll, 0, 1);
            if (roll <= 0)
            {
                // A flat annular rim joins the bark walls; the center remains open.
                var outer = new int[nRad + 1];
                var inner = new int[nRad + 1];
                for (int j = 0; j <= nRad; j++)
                {
                    double th = Math.Tau * j / nRad;
                    var dv = endN * Math.Cos(th) + endB * Math.Sin(th);
                    outer[j] = m.AddVertex(end.P + dv * end.R, end.T, rgb[0], rgb[1], rgb[2], 1, end.D, j / (double)nRad, u2x, 0);
                    inner[j] = m.AddVertex(end.P + dv * (end.R * .6), end.T, rgb[0] * .55, rgb[1] * .55, rgb[2] * .55, 1, end.D, j / (double)nRad, u2x, 0);
                }
                Strip(m, outer, inner);
                return;
            }
            // Rolled, grown-over lip: the bark crests over the mouth with seeded
            // bolling knuckles and curls back into the cavity, like a veteran pollard.
            double Knuckle(double th)
            {
                double kw = .5 + .5 * Math.Sin(th * 5 + (o.Seed % 97) * .13);
                return Math.Pow(kw, 1.5);
            }
            var crest = new int[nRad + 1];
            var ret = new int[nRad + 1];
            for (int j = 0; j <= nRad; j++)
            {
                double th = Math.Tau * j / nRad;
                var dv = endN * Math.Cos(th) + endB * Math.Sin(th);
                double kw = Knuckle(th);
                var crestN = PlantMath.SafeNormal(dv * .55 + end.T * .85, end.T);
                crest[j] = m.AddVertex(end.P + dv * (end.R * (1 + .34 * roll * kw)) + end.T * (end.R * roll * .11 * (.6 + .4 * kw)),
                    crestN, rgb[0], rgb[1], rgb[2], 1, end.D + uvOffset, j / (double)nRad, u2x, 0);
                var retN = PlantMath.SafeNormal(end.T * .6 - dv * .4, end.T);
                ret[j] = m.AddVertex(end.P + dv * (end.R * .6 * (1 + .18 * roll * kw)) + end.T * (end.R * roll * .04 * (.6 + .4 * kw)),
                    retN, rgb[0] * .7, rgb[1] * .7, rgb[2] * .7, 1, end.D + uvOffset, j / (double)nRad, u2x, 0);
            }
            Strip(m, rings[^1], crest);
            Strip(m, crest, ret);
            Strip(m, ret, innerRings![^1]);
            // Register the crest at child weld resolution so authored Continuous limbs
            // share the lip ring (merged junctions) instead of collaring on as laterals.
            if (joints != null)
            {
                bool any = false;
                for (int child = firstChild[idx]; child >= 0; child = nextChild[child])
                {
                    var c = p.Organs[child];
                    if ((c.Flags & OrganFlags.Continuous) != 0 && (c.Start - o.End).Length < 1e-6
                        && Math.Abs(c.RadiusStart - o.RadiusEnd) < 1e-6) { any = true; break; }
                }
                if (any)
                {
                    int cn = detail == 0 ? 20 : detail == 1 ? 12 : 8;
                    var jr = new int[cn + 1];
                    for (int j = 0; j <= cn; j++)
                    {
                        double th = Math.Tau * j / cn;
                        var dv = endN * Math.Cos(th) + endB * Math.Sin(th);
                        double kw = Knuckle(th);
                        var nrm = PlantMath.SafeNormal(dv * .55 + end.T * .85, end.T);
                        jr[j] = m.AddVertex(end.P + dv * (end.R * (1 + .34 * roll * kw)) + end.T * (end.R * roll * .11 * (.6 + .4 * kw)),
                            nrm, rgb[0], rgb[1], rgb[2], 1, end.D + uvOffset, j / (double)cn, u2x, 0);
                    }
                    joints[idx] = new AxisJoint(jr, nPrev, end.D + uvOffset);
                }
            }
            return;
        }

        if(continuous&&joints!=null)
        {
            joints[idx]=new AxisJoint(rings[^1],nPrev,samples[^1].D+uvOffset);
            for(int child=firstChild[idx];child>=0;child=nextChild[child])
                if((p.Organs[child].Flags&OrganFlags.Continuous)!=0
                    &&(p.Organs[child].Start-o.End).Length<1e-6
                    &&(p.Organs[child].End-p.Organs[child].Start).Length>1e-5)
                    return;
        }
        // Rounded tip: two arc rings then an apex.
        var last = samples[^1];
        var tip = last.T;
        var nL = nPrev;
        var bL = tip.Cross(nL);
        double rEnd = last.R;
        int[] prev = rings[^1];
        int capRings = detail == 0 ? (nRad >= 6 ? 2 : 0) : detail == 1 ? (nRad >= 6 ? 1 : 0) : 0;
        for (int q = 1; q <= capRings; q++)
        {
            double phi = q / (capRings + 1.0) * Math.PI / 2;
            var cur = new int[nRad + 1];
            for (int j = 0; j <= nRad; j++)
            {
                double th = Math.Tau * j / nRad;
                var dv = nL * Math.Cos(th) + bL * Math.Sin(th);
                double capRadius = rEnd * (gnarled ? GnarlRadius(Math.Clamp(o.Maturity,0,1),th,o.Seed,gnarl) : 1);
                var pos = last.P + dv * (capRadius * Math.Cos(phi)) + tip * (rEnd * Math.Sin(phi));
                var nrm = (dv * Math.Cos(phi) + tip * Math.Sin(phi)).Normalized();
                cur[j] = m.AddVertex(pos, nrm, rgb[0], rgb[1], rgb[2], 1, last.D+uvOffset+rEnd*phi, j / (double)nRad, u2x, 0);
            }
            Strip(m, prev, cur);
            prev = cur;
        }
        int apex = m.AddVertex(last.P + tip * rEnd, tip, rgb[0], rgb[1], rgb[2], 1, last.D+uvOffset+rEnd*Math.PI*.5, 0, u2x, 0);
        for (int j = 0; j < nRad; j++)
        {
            m.AddTriangle(prev[j], prev[j + 1], apex);
        }
    }

    // Broad, seed-oriented lobes and a narrow winding furrow, confined to the
    // full design interval. Prefix growth samples the same interval in place.
    private static double GnarlRadius(double s,double angle,uint seed,double strength)
    {
        s=Math.Clamp(s,0,1);
        double phase=(seed & 65535)/65535.0*Math.Tau;
        double envelope=Math.Pow(Math.Sin(Math.PI*s),2);
        double turn=angle-phase-1.7*Math.Sin(Math.Tau*s);
        double lobe=.42*Math.Cos(turn)+.24*Math.Cos(2*turn+3.5*s);
        double groove=Math.Pow((1+Math.Cos(turn*2-4*s))*.5,8);
        double swell=.20*Math.Sin(Math.Tau*s+phase);
        return Math.Max(.35,1+strength*envelope*(lobe+swell-.28*groove));
    }

    private static double GnarlUv(double s,double angle,uint seed,double strength)
    {
        double phase=(seed & 65535)/65535.0*Math.Tau;
        double envelope=Math.Pow(Math.Sin(Math.PI*Math.Clamp(s,0,1)),2);
        return strength*.035*envelope*Math.Sin(angle-phase-1.7*Math.Sin(Math.Tau*s));
    }

    /// <summary>Radial side count from axis radius (m) and detail.</summary>
    public static int WoodSides(double radius, int detail)
    {
        int cls = radius >= 0.008 ? 3 : radius >= 0.003 ? 2 : radius >= 0.001 ? 1 : 0;   // 3=thick .. 0=hair
        return detail switch
        {
            0 => cls switch { 3 => 8, 2 => 6, 1 => 4, _ => 3 },
            1 => cls switch { 3 => 6, 2 => 4, _ => 3 },
            _ => cls >= 3 ? 4 : 3,
        };
    }

    /// <summary>Total turning angle (degrees) of the Hermite curve, summed over 8 spans.</summary>
    private static double TotalBendDeg(Vec3 p0, Vec3 t0, Vec3 p1, Vec3 t1)
    {
        double sum = 0;
        var prev = PlantMath.SafeNormal(PlantMath.HermiteD(p0, t0, p1, t1, 0), p1 - p0);
        for (int i = 1; i <= 8; i++)
        {
            var cur = PlantMath.HermiteD(p0, t0, p1, t1, i / 8.0);
            if (cur.LengthSq < 1e-18) continue;
            cur = cur.Normalized();
            sum += Math.Acos(Math.Clamp(prev.Dot(cur), -1, 1)) * 180.0 / Math.PI;
            prev = cur;
        }
        return sum;
    }

    private static void AddSample(List<(Vec3 P, Vec3 T, double R, double D)> list, Vec3 p0, Vec3 t0, Vec3 p1, Vec3 t1,
        double s, double rs, double re, double flare, double len, bool sink,double waist=0,double maturity=1,bool exactRadius=false)
    {
        var pos = PlantMath.Hermite(p0, t0, p1, t1, s);
        var tan = PlantMath.HermiteD(p0, t0, p1, t1, s);
        if (tan.LengthSq < 1e-18) tan = p1 - p0;
        tan = tan.Normalized();
        double d = Math.Max(0, s) * len;
        double r;
        if (s < 0) r = flare;
        else
        {
            double rLin = rs + (re - rs) * s;
            double w = Math.Exp(-d / (2 * Math.Max(rs, 1e-4)));
            r = PlantMath.AxisRadius(rs,re,waist,s,maturity)
                + (exactRadius||waist>0&&Math.Abs(flare-rs)<1e-9?0:(flare-rLin)*w);
        }
        list.Add((pos, tan, r, d));
    }

    private static void Strip(MeshData m, int[] a, int[] b)
    {
        int n = a.Length - 1;
        for (int j = 0; j < n; j++)
        {
            int jn = j + 1;
            m.AddTriangle(a[j], b[j], a[jn]);
            m.AddTriangle(a[jn], b[j], b[jn]);
        }
    }

    // Pull the two edges toward the seam at either end to form a tapered wound.
    private static double WindowAngle(int j, int nRad, double s, bool window)
    {
        double th = Math.Tau * j / nRad;
        if (!window || (j != 1 && j != nRad - 1) || s < .20 - 1e-7 || s > .78 + 1e-7) return th;
        double t = Math.Clamp((s - .20) / .58, 0, 1);
        // Peak width stays below the next ring vertex (2 sectors) and caps low-detail wrapping.
        double width = .44 + 1.18 * Math.Pow(Math.Sin(Math.PI * t), .85);
        // Slight asymmetry keeps the scar from reading as a machined oval.
        if (j == 1) width *= .92 + .08 * t;
        double edge = Math.Min(Math.Tau / nRad * width, 2.20);
        return j == 1 ? edge : Math.Tau - edge;
    }

    // Omit the two sectors straddling the forward seam.
    private static void StripWindow(MeshData m, int[] a, int[] b)
    {
        for (int j = 1; j < a.Length - 2; j++)
        {
            m.AddTriangle(a[j], b[j], a[j + 1]);
            m.AddTriangle(a[j + 1], b[j], b[j + 1]);
        }
    }

    private static void HollowEdge(MeshData m, int ia, int ib, int ic, int id, Vec3 desired, double[] rgb, double u2x)
    {
        var a = m.Position(ia); var b = m.Position(ib); var c = m.Position(ic); var d = m.Position(id);
        // Bark rolls into the opening, joining the outer bole to the inner wall.
        int previousA=ia, previousC=ic;
        for (int step=1;step<=4;step++)
        {
            double t=step*.25, wave=Math.Sin(Math.PI*t);
            int LipVertex(Vec3 outer,Vec3 inner,int outerIndex,int innerIndex)
            {
                var position=outer*(1-t)+inner*t+desired*(.24*(outer-inner).Length*wave);
                var normal=PlantMath.SafeNormal(m.NormalAt(outerIndex)*(1-t)+m.NormalAt(innerIndex)*t+desired*wave,desired);
                return m.AddVertex(position,normal,rgb[0],rgb[1],rgb[2],1,position.Y,t,u2x,0);
            }
            int nextA=step==4 ? ib : LipVertex(a,b,ia,ib);
            int nextC=step==4 ? id : LipVertex(c,d,ic,id);
            if ((m.Position(nextA)-m.Position(previousA)).Cross(m.Position(previousC)-m.Position(previousA)).Dot(desired)>0)
            { m.AddTriangle(previousA,previousC,nextA); m.AddTriangle(nextA,previousC,nextC); }
            else
            { m.AddTriangle(previousA,nextA,previousC); m.AddTriangle(nextA,nextC,previousC); }
            previousA=nextA; previousC=nextC;
        }
    }

    // ------------------------------------------------------------------ shape meshes

    private static double ProfileMax(OrganShape s)
    {
        double mx = 1e-6;
        foreach (var v in s.WidthProfile) mx = Math.Max(mx, v);
        return mx;
    }

    private static double ProfileAt(OrganShape s, double t)
    {
        var w = s.WidthProfile;
        if (w.Length == 0) return 0;
        if (w.Length == 1) return w[0];
        double x = Math.Clamp(t, 0, 1) * (w.Length - 1);
        int i = Math.Min((int)Math.Floor(x), w.Length - 2);
        double f = x - i;
        return w[i] + (w[i + 1] - w[i]) * f;
    }

    private static double Enc(double c)
    {
        c = Math.Clamp(c, 0, 1);
        return c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
    }

    private static double[] EncRgb(Vec3 lin) => new[] { Enc(lin.X), Enc(lin.Y), Enc(lin.Z) };

    /// <summary>COLOR.a carries OrganShape.Roughness: a = 0.55 + 0.44 * roughness (0.55..0.99); 1.0 means "unset".
    /// Always above 0.5 so leaf.gdshader's nonleaf test (COLOR.a > 0.5) is unaffected.</summary>
    private static double ShapeRoughAlpha(OrganShape s) => 0.55 + 0.44 * Math.Clamp((double)s.Roughness, 0.0, 1.0);

    private static MeshData BuildRainshieldBlade(OrganShape shape, int detail)
    {
        var mesh = new MeshData();
        int rays = detail == 0 ? 60 : detail == 1 ? 30 : 20;
        int rings = detail == 0 ? 8 : detail == 1 ? 5 : 3;
        var green = EncRgb(shape.ColorAdaxial);
        double roughness = ShapeRoughAlpha(shape);
        // Tip, sinus, lateral lobe, shoulder, and the short heel behind the petiole.
        double[] outline = { 1, .48, .78, .54, .30, .22 };

        (Vec3 Position, double Vein) Surface(double radial, double angle)
        {
            double sample = Math.Abs(Math.IEEERemainder(angle, Math.Tau)) * (5 / Math.PI);
            int section = Math.Min(4, (int)sample);
            double blend = .5 - .5 * Math.Cos((sample - section) * Math.PI);
            double r = (outline[section] + (outline[section + 1] - outline[section]) * blend) * radial;
            double primary = Math.Min(sample, Math.Abs(sample - 2));
            double vein = Math.Exp(-16 * primary * primary);
            double z = r * Math.Cos(angle);
            double x = .68 * r * Math.Sin(angle);
            double crown = .15 * r - .36 * r * r;
            double folds = .075 * r * vein;
            double margin = .013 * Math.Pow(radial, 3) * Math.Sin(9 * angle + .65);
            return (new Vec3(x, crown + folds + margin, z), vein);
        }

        mesh.AddVertex(Vec3.Zero, Vec3.Up, green[0], green[1], green[2], roughness, .22 / 1.22, .5, 0, 1);
        for (int i = 1; i <= rings; i++)
        {
            double r = i / (double)rings;
            for (int j = 0; j < rays; j++)
            {
                double angle = j * Math.Tau / rays;
                var (pos, vein) = Surface(r, angle);
                const double eps = .001;
                var along = Surface(r + eps, angle).Position - Surface(r - eps, angle).Position;
                var across = Surface(r, angle + eps).Position - Surface(r, angle - eps).Position;
                var normal = PlantMath.SafeNormal(along.Cross(across), Vec3.Up);
                double tint = .89 + .16 * vein + .08 * Math.Cos(9 * angle + 9 * r) * r;
                mesh.AddVertex(pos, normal, green[0] * tint, green[1] * tint, green[2] * tint,
                    roughness, (pos.Z + .22) / 1.22, .5 + pos.X * .83, 0, 1);
            }
        }

        for (int j = 0; j < rays; j++)
        {
            int next = (j + 1) % rays;
            mesh.AddTriangle(0, 1 + next, 1 + j);
            for (int i = 1; i < rings; i++)
            {
                int inner = 1 + (i - 1) * rays;
                int outer = inner + rays;
                mesh.AddTriangle(inner + j, inner + next, outer + j);
                mesh.AddTriangle(inner + next, outer + next, outer + j);
            }
        }
        return mesh;
    }

    private static MeshData BuildLamina(OrganShape s, int detail)
    {
        var m = new MeshData();
        // Keep a midrib and cupped cross-section at every level. The former
        // two-span far blade flattened curved fern pinnae into angular plates.
        int L = s.PairedLaminaApertures ? Math.Max(2, s.LobeCount) * (detail == 0 ? 6 : detail == 1 ? 4 : 2) : detail == 0 ? 18 : detail == 1 ? 8 : 4;
        if (s.Name is "quillsedge_curled_blade" or "streamribbon_twining_leaf" && detail == 2) L = 8;
        int W = s.PairedLaminaApertures ? 8 : detail == 2 ? 2 : detail == 1 ? 4 : (s.BasalLobeLength > 0 ? 8 : 6);
        double pmax = ProfileMax(s);
        var cA = EncRgb(s.ColorAdaxial);
        var cB = EncRgb(s.ColorAbaxial);
        double k = s.MidribCurl;
        var idx = new int[L + 1, W + 1];
        for (int i = 0; i <= L; i++)
        {
            double t = i / (double)L;
            double th = k * t;
            double zc, yc;
            if (Math.Abs(k) < 1e-4) { zc = t; yc = 0; }
            else { zc = Math.Sin(th) / k; yc = -(1 - Math.Cos(th)) / k; }
            double cy = Math.Cos(th), sy = Math.Sin(th);     // midrib normal (0, cy, sy)
            // Monotone cubic interpolation rounds the authored outline without
            // overshooting its widths at a shoulder or a pointed tip.
            var widths = s.WidthProfile;
            double pw = ProfileAt(s, t);
            if (widths.Length >= 3)
            {
                double q = t * (widths.Length - 1);
                int a = Math.Min((int)q, widths.Length - 2);
                double f = q - a;
                double d = widths[a + 1] - widths[a];
                double left = a == 0 ? d : widths[a] - widths[a - 1];
                double right = a + 2 >= widths.Length ? d : widths[a + 2] - widths[a + 1];
                double m0 = left * d <= 0 ? 0 : 2 * left * d / (left + d);
                double m1 = right * d <= 0 ? 0 : 2 * right * d / (right + d);
                pw = (2*f*f*f - 3*f*f + 1)*widths[a] + (f*f*f - 2*f*f + f)*m0
                    + (-2*f*f*f + 3*f*f)*widths[a + 1] + (f*f*f - f*f)*m1;
            }
            if (s.PairedLaminaApertures)
            {
                double wave = 0.5 - 0.5 * Math.Cos(LobePhase(s, t));
                pw *= 1 - s.LobeDepth + s.LobeDepth * Math.Pow(wave, 0.65);
            }
            double nd = Math.Clamp(s.TipNotchDepth, 0, .35f);
            if (nd > 0 && t > 1 - nd)
            {
                double v = (t - (1 - nd)) / nd;
                double shoulderW = ProfileAt(s, 1 - nd) * (1 - .14 * v * v);
                pw = Math.Max(pw, shoulderW);
            }
            for (int j = 0; j <= W; j++)
            {
                double u = j / (double)W;
                double x = (2 * u - 1) * pw;
                double frac = Math.Abs(2 * u - 1);
                double cup = s.CrossCurl * x * x * 3.0;
                double phi = s.Twist * t;
                double xr = x * Math.Cos(phi);
                double off = x * Math.Sin(phi) * s.TwistDepth + cup
                    + s.EdgeWave * 0.1 * Math.Sin(s.EdgeWaveFreq * Math.Tau * t) * frac * frac;
                if (detail == 0 && (j == 0 || j == W) && s.Serration > 0)
                    xr *= 1 - s.Serration * 0.5 * (1 + Math.Cos(s.SerrationFreq * Math.Tau * t));
                // A broad, shallow crown avoids a hard ridge running down the blade.
                off += 0.004 * pw * (1 - frac * frac);
                // A sagittate blade attaches at the central notch. Its two basal
                // shoulders extend behind that notch as connected, pointed lobes.
                double basalLobe = Math.Clamp(s.BasalLobeLength,0,.7f)
                    * Math.Pow(Math.Max(0,1-t/.32),2) * frac * frac;
                if (s.Name == "barbarrow_leaf")
                    xr *= 1.0 + 0.38 * Math.Pow(Math.Max(0, 1.0 - t / .30), 2) * frac * frac;
                double weave = s.Name == "streamribbon_twining_leaf" ? .65 * Math.Sin(Math.Tau * t) * Math.Sin(Math.PI*t) : 0;
                // A recessed centre-tip notch splits the apex into two apical lobes
                // (ginkgo fans): the midrib region recedes over the last TipNotchDepth
                // while the shoulders stay wide and rounded without folding tip triangles.
                double recess = 0;
                if (nd > 0 && t > 1 - nd)
                {
                    double v = (t - (1 - nd)) / nd;
                    double notch = Math.Pow(1 - frac * frac, 1.6);
                    double corner = Math.Pow(Math.Max(0, (frac - .68) / .32), 2);
                    recess = nd * v * (.72 * notch + .22 * corner);
                    xr *= 1 + Math.Clamp(s.TipNotchWidth, 0, .4f) * v * 4 * frac * (1 - frac);
                }
                var pos = new Vec3(xr + weave, yc + cy * off - sy * recess, zc + sy * off - cy * recess - basalLobe);
                var col = s.Name == "quillsedge_curled_blade" ? Mix(cA, cB, Math.Clamp((t-.08)/.78,0,1)) : Mix(cA, cB, 0.25 + 0.5 * frac);
                double u2x = s.Name == "quillsedge_curled_blade" ? -4
                    : s.Name.EndsWith("_colony_understory", StringComparison.Ordinal) ? -1
                    : s.Name.StartsWith("plumegrass_rainbow_frond_", StringComparison.Ordinal) ? 1.28
                    : s.Type == OrganType.Flower && !s.Name.EndsWith("_needle", StringComparison.Ordinal) && !s.Name.EndsWith("_blade", StringComparison.Ordinal) ? 1.35
                    : 0;
                // Analytic adaxial normal from the midrib frame (RecomputeNormals leaves base/tip rows at zero,
                // where the profile collapses to a point).
                idx[i, j] = m.AddVertex(pos, new Vec3(0, cy, sy), col[0], col[1], col[2], ShapeRoughAlpha(s), t, u, u2x, 1);
            }
        }
        for (int i = 0; i < L; i++)
        {
            for (int j = 0; j < W; j++)
            {
                int samples = s.PairedLaminaApertures ? L / Math.Max(2, s.LobeCount) : 0;
                if (s.PairedLaminaApertures && i >= samples && i < L - samples
                    && (LobePhase(s, i / (double)L) / Math.Tau) % 1 < 1.0 / 3 && (j == 1 || j == 6)) continue;
                int a = idx[i, j], b = idx[i, j + 1], c = idx[i + 1, j], d = idx[i + 1, j + 1];
                // Godot front faces are clockwise from the adaxial side.
                m.AddTriangle(a, b, c);
                m.AddTriangle(b, d, c);
            }
        }
        // Shade the actual cup/twist instead of assigning one normal across
        // each row. Collapsed endpoint rows retain their analytic fallback.
        for (int i = 0; i <= L; i++) for (int j = 0; j <= W; j++)
        {
            var along = m.Position(idx[Math.Min(L,i+1),j])-m.Position(idx[Math.Max(0,i-1),j]);
            var across = m.Position(idx[i,Math.Min(W,j+1)])-m.Position(idx[i,Math.Max(0,j-1)]);
            var n = along.Cross(across);
            if (n.LengthSq <= 1e-18) continue;
            n = n.Normalized(); int v = idx[i,j]*3;
            m.Normals[v]=(float)n.X; m.Normals[v+1]=(float)n.Y; m.Normals[v+2]=(float)n.Z;
        }
        return m;
    }

    private static double[] Mix(double[] a, double[] b, double t) =>
        new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t };

    /// <summary>Lobe boundary phase; LobePhaseWarp bends intervals without breaking periodicity at the ends.</summary>
    private static double LobePhase(OrganShape s, double t)
        => Math.Tau * s.LobeCount * t + s.LobePhaseWarp * Math.Sin(Math.Tau * t);

    /// <summary>Revolved bell (flower) or ellipsoid (fruit), base at origin, length 1 along +Z, mouth radius 0.5.</summary>
    private static MeshData BuildBell(OrganShape s, int detail, bool ellipsoid)
    {
        var m = new MeshData();
        int R = detail == 0 && !ellipsoid ? 15 : detail == 0 ? 8 : detail == 1 ? 6 : 4;
        int G = detail == 0 && !ellipsoid ? 9 : detail == 0 ? 5 : detail == 1 ? 3 : 2;
        var cA = EncRgb(s.ColorAdaxial);
        var cB = EncRgb(s.ColorAbaxial);
        double u2x = ellipsoid ? .75 : 1.45, u2y = ellipsoid ? 0 : 0.92;
        var ids = new int[G + 1, R];
        for (int k = 0; k <= G; k++)
        {
            double z = k / (double)G;
            double r = ellipsoid
                ? Math.Max(0.02, 0.5 * Math.Sin(Math.PI * z))
                : 0.5 * (0.24 + 0.54 * Math.Pow(z, 0.8) + 0.22 * Math.Pow(z, 5));
            double cleftT = Math.Clamp((z - 0.55) / 0.45, 0.0, 1.0);
            double throatLum = ellipsoid ? 1.0 : (0.72 + 0.28 * Math.Pow(z, 0.7));
            for (int j = 0; j < R; j++)
            {
                double th = Math.Tau * j / R;
                double lobe = !ellipsoid && detail <= 1 ? Math.Pow(cleftT, 1.8) * Math.Cos(5.0 * th) : 0.0;
                double lipFlare = !ellipsoid && detail == 0 ? 0.14 * Math.Pow(cleftT, 2.2) * (0.65 + 0.35 * Math.Cos(5.0 * th)) : 0.0;
                double asym = !ellipsoid && detail == 0 ? 0.035 * z * Math.Sin(2.0 * th + 0.7) : 0.0;
                double scallop = 1.0 + 0.075 * lobe + lipFlare + asym;
                double zCur = z + (!ellipsoid && detail == 0 ? 0.03 * lobe - 0.055 * Math.Pow(cleftT, 3.0) : 0.025 * lobe);
                var pos = new Vec3(r * scallop * Math.Cos(th), r * scallop * Math.Sin(th), zCur);
                var col = Mix(cA, cB, ellipsoid ? 0.15 * z : 0.22 * Math.Pow(z, 1.4));
                col[0] *= throatLum; col[1] *= throatLum; col[2] *= throatLum;
                ids[k, j] = m.AddVertex(pos, Vec3.Forward, col[0], col[1], col[2], ShapeRoughAlpha(s), j / (double)R, z, u2x, u2y);
            }
        }
        for (int k = 0; k < G; k++)
        {
            for (int j = 0; j < R; j++)
            {
                int jn = (j + 1) % R;
                int a = ids[k, j], b = ids[k, jn], c = ids[k + 1, j], d = ids[k + 1, jn];
                m.AddTriangle(a, c, b);
                m.AddTriangle(b, c, d);
            }
        }
        // Base cap (bell only): closes the flower at the pedicel end.
        if (!ellipsoid)
        {
            int centre = m.AddVertex(Vec3.Zero, -Vec3.Forward, cA[0] * 0.72, cA[1] * 0.72, cA[2] * 0.72, ShapeRoughAlpha(s), 0, 0, u2x, u2y);
            for (int j = 0; j < R; j++) m.AddTriangle(centre, ids[0, j], ids[0, (j + 1) % R]);
        }
        m.RecomputeNormals();
        // RecomputeNormals uses a right-handed cross; these indices are Godot
        // clockwise, so the exterior shading normal is its negative.
        for (int i = 0; i < m.Normals.Count; i++) m.Normals[i] = -m.Normals[i];
        return m;
    }

    // ------------------------------------------------------------------ aggregates

    private static int AncestorAtOrder(PlantDescriptor p, int i, int order)
    {
        int j = i;
        while (j >= 0 && p.Organs[j].Order > order) j = p.Organs[j].Parent;
        return j;
    }

    /// <summary>
    /// Clusters leaves by the order-1 branch that carries them (order-2 if a cluster has more than 12 leaves) and
    /// fills p.Aggregates.
    /// </summary>
    private static void ComputeAggregates(PlantDescriptor p)
    {
        var byKey = new Dictionary<int, List<int>>();
        for (int i = 0; i < p.Organs.Length; i++)
        {
            var o = p.Organs[i];
            if (!(o.Type is OrganType.Leaf or OrganType.Leaflet) || FlatArea(o) <= 0) continue;
            int key = AncestorAtOrder(p, i, 1);
            if (!byKey.TryGetValue(key, out var list)) byKey[key] = list = new List<int>();
            list.Add(i);
        }

        var result = new List<FoliageAggregate>();
        foreach (var kv in byKey)
        {
            if (kv.Value.Count <= 12)
            {
                result.Add(Aggregate(p, kv.Value));
                continue;
            }
            var byKey2 = new Dictionary<int, List<int>>();
            foreach (int i in kv.Value)
            {
                int key2 = AncestorAtOrder(p, i, 2);
                if (key2 == i) key2 = kv.Key;   // leaves that are themselves order 2 (moonfern pinnae) stay with their branch
                if (!byKey2.TryGetValue(key2, out var l2)) byKey2[key2] = l2 = new List<int>();
                l2.Add(i);
            }
            foreach (var g in byKey2.Values) result.Add(Aggregate(p, g));
        }
        p.Aggregates = result.ToArray();
    }

    private static FoliageAggregate Aggregate(PlantDescriptor p, List<int> members)
    {
        var mn = new Vec3(double.MaxValue, double.MaxValue, double.MaxValue);
        var mx = new Vec3(double.MinValue, double.MinValue, double.MinValue);
        double area = 0, tr = 0, ro = 0;
        var nSum = Vec3.Zero;
        var cSum = Vec3.Zero;
        foreach (int i in members)
        {
            var o = p.Organs[i];
            var s = p.Shapes[o.ShapeId];
            double rad = Math.Max(o.RadiusStart, o.RadiusEnd);
            foreach (var q in new[] { o.Start, o.End })
            {
                mn = new Vec3(Math.Min(mn.X, q.X - rad), Math.Min(mn.Y, q.Y - rad), Math.Min(mn.Z, q.Z - rad));
                mx = new Vec3(Math.Max(mx.X, q.X + rad), Math.Max(mx.Y, q.Y + rad), Math.Max(mx.Z, q.Z + rad));
            }
            area += FlatArea(o);
            nSum += o.Up;
            cSum += s.ColorAdaxial;
            tr += s.Transmission;
            ro += s.Roughness;
        }
        int n = Math.Max(1, members.Count);
        double proj = Math.Max((mx.X - mn.X) * (mx.Z - mn.Z), 1e-6);
        return new FoliageAggregate
        {
            Bounds = new Aabb(mn, mx),
            LeafArea = (float)area,
            Opacity = (float)Math.Clamp(1 - Math.Exp(-0.5 * area / proj), 0, 1),
            MeanNormal = nSum / n,
            Color = cSum / n,
            Transmission = (float)(tr / n),
            Roughness = (float)(ro / n),
        };
    }
}
