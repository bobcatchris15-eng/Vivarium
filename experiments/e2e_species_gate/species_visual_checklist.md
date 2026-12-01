# Vivarium 152-Species Visual & Lore Acceptance Checklist

- **Total Species:** 152 (Guardians: 10, Fauna: 17, Flora: 125)
- **Scorecard:** PASS=47 (incl. 13 PASS+polish), FANTASTICAL UPGRADE=18, TUNE=50, REWORK=37
- **Allowed Bioluminescent Flora (7):** ghostbonnet, glowbriar, lanternsedge, moonfern, siltstars, starmoss, tidebell

> **Lore-Safe Overrides:** `barrowbole` is preserved as a bolete fungus (`CryptogamGraphSpecies.cs`, §3.9) rather than §3.2 woody shrub; `snaptrap`, `sootband`, and `marrowbloom` enforce authored JSON lore.

## Part 1: Guardians (10)

### `hoatzin_crested` — Cindercrest (`crested_canopy, FANTASTICAL UPGRADE`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Crested Canopy Guardian` → **Target Name:** `Cindercrest`
- **Lore Notes:** GuardianCatalog.Description: Layered rust plumage, bright turquoise eye patch, erectile crest, and deliberate branch-climbing. | Assessment current read: Visually striking rufous fan-crest, cobalt eye skin, and scalloped wing coverts, **but** still named *"Crested Canopy Guardian"* (`hoatzin_crested`) as a 1:1 literal Hoatzin, with slight texture stretch on the neck mantle and black crush on the legs.
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Cindercrest' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Cindercrest*):** Rename in GuardianCatalog.cs to **Cindercrest** — retain the fiery fan-crest and cobalt facial skin, add **twin elongated iridescent copper-violet tail streamers** with glowing-ember pigment ocelli, add visible curved amber wing-thumb claws on the carpal joints (adult retention of the Hoatzin chick's prehistoric wing claws!), sharpen neck feather UVs, and lift ventral/leg feather value by `+22%`.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** crested_canopy_closeup.png, crested_canopy_feed.png, crested_canopy_feet.png, crested_canopy_motion_0.png, crested_canopy_motion_1.png, crested_canopy_motion_2.png, crested_canopy_motion_3.png, crested_canopy_motion_4.png, crested_canopy_motion_5.png, crested_canopy_side.png
- **Expected E2E Shots (10):** guardians/crested_canopy_closeup.png, guardians/crested_canopy_side.png, guardians/crested_canopy_feet.png, guardians/crested_canopy_feed.png, guardians/crested_canopy_motion_0.png, guardians/crested_canopy_motion_1.png, guardians/crested_canopy_motion_2.png, guardians/crested_canopy_motion_3.png, guardians/crested_canopy_motion_4.png, guardians/crested_canopy_motion_5.png

### `pangolin_armored` — Bramblecone (`armored_forest, FANTASTICAL UPGRADE`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Armored Forest Guardian` → **Target Name:** `Bramblecone`
- **Lore Notes:** GuardianCatalog.Description: Overlapping keratin plates, digging claws, heavy tail, and defensive curling reflex. | Assessment current read: Sculptural overlapping bronze-brown scales and convincing knuckle-walking posture, **but** named *"Armored Forest Guardian"* (`pangolin_armored`) as a literal pangolin, with cylindrical stacked scale cuffs on the shins and a very dark featureless snout.
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Bramblecone' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Bramblecone*):** Rename in GuardianCatalog.cs to **Bramblecone** — a forest-floor scale-bearer whose keeled keratin plates mimic weathered spruce cones rimmed in pale celadon lichen patina and translucent amber resin tips.
  - [ ] **Mesh & Material (`armored_forest/guardian.glb`):** Taper and shingle the lower-limb scale rings so they overlap organically down to the claws, brighten the wet dark eye + pale sub-ocular scale, and add subtle lichen-jade edge tinting + amber tip backlight (`mode = 0`) on dorsal scales.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** armored_forest_closeup.png, armored_forest_feed.png, armored_forest_feet.png, armored_forest_motion_0.png, armored_forest_motion_1.png, armored_forest_motion_2.png, armored_forest_motion_3.png, armored_forest_motion_4.png, armored_forest_motion_5.png, armored_forest_side.png
- **Expected E2E Shots (10):** guardians/armored_forest_closeup.png, guardians/armored_forest_side.png, guardians/armored_forest_feet.png, guardians/armored_forest_feed.png, guardians/armored_forest_motion_0.png, guardians/armored_forest_motion_1.png, guardians/armored_forest_motion_2.png, guardians/armored_forest_motion_3.png, guardians/armored_forest_motion_4.png, guardians/armored_forest_motion_5.png

### `serpent_canopy` — Tendrilwyrm (`canopy_serpent, REWORK`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Canopy Serpent Guardian` → **Target Name:** `Tendrilwyrm`
- **Lore Notes:** GuardianCatalog.Description: Muscular branch-wrapping coils, suspended resting loops, and slow deliberate thermal basking. | Assessment current read: Generic *"Canopy Serpent Guardian"*. Clean emerald scales in closeup, **but** in `motion_0..4` it looks like a short, blunt-ended green cucumber sliding stiffly across bare dirt with little neck definition.
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Tendrilwyrm' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Tendrilwyrm*):** Update GuardianCatalog.cs name/description to **Tendrilwyrm** — an arboreal vine-serpent whose keeled emerald scales carry golden leaf-vein chevrons and whose snout bears a soft, forked botanical rostral tendril (inspired by *Langaha* leaf-nosed snakes) balanced by a fern-crosier prehensile tail tip.
  - [ ] **Mesh & Locomotion (`canopy_serpent/guardian.glb`, `GuardianAppendageModifier.cs`):** Narrow the cervical neck by `35%` behind a sculpted leaf-shaped head, lengthen the visible body taper, and increase lateral S-wave undulation frequency (`1.6×`) and amplitude so terrestrial/canopy slithering forms 2.5 graceful sinusoidal loops instead of a rigid green log.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** canopy_serpent_closeup.png, canopy_serpent_feed.png, canopy_serpent_feet.png, canopy_serpent_motion_0.png, canopy_serpent_motion_1.png, canopy_serpent_motion_2.png, canopy_serpent_motion_3.png, canopy_serpent_motion_4.png, canopy_serpent_motion_5.png, canopy_serpent_side.png
- **Expected E2E Shots (10):** guardians/canopy_serpent_closeup.png, guardians/canopy_serpent_side.png, guardians/canopy_serpent_feet.png, guardians/canopy_serpent_feed.png, guardians/canopy_serpent_motion_0.png, guardians/canopy_serpent_motion_1.png, guardians/canopy_serpent_motion_2.png, guardians/canopy_serpent_motion_3.png, guardians/canopy_serpent_motion_4.png, guardians/canopy_serpent_motion_5.png

### `monitor_great` — Cragmaw (`great_ground, TUNE`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Great Ground Guardian` → **Target Name:** `Cragmaw`
- **Lore Notes:** GuardianCatalog.Description: Heavy sprawling walk, powerful lateral tail, probing forked tongue, and fallen log exploration. | Assessment current read: Generic *"Great Ground Guardian"*. Powerful varanid sprawl and fast stride (`0.285 m/s`), **but** dorsal albedo crushes almost completely black (`closeup`/`side`), hiding its scale work, and its design is a literal Earth monitor.
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Cragmaw' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Cragmaw*):** Rename in GuardianCatalog.cs to **Cragmaw** — a heavy sun-basking boulder-drake armored in weathered slate-and-ochre osteoderm rosettes with a copper-amber throat dewlap and mineral-glinting dorsal scutes.
  - [ ] **Mesh & Material (`great_ground/guardian.glb`):** Lift base scale reflectance `2.4×` into warm basalt-grey with lichen-ochre ocelli, add a row of raised craggy osteoderm ridge plates along neck/back/tail, and add a warm copper-gold gular fold under the jaw.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** great_ground_closeup.png, great_ground_feed.png, great_ground_feet.png, great_ground_motion_0.png, great_ground_motion_1.png, great_ground_motion_2.png, great_ground_motion_3.png, great_ground_motion_4.png, great_ground_motion_5.png, great_ground_side.png
- **Expected E2E Shots (10):** guardians/great_ground_closeup.png, guardians/great_ground_side.png, guardians/great_ground_feet.png, guardians/great_ground_feed.png, guardians/great_ground_motion_0.png, guardians/great_ground_motion_1.png, guardians/great_ground_motion_2.png, guardians/great_ground_motion_3.png, guardians/great_ground_motion_4.png, guardians/great_ground_motion_5.png

### `coati_woodland` — Trufflesnout (`woodland_omnivore, TUNE` | Systemic: S7)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Long-nosed Woodland Guardian` → **Target Name:** `Trufflesnout`
- **Lore Notes:** GuardianCatalog.Description: Flexible investigative snout, agile climbing gait, ringed tail carried upright, and litter rooting. | Assessment current read: Generic *"Long-nosed Woodland Guardian"*. Great foot contact (`0.001 m`) and expressive white eye-mask, **but** torso looks like smooth brown clay, legs show harsh horizontal corduroy AO stripes (`S7`), tail rings are faint, and claws jut straight out like pale toothpicks (`feet`).
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Trufflesnout' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Trufflesnout*):** Rename in GuardianCatalog.cs to **Trufflesnout** — an inquisitive woodland root-delver with a mobile, rosette-flared sensory nose pad, mossy-russet badger-striped shoulders, and a high-held lantern-plumed ringed tail.
  - [ ] **Mesh & Material (`woodland_omnivore/guardian.glb`):** Fix fur AO striping (`S7`), bake high-contrast alternating espresso-and-cream tail rings with a fuller brushy tip, curve claws downward by `38°` in dark horn keratin (`mode = 0`), and increase coat normal relief.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** woodland_omnivore_closeup.png, woodland_omnivore_feed.png, woodland_omnivore_feet.png, woodland_omnivore_motion_0.png, woodland_omnivore_motion_1.png, woodland_omnivore_motion_2.png, woodland_omnivore_motion_3.png, woodland_omnivore_motion_4.png, woodland_omnivore_motion_5.png, woodland_omnivore_side.png
- **Expected E2E Shots (10):** guardians/woodland_omnivore_closeup.png, guardians/woodland_omnivore_side.png, guardians/woodland_omnivore_feet.png, guardians/woodland_omnivore_feed.png, guardians/woodland_omnivore_motion_0.png, guardians/woodland_omnivore_motion_1.png, guardians/woodland_omnivore_motion_2.png, guardians/woodland_omnivore_motion_3.png, guardians/woodland_omnivore_motion_4.png, guardians/woodland_omnivore_motion_5.png

### `porcupine_quilled` — Chimequill (`quilled_arboreal, TUNE`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Quilled Arboreal Guardian` → **Target Name:** `Chimequill`
- **Lore Notes:** GuardianCatalog.Description: Prehensile gripping tail, bicoloured defensive quills, deliberate climbing, and canopy rest. | Assessment current read: Generic *"Quilled Arboreal Guardian"*. Lush `238k`-vert quill mantle and curled prehensile tail, **but** forward quills bury the face/eyes, the nose is an unshaded pink ball, and pitch-black legs clash with stark grey tail scales.
- **Acceptance Criteria:**
  - [ ] GuardianCatalog Rename: Name == 'Chimequill' (no 'Guardian' placeholder) and Description updated from baseline
  - [ ] **Fictional Identity (*Chimequill*):** Rename in GuardianCatalog.cs to **Chimequill** — a slow canopy browser whose hollow, translucent amber-and-ivory dorsal quills softly clatter like dry reed chimes when it climbs.
  - [ ] **Mesh & Material (`quilled_arboreal/guardian.glb`):** Trim/sweep back frontal brow quills to reveal warm obsidian eyes and rounded ears; recolor/texture the prehensile nose pad to pitted warm charcoal-plum; blend leg fur into grizzled umber-silver tail scales; and tint the outer 25% of major dorsal quills in warm translucent amber keratin (`mode = 0`).
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** quilled_arboreal_closeup.png, quilled_arboreal_feed.png, quilled_arboreal_feet.png, quilled_arboreal_motion_0.png, quilled_arboreal_motion_1.png, quilled_arboreal_motion_2.png, quilled_arboreal_motion_3.png, quilled_arboreal_motion_4.png, quilled_arboreal_motion_5.png, quilled_arboreal_side.png
- **Expected E2E Shots (10):** guardians/quilled_arboreal_closeup.png, guardians/quilled_arboreal_side.png, guardians/quilled_arboreal_feet.png, guardians/quilled_arboreal_feed.png, guardians/quilled_arboreal_motion_0.png, guardians/quilled_arboreal_motion_1.png, guardians/quilled_arboreal_motion_2.png, guardians/quilled_arboreal_motion_3.png, guardians/quilled_arboreal_motion_4.png, guardians/quilled_arboreal_motion_5.png

### `thylacine_fernback` — Fernback (`REWORK` | Systemic: S7)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Fernback (Thylacine)` → **Target Name:** `Fernback`
- **Lore Notes:** GuardianCatalog.Description: A watchful thylacine with rounded ears, a heavy tapering tail, and fern-branching hindquarter stripes. | Assessment current read: Great digitigrade marsupial-wolf stride (`motion_0..4`), **but** the jaws form two long parallel brown tubes like a crocodile/dolphin snout, the coat looks like smooth hairless brown clay with 6 plain dark bars (nothing fern-like!), and toes sink `3.5 cm` into soil (`sole_penetration = 0.0353 m`).
- **Acceptance Criteria:**
  - [ ] **Skull & Coat (`fernback/guardian.glb`):** Taper the anterior rostrum into a proper carnivoran/thylacine muzzle with a wet dark rhinarium pad, closed upper-lip flews, and subtle vibrissae; sculpt a low dorsal ridge of unfurling **moss-green & russet fiddlehead-shaped guard-hair tufts** along the lumbar spine, and repaint the dorsal stripes so each dark bar branches into delicate pinnate fern-frond silhouettes edged in lichen-ochre.
  - [ ] **IK & Shader (`GuardianTerrainLegModifier.cs`, `GuardianRenderer.cs`):** Raise `fernback` sole clearance offset by `+0.024 m` (bringing penetration `< 0.012 m`) and bind stochastic fur normal/roughness maps so the pelt reads as dense short fur.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
  - [ ] IK Clearance: raise sole clearance offset by +0.024 m so leg_max_sole_penetration_m <= 0.012 m (baseline was 0.0353 m)
- **Baseline Shots (10):** fernback_closeup.png, fernback_feed.png, fernback_feet.png, fernback_motion_0.png, fernback_motion_1.png, fernback_motion_2.png, fernback_motion_3.png, fernback_motion_4.png, fernback_motion_5.png, fernback_side.png
- **Expected E2E Shots (10):** guardians/fernback_closeup.png, guardians/fernback_side.png, guardians/fernback_feet.png, guardians/fernback_feed.png, guardians/fernback_motion_0.png, guardians/fernback_motion_1.png, guardians/fernback_motion_2.png, guardians/fernback_motion_3.png, guardians/fernback_motion_4.png, guardians/fernback_motion_5.png

### `saiga_dewhorn` — Dewhorn (`REWORK` | Systemic: S7)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Dewhorn (Saiga)` → **Target Name:** `Dewhorn`
- **Lore Notes:** GuardianCatalog.Description: A soft-nosed saiga with slender legs and amber horns that curl inward to catch dew. | Assessment current read: Expressive sandy-russet antelope silhouette and clean cloven-hoof IK (`stance_gap = 0.0039 m`), **but** 2–3 large opaque white styrofoam balls sit stuck to the horns (`closeup`/`side`), the trunk is 6 rigid torus rings like an accordion hose, and pale bulging eyes lack eyelids.
- **Acceptance Criteria:**
  - [ ] **Shader & Horn Optics (`GuardianRenderer.cs`, `guardian_surface.gdshader`):** Route horn condensation geometry to new refractive water-droplet `mode = 5`; remodel horn droplets in `dewhorn/guardian.glb` into 7–11 asymmetric clinging beads (`2–6 mm` radius) nestled in the horn annulations, and boost `dewhornamberhorn` subsurface amber backlight (`SSS_STRENGTH = 0.72`).
  - [ ] **Anatomy (`dewhorn/guardian.glb`):** Smooth the 6 hard torus creases on the proboscis into a continuous, velvety-furred muscular nasal arch with flared downward nostrils that pulse subtly via GuardianBreathingModifier.cs; add dark upper/lower eyelid rims and horizontal-oval ungulate pupils.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** dewhorn_closeup.png, dewhorn_feed.png, dewhorn_feet.png, dewhorn_motion_0.png, dewhorn_motion_1.png, dewhorn_motion_2.png, dewhorn_motion_3.png, dewhorn_motion_4.png, dewhorn_motion_5.png, dewhorn_side.png
- **Expected E2E Shots (10):** guardians/dewhorn_closeup.png, guardians/dewhorn_side.png, guardians/dewhorn_feet.png, guardians/dewhorn_feed.png, guardians/dewhorn_motion_0.png, guardians/dewhorn_motion_1.png, guardians/dewhorn_motion_2.png, guardians/dewhorn_motion_3.png, guardians/dewhorn_motion_4.png, guardians/dewhorn_motion_5.png

### `shoebill_hushbill` — Hushbill (`TUNE`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Hushbill (Shoebill)` → **Target Name:** `Hushbill`
- **Lore Notes:** GuardianCatalog.Description: A tall, still shoebill with a sculptural bill and two curling question-mark crest feathers. | Assessment current read: Poised, atmospheric marsh giant with the cleanest foot IK in the game (`sole_penetration = 0 m`). However, the huge amber clog bill intersects the dark slate head along a raw unfeathered seam with no nostrils or culmen keel, and dark slate body feathers crush near black.
- **Acceptance Criteria:**
  - [ ] **Bill & Crest (`hushbill/guardian.glb`):** Add a feathered lore/cere transition ring, slit nares, a sharp median culmen ridge ending in a hooked nail, and subtle opalescent "resonating chamber" fluting along the upper mandible; expand the occipital crest into 5 long,wispy silver-tipped plumes that sway via GuardianSecondaryMotion.cs.
  - [ ] **Plumage Optics:** Lift slate-blue body albedo by `+30%` with pale mist-silver feather-margin frosting on wing coverts so overlapping scapulars read clearly in shadow.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** hushbill_closeup.png, hushbill_feed.png, hushbill_feet.png, hushbill_motion_0.png, hushbill_motion_1.png, hushbill_motion_2.png, hushbill_motion_3.png, hushbill_motion_4.png, hushbill_motion_5.png, hushbill_side.png
- **Expected E2E Shots (10):** guardians/hushbill_closeup.png, guardians/hushbill_side.png, guardians/hushbill_feet.png, guardians/hushbill_feed.png, guardians/hushbill_motion_0.png, guardians/hushbill_motion_1.png, guardians/hushbill_motion_2.png, guardians/hushbill_motion_3.png, guardians/hushbill_motion_4.png, guardians/hushbill_motion_5.png

### `matamata_ruffleback` — Ruffleback (`REWORK`)
- **Section:** Part 1: Guardians | **JSON/Catalog Name:** `Ruffleback (Mata mata)` → **Target Name:** `Ruffleback`
- **Lore Notes:** GuardianCatalog.Description: A flat, rugged mata mata turtle with ribbon-curled neck fringes and a patient snorkelling nose. | Assessment current read: Low ambush-turtle creep (`walk_speed = 0.05 m/s`), **but** the carapace renders as a thin, wet-glossy chocolate pancake **floating visibly detached** above the torso with light leaking through the gap (`feet`/`side`), and the head is a smooth featureless brown paddle with zero skin "ruffles".
- **Acceptance Criteria:**
  - [ ] **Shell & Bridge (`ruffleback/guardian.glb`):** Extrude marginal scutes and lateral shell bridges downward to enclose the torso/plastron seamlessly; sculpt three craggy, bark-ridged longitudinal keels across the carapace with matte weathered stone/silt roughness (`0.72–0.88`) and tufts of living bog-moss via GuardianPlantSurface.cs.
  - [ ] **Head & Whimsy:** Re-sculpt the head/neck into a flat triangular leaf-mimic wedge bordered by scalloped dermal "fern-ruffle" fimbriae, a tubular snorkel nose tip, and golden-olive camouflaged eyes set forward near the snout.
  - [ ] Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30
