using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Vivarium.Sim.Content;
using Vivarium.Sim.Core;
using Vivarium.Sim.Repr;
using Vivarium.Sim.Repr.Plant;

namespace HerbariumBaker;

public enum ShootFamily : byte
{
    Shoot = 0,
    Conifer = 1,
    Frond = 2,
    Rosette = 3,
    Tussock = 4,
}

public sealed record MasterTexture(
    int Width,
    int Height,
    byte[] Rgb,
    float MeanLinR,
    float MeanLinG,
    float MeanLinB);

public sealed record SpeciesMorphologyHint(
    float[]? LeafWidthProfile,
    float LeafColorAdaxialR,
    float LeafColorAdaxialG,
    float LeafColorAdaxialB,
    float LeafColorAbaxialR,
    float LeafColorAbaxialG,
    float LeafColorAbaxialB,
    bool HasLeafShape,
    float Serration,
    float SerrationFreq,
    float BasalLobeLength,
    float TipNotchDepth,
    float ShapeRoughness,
    float ShapeTransmission,
    int VenationClass,
    bool HasOrnament,
    bool OrnamentIsFlower,
    float OrnamentR,
    float OrnamentG,
    float OrnamentB,
    float OrnamentRoughness,
    bool HasCompoundLeaflets);

public static class MinimalPng
{
    private static readonly byte[] Signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        uint c = crc;
        for (int i = 0; i < data.Length; i++)
            c = CrcTable[(c ^ data[i]) & 0xFF] ^ (c >> 8);
        return c;
    }

    private static void WriteChunk(Stream stream, ReadOnlySpan<byte> type4, ReadOnlySpan<byte> payload)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)payload.Length);
        stream.Write(lenBuf);
        stream.Write(type4);
        if (!payload.IsEmpty)
            stream.Write(payload);

        uint crc = UpdateCrc(0xFFFFFFFFu, type4);
        crc = UpdateCrc(crc, payload) ^ 0xFFFFFFFFu;
        Span<byte> crcBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBuf, crc);
        stream.Write(crcBuf);
    }

    public static void WriteRgba8(string path, int width, int height, ReadOnlySpan<byte> rgba)
    {
        if (rgba.Length != width * height * 4)
            throw new ArgumentException($"Expected {width * height * 4} bytes, got {rgba.Length}.", nameof(rgba));

        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        int stride = width * 4;
        byte[] raw = new byte[height * (1 + stride)];
        for (int y = 0; y < height; y++)
        {
            int dstRow = y * (1 + stride);
            int srcRow = y * stride;
            raw[dstRow] = 1; // PNG Sub filter for compact IDAT
            for (int x = 0; x < stride; x++)
            {
                byte cur = rgba[srcRow + x];
                byte left = x >= 4 ? rgba[srcRow + x - 4] : (byte)0;
                raw[dstRow + 1 + x] = (byte)(cur - left);
            }
        }

        using var compressed = new MemoryStream(raw.Length / 2);
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(raw, 0, raw.Length);
        }

        using var fs = File.Create(path);
        fs.Write(Signature);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)height);
        ihdr[8] = 8;  // 8-bit
        ihdr[9] = 6;  // RGBA
        ihdr[10] = 0; // Deflate
        ihdr[11] = 0; // Adaptive filter
        ihdr[12] = 0; // No interlace
        WriteChunk(fs, "IHDR"u8, ihdr);

        WriteChunk(fs, "IDAT"u8, compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
        WriteChunk(fs, "IEND"u8, ReadOnlySpan<byte>.Empty);
    }

    public static bool TryReadMasterRgb(string path, out MasterTexture? master)
    {
        master = null;
        if (!File.Exists(path))
            return false;

        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch { return false; }

        if (bytes.Length < 8 || !bytes.AsSpan(0, 8).SequenceEqual(Signature))
            return false;

        int pos = 8;
        int width = 0, height = 0;
        byte bitDepth = 0, colorType = 0, compression = 0, filter = 0, interlace = 0;
        bool sawIhdr = false;
        using var idat = new MemoryStream();

        while (pos + 12 <= bytes.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos, 4));
            if (len > int.MaxValue || pos + 12L + len > bytes.Length)
                return false;

            ReadOnlySpan<byte> type = bytes.AsSpan(pos + 4, 4);
            ReadOnlySpan<byte> payload = bytes.AsSpan(pos + 8, (int)len);

            if (type.SequenceEqual("IHDR"u8))
            {
                if (payload.Length < 13) return false;
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(payload[0..4]);
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(payload[4..8]);
                bitDepth = payload[8];
                colorType = payload[9];
                compression = payload[10];
                filter = payload[11];
                interlace = payload[12];
                sawIhdr = true;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                idat.Write(payload);
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                break;
            }

            pos += 12 + (int)len;
        }

        if (!sawIhdr || width <= 0 || height <= 0 || bitDepth != 8 || compression != 0 || filter != 0 || interlace != 0)
            return false;

        int bpp = colorType switch
        {
            0 => 1, // Grayscale
            2 => 3, // RGB
            6 => 4, // RGBA
            _ => 0,
        };
        if (bpp == 0)
            return false;

        int stride = width * bpp;
        int expectedRaw = height * (1 + stride);
        byte[] raw;
        try
        {
            idat.Position = 0;
            using var zlib = new ZLibStream(idat, CompressionMode.Decompress);
            using var outMs = new MemoryStream(expectedRaw);
            zlib.CopyTo(outMs);
            raw = outMs.ToArray();
        }
        catch
        {
            return false;
        }

        if (raw.Length < expectedRaw)
            return false;

        byte[] rgb = new byte[width * height * 3];
        byte[] prevRow = new byte[stride];
        byte[] curRow = new byte[stride];

        double sumR = 0, sumG = 0, sumB = 0;
        for (int y = 0; y < height; y++)
        {
            int srcOff = y * (1 + stride);
            byte f = raw[srcOff];
            raw.AsSpan(srcOff + 1, stride).CopyTo(curRow);

            switch (f)
            {
                case 0:
                    break;
                case 1:
                    for (int i = bpp; i < stride; i++)
                        curRow[i] = (byte)(curRow[i] + curRow[i - bpp]);
                    break;
                case 2:
                    for (int i = 0; i < stride; i++)
                        curRow[i] = (byte)(curRow[i] + prevRow[i]);
                    break;
                case 3:
                    for (int i = 0; i < stride; i++)
                    {
                        int a = i >= bpp ? curRow[i - bpp] : 0;
                        int b = prevRow[i];
                        curRow[i] = (byte)(curRow[i] + ((a + b) >> 1));
                    }
                    break;
                case 4:
                    for (int i = 0; i < stride; i++)
                    {
                        int a = i >= bpp ? curRow[i - bpp] : 0;
                        int b = prevRow[i];
                        int c = i >= bpp ? prevRow[i - bpp] : 0;
                        int pa = Math.Abs(b - c);
                        int pb = Math.Abs(a - c);
                        int pc = Math.Abs(a + b - 2 * c);
                        int pr = (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
                        curRow[i] = (byte)(curRow[i] + pr);
                    }
                    break;
                default:
                    return false;
            }

            int dstRow = y * width * 3;
            for (int x = 0; x < width; x++)
            {
                byte r, g, b;
                if (bpp == 1)
                {
                    r = g = b = curRow[x];
                }
                else
                {
                    int sIdx = x * bpp;
                    r = curRow[sIdx];
                    g = curRow[sIdx + 1];
                    b = curRow[sIdx + 2];
                }
                rgb[dstRow + x * 3] = r;
                rgb[dstRow + x * 3 + 1] = g;
                rgb[dstRow + x * 3 + 2] = b;

                sumR += SrgbToLinear(r / 255.0);
                sumG += SrgbToLinear(g / 255.0);
                sumB += SrgbToLinear(b / 255.0);
            }

            (prevRow, curRow) = (curRow, prevRow);
        }

        double invCount = 1.0 / (width * (double)height);
        master = new MasterTexture(
            width,
            height,
            rgb,
            (float)(sumR * invCount),
            (float)(sumG * invCount),
            (float)(sumB * invCount));
        return true;
    }

    private static double SrgbToLinear(double c) =>
        c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
}

