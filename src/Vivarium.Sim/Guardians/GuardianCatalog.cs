using System;
using System.Collections.Generic;
using System.Linq;
using Vivarium.Sim.Core;
using Vivarium.Sim.World;

namespace Vivarium.Sim.Guardians;

/// <summary>
/// Authoritative catalog of playable Guardian Animal archetypes.
/// The user chooses the guardian independently of the Pilot Tree.
/// </summary>
public static class GuardianCatalog
{
    public const string CrestedCanopy = "hoatzin_crested";
    public const string ArmoredForest = "pangolin_armored";
    public const string CanopySerpent = "serpent_canopy";
    public const string GreatGround = "monitor_great";
    public const string Woodland = "coati_woodland";
    public const string QuilledArboreal = "porcupine_quilled";
    public const string Fernback = "thylacine_fernback";
    public const string Dewhorn = "saiga_dewhorn";
    public const string Hushbill = "shoebill_hushbill";
    public const string Ruffleback = "matamata_ruffleback";

    public static IReadOnlyList<GuardianDef> All { get; } = Array.AsReadOnly(new[]
    {
        // G01 — Cindercrest (Hoatzin-inspired)
        new GuardianDef(
            Id: CrestedCanopy,
            Name: "Cindercrest",
            Archetype: "crested_canopy",
            Locomotion: LocomotionMode.AvianPerchHop,
            AdultMass: 1.2,
            VisualScale: 1.0,
            WalkSpeed: 0.20,
            RunSpeed: 0.36,
            EnergyMax: 100.0,
            BaseMetabolismRate: 0.015,
            PreferredDiets: Array.AsReadOnly(new[] { "fruit", "flora:foliage", "seeds" }),
            BaseColor: new Vec3(0.55, 0.38, 0.18),
            SecondaryColor: new Vec3(0.12, 0.45, 0.65),
            Description: "Layered rust plumage, cobalt facial skin, fiery fan-crest, curved wing-thumb claws, and twin copper-violet tail streamers tipped with ember ocelli.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 1.1,
                DrinkFrequency: 0.9,
                PlayThreshold: 0.65,
                BaskPriority: 0.4,
                DigAbility: 0.1,
                CuriosityBias: 0.9,
                NocturnalBias: 0.2,
                CanSwim: false,
                CanClimbTrunk: true,
                PreferredRestType: "tree_perch",
                HopArcHeight: 0.06,
                HopCadence: 2.6,
                MaxTurnRate: 3.6,
                Acceleration: 2.6
            )
        ),

        // G02 — Bramblecone (Pangolin-inspired)
        new GuardianDef(
            Id: ArmoredForest,
            Name: "Bramblecone",
            Archetype: "armored_forest",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 12.0,
            VisualScale: 1.05,
            WalkSpeed: 0.21,
            RunSpeed: 0.378,
            EnergyMax: 150.0,
            BaseMetabolismRate: 0.012,
            PreferredDiets: Array.AsReadOnly(new[] { "detritus", "litter", "biofilm" }),
            BaseColor: new Vec3(0.48, 0.38, 0.28),
            SecondaryColor: new Vec3(0.72, 0.58, 0.36),
            Description: "A forest-floor scale-bearer whose keeled keratin plates mimic weathered spruce cones rimmed in pale celadon lichen patina and translucent amber resin tips.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 1.0,
                DrinkFrequency: 0.7,
                PlayThreshold: 0.75,
                BaskPriority: 0.5,
                DigAbility: 1.8,
                CuriosityBias: 0.4,
                NocturnalBias: 0.8,
                CanSwim: false,
                CanClimbTrunk: false,
                PreferredRestType: "ball",
                CanDig: true,
                MaxTurnRate: 2.0,
                Acceleration: 1.4,
                Deceleration: 2.2
            )
        ),