- **Baseline Shots (10):** ruffleback_closeup.png, ruffleback_feed.png, ruffleback_feet.png, ruffleback_motion_0.png, ruffleback_motion_1.png, ruffleback_motion_2.png, ruffleback_motion_3.png, ruffleback_motion_4.png, ruffleback_motion_5.png, ruffleback_side.png
- **Expected E2E Shots (10):** guardians/ruffleback_closeup.png, guardians/ruffleback_side.png, guardians/ruffleback_feet.png, guardians/ruffleback_feed.png, guardians/ruffleback_motion_0.png, guardians/ruffleback_motion_1.png, guardians/ruffleback_motion_2.png, guardians/ruffleback_motion_3.png, guardians/ruffleback_motion_4.png, guardians/ruffleback_motion_5.png

## Part 2: Fauna (17)

### `coalback_beetle` — Coalback Beetle (`TUNE` | Systemic: S6)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Coalback beetle` → **Target Name:** `Coalback Beetle`
- **Lore Notes:** Role: Dry-ground detritivore and opportunistic grazer. | Description: A matte charcoal beetle-like scavenger with ridged wing cases, most active across dry litter and exposed soil. | Assessment: Crisp carabid proportions, **but** eyes render as bright white googly beads (`S6`), labrum shows a white seam line, and matte black elytra read as a 1:1 Earth ground beetle.
- **Acceptance Criteria:**
  - [ ] Fix corneal catchlight blowout in fauna.gdshader (`S6`) and darken labrum region
  - [ ] sculpt deep fluted anthracite-seam striae along the elytra in FaunaBeetleMeshes.cs with a **warm smoldering copper-ember specular glint inside the elytral suture and pronotal rim** (structural bronze-red interference, not night glow) to earn *Coalback*
  - [ ] S6 Verification: confirm ventral/limb countershading or tight corneal specular highlight fix
- **Baseline Shots (3):** 00_coalback_beetle_close_a.png, 00_coalback_beetle_close_b.png, 00_coalback_beetle_medium.png
- **Expected E2E Shots (6):** fauna_flat/00_coalback_beetle_close_a.png, fauna_flat/00_coalback_beetle_close_b.png, fauna_flat/00_coalback_beetle_medium.png, fauna_slope/00_coalback_beetle_close_a_slope.png, fauna_slope/00_coalback_beetle_close_b_slope.png, fauna_slope/00_coalback_beetle_medium_slope.png

### `dewmantle` — Dewmantle (`TUNE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Dewmantle` → **Target Name:** `Dewmantle`
- **Lore Notes:** Role: Moisture-bound soft-bodied grazer of fungi, tender growth and decaying plant matter. | Description: A broad velvet-skinned crawler with translucent sensory crowns; it emerges into saturated litter and retreats rapidly from drying ground. | Assessment: Good mottled slug mantle (`FaunaSlugMeshes.cs`), **but** ventral sole bridges micro-terrain gaps stiffly and upper tentacles look like plain dark tubes rather than *"translucent sensory crowns"*.
- **Acceptance Criteria:**
  - [ ] Apply terrain-conforming foot wave (`S5`)
  - [ ] flare the tips of the upper tentacle pair (`FaunaSlugMeshes.cs:64–68`) into delicate **3-lobed translucent dew-crown calyces** with tiny refractive water-drop tips, and add a pearlescent silver-dew mucus rim along the ruffled foot margin in `fauna.gdshader`
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 01_dewmantle_close_a.png, 01_dewmantle_close_b.png, 01_dewmantle_medium.png
- **Expected E2E Shots (6):** fauna_flat/01_dewmantle_close_a.png, fauna_flat/01_dewmantle_close_b.png, fauna_flat/01_dewmantle_medium.png, fauna_slope/01_dewmantle_close_a_slope.png, fauna_slope/01_dewmantle_close_b_slope.png, fauna_slope/01_dewmantle_medium_slope.png

### `duskflicker` — Duskflicker (`REWORK`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Duskflicker` → **Target Name:** `Duskflicker`
- **Lore Notes:** Role: Fantastical firefly carrying biomass from wet margins into the terrestrial web. | Description: A fantastical firefly whose needle body rises in dusk swarms over damp margins, pulsing a glowing spectrum cycle from its lantern at night. | Assessment: Built in FaunaMidgeMeshes.cs as a squat, humped grey house-midge with dipteran halteres and an unlit brown-grey tail (`unlit_organ = vec3(0.24, 0.22, 0.17)`), contradicting *"fantastical firefly whose needle body... pulses a glowing spectrum cycle"*.
- **Acceptance Criteria:**
  - [ ] **Needle-Firefly Anatomy (`FaunaMidgeMeshes.cs`):** Lower the humped dipteran scutum into a sleek pronotal shield hood, lengthen and slenderize the abdomen `1.75×` into a tapered 8-segment damselfly/firefly needle, replace dipteran halteres with short translucent bronze-tinted elytral wing-cases over Longer iridescent hindwings, and add feathery pectinate sensory antennae.
  - [ ] **Day/Night Lantern Optics (fauna.gdshader):** Give the terminal 3 lantern segments a pearlescent amber-opal daylight base (`vec3(0.78, 0.72, 0.52)` with thin-film cyan/rose iridescence) so Duskflicker is unmistakably magical by day before igniting its full spectrum pulse at dusk.
- **Baseline Shots (3):** 02_duskflicker_close_a.png, 02_duskflicker_close_b.png, 02_duskflicker_medium.png
- **Expected E2E Shots (6):** fauna_flat/02_duskflicker_close_a.png, fauna_flat/02_duskflicker_close_b.png, fauna_flat/02_duskflicker_medium.png, fauna_slope/02_duskflicker_close_a_slope.png, fauna_slope/02_duskflicker_close_b_slope.png, fauna_slope/02_duskflicker_medium_slope.png

### `emberglass_swimmer` — Emberglass Swimmer (`TUNE`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Emberglass swimmer` → **Target Name:** `Emberglass Swimmer`
- **Lore Notes:** Role: Small aquatic grazer of biofilm and suspended detritus. | Description: A nearly transparent red-veined crustacean-like swimmer that combs submerged surfaces and filters loose organic particles. | Assessment: Excellent shrimp silhouette (`FaunaShrimpMeshes.cs`), **but** renders opaque coral-salmon instead of *"nearly transparent red-veined crustacean"*.
- **Acceptance Criteria:**
  - [ ] In fauna.gdshader, give `emberglass_swimmer` genuine alpha/fresnel glass-shell translucency (`ALPHA = mix(0.42, 0.88, fresnel)` or deep pale-amber glass interior scattering) overlaid with a vivid branching **crimson-ember dorsal artery and golden hepatopancreas core** visible inside the cephalothorax, plus a Longer upward-swept serrated glass rostrum
- **Baseline Shots (3):** 03_emberglass_swimmer_close_a.png, 03_emberglass_swimmer_close_b.png, 03_emberglass_swimmer_medium.png
- **Expected E2E Shots (6):** fauna_flat/03_emberglass_swimmer_close_a.png, fauna_flat/03_emberglass_swimmer_close_b.png, fauna_flat/03_emberglass_swimmer_medium.png, fauna_slope/03_emberglass_swimmer_close_a_slope.png, fauna_slope/03_emberglass_swimmer_close_b_slope.png, fauna_slope/03_emberglass_swimmer_medium_slope.png

### `ghostbristle` — Ghostbristle (`TUNE`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Ghostbristle` → **Target Name:** `Ghostbristle`
- **Lore Notes:** Role: Fast litter-dwelling detritivore of cool sheltered ground. | Description: A pale flattened runner with three long sensory tail filaments that slips through shaded litter and under woody debris. | Assessment: Recognizable silverfish taper, **but** looks like a flat unshaded grey paper cutout with aliased white pixel dots at leg bases and zero whimsical identity.
- **Acceptance Criteria:**
  - [ ] Rebuild dorsal tergite arch and overlapping pleural fringes in `OrganismMeshes.cs` (`CinematicSilverfish`) so leg roots tuck cleanly underneath without normal/UV aliasing
  - [ ] add **5 long, gracefully curving opalescent plume-cerci** (3 caudal + 2 lateral thoracic sensory filaments) and a mother-of-pearl / moonstone scale shimmer in `fauna.gdshader` so it glides like a tiny silver ghost-feather
- **Baseline Shots (3):** 04_ghostbristle_close_a.png, 04_ghostbristle_close_b.png, 04_ghostbristle_medium.png
- **Expected E2E Shots (6):** fauna_flat/04_ghostbristle_close_a.png, fauna_flat/04_ghostbristle_close_b.png, fauna_flat/04_ghostbristle_medium.png, fauna_slope/04_ghostbristle_close_a_slope.png, fauna_slope/04_ghostbristle_close_b_slope.png, fauna_slope/04_ghostbristle_medium_slope.png