public static class Program
{
    private static readonly HashSet<string> Hero3DIds = new(StringComparer.Ordinal)
    {
        "sunstone_rosette",
        "cragset",
        "brightknot",
        "glassfinger",
        "fenbead",
        "pitcher_plant",
        "snaptrap",
        "mirepocket",
        "blue_sundew",
    };

    private static readonly HashSet<string> ConiferIds = new(StringComparer.Ordinal)
    {
        "mirespire",
        "greywatch",
        "fencomb",
        "deepquill",
        "sootband",
        "ringreed",
    };

    private static readonly HashSet<string> FrondIds = new(StringComparer.Ordinal)
    {
        "vaultfern",
        "veilfern",
        "swanfrond",
        "sceptrefern",
        "emberbracken",
        "tidebell",
        "moonfern",
    };

    private static readonly HashSet<string> RosetteIds = new(StringComparer.Ordinal)
    {
        "blackneedle",
        "burlmantle",
        "tankbloom",
        "starbulb",
        "prismstar",
        "marshkettle",
        "mistviolet",
        "cragparasol",
        "mirrorstrap_fern",
        "pondstars",
        "siltstars",
        "glasslily",
        "mirrorleaf",
        "bogfringe",
        "hushclover",
        "starveil",
        "rainshield",
    };

