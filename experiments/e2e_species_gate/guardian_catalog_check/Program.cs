using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Vivarium.Sim.Guardians;

namespace GuardianCatalogCheck;

internal static class Program
{
    private sealed record ExpectedGuardian(
        string Id,
        string Archetype,
        string? TargetName,
        string? BaselineDescription,
        bool ExpectRename);

    private static readonly ExpectedGuardian[] Expected =
    {
        new("hoatzin_crested", "crested_canopy", "Cindercrest",
            "Layered rust plumage, bright turquoise eye patch, erectile crest, and deliberate branch-climbing.", true),
        new("pangolin_armored", "armored_forest", "Bramblecone",
            "Overlapping keratin plates, digging claws, heavy tail, and defensive curling reflex.", true),
        new("serpent_canopy", "canopy_serpent", "Tendrilwyrm",
            "Muscular branch-wrapping coils, suspended resting loops, and slow deliberate thermal basking.", true),
        new("monitor_great", "great_ground", "Cragmaw",
            "Heavy sprawling walk, powerful lateral tail, probing forked tongue, and fallen log exploration.", true),
        new("coati_woodland", "woodland_omnivore", "Trufflesnout",
            "Flexible investigative snout, agile climbing gait, ringed tail carried upright, and litter rooting.", true),
        new("porcupine_quilled", "quilled_arboreal", "Chimequill",
            "Prehensile gripping tail, bicoloured defensive quills, deliberate climbing, and canopy rest.", true),
        new("thylacine_fernback", "fernback", "Fernback (Thylacine)", null, false),
        new("saiga_dewhorn", "dewhorn", "Dewhorn (Saiga)", null, false),
        new("shoebill_hushbill", "hushbill", "Hushbill (Shoebill)", null, false),
        new("matamata_ruffleback", "ruffleback", "Ruffleback (Mata mata)", null, false),
    };

    public static int Main(string[] args)
    {
        bool jsonOut = args.Contains("--json", StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        var actual = GuardianCatalog.All;

        if (actual.Count != 10)
            errors.Add($"Expected GuardianCatalog.All.Count == 10, got {actual.Count}");

        var byId = new Dictionary<string, GuardianDef>(StringComparer.Ordinal);
        foreach (var g in actual)
        {
            if (!byId.TryAdd(g.Id, g))
                errors.Add($"Duplicate Guardian Id: {g.Id}");
        }

        var actualArchetypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var g in actual)
        {
            if (!actualArchetypes.Add(g.Archetype))
                errors.Add($"Duplicate Guardian Archetype: {g.Archetype}");
        }

        var checks = new List<object>();

        foreach (var exp in Expected)
        {
            if (!byId.TryGetValue(exp.Id, out var g))
            {
                errors.Add($"Missing expected Guardian Id '{exp.Id}' (archetype '{exp.Archetype}')");
                checks.Add(new { id = exp.Id, archetype = exp.Archetype, ok = false, reason = "missing_id" });
                continue;
            }

            var itemErrors = new List<string>();

            if (!string.Equals(g.Archetype, exp.Archetype, StringComparison.Ordinal))
                itemErrors.Add($"Archetype mismatch for '{exp.Id}': expected '{exp.Archetype}', got '{g.Archetype}'");

            if (string.IsNullOrWhiteSpace(g.Name))
                itemErrors.Add($"Empty Name for '{exp.Id}'");

            if (string.IsNullOrWhiteSpace(g.Description))
                itemErrors.Add($"Empty Description for '{exp.Id}'");

            if (exp.ExpectRename)
            {
                if (!string.Equals(g.Name, exp.TargetName, StringComparison.Ordinal))
                    itemErrors.Add($"Name mismatch for '{exp.Id}': expected '{exp.TargetName}', got '{g.Name}'");

                if (g.Name.Contains("Guardian", StringComparison.OrdinalIgnoreCase))
                    itemErrors.Add($"Name for '{exp.Id}' still contains placeholder 'Guardian': '{g.Name}'");

                if (g.Description.Contains("Guardian", StringComparison.OrdinalIgnoreCase))
                    itemErrors.Add($"Description for '{exp.Id}' contains placeholder 'Guardian': '{g.Description}'");

                if (exp.BaselineDescription != null &&
                    string.Equals(g.Description.Trim(), exp.BaselineDescription.Trim(), StringComparison.Ordinal))
                {
                    itemErrors.Add($"Description for '{exp.Id}' was not updated from baseline placeholder");
                }
            }
            else
            {
                // Unrenamed Guardians (G07-G10): verify base name preserved (either exact or starts with core name without 'Guardian')
                string shortPrefix = exp.TargetName!.Split(' ')[0];
                if (!g.Name.StartsWith(shortPrefix, StringComparison.Ordinal))
                    itemErrors.Add($"Unexpected Name change for '{exp.Id}': expected prefix '{shortPrefix}', got '{g.Name}'");
            }

            errors.AddRange(itemErrors);
            checks.Add(new
            {
                id = g.Id,
                archetype = g.Archetype,
                name = g.Name,
                description = g.Description,
                expect_rename = exp.ExpectRename,
                target_name = exp.TargetName,
                ok = itemErrors.Count == 0,
                errors = itemErrors
            });
        }

        // Ensure no unexpected IDs
        var expectedIds = Expected.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var g in actual)
        {
            if (!expectedIds.Contains(g.Id))
                errors.Add($"Unexpected Guardian Id in catalog: '{g.Id}'");
        }

        if (jsonOut)
        {
            var payload = new
            {
                count = actual.Count,
                passed = errors.Count == 0,
                error_count = errors.Count,
                errors,
                guardians = checks
            };
            Console.WriteLine(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
        }
        else
        {
            Console.WriteLine($"GUARDIAN_CATALOG_CHECK count={actual.Count} errors={errors.Count}");
            foreach (var err in errors)
                Console.WriteLine($"FAIL: {err}");
            if (errors.Count == 0)
                Console.WriteLine("PASS: All 10 Guardian (Id, Archetype) pairs, 6 renames, and updated descriptions verified.");
        }

        return errors.Count == 0 ? 0 : 1;
    }
}