### `glasscoil` — Glasscoil (`TUNE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Glasscoil` → **Target Name:** `Glasscoil`
- **Lore Notes:** Role: Slow submerged-surface grazer of biofilm and fine detritus. | Description: A clear amber spiral shell rides above a dark muscular foot that rasps algae-like films from stones, wood and flooded stems. | Assessment: Translucent amber planispiral shell is gorgeous, **but** the soft body in FaunaDetailedMeshes.cs is three separate stacked flat ellipsoids ("double chocolate coin").
- **Acceptance Criteria:**
  - [ ] Replace stacked `BodySegment` discs with a single continuous lofted gastropod foot mesh (matching `CinematicSlug`'s flat-soled spline envelope) with a ruffled, pale-celadon translucent pedal skirt and golden-tipped optic tentacles, plus internal glowing-amber spire whorls visible through the glass shell
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 05_glasscoil_close_a.png, 05_glasscoil_close_b.png, 05_glasscoil_medium.png
- **Expected E2E Shots (6):** fauna_flat/05_glasscoil_close_a.png, fauna_flat/05_glasscoil_close_b.png, fauna_flat/05_glasscoil_medium.png, fauna_slope/05_glasscoil_close_a_slope.png, fauna_slope/05_glasscoil_close_b_slope.png, fauna_slope/05_glasscoil_medium_slope.png

### `glintfin` — Glintfin (`FANTASTICAL UPGRADE`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Glintfin` → **Target Name:** `Glintfin`
- **Lore Notes:** Role: Small schooling plankton feeder of open water. | Description: A narrow silver-blue swimmer with a reflective lateral flash; groups hold loose schools over the deeper pond. | Assessment: Clean minnow (`FaunaMinnowMeshes.cs`), **but** 100% indistinguishable from a real-world fathead minnow/shiner.
- **Acceptance Criteria:**
  - [ ] Extend the anterior dorsal fin ray (`FaunaMinnowMeshes.cs:89–95`) and upper/lower caudal lobes (`:79–87`) into **delicate flowing ribbon-pennants**, and upgrade its flank shader in `fauna.gdshader` with a row of **7 mirror-prism lateral scales** that flash kingfisher-cyan to rose-gold as the body undulates
- **Baseline Shots (3):** 06_glintfin_close_a.png, 06_glintfin_close_b.png, 06_glintfin_medium.png
- **Expected E2E Shots (6):** fauna_flat/06_glintfin_close_a.png, fauna_flat/06_glintfin_close_b.png, fauna_flat/06_glintfin_medium.png, fauna_slope/06_glintfin_close_a_slope.png, fauna_slope/06_glintfin_close_b_slope.png, fauna_slope/06_glintfin_medium_slope.png

### `loamthread` — Loamthread (`TUNE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Loamthread` → **Target Name:** `Loamthread`
- **Lore Notes:** Role: Subsurface-leaning soil detritivore and nutrient recycler. | Description: A flexible ringed burrower that tracks damp mineral soil and periodically surfaces beneath litter, accelerating dead-matter turnover. | Assessment: Good clitellum and countershading, **but** hovers diagonally across soil bumps like a rigid straight cinnamon stick and reads as a plain earthworm.
- **Acceptance Criteria:**
  - [ ] Enable multi-wave sinusoidal/peristaltic spine undulation + 3-point terrain height drape (`S5`) in fauna.gdshader and FaunaWormMeshes.cs
  - [ ] taper the anterior prostomium more acutely
  - [ ] and add a subtle **wet-oil / copper-violet cuticular diffraction sheen** across its 60 annuli plus translucent rose-gold clitellum bands so it glints like spun mineral thread in damp loam
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 07_loamthread_close_a.png, 07_loamthread_close_b.png, 07_loamthread_medium.png
- **Expected E2E Shots (6):** fauna_flat/07_loamthread_close_a.png, fauna_flat/07_loamthread_close_b.png, fauna_flat/07_loamthread_medium.png, fauna_slope/07_loamthread_close_a_slope.png, fauna_slope/07_loamthread_close_b_slope.png, fauna_slope/07_loamthread_medium_slope.png

### `marbleback` — Marbleback (`FANTASTICAL UPGRADE`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Marbleback` → **Target Name:** `Marbleback`
- **Lore Notes:** Role: Armoured terrestrial detritivore of humid litter and rotting vegetation. | Description: Overlapping stone-patterned plates protect a many-legged litter grazer that curls tightly when disturbed. | Assessment: Believable woodlouse tergites, **but** plates are so dark charcoal-brown that *"stone-patterned plates"* disappear completely.
- **Acceptance Criteria:**
  - [ ] Shift carapace shader in `fauna.gdshader` to **polished pale cream-and-jade serpentine / kintsugi-gold veined marble** (`albedo 0.45–0.72` with recessed dark-umber sutures and subtle mineral sparkle), and flare the marginal epimera slightly into scalloped stone-tile skirts
- **Baseline Shots (3):** 08_marbleback_close_a.png, 08_marbleback_close_b.png, 08_marbleback_medium.png
- **Expected E2E Shots (6):** fauna_flat/08_marbleback_close_a.png, fauna_flat/08_marbleback_close_b.png, fauna_flat/08_marbleback_medium.png, fauna_slope/08_marbleback_close_a_slope.png, fauna_slope/08_marbleback_close_b_slope.png, fauna_slope/08_marbleback_medium_slope.png

### `moonveil` — Moonveil (`REWORK`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Moonveil` → **Target Name:** `Moonveil`
- **Lore Notes:** Role: Nocturnal flying foliage grazer and canopy-to-understory biomass shuttle. | Description: Powdery pale wings carry a thick-bodied night flier between shrubs and trees; its larval stage is abstracted into the same population as persistent plant grazing. | Assessment: Feathery antennae and wingbeat mechanics work well, **but** directly contradicts *"powdery pale wings"* — shader morphs render dark rust-mahogany bark forewings while pale pink hindwing lobes extend forward past the head (`close_b`).
- **Acceptance Criteria:**
  - [ ] **Wing Rigging & Silhouette (FaunaDetailedMeshes.cs):** Shift forewing/hindwing X-offsets aft by `-0.14` so the costal margin sweeps back from the mesothorax (`root.X = 0.105`) rather than projecting past the head, and elongate the hindwing inner anal angle into **graceful trailing luna-veil streamer tails** (`+0.22` aft taper).
  - [ ] **Palette & Scales (fauna.gdshader):** Replace the 6 dark brown/rust moth morphs (`choice 0..5`) with powdery celadon-ivory, moonlit pearl, and pale lavender-ash morphs (`albedo 0.62–0.82` sRGB), soft velvet-farina grazing sheen, and twin translucent crescent window-ocelli ringed in dusky violet.
- **Baseline Shots (3):** 09_moonveil_close_a.png, 09_moonveil_close_b.png, 09_moonveil_medium.png
- **Expected E2E Shots (6):** fauna_flat/09_moonveil_close_a.png, fauna_flat/09_moonveil_close_b.png, fauna_flat/09_moonveil_medium.png, fauna_slope/09_moonveil_close_a_slope.png, fauna_slope/09_moonveil_close_b_slope.png, fauna_slope/09_moonveil_medium_slope.png

### `prismhopper` — Prismhopper (`PASS+polish`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Prismhopper` → **Target Name:** `Prismhopper`
- **Lore Notes:** Role: Minute terrestrial grazer of microbial films, fungal growth and fine detritus. | Description: A translucent many-segmented litter grazer whose iridescent flank scales flash as it launches from disturbance. | Assessment: Charming, well-proportioned periwinkle-and-slate collembolan (`FaunaSpringtailMeshes.cs`) with real 2-link leg IK.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Boost grazing-angle thin-film rainbow iridescence across abdominal segments A3–A4 in `fauna.gdshader` and slightly extend the ventral furcula tips (`:74–87`) so its spring-fork silhouette peeks beneath the tail
- **Baseline Shots (3):** 10_prismhopper_close_a.png, 10_prismhopper_close_b.png, 10_prismhopper_medium.png
- **Expected E2E Shots (6):** fauna_flat/10_prismhopper_close_a.png, fauna_flat/10_prismhopper_close_b.png, fauna_flat/10_prismhopper_medium.png, fauna_slope/10_prismhopper_close_a_slope.png, fauna_slope/10_prismhopper_close_b_slope.png, fauna_slope/10_prismhopper_medium_slope.png

### `rainspine` — Rainspine (`PASS+polish`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Rainspine` → **Target Name:** `Rainspine`
- **Lore Notes:** Role: Cool-wet litter predator linking soil invertebrates to the pond margin. | Description: A slender slick-skinned hunter with a finned tail ridge and bright dorsal flecks, most active under logs after wetting pulses. | Assessment: **Standout fauna exemplar.** Wet obsidian amphibian skin with a vivid vermilion-ember dorsal stripe and spots, planted toes, and natural stance.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Raise a scalloped translucent amber-edged dorsal tail-fin crest along the caudal spine (`OrganismMeshes.cs` `CinematicSalamander`) to accentuate its *"finned tail ridge"* in profile, and add `8%` more resting lateral S-curve
- **Baseline Shots (3):** 11_rainspine_close_a.png, 11_rainspine_close_b.png, 11_rainspine_medium.png
- **Expected E2E Shots (6):** fauna_flat/11_rainspine_close_a.png, fauna_flat/11_rainspine_close_b.png, fauna_flat/11_rainspine_medium.png, fauna_slope/11_rainspine_close_a_slope.png, fauna_slope/11_rainspine_close_b_slope.png, fauna_slope/11_rainspine_medium_slope.png

### `reedjaw` — Reedjaw (`TUNE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Reedjaw` → **Target Name:** `Reedjaw`
- **Lore Notes:** Role: Shallow-water ambush larva and predator of small aquatic animals. | Description: A broad-headed segmented nymph waits among stems and submerged debris, lunging with folding mouthparts at nearby swimmers. | Assessment: Strong odonate nymph body and pink-tipped gill tails, **but** eyes are cartoonishly round pitch-black balls, `close_b` pitches `90°` vertical nose-down, and the titular jaw mask is invisible.
- **Acceptance Criteria:**
  - [ ] Flatten and wrap the compound eyes laterally around the head capsule with olive-gold horizontal banding
  - [ ] clamp swimming/crawling pitch to `±18°` (`S5`)
  - [ ] and add a visible **folded raptorial labial "hinge-mask" with twin amber hooks** tucked beneath the chin plus leaf-ribbed dorsal wing-pad camouflage
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 12_reedjaw_close_a.png, 12_reedjaw_close_b.png, 12_reedjaw_medium.png
- **Expected E2E Shots (6):** fauna_flat/12_reedjaw_close_a.png, fauna_flat/12_reedjaw_close_b.png, fauna_flat/12_reedjaw_medium.png, fauna_slope/12_reedjaw_close_a_slope.png, fauna_slope/12_reedjaw_close_b_slope.png, fauna_slope/12_reedjaw_medium_slope.png

### `rustcoil` — Rustcoil (`TUNE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Rustcoil` → **Target Name:** `Rustcoil`
- **Lore Notes:** Role: Large many-segmented litter shredder and fungal detritivore. | Description: Copper-ringed body segments advance in slow waves through damp litter, reducing coarse dead material to fine organic fragments. | Assessment: Rich mahogany-and-copper banded diplosegments, **but** trunk is arrow-straight over ground bumps and pale legs hang in static curtains.
- **Acceptance Criteria:**
  - [ ] Apply sagittal terrain drape + gentle lateral S-wave (`S5`) and metachronal leg-wave phase offsets in `fauna.gdshader`
  - [ ] deepen the keeled paranota (side-plates) on each ring with burnished **oxidized-verdigris and polished-copper rim highlights** so it reads like an articulated clockwork-mineral millipede
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 13_rustcoil_close_a.png, 13_rustcoil_close_b.png, 13_rustcoil_medium.png
- **Expected E2E Shots (6):** fauna_flat/13_rustcoil_close_a.png, fauna_flat/13_rustcoil_close_b.png, fauna_flat/13_rustcoil_medium.png, fauna_slope/13_rustcoil_close_a_slope.png, fauna_slope/13_rustcoil_close_b_slope.png, fauna_slope/13_rustcoil_medium_slope.png

### `siltshield` — Siltshield (`FANTASTICAL UPGRADE` | Systemic: S5)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Siltshield` → **Target Name:** `Siltshield`
- **Lore Notes:** Role: Benthic temporary-water omnivore and detritivore. | Description: A broad flexible dorsal shield covers a many-segmented swimmer that churns soft sediment and grazes whatever the disturbance exposes. | Assessment: Literal pale-ivory *Triops* tadpole shrimp that pitches `55°` nose-down into pond mud.
- **Acceptance Criteria:**
  - [ ] Clamp benthic pitch to `±12°` (`S5`)
  - [ ] reshape the posterior carapace margin in `OrganismMeshes.cs` with **scalloped trilobite-like genal spines** and a raised median crystal-amber dorsal ocellus ("third eye" lens), and tint the shield to mottled river-bronze and iridescent silt-opal with feathery crimson gill-legs visible underneath
  - [ ] S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope
- **Baseline Shots (3):** 14_siltshield_close_a.png, 14_siltshield_close_b.png, 14_siltshield_medium.png
- **Expected E2E Shots (6):** fauna_flat/14_siltshield_close_a.png, fauna_flat/14_siltshield_close_b.png, fauna_flat/14_siltshield_medium.png, fauna_slope/14_siltshield_close_a_slope.png, fauna_slope/14_siltshield_close_b_slope.png, fauna_slope/14_siltshield_medium_slope.png

### `stiltclaw` — Stiltclaw (`FANTASTICAL UPGRADE`)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Stiltclaw` → **Target Name:** `Stiltclaw`
- **Lore Notes:** Role: Long-legged surface predator of minute litter and flying arthropods. | Description: A compact copper body rides on eight filamentous legs, stepping over moss and litter while probing for moving prey. | Assessment: Convincing 8-legged harvestman (`FaunaHarvestmanMeshes.cs`), **but** dark mud-colored body vanishes into litter, shows a rectangular highlight artifact on the right front carapace, and lacks visible claws or its authored *"compact copper body"*.
- **Acceptance Criteria:**
  - [ ] Fix the anterior cap normal/UV seam at `FaunaHarvestmanMeshes.cs:39–48`
  - [ ] enlarge and curve the pedipalps (`:66–69`) into **held-forward articulated mantis/pseudoscorpion micro-pincers**, crown the dorsal ocularium (`:49`) with a twin-horned bronze turret, and shade the soma in burnished hammered-copper chitin with pale banded tarsal tips
- **Baseline Shots (3):** 15_stiltclaw_close_a.png, 15_stiltclaw_close_b.png, 15_stiltclaw_medium.png
- **Expected E2E Shots (6):** fauna_flat/15_stiltclaw_close_a.png, fauna_flat/15_stiltclaw_close_b.png, fauna_flat/15_stiltclaw_medium.png, fauna_slope/15_stiltclaw_close_a_slope.png, fauna_slope/15_stiltclaw_close_b_slope.png, fauna_slope/15_stiltclaw_medium_slope.png

### `stonebell` — Stonebell (`REWORK` | Systemic: S6)
- **Section:** Part 2: Fauna | **JSON/Catalog Name:** `Stonebell` → **Target Name:** `Stonebell`
- **Lore Notes:** Role: Large damp-ground ambush predator of soft invertebrates and flying insects. | Description: A squat mottled hunter with a resonant throat sac and broad springing hind limbs; it waits near wet margins for passing prey. | Assessment: Crisp horizontal-pupil golden eye, **but** the dorsal head/torso meets the throat at a sharp horizontal helmet/saucer brim studded with beaded white lip dots, forelimbs render as unshaded beige pipes, skin lacks stone/wart relief, and the signature *"resonant throat sac"* is recessed out of sight.
- **Acceptance Criteria:**
  - [ ] **Head & Vocal Sac (FaunaToadMeshes.cs):** Replace the hard `sa < -0.45 ? 3 : 1` step and `squashY = 0.78` brim with a smooth continuous mandibular curve; sink the outer lip `Primitives.Tube` (`:85–91`) flush into the 32-ring jaw margin so it doesn't poke through as beads; enlarge and lower the region-8 gular vocal sac (`:81`) into a rounded, translucent bronze-amber bell pouch (`RY = 0.055`, `Y = 0.052`) that inflates rhythmically during call cycles.
  - [ ] **Osteoderms & Limbs (fauna.gdshader):** Fix the `p.y < 0.065` ventral flood (`S6`) so limbs receive dorsal mottled lichen-and-river-stone wart relief; add 6–8 low sculpted dorsal pebble-osteoderm bosses + parotoid glands with subtle bronze metallic flecking along the Bell-sac and tympanum.
  - [ ] S6 Verification: confirm ventral/limb countershading or tight corneal specular highlight fix
- **Baseline Shots (3):** 16_stonebell_close_a.png, 16_stonebell_close_b.png, 16_stonebell_medium.png
- **Expected E2E Shots (6):** fauna_flat/16_stonebell_close_a.png, fauna_flat/16_stonebell_close_b.png, fauna_flat/16_stonebell_medium.png, fauna_slope/16_stonebell_close_a_slope.png, fauna_slope/16_stonebell_close_b_slope.png, fauna_slope/16_stonebell_medium_slope.png

## Part 3: Flora (125)

### `antlerlace_lichen` — Antlerlace lichen (`REWORK` | Systemic: S1,S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Antlerlace lichen` → **Target Name:** `Antlerlace lichen`
- **Lore Notes:** JSON role: Dry branching lichen of open lean ground and stable mineral surfaces. | JSON description: Pale branching thalli rise in miniature antlered tangles across dry exposed patches.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Build 3-order **dichotomous 3D cylindrical `AddAxis` podetia antlers** (`Tissue.PaleFungal` tinted frosty silver-celadon, `R0 = 2.2 mm` tapering to `0.5 mm` curved paired fork tips) in airy perforated cushions with tiny chestnut apothecia tips
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** antlerlace_lichen_growth.png, antlerlace_lichen_high_growth.png, antlerlace_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/antlerlace_lichen_growth.png, flora_day/plant_catalog/antlerlace_lichen_side_growth.png, flora_day/plant_catalog/antlerlace_lichen_high_growth.png

### `ashcomb` — Ashcomb (`REWORK` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Ashcomb` → **Target Name:** `Ashcomb`
- **Lore Notes:** JSON role: Spring honeycomb of hardwood shade. | JSON description: An ash-grey cap pitted like a drowned comb rides a cream stem; the pits deepen as it ripens and darken at the rim.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Fix `PaleFungal` (`S1`)
  - [ ] Exact Fix: rebuild cap mesh with true **3D cellular Voronoi/alveolar honeycomb ridges** (charcoal-ash chambers framed by pale smoky-ochre ridges) over a hollow cream stipe
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** ashcomb_growth.png, ashcomb_high_growth.png, ashcomb_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/ashcomb_growth.png, flora_day/plant_catalog/ashcomb_side_growth.png, flora_day/plant_catalog/ashcomb_high_growth.png, flora_night/plant_catalog/ashcomb_night_growth.png

### `ashfingers_lichen` — Ashfingers lichen (`TUNE` | Systemic: S1,S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Ashfingers lichen` → **Target Name:** `Ashfingers lichen`
- **Lore Notes:** JSON role: Pale branching lichen of dry heath. | JSON description: Ashen fingers stand upright on thin soil, brittle and slow, breaking with a chalky snap.
- **Acceptance Criteria:**
  - [ ] Fix: Flare half the podetia into **toothed pixie-cup goblets (`OrganSurfaceForm.Cup`)** studded along their rims with vivid **sealing-wax scarlet apothecia beads** (*Cladonia coccifera* / British soldiers whimsy!)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** ashfingers_lichen_growth.png, ashfingers_lichen_high_growth.png, ashfingers_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/ashfingers_lichen_growth.png, flora_day/plant_catalog/ashfingers_lichen_side_growth.png, flora_day/plant_catalog/ashfingers_lichen_high_growth.png

### `ashwire` — Ashwire (`PASS`)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Ashwire` → **Target Name:** `Ashwire`
- **Lore Notes:** JSON role: Fine dry-turf grass of thin exposed soil. | JSON description: Ashen bristle blades form a wiry turf that stays grey-green through the dry season and turns silver in seed.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Windswept steel-blue wire-grass cushion (`Habits.Upright.cs:267–309`) with parchment glumes leaning coherently in the breeze.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** ashwire_foliage_growth.png, ashwire_growth.png, ashwire_high_growth.png, ashwire_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/ashwire_growth.png, flora_day/plant_catalog/ashwire_side_growth.png, flora_day/plant_catalog/ashwire_high_growth.png, flora_day/plant_catalog/ashwire_foliage_growth.png

### `banksorrow` — Banksorrow (`PASS+polish`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Banksorrow` → **Target Name:** `Banksorrow`
- **Lore Notes:** JSON role: Leaning silky-leaved tree of stream banks. | JSON description: Stems lean far out over the water and the long silky leaves trail on the surface; grounded tips rise again as new trees.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Increase primary trunk lean from `0.22` to `0.38` toward water with pale silver-backed catkins along outer withes
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (5):** banksorrow_branch_join_growth.png, banksorrow_foliage_growth.png, banksorrow_growth.png, banksorrow_high_growth.png, banksorrow_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/banksorrow_growth.png, flora_day/plant_catalog/banksorrow_side_growth.png, flora_day/plant_catalog/banksorrow_high_growth.png, flora_day/plant_catalog/banksorrow_foliage_growth.png, flora_day/plant_catalog/banksorrow_branch_join_growth.png

### `bannerreed` — Bannerreed (`REWORK` | Systemic: S4)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Bannerreed` → **Target Name:** `Bannerreed`
- **Lore Notes:** JSON role: Tall vigorous reed-grass of rich marsh. | JSON description: Broad blades rise above the sedge and lift loose panicles of spikelets that hang like pale banners all summer.
- **Acceptance Criteria:**
  - [ ] Exact Rebuild: Remove `TussockWedgeCard` from `bannerreed`
  - [ ] Exact Rebuild: build `9–13` tall jointed bamboo-like reed culms (`h * 0.85..1.15`) bearing narrow streaming **one-sided weather-vane cauline strap leaves** (`Lamina`, `halfW = r * 0.028`) and big silky silver-rose asymmetric plume banners at the summit
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (5):** bannerreed_foliage_growth.png, bannerreed_growth.png, bannerreed_high_growth.png, bannerreed_seedhead_growth.png, bannerreed_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/bannerreed_growth.png, flora_day/plant_catalog/bannerreed_side_growth.png, flora_day/plant_catalog/bannerreed_high_growth.png, flora_day/plant_catalog/bannerreed_foliage_growth.png, flora_day/plant_catalog/bannerreed_seedhead_growth.png

### `barbarrow` — Barbarrow (`FANTASTICAL UPGRADE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Barbarrow` → **Target Name:** `Barbarrow`
- **Lore Notes:** JSON role: Arrow-leaved emergent of shallow margins. | JSON description: Leaves end in two long barbed lobes and the stems carry whorls of white triple flowers; the barbs hook drifting debris into shelter.
- **Acceptance Criteria:**
  - [ ] Upgrade: Lengthen basal barbs into gracefully recurved **swallowtail crescents** veined in bronze, and add a central tiered scape bearing whorls of 3-petalled snow-white blossoms with dark plum-purple eyes
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** barbarrow_foliage_growth.png, barbarrow_growth.png, barbarrow_high_growth.png, barbarrow_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/barbarrow_growth.png, flora_day/plant_catalog/barbarrow_side_growth.png, flora_day/plant_catalog/barbarrow_high_growth.png, flora_day/plant_catalog/barbarrow_foliage_growth.png

### `barrowbole` — Barrowbole (`FANTASTICAL UPGRADE` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (mislisted under 3.2 in species_assessment.md) | **JSON/Catalog Name:** `Barrowbole` → **Target Name:** `Barrowbole`
- **Lore Notes:** JSON role: Stout bolete of rich soil. | JSON description: A heavy brown dome like a burial mound sits over a fat stem; beneath, the pore face is cream and fine as bread. | CRITICAL LORE NOTE: species_assessment.md §3.2 misclassified barrowbole as a woody shrub with root windows/catkins; barrowbole.json defines archetype='fungus' ('Boletus edulis', heavy brown dome over fat stem with fine cream pore face) in CryptogamGraphSpecies.cs.
- **Acceptance Criteria:**
  - [ ] LORE-SAFE OVERRIDE: Keep barrowbole as a stout bolete fungus (archetype='fungus', CryptogamGraphSpecies.cs); DO NOT rebuild as a woody shrub in WoodyGraphSpecies.cs or add woody twigs/catkins
  - [ ] Bolete Cap Upgrade: heavy burial-mound chestnut-umber cap (Form.Cap) with organic duff/rim asymmetry
  - [ ] Stipe & Pore Face: plump bulbous reticulated bone-cream stipe with fine creamy-olive/bread-textured underside hymenophore pore surface
  - [ ] S1 Ground Attachment: subtle mycelial ground attachment with warm bone-ivory Tissue.PaleFungal (no cyan collar)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** barrowbole_growth.png, barrowbole_high_growth.png, barrowbole_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/barrowbole_growth.png, flora_day/plant_catalog/barrowbole_side_growth.png, flora_day/plant_catalog/barrowbole_high_growth.png

### `bitterbine` — Bitterbine (`PASS`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Bitterbine` → **Target Name:** `Bitterbine`
- **Lore Notes:** JSON role: Coarse vigorous twiner of rich ground. | JSON description: The bine climbs faster than it can thicken, slumping back in a tangle of papery cones that smell sharply bitter when crushed.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Assessment:** Strong airy climber with lobed leaves and dangling clusters of translucent ruby-currant berries.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** bitterbine_foliage_growth.png, bitterbine_growth.png, bitterbine_high_growth.png, bitterbine_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/bitterbine_growth.png, flora_day/plant_catalog/bitterbine_side_growth.png, flora_day/plant_catalog/bitterbine_high_growth.png, flora_day/plant_catalog/bitterbine_foliage_growth.png

### `blackneedle` — Blackneedle (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Blackneedle` → **Target Name:** `Blackneedle`
- **Lore Notes:** JSON role: Spiny pioneer of disturbed, sun-baked ground. | JSON description: A spiny rosette of white-backed leaves holds a winged stem, and each stem ends in a bronze-edged bract cage around a crown of violet florets.
- **Acceptance Criteria:**
  - [ ] Fix: Give the scape rugged spiny stem-wings, enlarge the obsidian-spined involucral globe, and crown with a dense vivid **royal-amethyst brush capitulum**
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** blackneedle_foliage_growth.png, blackneedle_growth.png, blackneedle_high_growth.png, blackneedle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/blackneedle_growth.png, flora_day/plant_catalog/blackneedle_side_growth.png, flora_day/plant_catalog/blackneedle_high_growth.png, flora_day/plant_catalog/blackneedle_foliage_growth.png

### `blue_sundew` — Dewlash (`TUNE`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Blue Sundew Mat` → **Target Name:** `Dewlash`
- **Lore Notes:** JSON role: Distributed carnivorous sundew analogue carpeting saturated mossy soil. | JSON description: A rhizomatous colony forms dense shrubs of small round dark-green leaves. Taller scaly stalks rise above them, ending in bright blue dewy tentacle clubs.
- **Acceptance Criteria:**
  - [ ] Fix: Thin tentacle stalks by `50%` (`r * 0.0006`) tinted ruby-crimson, and give `sundewMucilage` high specular dew gloss (`Roughness = 0.04`, `Transmission = 0.85`, `sundew_mucilage = true` in `flora.gdshader`) plus a slender coiled scorpioid flower scape rising from the central ramet
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** blue_sundew_foliage_growth.png, blue_sundew_growth.png, blue_sundew_high_growth.png, blue_sundew_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/blue_sundew_growth.png, flora_day/plant_catalog/blue_sundew_side_growth.png, flora_day/plant_catalog/blue_sundew_high_growth.png, flora_day/plant_catalog/blue_sundew_foliage_growth.png

### `bogfringe` — Bogfringe (`TUNE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Bogfringe` → **Target Name:** `Bogfringe`
- **Lore Notes:** JSON role: Trifoliate rafts with fringed white flowers. | JSON description: Three-lobed leaves lie on still water and the white flowers open feathered like small fringes; the whole raft rises an inch as it flowers.
- **Acceptance Criteria:**
  - [ ] Fix: Add deeply laciniate/serrated fringe teeth (`Serration = 0.65`, `SerrationFreq = 9` or dual-layer feathery inner corolla corona) and curve rhizome petioles organically
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** bogfringe_foliage_growth.png, bogfringe_growth.png, bogfringe_high_growth.png, bogfringe_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/bogfringe_growth.png, flora_day/plant_catalog/bogfringe_side_growth.png, flora_day/plant_catalog/bogfringe_high_growth.png, flora_day/plant_catalog/bogfringe_foliage_growth.png

### `bogglass_moss` — Bogglass moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Bogglass moss` → **Target Name:** `Bogglass moss`
- **Lore Notes:** JSON role: Water-holding bog moss of saturated nutrient-poor ground. | JSON description: Pale translucent branchlets form springy hummocks that retain water and favor persistently saturated ground.
- **Acceptance Criteria:**
  - [ ] Fix: Build plump *Sphagnum*-style imbricate star-capitula cushions with **water-swollen translucent hyaline cells** (`Transmission = 0.52`, pale sea-glass jade grading to rose-peach capitulum crowns) and tiny spherical dark-chestnut explode-capsules on short pseudopodia
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** bogglass_moss_growth.png, bogglass_moss_high_growth.png, bogglass_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/bogglass_moss_growth.png, flora_day/plant_catalog/bogglass_moss_side_growth.png, flora_day/plant_catalog/bogglass_moss_high_growth.png

### `bonecup` — Bonecup (`TUNE` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Bonecup` → **Target Name:** `Bonecup`
- **Lore Notes:** JSON role: Wood-decaying cup fungus of damp, shaded litter. | JSON description: A pale lobed cushion on rotting wood carries a crowd of alabaster cups, each one holding a still disc of dark fluid that never spills.
- **Acceptance Criteria:**
  - [ ] Fix: Insert a horizontal **mirror-glossy obsidian-wine meniscus disc** (`Roughness = 0.03`, `OrganSurfaceForm.Lamina` circle at `0.72 * cupDepth`) inside every alabaster cup — instant uncanny magic!
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** bonecup_growth.png, bonecup_high_growth.png, bonecup_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/bonecup_growth.png, flora_day/plant_catalog/bonecup_side_growth.png, flora_day/plant_catalog/bonecup_high_growth.png

### `brightknot` — Brightknot (`TUNE`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Brightknot` → **Target Name:** `Brightknot`
- **Lore Notes:** JSON role: Low starry succulent of dry stone. | JSON description: Tiny rosettes knot together over bare ground and break into gold stars; whole mats turn pink at their margins in the sun.
- **Acceptance Criteria:**
  - [ ] Fix: Flush leaf tips and upper margins with **sunset coral-amber stress pigment** (`ColorAbaxial = Srgb(.76,.34,.22)`) and add 3–4 tiny starry citron-gold cymes on the oldest knots
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** brightknot_foliage_growth.png, brightknot_growth.png, brightknot_high_growth.png, brightknot_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/brightknot_growth.png, flora_day/plant_catalog/brightknot_side_growth.png, flora_day/plant_catalog/brightknot_high_growth.png, flora_day/plant_catalog/brightknot_foliage_growth.png

### `brooklace` — Brooklace (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Brooklace` → **Target Name:** `Brooklace`
- **Lore Notes:** JSON role: Fast runner of shallow flowing water and soaked margins. | JSON description: Glossy narrow leaves root repeatedly along floating and submerged stems, knitting together cool shallows.
- **Acceptance Criteria:**
  - [ ] Fix: Curve the primary stolon (`Sweep`), add delicate white 4-petalled brooklime/cardamine flower racemes at rooting nodes, and boost wet cuticle sheen (`0.48`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** brooklace_foliage_growth.png, brooklace_growth.png, brooklace_high_growth.png, brooklace_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/brooklace_growth.png, flora_day/plant_catalog/brooklace_side_growth.png, flora_day/plant_catalog/brooklace_high_growth.png, flora_day/plant_catalog/brooklace_foliage_growth.png

### `burlmantle` — Burlmantle (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Burlmantle` → **Target Name:** `Burlmantle`
- **Lore Notes:** JSON role: Huge felted leaves and hooked seed-burs. | JSON description: A rosette of enormous woolly leaves shrouds the ground, and the hooked burs stand waiting at shoulder height for anything that passes.
- **Acceptance Criteria:**
  - [ ] Fix: Shorten and thicken the fluted scape (`0.52 * h`, `r * 0.028`) clothed in clasping spiral stem-bracts, and crown the fibrous burl head with a ring of **iridescent bronze-violet bracts**
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** burlmantle_foliage_growth.png, burlmantle_growth.png, burlmantle_high_growth.png, burlmantle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/burlmantle_growth.png, flora_day/plant_catalog/burlmantle_side_growth.png, flora_day/plant_catalog/burlmantle_high_growth.png, flora_day/plant_catalog/burlmantle_foliage_growth.png

### `burrflag` — Burrflag (`REWORK` | Systemic: S4)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Burrflag` → **Target Name:** `Burrflag`
- **Lore Notes:** JSON role: Floating ribbon and burr of shallow margins. | JSON description: Long ribbons trail from the bank and end in spiked burr heads; grazing animals carry them to the next pool in their coats.
- **Acceptance Criteria:**
  - [ ] Exact Rebuild: Delete `burrStar` (`OrganSurfaceForm.Star`) and instead stud each `burrBody` sphere with **18–24 tiny 3D radially radiating hooked `AddAxis` spines** (`len = r * 0.022`, amber-tipped chestnut) in a Fibonacci sphere distribution (*Sparganium* mace-burr look!), and shift `burrBlade` to lush wet-ribbon emerald (`Srgb(.18,.44,.16)`)
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** burrflag_foliage_growth.png, burrflag_growth.png, burrflag_high_growth.png, burrflag_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/burrflag_growth.png, flora_day/plant_catalog/burrflag_side_growth.png, flora_day/plant_catalog/burrflag_high_growth.png, flora_day/plant_catalog/burrflag_foliage_growth.png

### `butterglint` — Butterglint (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Butterglint` → **Target Name:** `Butterglint`
- **Lore Notes:** JSON role: Glossy gold-flowered meadow herb. | JSON description: The cupped petals carry a varnish so deep that each flower keeps a small bright copy of the sky.
- **Acceptance Criteria:**
  - [ ] Fix: Add deeply palmately 5-parted basal leaves with pale watermark chevrons and boost inner petal mirror-gloss (`Roughness = 0.14`) around a chartreuse-and-gold stamen boss (preserving `LocalBounds.Min.Y <= 0.015`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** butterglint_foliage_growth.png, butterglint_growth.png, butterglint_high_growth.png, butterglint_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/butterglint_growth.png, flora_day/plant_catalog/butterglint_side_growth.png, flora_day/plant_catalog/butterglint_high_growth.png, flora_day/plant_catalog/butterglint_foliage_growth.png

### `candlecoral` — Candlecoral (`TUNE`)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Candlecoral` → **Target Name:** `Candlecoral`
- **Lore Notes:** JSON role: Upright coral fungus of buried wood. | JSON description: Cream fingers rise and fork like soft candles, their tips blushing rose where the light finds them.
- **Acceptance Criteria:**
  - [ ] Fix: Add 1 extra dichotomous fork order (`order 3` candelabrum tips) and intensify **translucent rose-amber wax subsurface blush** (`Transmission = 0.55`) at the upper 30% of every finger tip
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** candlecoral_growth.png, candlecoral_high_growth.png, candlecoral_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/candlecoral_growth.png, flora_day/plant_catalog/candlecoral_side_growth.png, flora_day/plant_catalog/candlecoral_high_growth.png

### `capstar_moss` — Capstar moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Capstar moss` → **Target Name:** `Capstar moss`
- **Lore Notes:** JSON role: Star-leaved tall moss ripening gold spore-capsules. | JSON description: Spear-straight shoots open into star-leaved heads; each fertile shoot raises a long seta and a nodding gold cap that sparks in low sun.
- **Acceptance Criteria:**
  - [ ] Differentiation Fix: Make `capstar_moss` a bold bluish-juniper *Polytrichum* ("haircap") turf of stiff 6-ranked star-shoots topped by **shaggy golden-blond hairy calyptra wizard-caps** completely draping angled 4-sided box capsules
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** capstar_moss_growth.png, capstar_moss_high_growth.png, capstar_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/capstar_moss_growth.png, flora_day/plant_catalog/capstar_moss_side_growth.png, flora_day/plant_catalog/capstar_moss_high_growth.png

### `carrion_bell` — Carrion Bell (`TUNE` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Carrion Bell` → **Target Name:** `Carrion Bell`
- **Lore Notes:** JSON role: Short-lived dramatic stinkhorn analogue that erupts from rich litter and rapidly returns to detritus. | JSON description: Wine-dark bell chambers rise on pale fleshy stalks after rich wet pulses, advertising themselves to small flying scavengers before collapsing within days.
- **Acceptance Criteria:**
  - [ ] Fix: Carve 4–5 arched lattice windows around the wine-crimson bell wall revealing a glossy dark olive-gleba interior core
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** carrion_bell_growth.png, carrion_bell_high_growth.png, carrion_bell_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/carrion_bell_growth.png, flora_day/plant_catalog/carrion_bell_side_growth.png, flora_day/plant_catalog/carrion_bell_high_growth.png

### `cinderberry` — Cinderberry (`REWORK`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Cinderberry` → **Target Name:** `Cinderberry`
- **Lore Notes:** JSON role: Low runner with scarlet fruit and trifoliate leaves. | JSON description: Red fruit sits on the ground under three-lobed leaves; the runners root as they run, and the seeds travel in fur and feathers.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Add organic Hermite lateral S-bends (`Sweep`) to every stolon internode hugged to `y = 0.0015`, replace `runnerShootCard` with 3D crinkled dark-bronze woodland strawberry trifoliate leaves, and hang glowing-looking **glossy ember-crimson aggregate berries speckled with golden achenes**
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** cinderberry_foliage_growth.png, cinderberry_growth.png, cinderberry_high_growth.png, cinderberry_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/cinderberry_growth.png, flora_day/plant_catalog/cinderberry_side_growth.png, flora_day/plant_catalog/cinderberry_high_growth.png, flora_day/plant_catalog/cinderberry_foliage_growth.png

### `clinglace` — Clinglace (`PASS`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Clinglace` → **Target Name:** `Clinglace`
- **Lore Notes:** JSON role: Shade-tolerant climber that runs across the ground until it finds structure, then adheres and ascends. | JSON description: Fine rooting stems creep widely through litter before attaching to wood, rock or woody plants; overlapping plated leaves thicken after attachment.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Assessment:** Crisp creeping ivy habit with palmate glossy dark-emerald leaves and rootlet holdfasts.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** clinglace_foliage_growth.png, clinglace_growth.png, clinglace_high_growth.png, clinglace_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/clinglace_growth.png, flora_day/plant_catalog/clinglace_side_growth.png, flora_day/plant_catalog/clinglace_high_growth.png, flora_day/plant_catalog/clinglace_foliage_growth.png

### `cloudtuft` — Cloudtuft (`TUNE` | Systemic: S4)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Cloudtuft` → **Target Name:** `Cloudtuft`
- **Lore Notes:** JSON role: Cottongrass of acid pool margins. | JSON description: Thin stems carry white tufts that hold together in wind and shine after rain; a stand of it reads as a low cloud resting on the mire.
- **Acceptance Criteria:**
  - [ ] Fix: Narrow `cloudBasal` (`r * 0.08`), boost `cloudWisp` albedo to pure silky snow-ivory (`Srgb(.98,.97,.94)`, `Transmission = 0.72`) with 5 multi-angled crossed silk plumes emerging from dark espresso involucral scales (`cloudBract`)
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** cloudtuft_foliage_growth.png, cloudtuft_growth.png, cloudtuft_high_growth.png, cloudtuft_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/cloudtuft_growth.png, flora_day/plant_catalog/cloudtuft_side_growth.png, flora_day/plant_catalog/cloudtuft_high_growth.png, flora_day/plant_catalog/cloudtuft_foliage_growth.png

### `coalspike` — Coalspike (`PASS`)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Coalspike` → **Target Name:** `Coalspike`
- **Lore Notes:** JSON role: Dense emergent margin stand of saturated ground. | JSON description: A tight stand of keeled strap leaves rises out of wet mud, each stalk ending in a shingled coal-black spike with a violet ember at its tip.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Arching olive sedge straps topped by velvety soot-black cylindrical *Carex*/*Typha* spikes (`Habits.Upright.cs:478–550`) dusted with golden pollen tips.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** coalspike_foliage_growth.png, coalspike_growth.png, coalspike_high_growth.png, coalspike_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/coalspike_growth.png, flora_day/plant_catalog/coalspike_side_growth.png, flora_day/plant_catalog/coalspike_high_growth.png, flora_day/plant_catalog/coalspike_foliage_growth.png

### `coinrunner` — Coinrunner (`FANTASTICAL UPGRADE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Coinrunner` → **Target Name:** `Coinrunner`
- **Lore Notes:** JSON role: Fast vascular groundcover of moist fertile soil. | JSON description: Round coinlike leaves ride on creeping runners that rapidly stitch together rich open ground.
- **Acceptance Criteria:**
  - [ ] Upgrade: Pair opposite **cupped golden-chartreuse coin leaves** with axillary **metallic copper-bell flowers** nested inside each leaf coin like tiny offering bowls
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** coinrunner_foliage_growth.png, coinrunner_growth.png, coinrunner_high_growth.png, coinrunner_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/coinrunner_growth.png, flora_day/plant_catalog/coinrunner_side_growth.png, flora_day/plant_catalog/coinrunner_high_growth.png, flora_day/plant_catalog/coinrunner_foliage_growth.png

### `cradlecup` — Cradlecup (`REWORK` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Cradlecup` → **Target Name:** `Cradlecup`
- **Lore Notes:** JSON role: Tiny nest fungus of wet wood. | JSON description: Little ochre nests hold clutches of glossy spore-eggs, each fitted with a coiled cord that snaps free when rain strikes the cup.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Fix `PaleFungal` (`S1`)
  - [ ] Exact Fix: flute the inner cup wall (`RadialPitDepth = 0.12`, striate splash-cup ribs), flare the shaggy cinnamon outer tomentum, and seat **4–6 glossy lenticular obsidian-silver peridiole "coins"** tethered by tiny pale funiculus cords inside each nest
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** cradlecup_growth.png, cradlecup_high_growth.png, cradlecup_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/cradlecup_growth.png, flora_day/plant_catalog/cradlecup_side_growth.png, flora_day/plant_catalog/cradlecup_high_growth.png

### `cragparasol` — Cragparasol (`TUNE`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Cragparasol` → **Target Name:** `Cragparasol`
- **Lore Notes:** JSON role: Dry-soil twisted microcanopy with airy exposed branches and leathery terminal rosettes. | JSON description: Crooked bare trunks branch outward to wide, asymmetrical terminal clusters of tough tapered leaves, forming small resilient umbrellas above gravel and rocky soil.
- **Acceptance Criteria:**
  - [ ] **Assessment:** Great crooked candelabra silhouette, but macro view exposes coarse folded navy `Cup` cones and stretched upper-fork bark UVs. **Fix (WoodyGraphSpecies.cs):** Replace the 5 oversized `height * 0.048` `Cup` cones per spike with 14–18 smaller whorled 5-lobed indigo-violet tubular bells (`height * 0.022`, `Transmission = 0.45`) with golden-ochre protruding anthers, and normalize V-axis bark repeat across `limb`/`sub` junctions
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** cragparasol_foliage_growth.png, cragparasol_growth.png, cragparasol_high_growth.png, cragparasol_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/cragparasol_growth.png, flora_day/plant_catalog/cragparasol_side_growth.png, flora_day/plant_catalog/cragparasol_high_growth.png, flora_day/plant_catalog/cragparasol_foliage_growth.png

### `cragset` — Cragset (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Cragset` → **Target Name:** `Cragset`
- **Lore Notes:** JSON role: Tight blue rosette wedged in rock. | JSON description: A sculpted blue-grey rosette grows perfectly set to the crack, and its children ring it in ever-smaller copies.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Tight spiral glaucous *Sempervivum* succulent rosettes with rose-flushed outer skirts.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** cragset_foliage_growth.png, cragset_growth.png, cragset_high_growth.png, cragset_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/cragset_growth.png, flora_day/plant_catalog/cragset_side_growth.png, flora_day/plant_catalog/cragset_high_growth.png, flora_day/plant_catalog/cragset_foliage_growth.png

### `deepquill` — Deepquill (`TUNE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Deepquill` → **Target Name:** `Deepquill`
- **Lore Notes:** JSON role: Deep-water plume of still pools. | JSON description: Whorls of stiff forked quills climb dark stems in deep water; the plumes sway with currents too slow for the eye to catch.
- **Acceptance Criteria:**
  - [ ] Fix: Give quills a bulbous dark-brown corm base (`Tissue.Bark`), progressive outward parabolic curve (`MidribCurl = 0.42`), Chambered internal septa banding in `FloraSurfaceProfiles.cs`, and translucent pearlescent sporangia sacs nestled in the inner leaf bases
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** deepquill_foliage_growth.png, deepquill_growth.png, deepquill_high_growth.png, deepquill_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/deepquill_growth.png, flora_day/plant_catalog/deepquill_side_growth.png, flora_day/plant_catalog/deepquill_high_growth.png, flora_day/plant_catalog/deepquill_foliage_growth.png

### `dewbonnet` — Dewbonnet (`TUNE` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Dewbonnet fungus` → **Target Name:** `Dewbonnet`
- **Lore Notes:** JSON role: Small litter decomposer of humid nutrient-rich ground. | JSON description: Clusters of translucent bell caps rise briefly from rich litter after damp periods, then collapse back into the detrital layer.
- **Acceptance Criteria:**
  - [ ] Fix: Apply `S1` mycelial fuzz fix (translucent white basal strigose hairs) and add 2–3 tiny glistening hygrophanous margin dew-beads (`mode` specular glints, non-emissive)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** dewbonnet_growth.png, dewbonnet_high_growth.png, dewbonnet_side_growth.png, night_baseline/dewbonnet_night_growth.png (non-biolum spot-check)
- **Expected E2E Shots (4):** flora_day/plant_catalog/dewbonnet_growth.png, flora_day/plant_catalog/dewbonnet_side_growth.png, flora_day/plant_catalog/dewbonnet_high_growth.png, flora_night/plant_catalog/dewbonnet_night_growth.png

### `duskbristle` — Duskbristle (`REWORK` | Systemic: S4)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Duskbristle` → **Target Name:** `Duskbristle`
- **Lore Notes:** JSON role: Shaggy tuft of shaded woodland floors. | JSON description: Hairy grey-green blades carry long bristles along their margins; the whole tuft shivers and whispers at the slightest air.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Replace wide `TussockWedgeCard` basal paddles with `28–36` narrow arching filiform `Lamina` grass blades (`halfW = r * 0.011`) and crown the culms with dense **dusky plum-violet capillary awn panicles** (`prismatic_plume` rim backlight at low sun angles)
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** duskbristle_foliage_growth.png, duskbristle_growth.png, duskbristle_high_growth.png, duskbristle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/duskbristle_growth.png, flora_day/plant_catalog/duskbristle_side_growth.png, flora_day/plant_catalog/duskbristle_high_growth.png, flora_day/plant_catalog/duskbristle_foliage_growth.png

### `duskpuff` — Duskpuff (`TUNE` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Duskpuff` → **Target Name:** `Duskpuff`
- **Lore Notes:** JSON role: Squat papery spore-puff of rich humus. | JSON description: A dull papery sphere on a short stem; bruised, it stains violet and puffs a cloud of dusk-coloured spores.
- **Acceptance Criteria:**
  - [ ] Fix: Add pyramidal polygonal wart-scales (`RadialPitDepth = 0.16`) bruising **dusky violet-plum** around a torn apical spore-chimney crater
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** duskpuff_growth.png, duskpuff_high_growth.png, duskpuff_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/duskpuff_growth.png, flora_day/plant_catalog/duskpuff_side_growth.png, flora_day/plant_catalog/duskpuff_high_growth.png

### `emberbracken` — Emberbracken (`PASS+polish`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Emberbracken` → **Target Name:** `Emberbracken`
- **Lore Notes:** JSON role: Stiff triangular pioneer of dry open slopes. | JSON description: A vivid scarlet, striated rhizome creeps in slow curves across open ground, throwing up uneven clusters of arching, finely divided fronds whose leaflets bronze as they age.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Warm outer/older frond margins toward **autumnal copper-russet** (`ColorAdaxial` age gradient) to earn *Emberbracken*
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** emberbracken_foliage_growth.png, emberbracken_growth.png, emberbracken_high_growth.png, emberbracken_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/emberbracken_growth.png, flora_day/plant_catalog/emberbracken_side_growth.png, flora_day/plant_catalog/emberbracken_high_growth.png, flora_day/plant_catalog/emberbracken_foliage_growth.png

### `embercrown` — Embercrown (`PASS`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Embercrown` → **Target Name:** `Embercrown`
- **Lore Notes:** JSON role: Fast clonal shrub that builds loose sunny thickets on dry disturbed ground. | JSON description: Several crooked dark stems carry long divided leaves and upright ember-red fruit lanterns, spreading outward by short clonal runs.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Crooked clonal stems, compound leaves, and warm persimmon-ember lantern fruits.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** embercrown_foliage_growth.png, embercrown_growth.png, embercrown_high_growth.png, embercrown_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/embercrown_growth.png, flora_day/plant_catalog/embercrown_side_growth.png, flora_day/plant_catalog/embercrown_high_growth.png, flora_day/plant_catalog/embercrown_foliage_growth.png

### `embercrust_lichen` — Embercrust lichen (`REWORK` | Systemic: S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Embercrust lichen` → **Target Name:** `Embercrust lichen`
- **Lore Notes:** JSON role: Slow crust-forming pioneer of stable bare mineral surfaces. | JSON description: A rust-gold crust freckles exposed stone, welding itself tightly to surfaces too lean for vascular plants.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Flatten colony profile tightly onto rock (`height <= 4 mm`), break into angular **map-lichen (*Rhizocarpon*) polygonal sulfur-gold & rust areoles** framed by a crisp charcoal-black prothallus border in `flora.gdshader` (`surface_mode = 1`)
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** embercrust_lichen_growth.png, embercrust_lichen_high_growth.png, embercrust_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/embercrust_lichen_growth.png, flora_day/plant_catalog/embercrust_lichen_side_growth.png, flora_day/plant_catalog/embercrust_lichen_high_growth.png

### `embercup` — Embercup (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Embercup` → **Target Name:** `Embercup`
- **Lore Notes:** JSON role: Cushion moss of damp stone and rotten wood, ripening lit spore cups. | JSON description: A gold-flecked cushion of fine upright shoots hides a scatter of long setae, each carrying an ember-coloured capsule under a pointed hood.
- **Acceptance Criteria:**
  - [ ] Differentiation Fix: Separate sharply from `capstar_moss`! Build `embercup` as a low, gold-flecked emerald cushion bearing **broad orange-scarlet *Splachnum* ("petticoat moss") parasol apophyses** — glowing-colored (non-emissive!) crimson-amber flared skirts under tiny pointed hoods on tall ruby setae
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** embercup_growth.png, embercup_high_growth.png, embercup_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/embercup_growth.png, flora_day/plant_catalog/embercup_side_growth.png, flora_day/plant_catalog/embercup_high_growth.png

### `emberfan_fungus` — Emberfan (`TUNE`)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Emberfan fungus` → **Target Name:** `Emberfan`
- **Lore Notes:** JSON role: Persistent bracket decomposer of dead wood. | JSON description: Layered rust-and-cream fans emerge from rotting wood, slowly converting tough structural tissue back into detritus.
- **Acceptance Criteria:**
  - [ ] Fix: Sharpen concentric velvety rust-to-saffron-gold margin bands (`ColorAdaxial` rim gradient) and pale cream porous hymenium undersides
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** emberfan_fungus_growth.png, emberfan_fungus_high_growth.png, emberfan_fungus_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/emberfan_fungus_growth.png, flora_day/plant_catalog/emberfan_fungus_side_growth.png, flora_day/plant_catalog/emberfan_fungus_high_growth.png

### `fenbead` — Fenbead (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Fenbead` → **Target Name:** `Fenbead`
- **Lore Notes:** JSON role: Soft-stem aquatic-margin plant tolerant of shallow water. | JSON description: Fleshy beadlike leaves climb short stems through wet mud and quiet shallows.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Plump translucent jade bead-strings creeping over wet peat.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** fenbead_growth.png, fenbead_high_growth.png, fenbead_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/fenbead_growth.png, flora_day/plant_catalog/fenbead_side_growth.png, flora_day/plant_catalog/fenbead_high_growth.png

### `fencomb` — Fencomb (`TUNE` | Systemic: S4)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Fencomb` → **Target Name:** `Fencomb`
- **Lore Notes:** JSON role: Feathery whorled milfoil forming dense submerged thickets in quiet deep water. | JSON description: Delicate comb-like whorls of fine segmented leaves clothe flexuous red-tinted stems, creating lush underwater nurseries.
- **Acceptance Criteria:**
  - [ ] Fix: Add gentle buoyant S-curve sway (`Sweep`) to each submerged axis and crown emergent tips with tiny coral-red comb-bract flower spikes
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** fencomb_foliage_growth.png, fencomb_growth.png, fencomb_high_growth.png, fencomb_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/fencomb_growth.png, flora_day/plant_catalog/fencomb_side_growth.png, flora_day/plant_catalog/fencomb_high_growth.png, flora_day/plant_catalog/fencomb_foliage_growth.png

### `fenfoam` — Fenfoam (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Fenfoam` → **Target Name:** `Fenfoam`
- **Lore Notes:** JSON role: Frothy cream plumes of wet meadow. | JSON description: Interrupted pinnate leaves climb wine-red stems to frothy plumes; the foam holds its shape for weeks and smells sweet enough to gather.
- **Acceptance Criteria:**
  - [ ] Fix: Soften corymb silhouette into billowing asymmetric froth clouds of tiny cream-rose florets on crimson-flushed zig-zag stems with interruptedly pinnate ferny cauline leaves
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** fenfoam_foliage_growth.png, fenfoam_growth.png, fenfoam_high_growth.png, fenfoam_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/fenfoam_growth.png, flora_day/plant_catalog/fenfoam_side_growth.png, flora_day/plant_catalog/fenfoam_high_growth.png, flora_day/plant_catalog/fenfoam_foliage_growth.png

### `fenforge` — Fenforge (`PASS+polish`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Fenforge` → **Target Name:** `Fenforge`
- **Lore Notes:** JSON role: Dark waterside tree that knits the bank. | JSON description: Fissured dark bark leans over the water and cone-catkins hang through winter; its rooting swells the bank where every stream bend needs it.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Add subtle rust-amber lenticel banding on young prop roots
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** fenforge_foliage_growth.png, fenforge_growth.png, fenforge_high_growth.png, fenforge_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/fenforge_growth.png, flora_day/plant_catalog/fenforge_side_growth.png, flora_day/plant_catalog/fenforge_high_growth.png, flora_day/plant_catalog/fenforge_foliage_growth.png

### `fenhook` — Fenhook (`PASS`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Fenhook` → **Target Name:** `Fenhook`
- **Lore Notes:** JSON role: Wet-ground scrambling climber that searches through saturated margins for shrubs and low woody structure. | JSON description: Flexible hooked leaf stalks drag long stems across wet soil, catching low branches and shrub stems before scrambling upward in tangled curtains.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Assessment:** Distinctive pale-jade succulent marsh scrambler armed with dark recurved grapnel hooks.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** fenhook_foliage_growth.png, fenhook_growth.png, fenhook_high_growth.png, fenhook_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/fenhook_growth.png, flora_day/plant_catalog/fenhook_side_growth.png, flora_day/plant_catalog/fenhook_high_growth.png, flora_day/plant_catalog/fenhook_foliage_growth.png

### `floodlace_moss` — Floodlace moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Floodlace moss` → **Target Name:** `Floodlace moss`
- **Lore Notes:** JSON role: Wet-bank moss of saturated soil just above standing water. | JSON description: Loose emerald fans creep along splash zones and saturated banks, tolerating brief flooding but not permanent submergence.
- **Acceptance Criteria:**
  - [ ] Fix: Prostrate, streaming *Fontinalis*/*Plagiomnium* aquatic-margin weft of flattened complanate translucent emerald fronds arranged in overlapping herringbone fans (`Sweep` aligned down-slope as if combed by flowing water)
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** floodlace_moss_growth.png, floodlace_moss_high_growth.png, floodlace_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/floodlace_moss_growth.png, flora_day/plant_catalog/floodlace_moss_side_growth.png, flora_day/plant_catalog/floodlace_moss_high_growth.png

### `frosttussock` — Frosttussock (`PASS` | Systemic: S4)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Frosttussock` → **Target Name:** `Frosttussock`
- **Lore Notes:** JSON role: Tufted dry-ground grasslike plant of open nutrient-poor soil. | JSON description: Fine blue-silver blades arch from dense tussocks, thriving in bright dry gaps where broader leaves wilt.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Hemispherical glaucous ice-blue needle tussock (`Habits.Upright.cs:312–390`) with silver-parchment spikelets.)
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** frosttussock_foliage_growth.png, frosttussock_growth.png, frosttussock_high_growth.png, frosttussock_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/frosttussock_growth.png, flora_day/plant_catalog/frosttussock_side_growth.png, flora_day/plant_catalog/frosttussock_high_growth.png, flora_day/plant_catalog/frosttussock_foliage_growth.png

### `ghostbonnet` — Ghostbonnet (`PASS` | Systemic: S1 | BIOLUMINESCENT)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Ghostbonnet` → **Target Name:** `Ghostbonnet`
- **Lore Notes:** JSON role: Bioluminescent detritus-feeding fungus of damp, shaded litter. | JSON description: An airy troop of attenuated stalks holds thin blue-grey spectral bell membranes with torn veils and exposed luminous gills above shaded litter.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Attenuated spectral blue-grey *Mycena* troop with torn partial veils and eerie nocturnal gill luminescence.)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (4):** ghostbonnet_growth.png, ghostbonnet_high_growth.png, ghostbonnet_side_growth.png, night_baseline/ghostbonnet_night_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/ghostbonnet_growth.png, flora_day/plant_catalog/ghostbonnet_side_growth.png, flora_day/plant_catalog/ghostbonnet_high_growth.png, flora_night/plant_catalog/ghostbonnet_night_growth.png

### `glass_antlers` — Glass Antlers (`PASS` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Glass Antlers` → **Target Name:** `Glass Antlers`
- **Lore Notes:** JSON role: Persistent translucent branching wood fungus. | JSON description: Opaline antler branches emerge from damp deadwood and persist far longer than ordinary mushroom flushes.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Translucent ice-blue gelatinous *Xylaria*/*Calocera* forked antlers (`fungal_material_mode = 2`).)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** glass_antlers_growth.png, glass_antlers_high_growth.png, glass_antlers_side_growth.png, night_baseline/glass_antlers_night_growth.png (non-biolum spot-check)
- **Expected E2E Shots (4):** flora_day/plant_catalog/glass_antlers_growth.png, flora_day/plant_catalog/glass_antlers_side_growth.png, flora_day/plant_catalog/glass_antlers_high_growth.png, flora_night/plant_catalog/glass_antlers_night_growth.png

### `glassfinger` — Glassfinger (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Glassfinger` → **Target Name:** `Glassfinger`
- **Lore Notes:** JSON role: Drought-tolerant succulent groundcover of exposed gravelly soil. | JSON description: Low creeping stems carry translucent angular water-storing leaves that redden at the tips under intense light.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Chubby sea-glass-blue fingers with frosted azure tips (*Haworthia*/*Fenestraria* window feel).)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** glassfinger_foliage_growth.png, glassfinger_growth.png, glassfinger_high_growth.png, glassfinger_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/glassfinger_growth.png, flora_day/plant_catalog/glassfinger_side_growth.png, flora_day/plant_catalog/glassfinger_high_growth.png, flora_day/plant_catalog/glassfinger_foliage_growth.png