    private static readonly HashSet<string> TussockIds = new(StringComparer.Ordinal)
    {
        "ashwire",
        "frosttussock",
        "bannerreed",
        "coalspike",
        "duskbristle",
        "quillsedge",
        "veilblade",
        "plumegrass",
        "cloudtuft",
        "burrflag",
        "lanternsedge",
        "glassrush",
        "streamribbon",
        "silverweed",
    };

    private static readonly HashSet<string> InflorescenceIds = new(StringComparer.Ordinal)
    {
        "ashwire",
        "bannerreed",
        "cloudtuft",
        "duskbristle",
        "fenfoam",
        "frosttussock",
        "glassrush",
        "hallowsting",
        "heddlelace",
        "paddlerib",
        "plumegrass",
        "quillsedge",
        "veilblade",
    };

    public static bool IsTargetSpecies(FloraSpeciesDef sp) =>
        !sp.IsCoverageSpecies
        && sp.Archetype is not ("moss" or "lichen" or "fungus" or "slime")
        && !Hero3DIds.Contains(sp.Id);

    public static ShootFamily ClassifyFamily(FloraSpeciesDef sp)
    {
        if (ConiferIds.Contains(sp.Id)) return ShootFamily.Conifer;
        if (FrondIds.Contains(sp.Id)) return ShootFamily.Frond;
        if (RosetteIds.Contains(sp.Id)) return ShootFamily.Rosette;
        if (TussockIds.Contains(sp.Id)) return ShootFamily.Tussock;

        if (sp.Tags.Contains("fern", StringComparer.OrdinalIgnoreCase))
            return sp.Form?.Archetype == ForbArchetype.Rosette ? ShootFamily.Rosette : ShootFamily.Frond;
        if (sp.Woody != null && sp.Tags.Contains("evergreen", StringComparer.OrdinalIgnoreCase))
            return ShootFamily.Conifer;
        if (sp.Form?.Archetype == ForbArchetype.Clump
            || sp.Tags.Contains("grass", StringComparer.OrdinalIgnoreCase)
            || sp.Tags.Contains("sedge", StringComparer.OrdinalIgnoreCase)
            || sp.Tags.Contains("reed", StringComparer.OrdinalIgnoreCase))
            return ShootFamily.Tussock;
        if (sp.Form?.Archetype == ForbArchetype.Rosette)
            return ShootFamily.Rosette;

        return ShootFamily.Shoot;
    }

    public static uint StableSeed(string id)
    {
        ulong h = 14695981039346656037UL;
        foreach (char ch in id)
        {
            h ^= ch;
            h *= 1099511628211UL;
        }
        h ^= h >> 33;
        h *= 0xff51afd7ed558ccdUL;
        h ^= h >> 33;
        return (uint)(h ^ (h >> 32));
    }

