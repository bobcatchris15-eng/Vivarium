using System;
using Vivarium.Sim.Core;

namespace Vivarium.Sim.Repr.Plant;

/// <summary>
/// A tiered crown of 8-11 gracefully arching moonlit fronds with basal crown scales.
/// </summary>
public sealed class MoonfernGenerator : PlanGenerator
{
    public sealed record FormSettings
    {
        public int MinFronds { get; init; } = 12;
        public double FrondGrowthDuration { get; init; } = 0.50;
        public double PetioleGrowthDuration { get; init; } = 0.12;
        public double FrondLengthMin { get; init; } = 0.48;
        public double FrondLengthMax { get; init; } = 0.65;
        public double FrondHalfWidthRatio { get; init; } = 0.28;
        public double FrondCurl { get; init; } = 1.1;

    }

    private readonly FormSettings _form;
    public MoonfernGenerator() : this(new FormSettings()) { }
    public MoonfernGenerator(FormSettings form) => _form = form ?? throw new ArgumentNullException(nameof(form));
    public override string SpeciesId => "moonfern";

    protected override void Design(PlanBuilder b)
    {
        var form = _form;
        var up = Vec3.Up;
        ushort sheet = b.AddShape(new OrganShape
        {
            Name = "moonfern_connected_frond", Type = OrganType.Leaf,
            SurfaceForm = OrganSurfaceForm.FrondCard,
            WidthProfile = PlantShapes.Profile(t => 0.5 * Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 0.80))), 0.68) * (1 - 0.24 * t)),
            LobeCount = 14, LobeDepth = 0.60f, PairedLaminaApertures = true, LobePhaseWarp = 0.9f,
            LengthToWidth = 2.6f, MidribCurl = (float)(form.FrondCurl * 0.22), CrossCurl = 0.04f,
            Thickness = 0.0005f, ColorAdaxial = PlantShapes.Srgb(0.18, 0.48, 0.40),
            ColorAbaxial = PlantShapes.Srgb(0.38, 0.72, 0.62), Transmission = 0.58f, Roughness = 0.42f,
        });
        ushort scaleShape = b.AddShape(new OrganShape
        {
            Name = "moonfern_crown_scale", Type = OrganType.Flower,
            SurfaceForm = OrganSurfaceForm.Lamina,
            WidthProfile = PlantShapes.Profile(t => 0.5 * Math.Sin(Math.PI * Math.Pow(t, 0.65))),
            MidribCurl = 0.15f, Thickness = 0.0004f,
            ColorAdaxial = PlantShapes.Srgb(0.14, 0.22, 0.18),
            ColorAbaxial = PlantShapes.Srgb(0.10, 0.16, 0.13), Roughness = 0.72f,
        });
        int count = Math.Max(1, form.MinFronds) + (int)Math.Floor(b.Draw() * 4.0);
        int crown = b.AddAxis(-1, 0, up, 0.022, Vec3.Zero, 0.009, 0.0055, 0, Tissue.Bark, 0, 0.04, OrganFlags.Continuous);
        double rot = b.Range(0, Math.Tau);
        // Small basal crown scales sheathing the rhizome crown.
        for (int s = 0; s < 4; s++)
        {
            double saz = rot + s * Math.Tau / 4 + b.Range(-0.25, 0.25);
            var sDir = PlantMath.SafeNormal(PlantMath.Horizontal(saz) * 0.65 + up, up);
            b.AddFlat(crown, 0.35 + 0.15 * s, sDir, 0.045, 0.016, 0.0004, OrganType.Flower, scaleShape, 1, 0.01, 0.06);
        }
        // Tiered rosette: outer gracefully arching mature fronds, inner shorter upright young fronds.
        int outerCount = (count + 1) / 2;
        for (int f = 0; f < count; f++)
        {
            bool outer = f < outerCount;
            double tierT = outer ? f / Math.Max(1.0, outerCount) : (f - outerCount) / Math.Max(1.0, count - outerCount);
            double az = rot + (outer ? 0.0 : Math.PI / Math.Max(2, count - outerCount)) + tierT * Math.Tau + b.Range(-0.26, 0.26);
            var outward = PlantMath.Horizontal(az);
            double age = outer ? b.Range(0.86, 1.0) : b.Range(0.56, 0.78);
            double length = b.Range(form.FrondLengthMin * 0.92, form.FrondLengthMax * 1.08) * age;
            double pitch = outer ? b.Range(0.55, 0.88) : b.Range(0.18, 0.40);
            var direction = PlantMath.SafeNormal(outward * pitch + up, up);
            double attachT = outer ? Math.Clamp(0.68 + 0.06 * f, 0.60, 0.94) : Math.Clamp(0.82 + 0.04 * (f - outerCount), 0.78, 0.98);
            int rachis = f == 0
                ? b.AddAxis(crown, 1, direction, length * 0.06, outward * b.Range(0.08, 0.20),
                    0.0055, 0.0032, 1, Tissue.Green, 0.02 * f, form.PetioleGrowthDuration, OrganFlags.Continuous)
                : b.AddAxis(crown, attachT, direction, length * 0.06, outward * b.Range(0.06, 0.18),
                    0.0044, 0.0028, 1, Tissue.Green, 0.02 * f, form.PetioleGrowthDuration);
            if (f == 0)
            {
                b[rachis].P0 = b[crown].P1;
                b[rachis].R0 = b[crown].R1;
                b[rachis].P1 = b[rachis].P0 + (b[rachis].T0 + b[rachis].T1) * 0.5;
            }
            b.AddFlat(rachis, 1, direction, length * 0.94, length * form.FrondHalfWidthRatio * b.Range(0.92, 1.08), 0.0005,
                OrganType.Leaf, sheet, 2, 0.02 * f, form.FrondGrowthDuration * age);
        }
    }
}