### `glasslily` — Glasslily (`TUNE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Glasslily` → **Target Name:** `Glasslily`
- **Lore Notes:** JSON role: Rooted floating-leaf lily of still, sheltered pond water. | JSON description: A knuckled rhizome under still water lifts round pads on long petioles, and a single tall flower holds a cup of cut glass over the surface.
- **Acceptance Criteria:**
  - [ ] Fix: Add a low `2.5 mm` upturned crimson-bronze rim curl (`RimCurl = 0.14` / `CrossCurl = 0.06`) with radial abaxial air-rib veins so pads sit with surface-tension weight on water
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** glasslily_foliage_growth.png, glasslily_growth.png, glasslily_high_growth.png, glasslily_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/glasslily_growth.png, flora_day/plant_catalog/glasslily_side_growth.png, flora_day/plant_catalog/glasslily_high_growth.png, flora_day/plant_catalog/glasslily_foliage_growth.png

### `glassrush` — Glassrush (`TUNE` | Systemic: S4)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Glassrush` → **Target Name:** `Glassrush`
- **Lore Notes:** JSON role: Emergent waterside plant of saturated margins and shallows. | JSON description: Translucent-jointed stems rise in compact fans from mud and very shallow water, trapping humid shade around their bases.
- **Acceptance Criteria:**
  - [ ] Fix: Add glowing backlit **translucent jade-amber pith chambers** banded by dark ring diaphragms (`Transmission = 0.55`) and fuller chestnut-gold lateral glomerule bursts at `t = 0.78`
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** glassrush_foliage_growth.png, glassrush_growth.png, glassrush_high_growth.png, glassrush_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/glassrush_growth.png, flora_day/plant_catalog/glassrush_side_growth.png, flora_day/plant_catalog/glassrush_high_growth.png, flora_day/plant_catalog/glassrush_foliage_growth.png