    public static int Main(string[] args)
    {
        HashSet<string>? speciesFilter = null;
        int size = 1024;
        string? outOverride = null;
        string? contentOverride = null;
        string? mastersOverride = null;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            string? val = null;
            int eq = arg.IndexOf('=');
            if (eq > 0 && arg.StartsWith("--", StringComparison.Ordinal))
            {
                val = arg[(eq + 1)..];
                arg = arg[..eq];
            }

            string NextVal()
            {
                if (val != null) return val;
                if (i + 1 >= args.Length)
                    throw new ArgumentException($"Missing value for {arg}");
                return args[++i];
            }

            switch (arg)
            {
                case "--help":
                case "-h":
                    PrintUsage();
                    return 0;
                case "--species":
                    speciesFilter ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var part in NextVal().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        speciesFilter.Add(part);
                    break;
                case "--size":
                    if (!int.TryParse(NextVal(), out size) || size < 64 || size > 4096)
                    {
                        Console.Error.WriteLine("Invalid --size (expected integer in 64..4096).");
                        return 2;
                    }
                    break;
                case "--out":
                    outOverride = NextVal();
                    break;
                case "--content":
                    contentOverride = NextVal();
                    break;
                case "--masters":
                    mastersOverride = NextVal();
                    break;
                default:
                    Console.Error.WriteLine($"Unknown argument: {arg}");
                    PrintUsage();
                    return 2;
            }
        }

        string? repoRoot = LocateRepoRoot(contentOverride);
        if (repoRoot == null && contentOverride == null)
        {
            Console.Error.WriteLine("Could not locate repository root (looking for game/content/index.json). Pass --content <dir>.");
            return 1;
        }

        string contentDir = contentOverride != null
            ? Path.GetFullPath(contentOverride)
            : Path.Combine(repoRoot!, "game", "content");
        string outDir = outOverride != null
            ? Path.GetFullPath(outOverride)
            : Path.Combine(repoRoot ?? Directory.GetCurrentDirectory(), "game", "Textures", "ShootCards");
        string mastersDir = mastersOverride != null
            ? Path.GetFullPath(mastersOverride)
            : Path.Combine(repoRoot ?? Directory.GetCurrentDirectory(), "game", "Textures", "LeafPools", "Masters");

        var library = ContentLoader.Load(new DirectoryContentSource(contentDir));
        var targets = library.Flora.Where(IsTargetSpecies).ToList();