        // G03 — Tendrilwyrm (Tree boa-inspired)
        new GuardianDef(
            Id: CanopySerpent,
            Name: "Tendrilwyrm",
            Archetype: "canopy_serpent",
            Locomotion: LocomotionMode.Serpentine,
            AdultMass: 6.5,
            VisualScale: 1.1,
            WalkSpeed: 0.4402232,
            RunSpeed: 0.79240176,
            EnergyMax: 140.0,
            BaseMetabolismRate: 0.008,
            PreferredDiets: Array.AsReadOnly(new[] { "fauna:small", "detritus" }),
            BaseColor: new Vec3(0.32, 0.42, 0.24),
            SecondaryColor: new Vec3(0.70, 0.55, 0.18),
            Description: "An arboreal vine-serpent whose keeled emerald scales carry golden leaf-vein chevrons, a soft forked botanical rostral tendril, and a fern-crosier prehensile tail tip.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 0.8,
                DrinkFrequency: 0.6,
                PlayThreshold: 0.80,
                BaskPriority: 1.8,
                DigAbility: 0.0,
                CuriosityBias: 0.6,
                NocturnalBias: 0.3,
                CanSwim: true,
                CanClimbTrunk: true,
                PreferredRestType: "coil",
                MaxTurnRate: 2.4,
                Acceleration: 1.5,
                MaxSlopeDegrees: 48.0
            )
        ),

        // G04 — Cragmaw (Monitor-inspired)
        new GuardianDef(
            Id: GreatGround,
            Name: "Cragmaw",
            Archetype: "great_ground",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 25.0,
            VisualScale: 1.25,
            WalkSpeed: 0.5769231,
            RunSpeed: 1.03846158,
            EnergyMax: 200.0,
            BaseMetabolismRate: 0.014,
            PreferredDiets: Array.AsReadOnly(new[] { "fruit", "detritus", "fauna:small" }),
            BaseColor: new Vec3(0.24, 0.26, 0.22),
            SecondaryColor: new Vec3(0.65, 0.62, 0.45),
            Description: "A heavy sun-basking boulder-drake armored in weathered slate-and-ochre osteoderm rosettes with mineral-glinting dorsal scutes and a copper-amber throat dewlap.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 1.2,
                DrinkFrequency: 1.3,
                PlayThreshold: 0.50,
                BaskPriority: 1.5,
                DigAbility: 0.6,
                CuriosityBias: 0.8,
                NocturnalBias: 0.1,
                CanDig: true,
                MaxTurnRate: 2.1,
                Acceleration: 1.8,
                CanSwim: true,
                CanClimbTrunk: false,
                PreferredRestType: "ground_curl"
            )
        ),

        // G05 — Trufflesnout (Coati-inspired)
        new GuardianDef(
            Id: Woodland,
            Name: "Trufflesnout",
            Archetype: "woodland_omnivore",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 5.5,
            VisualScale: 0.95,
            WalkSpeed: 0.4676923,
            RunSpeed: 0.84184614,
            EnergyMax: 120.0,
            BaseMetabolismRate: 0.022,
            PreferredDiets: Array.AsReadOnly(new[] { "fruit", "seeds", "litter", "detritus" }),
            BaseColor: new Vec3(0.50, 0.32, 0.20),
            SecondaryColor: new Vec3(0.85, 0.78, 0.65),
            Description: "An inquisitive woodland root-delver with a mobile, rosette-flared sensory nose pad, mossy-russet badger-striped shoulders, and a high-held lantern-plumed ringed tail.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 1.3,
                DrinkFrequency: 1.1,
                PlayThreshold: 0.45,
                BaskPriority: 0.3,
                DigAbility: 1.4,
                CuriosityBias: 1.6,
                CanDig: true,
                MaxTurnRate: 3.2,
                Acceleration: 2.5,
                NocturnalBias: 0.3,
                CanSwim: true,
                CanClimbTrunk: true,
                PreferredRestType: "ground_curl"
            )
        ),

        // G06 — Chimequill (Porcupine-inspired)
        new GuardianDef(
            Id: QuilledArboreal,
            Name: "Chimequill",
            Archetype: "quilled_arboreal",
            Locomotion: LocomotionMode.ArborealClimber,
            AdultMass: 4.8,
            VisualScale: 0.9,
            WalkSpeed: 0.108,
            RunSpeed: 0.1944,
            EnergyMax: 110.0,
            BaseMetabolismRate: 0.011,
            PreferredDiets: Array.AsReadOnly(new[] { "fruit", "flora:bark", "flora:fungus" }),
            BaseColor: new Vec3(0.28, 0.24, 0.20),
            SecondaryColor: new Vec3(0.85, 0.82, 0.68),
            Description: "A slow canopy browser with a prehensile gripping tail whose hollow, translucent amber-and-ivory dorsal quills softly clatter like dry reed chimes as it climbs.",
            BehaviorProfile: new GuardianBehaviorProfile(
                ForageWeight: 0.9,
                DrinkFrequency: 0.8,
                PlayThreshold: 0.70,
                BaskPriority: 0.4,
                DigAbility: 0.2,
                CuriosityBias: 0.5,
                NocturnalBias: 0.7,
                CanSwim: false,
                CanClimbTrunk: true,
                PreferredRestType: "fork_wedge",
                MaxTurnRate: 2.0,
                Acceleration: 1.4,
                MaxSlopeDegrees: 45.0
            )
        ),
        new GuardianDef(
            Id: Fernback, Name: "Fernback (Thylacine)", Archetype: "fernback",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 22.0, VisualScale: 1.0, WalkSpeed: 0.46, RunSpeed: 0.83,
            EnergyMax: 160.0, BaseMetabolismRate: 0.017,
            PreferredDiets: Array.AsReadOnly(new[] { "fauna:small", "detritus" }),
            BaseColor: new Vec3(0.51, 0.39, 0.28), SecondaryColor: new Vec3(0.15, 0.12, 0.10),
            Description: "A watchful thylacine with rounded ears, a heavy tapering tail, and fern-branching hindquarter stripes.",
            BehaviorProfile: new GuardianBehaviorProfile(ForageWeight: 1.1, DrinkFrequency: 0.9,
                PlayThreshold: 0.65, BaskPriority: 0.4, DigAbility: 0.3, CuriosityBias: 1.2,
                NocturnalBias: 0.7, CanSwim: true, CanClimbTrunk: false,
                CanDig: true, MaxTurnRate: 2.9, Acceleration: 2.6, Deceleration: 3.2)),
        new GuardianDef(
            Id: Dewhorn, Name: "Dewhorn (Saiga)", Archetype: "dewhorn",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 30.0, VisualScale: 1.0, WalkSpeed: 0.40, RunSpeed: 0.90,
            EnergyMax: 170.0, BaseMetabolismRate: 0.016,
            PreferredDiets: Array.AsReadOnly(new[] { "flora:foliage", "seeds", "fruit" }),
            BaseColor: new Vec3(0.67, 0.53, 0.34), SecondaryColor: new Vec3(0.88, 0.75, 0.48),
            Description: "A soft-nosed saiga with slender legs and amber horns that curl inward to catch dew.",
            BehaviorProfile: new GuardianBehaviorProfile(ForageWeight: 1.3, DrinkFrequency: 1.1,
                PlayThreshold: 0.5, BaskPriority: 0.3, DigAbility: 0.2, CuriosityBias: 1.0,
                NocturnalBias: 0.2, CanSwim: false, CanClimbTrunk: false,
                MaxTurnRate: 3.0, Acceleration: 3.0, Deceleration: 3.5)),
        new GuardianDef(
            Id: Hushbill, Name: "Hushbill (Shoebill)", Archetype: "hushbill",
            Locomotion: LocomotionMode.AvianPerchHop,
            AdultMass: 5.5, VisualScale: 1.0, WalkSpeed: 0.18, RunSpeed: 0.34,
            EnergyMax: 130.0, BaseMetabolismRate: 0.012,
            PreferredDiets: Array.AsReadOnly(new[] { "fauna:small", "detritus" }),
            BaseColor: new Vec3(0.38, 0.44, 0.48), SecondaryColor: new Vec3(0.72, 0.66, 0.43),
            Description: "A tall, still shoebill with a sculptural keeled bill and 5 wispy silver-tipped crest plumes.",
            BehaviorProfile: new GuardianBehaviorProfile(ForageWeight: 0.9, DrinkFrequency: 1.3,
                PlayThreshold: 0.85, BaskPriority: 0.5, DigAbility: 0.0, CuriosityBias: 0.5,
                NocturnalBias: 0.2, CanSwim: true, CanClimbTrunk: false,
                HopArcHeight: 0.015, HopCadence: 1.25, MaxTurnRate: 2.2, Acceleration: 1.3)),
        new GuardianDef(
            Id: Ruffleback, Name: "Ruffleback (Mata mata)", Archetype: "ruffleback",
            Locomotion: LocomotionMode.TerrestrialQuadruped,
            AdultMass: 12.0, VisualScale: 1.0, WalkSpeed: 0.11, RunSpeed: 0.20,
            EnergyMax: 140.0, BaseMetabolismRate: 0.007,
            PreferredDiets: Array.AsReadOnly(new[] { "fauna:small", "detritus", "biofilm" }),
            BaseColor: new Vec3(0.32, 0.28, 0.20), SecondaryColor: new Vec3(0.59, 0.46, 0.30),
            Description: "A flat, rugged mata mata turtle with ribbon-curled neck fringes and a patient snorkelling nose.",
            BehaviorProfile: new GuardianBehaviorProfile(ForageWeight: 0.8, DrinkFrequency: 1.4,
                PlayThreshold: 0.9, BaskPriority: 1.5, DigAbility: 0.1, CuriosityBias: 0.4,
                NocturnalBias: 0.5, CanSwim: true, CanClimbTrunk: false,
                MaxTurnRate: 1.4, Acceleration: 0.9, Deceleration: 1.8)),
    });

    public static GuardianDef? Find(string id) =>
        All.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(g.Archetype, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Evaluates which guardian form a descriptor will spawn.
    /// Supports "random", "none", and a specific archetype/id.
    /// Legacy "auto" and omitted selections use the same tree-independent random stream.
    /// </summary>
    public static string? SeededGuardianFormId(WorldDescriptor descriptor)
    {
        if (descriptor.GuardianId == "none") return null;
        if (descriptor.GuardianId is "random" or "auto" or "" or null)
        {
            var rng = Rng.Stream(descriptor.Seed, "world.guardian");
            return All[rng.NextInt(All.Count)].Id;
        }
        return Find(descriptor.GuardianId)?.Id;
    }
}