### `glowbriar` — Glowbriar (`PASS` | BIOLUMINESCENT)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Glowbriar` → **Target Name:** `Glowbriar`
- **Lore Notes:** JSON role: Low bioluminescent shrub of shaded banks and loam. | JSON description: Compact arching blue-green branches carry clusters of cool mint lights beneath the leaves.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Sprawling crooked canes with blue-sage leaves and pendant mint bell-lanterns; balanced night glow.)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (5):** glowbriar_foliage_growth.png, glowbriar_growth.png, glowbriar_high_growth.png, glowbriar_side_growth.png, night_baseline/glowbriar_night_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/glowbriar_growth.png, flora_day/plant_catalog/glowbriar_side_growth.png, flora_day/plant_catalog/glowbriar_high_growth.png, flora_day/plant_catalog/glowbriar_foliage_growth.png, flora_night/plant_catalog/glowbriar_night_growth.png

### `greywatch` — Greywatch (`PASS`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Greywatch` → **Target Name:** `Greywatch`
- **Lore Notes:** JSON role: Blue-green evergreen of dry rock and scree. | JSON description: A short fluted trunk splits into ascending limbs clothed in needle sprays; the berry-cones ripen blue-grey and stay on the wood through winter.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Windswept leaning bole and weeping blue-grey juniper curtains.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** greywatch_foliage_growth.png, greywatch_growth.png, greywatch_high_growth.png, greywatch_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/greywatch_growth.png, flora_day/plant_catalog/greywatch_side_growth.png, flora_day/plant_catalog/greywatch_high_growth.png, flora_day/plant_catalog/greywatch_foliage_growth.png

### `hagshair_lichen` — Hagshair lichen (`REWORK` | Systemic: S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Hagshair lichen` → **Target Name:** `Hagshair lichen`
- **Lore Notes:** JSON role: Hanging fruticose lichen of humid air. | JSON description: Long grey strands hang and curl from old branches, combed by the damp; in dry spells they rattle like straw.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Anchor colony onto an arched **weathered deadwood bark snag (`Tissue.Bark`)** (`y = 0.14..0.22 m`) from which `18–26` **pendulous, dichotomously forked pale grey-sage *Usnea* beard strands** drape downward (`Vec3.Down`) adorned with spoke-ringed discoid apothecia ("old man's beard" eyelash discs)
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** hagshair_lichen_growth.png, hagshair_lichen_high_growth.png, hagshair_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/hagshair_lichen_growth.png, flora_day/plant_catalog/hagshair_lichen_side_growth.png, flora_day/plant_catalog/hagshair_lichen_high_growth.png

### `hallowsting` — Hallowsting (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Hallowsting` → **Target Name:** `Hallowsting`
- **Lore Notes:** JSON role: Serrated coloniser of rich disturbed ground. | JSON description: Tall stalks of opposite serrated leaves cast drooping green tassels; touch one and pale welts rise and burn for an hour.
- **Acceptance Criteria:**
  - [ ] Fix: Add glistening **translucent glass-needle trichome hairs** catching grazing light along stem angles/petioles and pendulous catkins of pale jade-and-violet pearls in upper axils
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** hallowsting_foliage_growth.png, hallowsting_growth.png, hallowsting_high_growth.png, hallowsting_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/hallowsting_growth.png, flora_day/plant_catalog/hallowsting_side_growth.png, flora_day/plant_catalog/hallowsting_high_growth.png, flora_day/plant_catalog/hallowsting_foliage_growth.png

### `heddlelace` — Heddlelace (`FANTASTICAL UPGRADE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Heddlelace` → **Target Name:** `Heddlelace`
- **Lore Notes:** JSON role: White lace umbels on hollow stems. | JSON description: Hollow grooved stems thread up through feathery leaves and open white lace heads; the whole plant nods and rattles in a breeze.
- **Acceptance Criteria:**
  - [ ] Upgrade: Weave the compound umbel rays into a **concave geometric filigree basket ("heddle" loom wheel)** with a single deep ruby-garnet sterile central "weaver's jewel" floret at the hub of each white lace umbel (inspired by wild *Daucus carota*'s dark central floret, amplified into a crisp jewel)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** heddlelace_foliage_growth.png, heddlelace_growth.png, heddlelace_high_growth.png, heddlelace_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/heddlelace_growth.png, flora_day/plant_catalog/heddlelace_side_growth.png, flora_day/plant_catalog/heddlelace_high_growth.png, flora_day/plant_catalog/heddlelace_foliage_growth.png

### `hollowcrown` — Hollowcrown (`TUNE`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Hollowcrown` → **Target Name:** `Hollowcrown`
- **Lore Notes:** JSON role: Veteran shade tree of moist, sheltered ground, hollowed and pollarded. | JSON description: A furrowed, buttressed bole stands open like a door, its dark cavity lined with lit moss, while a few cut-back limbs throw a tight crown of epicormic shoots.
- **Acceptance Criteria:**
  - [ ] Fix: Widen the `HollowWindow` arc on `bole` by `1.65×` (`HollowRimRoll = 1.15f`), add a rolled wound-wood callus lip axis framing the portal, and tuck 8–12 lush emerald-jade moss cushion pads along the interior floor/walls of the hollow
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (5):** hollowcrown_cavity_growth.png, hollowcrown_foliage_growth.png, hollowcrown_growth.png, hollowcrown_high_growth.png, hollowcrown_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/hollowcrown_growth.png, flora_day/plant_catalog/hollowcrown_side_growth.png, flora_day/plant_catalog/hollowcrown_high_growth.png, flora_day/plant_catalog/hollowcrown_foliage_growth.png, flora_day/plant_catalog/hollowcrown_cavity_growth.png

### `hookthicket` — Hookthicket (`PASS+polish`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Hookthicket` → **Target Name:** `Hookthicket`
- **Lore Notes:** JSON role: Interlaced thorn-brake shrub analogue used as a dense visual and movement-looking barrier. | JSON description: Slender hook-spined canes carry dense serrated compound leaves. Mature canes bow back to the soil, rooting at their tips to extend the tangled thicket.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Add sparse clusters of translucent ruby-black aggregate drupelets on mid-cane spurs
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** hookthicket_foliage_growth.png, hookthicket_growth.png, hookthicket_high_growth.png, hookthicket_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/hookthicket_growth.png, flora_day/plant_catalog/hookthicket_side_growth.png, flora_day/plant_catalog/hookthicket_high_growth.png, flora_day/plant_catalog/hookthicket_foliage_growth.png

### `hushclover` — Hushclover (`PASS`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Hushclover` → **Target Name:** `Hushclover`
- **Lore Notes:** JSON role: Shamrock-leaved clumper of acid shade. | JSON description: Three heart-leaves fold at dusk and open again at first light, and the small veined white flowers appear to hover well above the leaves.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Soft velvety 4-lobed clover cushion with muted dusty-rose globose flower heads.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** hushclover_foliage_growth.png, hushclover_growth.png, hushclover_high_growth.png, hushclover_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/hushclover_growth.png, flora_day/plant_catalog/hushclover_side_growth.png, flora_day/plant_catalog/hushclover_high_growth.png, flora_day/plant_catalog/hushclover_foliage_growth.png

### `kinkcane` — Kinkcane (`TUNE`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Kinkcane` → **Target Name:** `Kinkcane`
- **Lore Notes:** JSON role: Tall rhizomatous cane brake that forms dense visual partitions on moist ordinary soil. | JSON description: Thin near-black kink-jointed canes remain bare along their lower four-fifths, while every fifth cane rises perfectly straight into a broad alien palmate leaf rosette.
- **Acceptance Criteria:**
  - [ ] Fix: Increase alternating zig-zag node deflection to `18°–26°` with swollen golden-ivory diaphragm rings and papery rust culm sheaths so the whimsical zig-zag cane geometry reads instantly
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** kinkcane_foliage_growth.png, kinkcane_growth.png, kinkcane_high_growth.png, kinkcane_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/kinkcane_growth.png, flora_day/plant_catalog/kinkcane_side_growth.png, flora_day/plant_catalog/kinkcane_high_growth.png, flora_day/plant_catalog/kinkcane_foliage_growth.png

### `lacemantle` — Lacemantle (`PASS+polish`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Lacemantle` → **Target Name:** `Lacemantle`
- **Lore Notes:** JSON role: Tiered understory woody plant with lacy horizontal branch shelves and substantial filtered light. | JSON description: A straight dark woody trunk carries regularly spaced tiers of branches rotating in 120-degree intervals, curving outward to heavy terminal concentrations of fine lacy foliage with an upright apex spray.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Add `rootFlare` buttress taper (`1.35×` base radius) so the bole doesn't pinch at soil level
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** lacemantle_foliage_growth.png, lacemantle_growth.png, lacemantle_high_growth.png, lacemantle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/lacemantle_growth.png, flora_day/plant_catalog/lacemantle_side_growth.png, flora_day/plant_catalog/lacemantle_high_growth.png, flora_day/plant_catalog/lacemantle_foliage_growth.png

### `lanternbrush` — Lanternbrush (`PASS`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Lanternbrush` → **Target Name:** `Lanternbrush`
- **Lore Notes:** JSON role: Arching wet-margin shrub of bright saturated soil and pond edges. | JSON description: Smooth wine-dark stems bow over wet ground beneath translucent bladderlike seed lanterns and broad blue-green leaves.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Glossy red-backed leaves and glowing translucent amber-orange inflated bladder lanterns.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (5):** lanternbrush_foliage_growth.png, lanternbrush_growth.png, lanternbrush_high_growth.png, lanternbrush_side_growth.png, night_baseline/lanternbrush_night_growth.png (non-biolum spot-check)
- **Expected E2E Shots (5):** flora_day/plant_catalog/lanternbrush_growth.png, flora_day/plant_catalog/lanternbrush_side_growth.png, flora_day/plant_catalog/lanternbrush_high_growth.png, flora_day/plant_catalog/lanternbrush_foliage_growth.png, flora_night/plant_catalog/lanternbrush_night_growth.png

### `lanternsedge` — Lanternsedge (`PASS` | BIOLUMINESCENT)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Lanternsedge` → **Target Name:** `Lanternsedge`
- **Lore Notes:** JSON role: Bioluminescent sedge of saturated margins and very shallow water. | JSON description: Maroon-purple ribbed culms carry clasping compound leaves beneath domed, many-rayed clusters of cool mint seed lanterns on saturated banks.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Graceful arching sedge culms dangling papery translucent celadon-cream 3-angled lanterns (`Habits.Upright.cs:1034–1105`).)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (5):** lanternsedge_foliage_growth.png, lanternsedge_growth.png, lanternsedge_high_growth.png, lanternsedge_side_growth.png, night_baseline:NO NIGHT BASELINE (lanternsedge omitted from verify_final_night)
- **Expected E2E Shots (5):** flora_day/plant_catalog/lanternsedge_growth.png, flora_day/plant_catalog/lanternsedge_side_growth.png, flora_day/plant_catalog/lanternsedge_high_growth.png, flora_day/plant_catalog/lanternsedge_foliage_growth.png, flora_night/plant_catalog/lanternsedge_night_growth.png