        if (speciesFilter != null)
        {
            var matched = targets.Where(s => speciesFilter.Contains(s.Id)).ToList();
            var missing = speciesFilter.Where(id => matched.All(s => !string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (missing.Length > 0)
            {
                Console.Error.WriteLine($"Warning: requested species not in eligible shoot-card target set: {string.Join(", ", missing)}");
            }
            targets = matched;
        }

        if (targets.Count == 0)
        {
            Console.Error.WriteLine("No matching species to bake.");
            return 1;
        }

        Directory.CreateDirectory(outDir);
        var sw = Stopwatch.StartNew();
        int completed = 0;
        int inflorCompleted = 0;
        int masterHits = 0;
        double sumFill = 0;
        object statLock = new();

        Parallel.ForEach(targets, sp =>
        {
            var family = ClassifyFamily(sp);
            uint seed = StableSeed(sp.Id);
            var hint = ExtractMorphologyHint(sp);

            MasterTexture? master = null;
            string masterPath = Path.Combine(mastersDir, $"{sp.Id}-0.png");
            if (MinimalPng.TryReadMasterRgb(masterPath, out var loaded))
                master = loaded;

            var result = ShootSynthesizer.Synthesize(sp, family, size, seed, hint, master);
            string spDir = Path.Combine(outDir, sp.Id);
            Directory.CreateDirectory(spDir);

            MinimalPng.WriteRgba8(Path.Combine(spDir, "albedo_alpha.png"), size, size, result.AlbedoAlpha);
            MinimalPng.WriteRgba8(Path.Combine(spDir, "normal_rough.png"), size, size, result.NormalRough);
            MinimalPng.WriteRgba8(Path.Combine(spDir, "optics_growth.png"), size, size, result.OpticsGrowth);

            bool bakedInflor = false;
            if (InflorescenceIds.Contains(sp.Id))
            {
                var inflor = ShootSynthesizer.SynthesizeInflorescence(sp, size, seed ^ 0x517CC1B7u, hint);
                MinimalPng.WriteRgba8(Path.Combine(spDir, "inflor_albedo_alpha.png"), size, size, inflor.AlbedoAlpha);
                MinimalPng.WriteRgba8(Path.Combine(spDir, "inflor_normal_rough.png"), size, size, inflor.NormalRough);
                MinimalPng.WriteRgba8(Path.Combine(spDir, "inflor_optics_growth.png"), size, size, inflor.OpticsGrowth);
                bakedInflor = true;
            }

            lock (statLock)
            {
                completed++;
                if (bakedInflor) inflorCompleted++;
                if (master != null) masterHits++;
                sumFill += result.EnvelopeFillRatio;
            }
        });

        sw.Stop();
        Console.WriteLine(
            $"HerbariumBaker: baked {completed} species + {inflorCompleted} inflorescences ({size}x{size}, {masterHits} infused from LeafPools/Masters) " +
            $"into {outDir} in {sw.ElapsedMilliseconds} ms (mean envelope fill {(sumFill / completed) * 100.0:F1}%).");
        return 0;
    }

    private static SpeciesMorphologyHint? ExtractMorphologyHint(FloraSpeciesDef sp)
    {
        try
        {
            if (!PlantGraphCatalog.Supports(sp.Id))
                return null;

            var gen = PlantGraphCatalog.Create(sp);
            var plan = gen.PlanFor(8675309UL, 101UL);

            OrganShape? leaf = null;
            OrganShape? ornament = null;
            bool hasCompound = false;

            foreach (var item in plan.Items)
            {
                if (item.Type == OrganType.Leaflet)
                    hasCompound = true;
            }

            foreach (var sh in plan.Shapes)
            {
                if (leaf == null && (sh.Type == OrganType.Leaf || sh.Type == OrganType.Leaflet))
                    leaf = sh;
                else if (ornament == null && (sh.Type == OrganType.Flower || sh.Type == OrganType.Fruit))
                {
                    bool used = plan.Items.Any(it => it.ShapeId == Array.IndexOf(plan.Shapes, sh));
                    if (used) ornament = sh;
                }
            }

            if (leaf == null && ornament == null)
                return null;

            return new SpeciesMorphologyHint(
                leaf?.WidthProfile is { Length: >= 3 } wp ? (float[])wp.Clone() : null,
                (float)(leaf?.ColorAdaxial.X ?? 0.13),
                (float)(leaf?.ColorAdaxial.Y ?? 0.32),
                (float)(leaf?.ColorAdaxial.Z ?? 0.14),
                (float)(leaf?.ColorAbaxial.X ?? 0.28),
                (float)(leaf?.ColorAbaxial.Y ?? 0.46),
                (float)(leaf?.ColorAbaxial.Z ?? 0.24),
                leaf != null,
                leaf?.Serration ?? 0f,
                leaf?.SerrationFreq ?? 8f,
                leaf?.BasalLobeLength ?? 0f,
                leaf?.TipNotchDepth ?? 0f,
                leaf?.Roughness ?? 0.55f,
                leaf?.Transmission ?? 0.35f,
                leaf?.VenationClass ?? 0,
                ornament != null,
                ornament?.Type == OrganType.Flower,
                (float)(ornament?.ColorAdaxial.X ?? 0.8),
                (float)(ornament?.ColorAdaxial.Y ?? 0.5),
                (float)(ornament?.ColorAdaxial.Z ?? 0.2),
                ornament?.Roughness ?? 0.55f,
                hasCompound);
        }
        catch
        {
            return null;
        }
    }

    private static string? LocateRepoRoot(string? contentOverride)
    {
        if (contentOverride != null)
        {
            string full = Path.GetFullPath(contentOverride);
            var dir = Directory.GetParent(full)?.Parent;
            return dir?.FullName;
        }

        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var cur = new DirectoryInfo(start);
            while (cur != null)
            {
                if (File.Exists(Path.Combine(cur.FullName, "game", "content", "index.json")))
                    return cur.FullName;
                cur = cur.Parent;
            }
        }
        return null;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("HerbariumBaker --species id1,id2 --size 1024 --out <dir> --content <dir> --masters <dir>");
    }
}