### `marrowbloom` — Marrowbloom (`REWORK` | Systemic: S1)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Marrowbloom` → **Target Name:** `Marrowbloom`
- **Lore Notes:** JSON role: Rootless woodland understory flower of deep shade, feeding on leaf litter. | JSON description: A cluster of bone-white stems rises out of the duft and nods over at the top, each carrying a single translucent bell that never opens green. | CRITICAL LORE MANDATE: marrowbloom (chlorophyll-free ghost-pipe) must use warm bone-ivory Tissue.PaleFungal stems/necks (S1), never green Tissue.Green.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Switch `stem` and `neck` to `Tissue.PaleFungal` (updated to warm bone-ivory in `S1`), tint `scaleBract` and `bellShape` to translucent waxy alabaster-pearl (`Transmission = 0.62`, faint bruising violet-rose at bract tips), and deepen the nodding shepherd's-crook `neck` arch
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** marrowbloom_foliage_growth.png, marrowbloom_growth.png, marrowbloom_high_growth.png, marrowbloom_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/marrowbloom_growth.png, flora_day/plant_catalog/marrowbloom_side_growth.png, flora_day/plant_catalog/marrowbloom_high_growth.png, flora_day/plant_catalog/marrowbloom_foliage_growth.png, flora_night/plant_catalog/marrowbloom_night_growth.png

### `marshkettle` — Marshkettle (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Marshkettle` → **Target Name:** `Marshkettle`
- **Lore Notes:** JSON role: Glossy gold cups at the edge of spring pools. | JSON description: Round glossy leaves hold dewdrops like coins and the first gold cups open while there is still ice in the shadows.
- **Acceptance Criteria:**
  - [ ] Fix: Curve hollow succulent stems low over wet mud, deepen `kettleCup` into a **burnished copper-gold kettle goblet** (`RimCurl = -0.25` incurved lip) holding a shimmering nectar-dew disc inside
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** marshkettle_foliage_growth.png, marshkettle_growth.png, marshkettle_high_growth.png, marshkettle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/marshkettle_growth.png, flora_day/plant_catalog/marshkettle_side_growth.png, flora_day/plant_catalog/marshkettle_high_growth.png, flora_day/plant_catalog/marshkettle_foliage_growth.png

### `miremyrtle` — Miremyrtle (`PASS+polish`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Miremyrtle` → **Target Name:** `Miremyrtle`
- **Lore Notes:** JSON role: Aromatic grey shrub of fen and peat. | JSON description: Grey-green leaves crowd slender arching stems and the catkins stand straight up before the leaves; bruised, the whole shrub perfumes the air.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Add subtle waxy resin-dot glints (`cuticle_sheen = 0.42`) on upper leaf surfaces
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** miremyrtle_foliage_growth.png, miremyrtle_growth.png, miremyrtle_high_growth.png, miremyrtle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/miremyrtle_growth.png, flora_day/plant_catalog/miremyrtle_side_growth.png, flora_day/plant_catalog/miremyrtle_high_growth.png, flora_day/plant_catalog/miremyrtle_foliage_growth.png

### `mirepocket` — Mirepocket (`TUNE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Mirepocket` → **Target Name:** `Mirepocket`
- **Lore Notes:** JSON role: Carnivorous floater with pocketed stems. | JSON description: Feathery submerged stems carry little traps, each with a hinged mouth; pale yellow lipped flowers lift clear of the water to be seen.
- **Acceptance Criteria:**
  - [ ] Fix: Make bladders **iridescent translucent pearl-violet suction traps** (`Roughness = 0.12`, `Transmission = 0.72`) with 2 tiny trigger-bristle antennae at each trap mouth, and raise a slender emergent stalk bearing a hooded canary-yellow snapdragon flower!
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mirepocket_foliage_growth.png, mirepocket_growth.png, mirepocket_high_growth.png, mirepocket_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mirepocket_growth.png, flora_day/plant_catalog/mirepocket_side_growth.png, flora_day/plant_catalog/mirepocket_high_growth.png, flora_day/plant_catalog/mirepocket_foliage_growth.png

### `mirespire` — Mirespire (`PASS+polish`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Mirespire` → **Target Name:** `Mirespire`
- **Lore Notes:** JSON role: Sparse evergreen of bog margins. | JSON description: A straight red-barked spire stands over the mire with needle sprays on every limb and cones kept close to the trunk.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Replace smooth oval `ornament` sphere with a tiered scaly ovulate cone (`RadialPitDepth = 0.28`, `LobeCount = 8`) in resinous copper-brown
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mirespire_foliage_growth.png, mirespire_growth.png, mirespire_high_growth.png, mirespire_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mirespire_growth.png, flora_day/plant_catalog/mirespire_side_growth.png, flora_day/plant_catalog/mirespire_high_growth.png, flora_day/plant_catalog/mirespire_foliage_growth.png

### `mirrorleaf` — Mirrorleaf (`PASS`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Mirrorleaf` → **Target Name:** `Mirrorleaf`
- **Lore Notes:** JSON role: Rooted floating-leaf plant of still deeper pond water. | JSON description: Long petioles lift broad metallic-green floating leaves to the surface while pale cup flowers rise just above them.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Floating glossy peltate pads with pale silver radial venation and dainty white surface stars.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mirrorleaf_foliage_growth.png, mirrorleaf_growth.png, mirrorleaf_high_growth.png, mirrorleaf_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mirrorleaf_growth.png, flora_day/plant_catalog/mirrorleaf_side_growth.png, flora_day/plant_catalog/mirrorleaf_high_growth.png, flora_day/plant_catalog/mirrorleaf_foliage_growth.png

### `mirrorstrap_fern` — Mirrorstrap fern (`PASS+polish`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Mirrorstrap fern` → **Target Name:** `Mirrorstrap fern`
- **Lore Notes:** JSON role: Undivided glossy strap fern of shaded crevices. | JSON description: Broad undivided straps grow from cracks, varnished so deeply they mirror the light that reaches them; the dark midrib holds the two halves like a hinge.
- **Acceptance Criteria:**
  - [ ] **Exemplar.** Glossy undivided rippled *Asplenium* bird's-nest rosette (`Roughness = 0.24`); add subtle cinnamon sori stripes on abaxial undersides.
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mirrorstrap_fern_foliage_growth.png, mirrorstrap_fern_growth.png, mirrorstrap_fern_high_growth.png, mirrorstrap_fern_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mirrorstrap_fern_growth.png, flora_day/plant_catalog/mirrorstrap_fern_side_growth.png, flora_day/plant_catalog/mirrorstrap_fern_high_growth.png, flora_day/plant_catalog/mirrorstrap_fern_foliage_growth.png

### `mistviolet` — Mistviolet (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Mistviolet` → **Target Name:** `Mistviolet`
- **Lore Notes:** JSON role: Violet star of spring flushes and wet meadows. | JSON description: Round leaves lie flat under pale violet flowers that nod; whole patches surface for a few spring weeks and vanish beneath the summer growth.
- **Acceptance Criteria:**
  - [ ] Fix: Arch peduncles into a nodding hook at `t = 0.92`, enlarge the lower spurred lip petal with **hand-painted white-and-gold throat nectar lines**, and add pale mist-silver leaf veining
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mistviolet_foliage_growth.png, mistviolet_growth.png, mistviolet_high_growth.png, mistviolet_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mistviolet_growth.png, flora_day/plant_catalog/mistviolet_side_growth.png, flora_day/plant_catalog/mistviolet_high_growth.png, flora_day/plant_catalog/mistviolet_foliage_growth.png

### `moonbark` — Moonbark (`PASS`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Moonbark` → **Target Name:** `Moonbark`
- **Lore Notes:** JSON role: Pale pioneer tree of dry-mesic ground. | JSON description: Peeling white bark keeps a cold radiance even at noon, and the airy crown lets light pour through to the ground beneath.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Sinuous chalk-white peeling multi-stems leaning apart into airy weeping olive crowns; keep as reference benchmark.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (6):** moonbark_base_growth.png, moonbark_foliage_growth.png, moonbark_growth.png, moonbark_high_growth.png, moonbark_junction_growth.png, moonbark_side_growth.png
- **Expected E2E Shots (6):** flora_day/plant_catalog/moonbark_growth.png, flora_day/plant_catalog/moonbark_side_growth.png, flora_day/plant_catalog/moonbark_high_growth.png, flora_day/plant_catalog/moonbark_foliage_growth.png, flora_day/plant_catalog/moonbark_base_growth.png, flora_day/plant_catalog/moonbark_junction_growth.png

### `mooncoin` — Mooncoin (`PASS`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Mooncoin` → **Target Name:** `Mooncoin`
- **Lore Notes:** JSON role: Low dry-ground mat former that tolerates lean sunny soil. | JSON description: Small silver-green round leaves hug the ground on wiry runners, forming thin mats across warm open soil.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Matte farina-frosted silver-sage coin leaves (`FloraSurfaceProfiles.cs:455`) with translucent papery *Lunaria* moon-disc seed pods.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** mooncoin_foliage_growth.png, mooncoin_growth.png, mooncoin_high_growth.png, mooncoin_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/mooncoin_growth.png, flora_day/plant_catalog/mooncoin_side_growth.png, flora_day/plant_catalog/mooncoin_high_growth.png, flora_day/plant_catalog/mooncoin_foliage_growth.png

### `moonfern` — Moonfern (`PASS` | BIOLUMINESCENT)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Moonfern` → **Target Name:** `Moonfern`
- **Lore Notes:** JSON role: Bioluminescent fern for humid, shaded woodland. | JSON description: Two or three large blue-green fronds arch from a sparse crown. Their flat, ruffled blades have tapering Boston-fern-like lobes and pierced openings, carrying sparse cool white-blue lights.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Cool blue-teal fern clumps with gentle nocturnal cyan-jade bioluminescence.)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (5):** moonfern_foliage_growth.png, moonfern_growth.png, moonfern_high_growth.png, moonfern_side_growth.png, night_baseline/moonfern_night_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/moonfern_growth.png, flora_day/plant_catalog/moonfern_side_growth.png, flora_day/plant_catalog/moonfern_high_growth.png, flora_day/plant_catalog/moonfern_foliage_growth.png, flora_night/plant_catalog/moonfern_night_growth.png

### `moonshell_lichen` — Moonshell lichen (`REWORK` | Systemic: S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Moonshell lichen` → **Target Name:** `Moonshell lichen`
- **Lore Notes:** JSON role: Pale foliose lichen of shaded bark. | JSON description: White-blue lobes lift like shell fragments from quiet bark, cool and faintly pearled in low light.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Replace `Shelf` with thin, overlapping **concave shell-ear `Cup`/`Lamina` foliose lobes** (`RimCurl = -0.22`, scalloped chalk-pearl upperside, velvety dark-umber underside, `farina_strength = 0.65`) cupped like miniature oyster shells catching moonlight
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** moonshell_lichen_growth.png, moonshell_lichen_high_growth.png, moonshell_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/moonshell_lichen_growth.png, flora_day/plant_catalog/moonshell_lichen_side_growth.png, flora_day/plant_catalog/moonshell_lichen_high_growth.png

### `nutglade` — Nutglade (`FANTASTICAL UPGRADE`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Nutglade` → **Target Name:** `Nutglade`
- **Lore Notes:** JSON role: Coppice shrub of generous hardwood edges. | JSON description: Round scalloped leaves cast a green shade, golden catkins dangle in rows, and the little bearded nuts come in clusters of three.
- **Acceptance Criteria:**
  - [ ] Upgrade: Add prominent clusters of **3–4 glossy chestnut-amber nuts cradled inside deeply fringed, sea-anemone-like pale chartreuse leafy husks** (`OrganSurfaceForm.Cup`, `LobeCount = 7`, `RimCurl = 0.55`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** nutglade_foliage_growth.png, nutglade_growth.png, nutglade_high_growth.png, nutglade_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/nutglade_growth.png, flora_day/plant_catalog/nutglade_side_growth.png, flora_day/plant_catalog/nutglade_high_growth.png, flora_day/plant_catalog/nutglade_foliage_growth.png

### `paddlerib` — Paddlerib (`FANTASTICAL UPGRADE`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Paddlerib` → **Target Name:** `Paddlerib`
- **Lore Notes:** JSON role: Broad ribbed leaves and whorled airy stems of mud and shallows. | JSON description: Deep-ribbed leaves stand out of the mud on long stalks, and the branching stems open whorl upon whorl of small pale flowers.
- **Acceptance Criteria:**
  - [ ] Upgrade: Emboss prominent **raised ivory-jade parallel keel ribs** along the blade underside and add 2–3 dense upright spikes of periwinkle-blue nectar florets with golden guide-spots
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** paddlerib_foliage_growth.png, paddlerib_growth.png, paddlerib_high_growth.png, paddlerib_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/paddlerib_growth.png, flora_day/plant_catalog/paddlerib_side_growth.png, flora_day/plant_catalog/paddlerib_high_growth.png, flora_day/plant_catalog/paddlerib_foliage_growth.png

### `pearl_cushion_moss` — Pearl cushion moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Pearl-cushion moss` → **Target Name:** `Pearl cushion moss`
- **Lore Notes:** JSON role: Compact mound-forming moss of bright mineral surfaces. | JSON description: Dense blue-green cushions rise into pearl-tipped hummocks where exposed stone stays intermittently damp.
- **Acceptance Criteria:**
  - [ ] Fix: Tightly packed hemispherical *Leucobryum* pincushion domes in frosted celadon-white (`farina_strength = 0.55`) studded with **glistening spherical opalescent-pearl brood gemmae** (`Bartramia` "apple-moss" pearls) on short stalks
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** pearl_cushion_moss_growth.png, pearl_cushion_moss_high_growth.png, pearl_cushion_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/pearl_cushion_moss_growth.png, flora_day/plant_catalog/pearl_cushion_moss_side_growth.png, flora_day/plant_catalog/pearl_cushion_moss_high_growth.png

### `pinequilt_moss` — Pinequilt moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Pinequilt moss` → **Target Name:** `Pinequilt moss`
- **Lore Notes:** JSON role: Tufted acid-litter moss of dry needle-fall shade. | JSON description: Khaki tufts stitch the needle-fall into a loose quilt; beneath it the litter stays dry and slow to rot.
- **Acceptance Criteria:**
  - [ ] Fix: Tiered, stair-step *Hylocomium splendens* ("glittering wood-moss") fronds — each curved red-stemmed annual arch sprouting the next year's delicate bipinnate olive-gold lacy fan horizontally above the last
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** pinequilt_moss_growth.png, pinequilt_moss_high_growth.png, pinequilt_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/pinequilt_moss_growth.png, flora_day/plant_catalog/pinequilt_moss_side_growth.png, flora_day/plant_catalog/pinequilt_moss_high_growth.png

### `pitcher_plant` — Raincup pitcher (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Raincup Pitcher` → **Target Name:** `Raincup pitcher`
- **Lore Notes:** JSON role: Tracked carnivorous bog plant with a small cluster of rain-filled prey pitchers. | JSON description: Each plant carries several swollen upright pitchers with dark rainwater mouths and hooded lids, favoring bright nutrient-poor wet ground.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Sculptural crimson-veined ascidia with peristome collars and arched rain-hoods.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** pitcher_plant_foliage_growth.png, pitcher_plant_growth.png, pitcher_plant_high_growth.png, pitcher_plant_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/pitcher_plant_growth.png, flora_day/plant_catalog/pitcher_plant_side_growth.png, flora_day/plant_catalog/pitcher_plant_high_growth.png, flora_day/plant_catalog/pitcher_plant_foliage_growth.png

### `plumegrass` — Plumegrass (`TUNE` | Systemic: S4)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Plumestep grass` → **Target Name:** `Plumegrass`
- **Lore Notes:** JSON role: Open-ground grass with multiple soft plume tufts arranged down each stalk. | JSON description: Multiple pale straw plume tufts grow at intervals down a single upright stalk, giving this meadow grass a layered, feathery profile.
- **Acceptance Criteria:**
  - [ ] Fix: Stagger azimuth rolls by golden-angle increments (`2.39996 rad`) along `tiers = 9`, taper upper plume widths more acutely, and enable `prismatic_plume = true` pearlescent champagne-gold sheen
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** plumegrass_foliage_growth.png, plumegrass_growth.png, plumegrass_high_growth.png, plumegrass_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/plumegrass_growth.png, flora_day/plant_catalog/plumegrass_side_growth.png, flora_day/plant_catalog/plumegrass_high_growth.png, flora_day/plant_catalog/plumegrass_foliage_growth.png

### `pondstars` — Pondstars (`REWORK`)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Pondstars` → **Target Name:** `Pondstars`
- **Lore Notes:** JSON role: Floating star-rosettes of calm water. | JSON description: Tiny star rosettes drift in loose fleets at the surface and re-form within minutes wherever they are parted.
- **Acceptance Criteria:**
  - [ ] Exact Rebuild: Replace each single `Star` polygon with a **true multi-whorl *Callitriche* water-starwort rosette** of `14–18` tiny individual spatulate/obovate `Lamina` blades (`TipNotchDepth = 0.08`, bright emerald center grading to copper-blushed outer floaters) arranged in a tight Fibonacci spiral floating flat on the meniscus above curved buoyant stems
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** pondstars_foliage_growth.png, pondstars_growth.png, pondstars_high_growth.png, pondstars_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/pondstars_growth.png, flora_day/plant_catalog/pondstars_side_growth.png, flora_day/plant_catalog/pondstars_high_growth.png, flora_day/plant_catalog/pondstars_foliage_growth.png

### `prismstar` — Prismstar (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Prismstar` → **Target Name:** `Prismstar`
- **Lore Notes:** JSON role: Small flowering herb of bright fertile ground. | JSON description: Low star-shaped rosettes throw tiny iridescent blooms above the leaf layer wherever light and nutrients coincide.
- **Acceptance Criteria:**
  - [ ] Fix: Replace `j == 0` `rosetteTierCard` with `glaucousLeaf` so all 7 whorled leaves match cleanly, and give `prismPetal` subtle **mother-of-pearl prismatic thin-film dispersion** (`Roughness = 0.22`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** prismstar_foliage_growth.png, prismstar_growth.png, prismstar_high_growth.png, prismstar_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/prismstar_growth.png, flora_day/plant_catalog/prismstar_side_growth.png, flora_day/plant_catalog/prismstar_high_growth.png, flora_day/plant_catalog/prismstar_foliage_growth.png

### `quillfeather_moss` — Quillfeather moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Quillfeather moss` → **Target Name:** `Quillfeather moss`
- **Lore Notes:** JSON role: Prostrate shade moss whose fronds lie like fallen quills. | JSON description: Feather-flat fronds sweep one way across shaded ground; when dry each tip curls into a tight quill and springs open again after rain.
- **Acceptance Criteria:**
  - [ ] Fix: Crisp regular *Ptilium crista-castrensis* ("knight's plume") ostrich-plume triangles lying flat in overlapping chartreuse-emerald mats with strongly circinate (curled-tip) pinnules
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** quillfeather_moss_growth.png, quillfeather_moss_high_growth.png, quillfeather_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/quillfeather_moss_growth.png, flora_day/plant_catalog/quillfeather_moss_side_growth.png, flora_day/plant_catalog/quillfeather_moss_high_growth.png

### `quillsedge` — Quillsedge (`PASS`)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Quillsedge` → **Target Name:** `Quillsedge`
- **Lore Notes:** JSON role: Arching fine-bladed fountain sedge. | JSON description: Blades fine as quills fan out and fall back as they lengthen, and each spray carries a few small brown spikelets nodding at its tips.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Assessment:** Crisp stiff-angled wetland sedge clump with bristly chestnut star-utricles (`Habits.Upright.cs:725–774`).)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** quillsedge_foliage_growth.png, quillsedge_growth.png, quillsedge_high_growth.png, quillsedge_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/quillsedge_growth.png, flora_day/plant_catalog/quillsedge_side_growth.png, flora_day/plant_catalog/quillsedge_high_growth.png, flora_day/plant_catalog/quillsedge_foliage_growth.png

### `rain_jelly` — Rain Jelly (`PASS`)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Rain Jelly` → **Target Name:** `Rain Jelly`
- **Lore Notes:** JSON role: Moisture-responsive jelly fungus that swells dramatically after rain and shrinks in dry spells. | JSON description: Translucent lobes lie low against rich litter and deadwood, becoming plump glassy cushions when the substrate is wet.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Glossy amber-gold tremelloid brain folds (`fungal_material_mode = 1`) glistening on damp wood.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** rain_jelly_growth.png, rain_jelly_high_growth.png, rain_jelly_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/rain_jelly_growth.png, flora_day/plant_catalog/rain_jelly_side_growth.png, flora_day/plant_catalog/rain_jelly_high_growth.png

### `rainshield` — Rainshield (`PASS+polish`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Rainshield` → **Target Name:** `Rainshield`
- **Lore Notes:** JSON role: Moist-soil broadleaf umbrella colony creating overlapping elevated leaf platforms around stream margins. | JSON description: Many thick separate petioles lift near-orbicular, lightly cupped leaves to unequal heights, layering large round leaf surfaces above a mostly open patch of wet soil.
- **Acceptance Criteria:**
  - [ ] Optional Polish: add tiny beads of caught rainwater in central leaf dimples
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** rainshield_foliage_growth.png, rainshield_growth.png, rainshield_high_growth.png, rainshield_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/rainshield_growth.png, flora_day/plant_catalog/rainshield_side_growth.png, flora_day/plant_catalog/rainshield_high_growth.png, flora_day/plant_catalog/rainshield_foliage_growth.png

### `reekhorn` — Reekhorn (`PASS` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Reekhorn` → **Target Name:** `Reekhorn`
- **Lore Notes:** JSON role: Tall carrion-scented spike of wet litter. | JSON description: A cream horn crowned in glistening dark jelly and hung with a tattered lace skirt; its reek draws flies from across the island.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Sculptural *Phallus indusiatus* stinkhorn with a perforated coral-ivory indusium lace skirt (`Plate A`).)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** reekhorn_growth.png, reekhorn_high_growth.png, reekhorn_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/reekhorn_growth.png, flora_day/plant_catalog/reekhorn_side_growth.png, flora_day/plant_catalog/reekhorn_high_growth.png

### `ringreed` — Ringreed (`TUNE` | Systemic: S4)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Ringreed` → **Target Name:** `Ringreed`
- **Lore Notes:** JSON role: Jointed rhizomatous wet-margin herb filling the horsetail-like structural niche. | JSON description: Unbranched scouring-rush rods rise in loose clumps, their hollow ribbed internodes divided by pale ash sheaths crowned with black rings and fine dark teeth; alternate rods end in a rounded spore cone or a smooth dark tip.
- **Acceptance Criteria:**
  - [ ] Fix: Replace wide `TussockWedgeCard` whorls with true whorls of `10–14` hair-fine, jointed 3D needle branchlets (`Lamina` `halfW = 0.0025`) arching upward like delicate green chandeliers around pale-ivory fertile strobilus shoots
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** ringreed_foliage_growth.png, ringreed_growth.png, ringreed_high_growth.png, ringreed_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/ringreed_growth.png, flora_day/plant_catalog/ringreed_side_growth.png, flora_day/plant_catalog/ringreed_high_growth.png, flora_day/plant_catalog/ringreed_foliage_growth.png

### `ruffle_lichen` — Ruffle lichen (`TUNE` | Systemic: S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Ruffle lichen` → **Target Name:** `Ruffle lichen`
- **Lore Notes:** JSON role: Leafy lichen of weathered bark, rock and older surfaces. | JSON description: Broad grey-green lobes lift from the substrate in wrinkled ruffles, favoring stable surfaces already softened by microbial growth.
- **Acceptance Criteria:**
  - [ ] Fix: Darken deep thallus crevices (`colony_relief = 0.55`), brighten powdery white sorediate ruffled margins, and add 3–5 chestnut saucer apothecia near the center
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** ruffle_lichen_growth.png, ruffle_lichen_high_growth.png, ruffle_lichen_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/ruffle_lichen_growth.png, flora_day/plant_catalog/ruffle_lichen_side_growth.png, flora_day/plant_catalog/ruffle_lichen_high_growth.png

### `rustbellow_moss` — Rustbellow moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Rustbellow moss` → **Target Name:** `Rustbellow moss`
- **Lore Notes:** JSON role: Acid-hummock moss of saturated peat. | JSON description: Rust-red and green mounds stand above the water film, and the hollow mat breathes water in and out with the water table.
- **Acceptance Criteria:**
  - [ ] Fix: Copper-russet and deep bronze *Buxbaumia*-inspired bog cushion carrying whimsical **asymmetrical, flattened copper-bellows spore capsules** (tilted teardrop "elf-shoes" that puff spores when raindrops hit their flat upper drum!)
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** rustbellow_moss_growth.png, rustbellow_moss_high_growth.png, rustbellow_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/rustbellow_moss_growth.png, flora_day/plant_catalog/rustbellow_moss_side_growth.png, flora_day/plant_catalog/rustbellow_moss_high_growth.png

### `sceptrefern` — Sceptrefern (`FANTASTICAL UPGRADE`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Sceptrefern` → **Target Name:** `Sceptrefern`
- **Lore Notes:** JSON role: Tall separated-pinnae crown of wet woodland. | JSON description: Widely spaced pinnae stand along each stem like the teeth of a sceptre, and the fronds hold themselves up long after rain.
- **Acceptance Criteria:**
  - [ ] Upgrade: Add **3–5 tall central fertile "sceptre" fronds** whose upper halves transform into dense, cinnamon-gold beaded sporangia panicles (`Revolved`/`ClusterHeadCard` golden-amber bead clusters) rising proudly out of the sterile green shuttlecock, plus coiled emerald fiddlehead crosiers at the heart
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** sceptrefern_foliage_growth.png, sceptrefern_growth.png, sceptrefern_high_growth.png, sceptrefern_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/sceptrefern_growth.png, flora_day/plant_catalog/sceptrefern_side_growth.png, flora_day/plant_catalog/sceptrefern_high_growth.png, flora_day/plant_catalog/sceptrefern_foliage_growth.png

### `shadebell` — Shadebell (`PASS`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Shadebell` → **Target Name:** `Shadebell`
- **Lore Notes:** JSON role: Broad-leaved understory shrub that is favored beneath partial woody canopy. | JSON description: Forked understory canes carry broad, rounded, dark waxy leaves held in horizontal rhubarb-like tiers, with dense clusters of pale hanging bells beneath the canopy.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Horizontal layered understory boughs hung with rows of creamy-pink bells underneath.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** shadebell_foliage_growth.png, shadebell_growth.png, shadebell_high_growth.png, shadebell_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/shadebell_growth.png, flora_day/plant_catalog/shadebell_side_growth.png, flora_day/plant_catalog/shadebell_high_growth.png, flora_day/plant_catalog/shadebell_foliage_growth.png

### `shadewrap` — Shadewrap (`FANTASTICAL UPGRADE`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Shadewrap` → **Target Name:** `Shadewrap`
- **Lore Notes:** JSON role: Deep-shade climber clothing trunks and stone. | JSON description: Lobed dark leaves wrap trunks in overlapping ranks, held by roots fine as mist along the stem; whole trunks go green with it.
- **Acceptance Criteria:**
  - [ ] Upgrade: Add **fenestrated key-hole / crescent window slits** (`LobeDepth` / alpha mask) in mature leaves plus pendant **dusky-plum hooded spathe lanterns** cradling a pale ivory spadix
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** shadewrap_foliage_growth.png, shadewrap_growth.png, shadewrap_high_growth.png, shadewrap_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/shadewrap_growth.png, flora_day/plant_catalog/shadewrap_side_growth.png, flora_day/plant_catalog/shadewrap_high_growth.png, flora_day/plant_catalog/shadewrap_foliage_growth.png

### `shiverleaf` — Shiverleaf (`PASS+polish`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Shiverleaf` → **Target Name:** `Shiverleaf`
- **Lore Notes:** JSON role: Pale-barked clonal pioneer of moist ground. | JSON description: Round leaves hang on flattened stalks and never settle, so the whole crown trembles in air that nothing else feels.
- **Acceptance Criteria:**
  - [ ] Optional Polish: Boost pale silver abaxial leaf contrast (`FloraSurfaceProfiles.cs:539`) so micro-breeze flutter flashes silver-and-sage
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (6):** shiverleaf_base_growth.png, shiverleaf_foliage_growth.png, shiverleaf_growth.png, shiverleaf_high_growth.png, shiverleaf_junction_growth.png, shiverleaf_side_growth.png
- **Expected E2E Shots (6):** flora_day/plant_catalog/shiverleaf_growth.png, flora_day/plant_catalog/shiverleaf_side_growth.png, flora_day/plant_catalog/shiverleaf_high_growth.png, flora_day/plant_catalog/shiverleaf_foliage_growth.png, flora_day/plant_catalog/shiverleaf_base_growth.png, flora_day/plant_catalog/shiverleaf_junction_growth.png

### `silkgleam_moss` — Silkgleam moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Silkgleam moss` → **Target Name:** `Silkgleam moss`
- **Lore Notes:** JSON role: Sunlit bank moss with a silken sheen. | JSON description: Golden-green mats on open banks catch the light like combed silk, brightest where the sun lingers longest.
- **Acceptance Criteria:**
  - [ ] Fix: Flowing combed-silk *Dicranella*/*Homalothecium* locks all swept in sinuous parallel waves with strong anisotropic golden-chartreuse grazing sheen
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** silkgleam_moss_growth.png, silkgleam_moss_high_growth.png, silkgleam_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/silkgleam_moss_growth.png, flora_day/plant_catalog/silkgleam_moss_side_growth.png, flora_day/plant_catalog/silkgleam_moss_high_growth.png

### `siltstars` — Siltstars (`PASS` | BIOLUMINESCENT)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Siltstars` → **Target Name:** `Siltstars`
- **Lore Notes:** JSON role: Fully aquatic, bottom-anchored luminous low carpet that spreads over submerged soil. | JSON description: Tiny blue-green rosettes form a close ground-hugging carpet on pond floors at any water depth.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Submerged teal-glaucous *Littorella* turf rosettes spreading by visible runners (`Habits.Low.cs:826–836`).)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (5):** siltstars_foliage_growth.png, siltstars_growth.png, siltstars_high_growth.png, siltstars_side_growth.png, night_baseline:NO NIGHT BASELINE (siltstars omitted from verify_final_night)
- **Expected E2E Shots (5):** flora_day/plant_catalog/siltstars_growth.png, flora_day/plant_catalog/siltstars_side_growth.png, flora_day/plant_catalog/siltstars_high_growth.png, flora_day/plant_catalog/siltstars_foliage_growth.png, flora_night/plant_catalog/siltstars_night_growth.png

### `silverfelt` — Silverfelt (`TUNE`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Silverfelt` → **Target Name:** `Silverfelt`
- **Lore Notes:** JSON role: Silver-downy tundra shrub. | JSON description: Felted silver leaves catch the low light and furry catkins stand out early; the whole shrub looks dusted with frost long before there is any.
- **Acceptance Criteria:**
  - [ ] Fix: Add `farina_strength = 0.65` velvet grazing rim-light, increase `CrossCurl = 0.14` cupping, and add tiny pale-gold felted flower-bud pom-poms at shoot apices
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** silverfelt_foliage_growth.png, silverfelt_growth.png, silverfelt_high_growth.png, silverfelt_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/silverfelt_growth.png, flora_day/plant_catalog/silverfelt_side_growth.png, flora_day/plant_catalog/silverfelt_high_growth.png, flora_day/plant_catalog/silverfelt_foliage_growth.png

### `silverweed` — Silverweed (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Silverweed` → **Target Name:** `Silverweed`
- **Lore Notes:** JSON role: Submerged meadow plant of flowing, well-oxygenated water. | JSON description: A creeping stolon on the bed throws up jointed stems that carry whorls of narrow ribbon leaves fringed with fine silver threads.
- **Acceptance Criteria:**
  - [ ] Fix: Spread fronds along creeping red-silk stolons with 5-petalled butter-yellow saucer blooms at stolon nodes and boost silver sericeous hair sheen (`farina_strength = 0.45`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** silverweed_foliage_growth.png, silverweed_growth.png, silverweed_high_growth.png, silverweed_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/silverweed_growth.png, flora_day/plant_catalog/silverweed_side_growth.png, flora_day/plant_catalog/silverweed_high_growth.png, flora_day/plant_catalog/silverweed_foliage_growth.png

### `slickmantle` — Slickmantle (`REWORK` | Systemic: S2,S3)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Slickmantle` → **Target Name:** `Slickmantle`
- **Lore Notes:** JSON role: Thallose mat of dripping rock and bark. | JSON description: Flat olive tongues keep their stone perpetually glossy, even in drought, as if the rock sweated under them.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Switch to thin dichotomous **Y-forked strap thalli (`Lamina`, `TipNotchDepth = 0.22`, `CrossCurl = -0.06`, `moss_material_mode = 1` wet film)** hugging rock, dotted with tiny **chalice-shaped jade gemmae cups** (`OrganSurfaceForm.Cup`, `r = 3 mm`) holding emerald lens-gemmae and miniature umbrella archegoniophores!
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** slickmantle_growth.png, slickmantle_high_growth.png, slickmantle_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/slickmantle_growth.png, flora_day/plant_catalog/slickmantle_side_growth.png, flora_day/plant_catalog/slickmantle_high_growth.png

### `snaptrap` — Latchjaw (`REWORK`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Latchjaw` → **Target Name:** `Latchjaw`
- **Lore Notes:** JSON role: Small tracked carnivorous snap-trap analogue of open wet acidic ground. | JSON description: A thick tapering column is studded with staggered pairs of red toothed traps, each pair seated on a short arm like a Brussels sprout, and closes in a scalloped trumpet funnel. | CRITICAL LORE MANDATE: snaptrap.json ('Latchjaw') requires thick tapering column studded with staggered pairs of red toothed traps on short arms, closing in a scalloped trumpet funnel.
- **Acceptance Criteria:**
  - [ ] Exact Rebuild: (1) Sweep a thick fleshy central `AddAxis` column (`R0 = r * 0.16` tapering to `R1 = r * 0.055`, height `h * 0.82`, `AxisWaist = -0.12`, waxy olive-chartreuse). (2) Along `t = 0.14..0.84` in golden-angle phyllotaxis (`10–14` nodes), attach short stout lateral arms (`len = r * 0.14`) each bearing **a pair of hinged concave crimson-lined `Cup`/`Lamina` jaw valves** (`CrossCurl = 0.42`, `ColorAdaxial = Srgb(.74,.11,.14)`, `ColorAbaxial = Srgb(.24,.46,.16)`) fringed with 7–9 explicit tiny pale-ivory marginal `AddAxis` cilia teeth per valve! (3) Crown the column apex (`t = 1.0`) with an upright **scalloped crimson-flushed `Cup` trumpet funnel** (`LobeCount = 6`, `RimCurl = 0.38`, glistening nectar rim `Roughness = 0.14`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** snaptrap_foliage_growth.png, snaptrap_growth.png, snaptrap_high_growth.png, snaptrap_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/snaptrap_growth.png, flora_day/plant_catalog/snaptrap_side_growth.png, flora_day/plant_catalog/snaptrap_high_growth.png, flora_day/plant_catalog/snaptrap_foliage_growth.png, flora_night/plant_catalog/snaptrap_night_growth.png

### `sootband` — Sootband (`REWORK`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Sootband` → **Target Name:** `Sootband`
- **Lore Notes:** JSON role: Unbranched evergreen jointed rush of damp banks and shallow margins. | JSON description: Soot-green shafts stand in dense clumps, ringed black at every joint and ribbed from base to crown; each fertile stem ends in a blunt pale cone that stays long after the rest of the mire has gone. | CRITICAL LORE MANDATE: sootband must have NO branchlets at all; 6-12 unbranched ribbed Equisetum shafts with coal-black/ash-white toothed nodal sheaths.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Delete `brushCard` (`:324–327`) and the `collarTs` branchlet loop (`:346–357`)
  - [ ] Exact Fix: increase unbranched shaft count from `7` to `12` (`sterile = 12`) in clustered vertical organ-pipe ranks
  - [ ] Exact Fix: sharpen the crisp **charcoal-black & ash-white double-ringed toothed nodal collars** (`soot` + narrow white tooth margin)
  - [ ] Exact Fix: and top 4 shafts with pointed bronze-black hexagonal spore cones
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** sootband_foliage_growth.png, sootband_growth.png, sootband_high_growth.png, sootband_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/sootband_growth.png, flora_day/plant_catalog/sootband_side_growth.png, flora_day/plant_catalog/sootband_high_growth.png, flora_day/plant_catalog/sootband_foliage_growth.png

### `spiralvine` — Spiralvine (`FANTASTICAL UPGRADE`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Spiralvine` → **Target Name:** `Spiralvine`
- **Lore Notes:** JSON role: Fast sun-seeking twiner that searches widely for tall structure before racing upward. | JSON description: A corded stem advances over open ground in broad searching arcs; after contact it coils around woody supports and throws narrow leaves into the brightest canopy.
- **Acceptance Criteria:**
  - [ ] Upgrade: Add true **helical watch-spring tendrils** (`3–4` turns of thin copper-green `AddAxis` spirals) at alternate nodes and **iridescent turquoise-throated pinwheel buds**
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** spiralvine_foliage_growth.png, spiralvine_growth.png, spiralvine_high_growth.png, spiralvine_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/spiralvine_growth.png, flora_day/plant_catalog/spiralvine_side_growth.png, flora_day/plant_catalog/spiralvine_high_growth.png, flora_day/plant_catalog/spiralvine_foliage_growth.png

### `splitcrown` — Splitcrown (`PASS`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Splitcrown` → **Target Name:** `Splitcrown`
- **Lore Notes:** JSON role: Forked miniature woodland tree carrying separated compound-leaf crowns above an open, traversable basal space. | JSON description: Two or three slender forked trunks rise into asymmetric clusters of fine compound leaves. Unequal outward branches produce small overlapping forest ceilings without closing the understory into a wall.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Low 3-way fluted trunk fork lifting wide flat-topped compound umbrella ceilings; keep as reference benchmark.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** splitcrown_foliage_growth.png, splitcrown_growth.png, splitcrown_high_growth.png, splitcrown_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/splitcrown_growth.png, flora_day/plant_catalog/splitcrown_side_growth.png, flora_day/plant_catalog/splitcrown_high_growth.png, flora_day/plant_catalog/splitcrown_foliage_growth.png

### `starbulb` — Starbulb (`PASS`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Starbulb` → **Target Name:** `Starbulb`
- **Lore Notes:** JSON role: Bulb plant of dry open ground, flowering on a leafless scape. | JSON description: A gold-papery bulb half buried in grit throws a rosette of glaucous strap leaves and a bare stalk crowned by a globe of pale blue stars.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Graceful arching *Allium* strap rosette raising a spherical umbel of 12 lilac-and-silver 6-pointed star florets (`Habits.Low.cs:518–543`).)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** starbulb_foliage_growth.png, starbulb_growth.png, starbulb_high_growth.png, starbulb_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/starbulb_growth.png, flora_day/plant_catalog/starbulb_side_growth.png, flora_day/plant_catalog/starbulb_high_growth.png, flora_day/plant_catalog/starbulb_foliage_growth.png

### `starmoss` — Starmoss (`PASS+polish` | Systemic: S2 | BIOLUMINESCENT)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Starmoss` → **Target Name:** `Starmoss`
- **Lore Notes:** JSON role: Bioluminescent low moss cushion for cool, moist ground. | JSON description: Dense emerald cushions hold tiny green points of light close to the soil.
- **Acceptance Criteria:**
  - [ ] **Exemplar.** Crisp 5-pointed star gametophyte rosettes with balanced night bioluminescence (`verify_final_night`); apply gentle `S2` base-disc softening while keeping upper star shoots intact.
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (4):** starmoss_growth.png, starmoss_high_growth.png, starmoss_side_growth.png, night_baseline:NO NIGHT BASELINE (starmoss omitted from verify_final_night)
- **Expected E2E Shots (4):** flora_day/plant_catalog/starmoss_growth.png, flora_day/plant_catalog/starmoss_side_growth.png, flora_day/plant_catalog/starmoss_high_growth.png, flora_night/plant_catalog/starmoss_night_growth.png

### `starsplit` — Starsplit (`REWORK` | Systemic: S1)
- **Section:** 3.9 Fungi & Slime Molds (13 Species) | **JSON/Catalog Name:** `Starsplit` → **Target Name:** `Starsplit`
- **Lore Notes:** JSON role: Star-crowned puffball of open soil. | JSON description: The outer skin splits into thick tan rays that lie flat on the ground while the pale heart swells and puffs above them.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Split exoperidium into **6–8 thick recurved fleshy tan star-rays** (`OrganSurfaceForm.Star` / radial arched `SucculentBlade` lobes, `MidribCurl = 0.55` arched downward onto soil) lifting a **plump, exposed papery-ash endoperidium puff-sac** (`h * 0.95`) crowned by a fringed conical peristome mouth (`ostiole`)
  - [ ] S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** starsplit_growth.png, starsplit_high_growth.png, starsplit_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/starsplit_growth.png, flora_day/plant_catalog/starsplit_side_growth.png, flora_day/plant_catalog/starsplit_high_growth.png

### `starveil` — Starveil (`REWORK`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Starveil` → **Target Name:** `Starveil`
- **Lore Notes:** JSON role: White-starred spring ephemeral of deep shade. | JSON description: Palmate leaves unfold under the first warm days and hold up a veil of white stars; the whole colony retreats to root before the canopy closes.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Anchor `P0` of every palmate lobe/card directly onto `b[petiole].P1` (`b[leaf].P0 = b[petiole].P1 - petioleTan * 0.004`), curve petioles out of a single-point star burst into an asymmetric woodland clump, and crown with airy sprays of 5-pointed starry white-and-lilac mist-blossoms
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** starveil_foliage_growth.png, starveil_growth.png, starveil_high_growth.png, starveil_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/starveil_growth.png, flora_day/plant_catalog/starveil_side_growth.png, flora_day/plant_catalog/starveil_high_growth.png, flora_day/plant_catalog/starveil_foliage_growth.png

### `stoneknot_moss` — Stoneknot moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Stoneknot moss` → **Target Name:** `Stoneknot moss`
- **Lore Notes:** JSON role: Drought-hardened pincushion of bare stone. | JSON description: Charcoal-green cushions draw tight against scree and boulders; each knot shrinks to a bead in drought and swells again with the first damp.
- **Acceptance Criteria:**
  - [ ] Fix: Hoary rock-hugging *Grimmia*/*Racomitrium* dark olive-charcoal cushions frosted with **silvery-white hyaline hair-points** at every leaf tip, looking like miniature silver cobwebs spun over granite knots
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** stoneknot_moss_growth.png, stoneknot_moss_high_growth.png, stoneknot_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/stoneknot_moss_growth.png, flora_day/plant_catalog/stoneknot_moss_side_growth.png, flora_day/plant_catalog/stoneknot_moss_high_growth.png

### `streamribbon` — Streamribbon (`TUNE` | Systemic: S4)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Streamribbon` → **Target Name:** `Streamribbon`
- **Lore Notes:** JSON role: Long translucent ribbon-grass of deep channels and submerged pools. | JSON description: Flexible tape-like blades rise from deep silt and gravel beds, undulating in currents and sheltering aquatic swimmers.
- **Acceptance Criteria:**
  - [ ] Fix: Vary ribbon lengths wider (`0.45–1.45×`), soften basal sheath cluster, and add 2–3 hair-thin spiral white flower peduncles reaching toward the water surface
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** streamribbon_foliage_growth.png, streamribbon_growth.png, streamribbon_high_growth.png, streamribbon_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/streamribbon_growth.png, flora_day/plant_catalog/streamribbon_side_growth.png, flora_day/plant_catalog/streamribbon_high_growth.png, flora_day/plant_catalog/streamribbon_foliage_growth.png

### `sunscald_lichen` — Sunscald lichen (`REWORK` | Systemic: S3)
- **Section:** 3.11 Lichens (7 Species) | **JSON/Catalog Name:** `Sunscald lichen` → **Target Name:** `Sunscald lichen`
- **Lore Notes:** JSON role: Radiant crust of sun-baked stone. | JSON description: A flat mustard-orange sunburst spreads over bare rock, warm to the touch even after dusk.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Recolor the central areolate crust to **weathered burnt-sienna & saffron-ochre (`Srgb(.62,.34,.11)`)** packed with tiny deep-orange jam-tart apothecia discs (`Cup`, `Srgb(.86,.38,.06)`), radiating into narrow pleated sunburst marginal lobes (`Srgb(.92,.58,.12)`)
  - [ ] S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** sunscald_lichen_growth.png, sunscald_lichen_high_growth.png, sunscald_lichen_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/sunscald_lichen_growth.png, flora_day/plant_catalog/sunscald_lichen_side_growth.png, flora_day/plant_catalog/sunscald_lichen_high_growth.png, flora_night/plant_catalog/sunscald_lichen_night_growth.png

### `sunstone_rosette` — Sunstone rosette (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Sunstone rosette` → **Target Name:** `Sunstone rosette`
- **Lore Notes:** JSON role: Compact succulent of dry bright mineral-rich ground. | JSON description: Tight bronze-green rosettes store water in thick triangular leaves and persist on exposed hot ground.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Powdery blue-grey succulent colony with coral-blushed margins and fleshy bracted flower stalk.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** sunstone_rosette_foliage_growth.png, sunstone_rosette_growth.png, sunstone_rosette_high_growth.png, sunstone_rosette_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/sunstone_rosette_growth.png, flora_day/plant_catalog/sunstone_rosette_side_growth.png, flora_day/plant_catalog/sunstone_rosette_high_growth.png, flora_day/plant_catalog/sunstone_rosette_foliage_growth.png

### `swanfrond` — Swanfrond (`FANTASTICAL UPGRADE`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Swanfrond` → **Target Name:** `Swanfrond`
- **Lore Notes:** JSON role: Soft bipinnate shuttlecock of rich moist shade. | JSON description: Pale-green fronds arch out in layered feathers, the youngest standing coiled with their frondlings tucked under them.
- **Acceptance Criteria:**
  - [ ] Upgrade: Curve each frond's apical third into a **graceful S-necked "swan-head" arch** (`MidribCurl` + terminal curved `AddAxis` crozier tip) and clothe the stipe bases in **silky silver-white chaffy ramenta scales** that catch rim light
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** swanfrond_foliage_growth.png, swanfrond_growth.png, swanfrond_high_growth.png, swanfrond_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/swanfrond_growth.png, flora_day/plant_catalog/swanfrond_side_growth.png, flora_day/plant_catalog/swanfrond_high_growth.png, flora_day/plant_catalog/swanfrond_foliage_growth.png

### `tankbloom` — Tankbloom (`PASS`)
- **Section:** 3.4 Succulents & Carnivores (9 Species) | **JSON/Catalog Name:** `Tankbloom` → **Target Name:** `Tankbloom`
- **Lore Notes:** JSON role: Tank-forming rosette of humid, bright ground. | JSON description: A wide rosette of strap leaves sweeps down to the soil and folds inward into a cupped tank that holds a mirror of still water under a scarlet spike of bracts.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Overlapping thick 3D channelled bromeliad tank leaves around a scarlet-and-violet bract spike.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** tankbloom_foliage_growth.png, tankbloom_growth.png, tankbloom_high_growth.png, tankbloom_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/tankbloom_growth.png, flora_day/plant_catalog/tankbloom_side_growth.png, flora_day/plant_catalog/tankbloom_high_growth.png, flora_day/plant_catalog/tankbloom_foliage_growth.png

### `thornmantle` — Thornmantle (`TUNE`)
- **Section:** 3.2 Shrubs & Cane Brakes (12 Species) | **JSON/Catalog Name:** `Thornmantle` → **Target Name:** `Thornmantle`
- **Lore Notes:** JSON role: Thorny thicket shrub with white blossom and crimson haws. | JSON description: Twigs are armed at every joint, and the thicket blossoms white for a fortnight before the crimson haws set it alight in autumn.
- **Acceptance Criteria:**
  - [ ] Fix: Add long (`3.5–5 cm`) **ivory-tipped mahogany stag-thorns** along outer branches, clusters of 5-petalled cream blossoms, and bright coral-crimson lantern haws
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** thornmantle_foliage_growth.png, thornmantle_growth.png, thornmantle_high_growth.png, thornmantle_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/thornmantle_growth.png, flora_day/plant_catalog/thornmantle_side_growth.png, flora_day/plant_catalog/thornmantle_high_growth.png, flora_day/plant_catalog/thornmantle_foliage_growth.png

### `tidebell` — Tidebell (`PASS` | BIOLUMINESCENT)
- **Section:** 3.5 Aquatic & Margin Plants (16 Species) | **JSON/Catalog Name:** `Tidebell` → **Target Name:** `Tidebell`
- **Lore Notes:** JSON role: Bioluminescent emergent herb of shallow pond shelves. | JSON description: Paired waxy leaves and warm bell-shaped blooms rise just above the waterline.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Fleshy sea-jade coastal rosettes hanging glowing aquamarine-bell blossoms (`Plate A`).)
  - [ ] Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)
- **Baseline Shots (5):** tidebell_foliage_growth.png, tidebell_growth.png, tidebell_high_growth.png, tidebell_side_growth.png, night_baseline/tidebell_night_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/tidebell_growth.png, flora_day/plant_catalog/tidebell_side_growth.png, flora_day/plant_catalog/tidebell_high_growth.png, flora_day/plant_catalog/tidebell_foliage_growth.png, flora_night/plant_catalog/tidebell_night_growth.png

### `trifold` — Trifold (`TUNE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Trifold` → **Target Name:** `Trifold`
- **Lore Notes:** JSON role: Moderate dry-ground nitrogen-efficient meadow groundcover. | JSON description: Three-lobed leaves spread in loose patches through moderately dry open soil and recover quickly after disturbance.
- **Acceptance Criteria:**
  - [ ] Fix: Give `trifold` true **deeply notched folded heart-leaflets** (`TipNotchDepth = 0.28`, `CrossCurl = 0.32` sleep-fold crease) and dainty translucent rose-veined porcelain bells
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** trifold_foliage_growth.png, trifold_growth.png, trifold_high_growth.png, trifold_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/trifold_growth.png, flora_day/plant_catalog/trifold_side_growth.png, flora_day/plant_catalog/trifold_high_growth.png, flora_day/plant_catalog/trifold_foliage_growth.png

### `trumpetbind` — Trumpetbind (`FANTASTICAL UPGRADE`)
- **Section:** 3.3 Climbers & Scramblers (6 Species) | **JSON/Catalog Name:** `Trumpetbind` → **Target Name:** `Trumpetbind`
- **Lore Notes:** JSON role: Wood-edge twiner with tubular flowers. | JSON description: Opposite oval leaves march up the stem, and at each pair hangs a small cream-pink trumpet that keeps its scent until evening.
- **Acceptance Criteria:**
  - [ ] Upgrade: Reshape corollas into **spirally twisted, 5-tailed star-trumpets** (`Twist = 0.85`, pale nectar-gold throat star) with inflated papery lantern calyces
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** trumpetbind_foliage_growth.png, trumpetbind_growth.png, trumpetbind_high_growth.png, trumpetbind_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/trumpetbind_growth.png, flora_day/plant_catalog/trumpetbind_side_growth.png, flora_day/plant_catalog/trumpetbind_high_growth.png, flora_day/plant_catalog/trumpetbind_foliage_growth.png

### `vaultfern` — Vaultfern (`PASS`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Vaultfern` → **Target Name:** `Vaultfern`
- **Lore Notes:** JSON role: Short trunked tree-fern analogue bearing arching fronds as a humid elevated microcanopy. | JSON description: A fibrous upright stipe supports an uneven fountain of many finely divided fronds. The lower trunk remains exposed while the arching pinnae interlock overhead.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Stout fibrous tree-fern trunk supporting a majestic spreading parasol of arching pinnate fronds.)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** vaultfern_foliage_growth.png, vaultfern_growth.png, vaultfern_high_growth.png, vaultfern_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/vaultfern_growth.png, flora_day/plant_catalog/vaultfern_side_growth.png, flora_day/plant_catalog/vaultfern_high_growth.png, flora_day/plant_catalog/vaultfern_foliage_growth.png

### `veilblade` — Veilblade (`REWORK` | Systemic: S4)
- **Section:** 3.7 Graminoids — Grasses, Sedges & Curtain Reeds (8 Species) | **JSON/Catalog Name:** `Veilblade` → **Target Name:** `Veilblade`
- **Lore Notes:** JSON role: Tall wet-ground ribbon plant that closes into a soft visual curtain. | JSON description: Long flexible blades rise from saturated soil and bow together into dense green curtains with a few wiry fertile stalks above them.
- **Acceptance Criteria:**
  - [ ] Exact Fix: Remove `"veilblade"` from `single_leaf_sheets` in FloraSurfaceProfiles.cs
  - [ ] Exact Fix: change `curtainBlade` sRGB from yellow `(.52,.62,.30)` to deep emerald-jade `(.18,.45,.22)`, widen blades slightly (`r * 0.018..0.026`), launch at steeper fountain angles (`Vec3.Up * 1.35 + d * 0.55`, `MidribCurl = 0.72f`, length `h * 0.78..1.02`), and lift the 4 fertile wiry seed culms to `h * 1.18..1.35` so `Sheet21GeometrySelfTest` (`heads.Min(P0.Y) > blades.Max(P1.Y)`) passes cleanly
  - [ ] S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** veilblade_foliage_growth.png, veilblade_growth.png, veilblade_high_growth.png, veilblade_side_growth.png
- **Expected E2E Shots (5):** flora_day/plant_catalog/veilblade_growth.png, flora_day/plant_catalog/veilblade_side_growth.png, flora_day/plant_catalog/veilblade_high_growth.png, flora_day/plant_catalog/veilblade_foliage_growth.png, flora_night/plant_catalog/veilblade_night_growth.png

### `veilfern` — Veilfern (`PASS`)
- **Section:** 3.6 Ferns & Horsetail Allies (9 Species) | **JSON/Catalog Name:** `Veilfern` → **Target Name:** `Veilfern`
- **Lore Notes:** JSON role: Shade-tolerant fernlike understory plant of moist soil. | JSON description: Arching divided fronds form a thin green veil in cool humid pockets and beneath partial cover.
- **Acceptance Criteria:**
  - [ ] Exemplar PASS: preserve morphology and optics (**Exemplar.** Delicate dark-stiped maidenhair rachises draping lacy fan-pinna curtains (`2*R0/len <= 0.22` self-test preserved).)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** veilfern_foliage_growth.png, veilfern_growth.png, veilfern_high_growth.png, veilfern_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/veilfern_growth.png, flora_day/plant_catalog/veilfern_side_growth.png, flora_day/plant_catalog/veilfern_high_growth.png, flora_day/plant_catalog/veilfern_foliage_growth.png

### `velvetweave_moss` — Velvetweave moss (`REWORK` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Velvetweave moss` → **Target Name:** `Velvetweave moss`
- **Lore Notes:** JSON role: Low mat-forming moss of humid soil and old wood. | JSON description: Fine dark-green threads knit into broad velvety mats that hold surface moisture and soften disturbed ground.
- **Acceptance Criteria:**
  - [ ] Fix: Ultra-dense deep emerald-jade *Bryum* velvet carpet (`porous_occ` deep cavity AO) dotted with nodding **ruby-mahogany pyriform (pear-shaped) pendant capsules** hung like miniature glass teardrops
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** velvetweave_moss_growth.png, velvetweave_moss_high_growth.png, velvetweave_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/velvetweave_moss_growth.png, flora_day/plant_catalog/velvetweave_moss_side_growth.png, flora_day/plant_catalog/velvetweave_moss_high_growth.png

### `widowspire` — Widowspire (`FANTASTICAL UPGRADE`)
- **Section:** 3.8 Forbs, Megaherbs & Groundcover Runners (21 Species) | **JSON/Catalog Name:** `Widowspire` → **Target Name:** `Widowspire`
- **Lore Notes:** JSON role: Tall magenta plant of marsh and streamside. | JSON description: Square stems carry narrow leaves and spire after spire of magenta flowers that keep their colour long after they dry standing.
- **Acceptance Criteria:**
  - [ ] Upgrade: Preserve stem taper invariant (`R0 >= 4*R1`), sculpt blossoms into **deep velvet midnight-indigo hooded helmets** (`velvet_flower = true` in `flora.gdshader`) with twin long silver-white nectary spurs trailing behind each hood
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (4):** widowspire_foliage_growth.png, widowspire_growth.png, widowspire_high_growth.png, widowspire_side_growth.png
- **Expected E2E Shots (4):** flora_day/plant_catalog/widowspire_growth.png, flora_day/plant_catalog/widowspire_side_growth.png, flora_day/plant_catalog/widowspire_high_growth.png, flora_day/plant_catalog/widowspire_foliage_growth.png

### `wispthread_moss` — Wispthread moss (`TUNE` | Systemic: S2)
- **Section:** 3.10 Bryophytes — Mosses & Liverworts (14 Species) | **JSON/Catalog Name:** `Wispthread moss` → **Target Name:** `Wispthread moss`
- **Lore Notes:** JSON role: Wispy thread moss of wet shaded timber. | JSON description: Fine threadlike shoots drift in still air over sodden logs; the strands never quite dry, even under cover.
- **Acceptance Criteria:**
  - [ ] Fix: Apply `S2` soft mossy film + hair-fine curling chartreuse-gold filaments carrying tiny amber bead-gemmae
  - [ ] S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (3):** wispthread_moss_growth.png, wispthread_moss_high_growth.png, wispthread_moss_side_growth.png
- **Expected E2E Shots (3):** flora_day/plant_catalog/wispthread_moss_growth.png, flora_day/plant_catalog/wispthread_moss_side_growth.png, flora_day/plant_catalog/wispthread_moss_high_growth.png

### `witchberry` — Witchberry (`TUNE`)
- **Section:** 3.1 Trees & Arborescent Micro-Canopies (10 Species) | **JSON/Catalog Name:** `Witchberry` → **Target Name:** `Witchberry`
- **Lore Notes:** JSON role: Berried wood-edge tree of thin soil. | JSON description: Grey limbs carry feathered leaves and corymbs of scarlet berries; the berries hang on past leaf-fall and no bird is seen to take the first of them.
- **Acceptance Criteria:**
  - [ ] Fix: Scale vertical trunk control points to reach `0.68 * height` with wider sinuous canopy boughs, change berry sRGB to vivid translucent crimson-scarlet `(0.84, 0.13, 0.11)` (`Roughness = 0.12`), and triple corymb cluster count (`j % 2 == 1`)
  - [ ] Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night
- **Baseline Shots (6):** witchberry_berries_growth.png, witchberry_burls_growth.png, witchberry_foliage_growth.png, witchberry_growth.png, witchberry_high_growth.png, witchberry_side_growth.png
- **Expected E2E Shots (6):** flora_day/plant_catalog/witchberry_growth.png, flora_day/plant_catalog/witchberry_side_growth.png, flora_day/plant_catalog/witchberry_high_growth.png, flora_day/plant_catalog/witchberry_foliage_growth.png, flora_day/plant_catalog/witchberry_berries_growth.png, flora_day/plant_catalog/witchberry_burls_growth.png
