"""Generate species_visual_checklist.json and species_visual_checklist.md
for all 152 Vivarium species (10 Guardians, 17 Fauna, 125 Flora).

Authoritative sources:
  - species_assessment.md
  - e:/Vivarium/game/content/flora/*.json (125)
  - e:/Vivarium/game/Content/fauna/*.json (17)
  - e:/Vivarium/src/Vivarium.Sim/Guardians/GuardianCatalog.cs (10)
  - Baseline capture directories (verify_final, verify_final_night, fauna_gallery, guardian_latest)
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

DEFAULT_ASSESSMENT = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\fc04ef32-9657-4d73-80aa-17c4171086e1\species_assessment.md"
)
DEFAULT_REPO = Path(r"e:\Vivarium")
DEFAULT_BASELINE_FLORA_DAY = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\19a03025-50c2-4cab-a403-833415876e8d\scratch\verify_final\plant_catalog"
)
DEFAULT_BASELINE_FLORA_NIGHT = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\19a03025-50c2-4cab-a403-833415876e8d\scratch\verify_final_night\plant_catalog"
)
DEFAULT_BASELINE_FAUNA = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\e4247bee-0dee-419f-8712-5a90c8567bca\fauna_gallery"
)
DEFAULT_BASELINE_GUARDIANS = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\fc04ef32-9657-4d73-80aa-17c4171086e1\scratch\guardian_latest"
)

ALLOWED_BIOLUM = {
    "ghostbonnet",
    "glowbriar",
    "lanternsedge",
    "moonfern",
    "siltstars",
    "starmoss",
    "tidebell",
}

NIGHT_SPOT_CHECK_NON_BIOLUM = {
    "dewbonnet",
    "glass_antlers",
    "lanternbrush",
    "snaptrap",
    "veilblade",
    "marrowbloom",
    "ashcomb",
    "sunscald_lichen",
}

GUARDIAN_RENAME_TARGETS = {
    "hoatzin_crested": "Cindercrest",
    "pangolin_armored": "Bramblecone",
    "serpent_canopy": "Tendrilwyrm",
    "monitor_great": "Cragmaw",
    "coati_woodland": "Trufflesnout",
    "porcupine_quilled": "Chimequill",
}

# Explicit systemic tag mapping (S1..S7) derived from species_assessment.md + code contracts
SYSTEMIC_TAGS: dict[str, list[str]] = {
    # S1: PaleFungal palette / basal mycelial collar / marrowbloom stem
    "ashcomb": ["S1"],
    "cradlecup": ["S1"],
    "dewbonnet": ["S1"],
    "marrowbloom": ["S1"],
    "ghostbonnet": ["S1"],
    "bonecup": ["S1"],
    "barrowbole": ["S1"],
    "carrion_bell": ["S1"],
    "duskpuff": ["S1"],
    "reekhorn": ["S1"],
    "starsplit": ["S1"],
    "glass_antlers": ["S1"],
    # S2: Bryophyte understory cushions & dense micro-phyllids
    "bogglass_moss": ["S2"],
    "capstar_moss": ["S2"],
    "embercup": ["S2"],
    "floodlace_moss": ["S2"],
    "pearl_cushion_moss": ["S2"],
    "pinequilt_moss": ["S2"],
    "quillfeather_moss": ["S2"],
    "rustbellow_moss": ["S2"],
    "silkgleam_moss": ["S2"],
    "slickmantle": ["S2", "S3"],
    "starmoss": ["S2"],
    "stoneknot_moss": ["S2"],
    "velvetweave_moss": ["S2"],
    "wispthread_moss": ["S2"],
    # S3: Lichen Shelf marshmallow, substrate orientation & coloration
    "antlerlace_lichen": ["S1", "S3"],
    "ashfingers_lichen": ["S1", "S3"],
    "embercrust_lichen": ["S3"],
    "hagshair_lichen": ["S3"],
    "moonshell_lichen": ["S3"],
    "ruffle_lichen": ["S3"],
    "sunscald_lichen": ["S3"],
    # S4: TussockWedgeCard width & single_leaf_sheets removal
    "veilblade": ["S4"],
    "frosttussock": ["S4"],
    "glassrush": ["S4"],
    "ringreed": ["S4"],
    "plumegrass": ["S4"],
    "streamribbon": ["S4"],
    "fencomb": ["S4"],
    "bannerreed": ["S4"],
    "duskbristle": ["S4"],
    "burrflag": ["S4"],
    "cloudtuft": ["S4"],
    # S5: Fauna terrain-conforming spine & aquatic pitch clamping
    "loamthread": ["S5"],
    "rustcoil": ["S5"],
    "dewmantle": ["S5"],
    "glasscoil": ["S5"],
    "reedjaw": ["S5"],
    "siltshield": ["S5"],
    # S6: Fauna ventral mask & corneal catchlight
    "stonebell": ["S6"],
    "coalback_beetle": ["S6"],
    # S7: Guardian shader dewdrop transparency & fur AO corduroy banding
    "saiga_dewhorn": ["S7"],
    "coati_woodland": ["S7"],
    "thylacine_fernback": ["S7"],
}

SPECIAL_FLORA_MACROS = {
    "banksorrow": ["branch_join"],
    "bannerreed": ["seedhead"],
    "hollowcrown": ["cavity"],
    "moonbark": ["base", "junction"],
    "shiverleaf": ["base", "junction"],
    "witchberry": ["berries", "burls"],
}


def normalize_tier(raw: str) -> tuple[str, str]:
    up = raw.upper().strip()
    if up.startswith("PASS"):
        return "PASS", raw.strip()
    if up.startswith("FANTASTICAL UPGRADE"):
        return "FANTASTICAL UPGRADE", raw.strip()
    if up.startswith("TUNE"):
        return "TUNE", raw.strip()
    if up.startswith("REWORK"):
        return "REWORK", raw.strip()
    if "FANTASTICAL UPGRADE" in up and "TUNE" in up:
        return "TUNE", raw.strip()
    if "REWORK" in up:
        return "REWORK", raw.strip()
    if "FANTASTICAL UPGRADE" in up:
        return "FANTASTICAL UPGRADE", raw.strip()
    if "TUNE" in up:
        return "TUNE", raw.strip()
    if "PASS" in up:
        return "PASS", raw.strip()
    raise ValueError(f"Unrecognized tier string: {raw!r}")


def strip_md_links(text: str) -> str:
    # Convert [Label](file:///...) -> Label
    text = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", text)
    return re.sub(r"\s+", " ", text).strip()


def split_sentences_preserving_parens(text: str) -> list[str]:
    # Split concrete action clauses separated by '; ' or '. ' when meaningful
    cleaned = strip_md_links(text)
    parts: list[str] = []
    # Keep bold section markers informative
    for chunk in re.split(r";\s+", cleaned):
        c = chunk.strip().rstrip(".")
        if c:
            parts.append(c)
    return parts


def parse_guardian_catalog(cs_path: Path) -> list[dict]:
    text = cs_path.read_text(encoding="utf-8-sig")
    const_map = dict(re.findall(r'public const string (\w+)\s*=\s*"([^"]+)";', text))
    entries: list[dict] = []
    # Parse each `new GuardianDef(...)` block inside All
    block_re = re.compile(
        r"new GuardianDef\(\s*"
        r"Id:\s*([^,]+),\s*"
        r'Name:\s*"([^"]+)",\s*'
        r'Archetype:\s*"([^"]+)",.*?'
        r'Description:\s*"([^"]+)"',
        re.DOTALL,
    )
    for m in block_re.finditer(text):
        id_expr, name, archetype, desc = m.groups()
        id_expr = id_expr.strip()
        gid = const_map.get(id_expr, id_expr.strip('"'))
        entries.append(
            {
                "id": gid,
                "archetype": archetype,
                "name": name,
                "description": desc,
            }
        )
    if len(entries) != 10:
        raise RuntimeError(f"Expected 10 Guardians in {cs_path}, parsed {len(entries)}")
    return entries


def parse_guardians_assessment(md_lines: list[str]) -> dict[str, dict]:
    in_part1 = False
    current_id: str | None = None
    data: dict[str, dict] = {}
    hdr_re = re.compile(
        r"^###\s+\d+\.\s+`([^`]+)`\s+(?:—|→\s*Rename & Upgrade to)\s+\*\*([^*]+)\*\*\s+\((.+)\)\s*$"
    )
    for line in md_lines:
        if line.startswith("## Part 1:"):
            in_part1 = True
            continue
        if line.startswith("## Part 2:"):
            break
        if not in_part1:
            continue
        m = hdr_re.match(line.strip())
        if m:
            gid, target_name, meta = m.groups()
            meta_clean = meta.replace("`", "")
            tier_base, tier_detail = normalize_tier(meta_clean)
            current_id = gid
            data[gid] = {
                "target_name": target_name.strip(),
                "tier": tier_base,
                "tier_detail": tier_detail,
                "current_read": "",
                "criteria": [],
            }
            continue
        if current_id is None:
            continue
        s = line.strip()
        if s.startswith("- **Current Read:**"):
            data[current_id]["current_read"] = strip_md_links(s[len("- **Current Read:**") :].strip())
        elif s.startswith("- **Specific Improvement Plan:**"):
            rest = strip_md_links(s[len("- **Specific Improvement Plan:**") :].strip())
            if rest:
                for item in split_sentences_preserving_parens(rest):
                    data[current_id]["criteria"].append(item)
        elif s.startswith("- **"):
            data[current_id]["criteria"].append(strip_md_links(s[2:].strip()))
    return data


def parse_fauna_assessment(md_lines: list[str]) -> dict[str, dict]:
    in_part2 = False
    current_id: str | None = None
    data: dict[str, dict] = {}
    hdr_re = re.compile(r"^\d+\.\s+\*\*`([^`]+)`\s+—\s+([^(]+)\(([^)]+)\)\*\*\s*$")
    for line in md_lines:
        if line.startswith("## Part 2:"):
            in_part2 = True
            continue
        if line.startswith("## Part 3:"):
            break
        if not in_part2:
            continue
        m = hdr_re.match(line.strip())
        if m:
            fid, target_name, tier_raw = m.groups()
            tier_clean = tier_raw.replace("`", "").strip()
            tier_base, tier_detail = normalize_tier(tier_clean)
            current_id = fid
            data[fid] = {
                "target_name": target_name.strip(),
                "tier": tier_base,
                "tier_detail": tier_detail,
                "visual_assessment": "",
                "criteria": [],
                "has_polish": False,
            }
            continue
        if current_id is None:
            continue
        s = line.strip()
        if s.startswith("- **Visual Assessment:**"):
            data[current_id]["visual_assessment"] = strip_md_links(
                s[len("- **Visual Assessment:**") :].strip()
            )
        elif s.startswith("- **Optional Polish:**"):
            data[current_id]["has_polish"] = True
            pol_text = strip_md_links(s[len("- **Optional Polish:**") :].strip())
            for item in split_sentences_preserving_parens(pol_text):
                data[current_id]["criteria"].append(f"Optional Polish: {item}")
        elif s.startswith("- **Specific Improvement Plan:**"):
            rest = strip_md_links(s[len("- **Specific Improvement Plan:**") :].strip())
            if rest:
                for item in split_sentences_preserving_parens(rest):
                    data[current_id]["criteria"].append(item)
        elif s.startswith("- **"):
            data[current_id]["criteria"].append(strip_md_links(s[2:].strip()))
    return data


def parse_flora_assessment(md_lines: list[str]) -> dict[str, dict]:
    in_part3 = False
    current_section = ""
    data: dict[str, dict] = {}
    sec_re = re.compile(r"^###\s+(3\.\d+\s+.+)$")
    row_re = re.compile(r"^\|\s*`([^`]+)`\s*\|\s*([^|]+?)\s*\|\s*\*\*([^*]+)\*\*\s*\|\s*(.+?)\s*\|\s*$")
    for line in md_lines:
        if line.startswith("## Part 3:"):
            in_part3 = True
            continue
        if line.startswith("## Part 4:"):
            break
        if not in_part3:
            continue
        sm = sec_re.match(line.strip())
        if sm:
            current_section = sm.group(1).strip()
            continue
        rm = row_re.match(line.strip())
        if rm:
            fid, target_name, tier_raw, spec_raw = rm.groups()
            tier_base, tier_detail = normalize_tier(tier_raw)
            spec_clean = strip_md_links(spec_raw)

            criteria: list[str] = []
            has_polish = False
            # Extract action clause(s) after Fix/Upgrade/Rebuild/Polish/Differentiation/Exemplar
            action_markers = [
                "Exact Fix",
                "Exact Rebuild",
                "Differentiation Fix",
                "Upgrade",
                "Polish",
                "Optional polish",
                "Fix",
            ]
            # Check if Polish / optional polish present on PASS species
            if tier_base == "PASS":
                m_pol = re.search(
                    r"\*\*(?:Optional\s+)?Polish(?:\s*\([^)]*\))?:\*\*\s*(.+)$",
                    spec_raw,
                    re.IGNORECASE,
                )
                if m_pol:
                    has_polish = True
                    for item in split_sentences_preserving_parens(m_pol.group(1)):
                        criteria.append(f"Optional Polish: {item}")
                elif "optional polish:" in spec_clean.lower():
                    has_polish = True
                    idx = spec_clean.lower().index("optional polish:")
                    for item in split_sentences_preserving_parens(spec_clean[idx + len("optional polish:") :]):
                        criteria.append(f"Optional Polish: {item}")
                elif "S2" in spec_clean or "add subtle" in spec_clean.lower():
                    has_polish = True
                    criteria.append(spec_clean)
                else:
                    criteria.append(f"Exemplar PASS: preserve morphology and optics ({spec_clean})")
            else:
                # Split Assessment vs Action if present
                m_act = re.search(
                    r"\*\*(" + "|".join(action_markers) + r")(?:\s*\([^)]*\))?:\*\*\s*(.+)$",
                    spec_raw,
                )
                if m_act:
                    act_label = m_act.group(1)
                    act_body = m_act.group(2)
                    for item in split_sentences_preserving_parens(act_body):
                        criteria.append(f"{act_label}: {item}")
                else:
                    for item in split_sentences_preserving_parens(spec_clean):
                        criteria.append(item)

            data[fid] = {
                "target_name": target_name.strip(),
                "section": current_section,
                "tier": tier_base,
                "tier_detail": tier_detail,
                "spec_raw": spec_clean,
                "criteria": criteria,
                "has_polish": has_polish,
            }
    return data


def build_checklist(
    assessment_path: Path,
    repo_root: Path,
    baseline_flora_day: Path,
    baseline_flora_night: Path,
    baseline_fauna: Path,
    baseline_guardians: Path,
) -> dict:
    md_lines = assessment_path.read_text(encoding="utf-8-sig").splitlines()
    g_cat = parse_guardian_catalog(repo_root / "src" / "Vivarium.Sim" / "Guardians" / "GuardianCatalog.cs")
    g_assess = parse_guardians_assessment(md_lines)
    fa_assess = parse_fauna_assessment(md_lines)
    fl_assess = parse_flora_assessment(md_lines)

    # Index baseline files
    flora_day_pngs = {p.name for p in baseline_flora_day.glob("*.png")} if baseline_flora_day.is_dir() else set()
    flora_night_pngs = {p.name for p in baseline_flora_night.glob("*.png")} if baseline_flora_night.is_dir() else set()
    fauna_pngs = sorted(p.name for p in baseline_fauna.glob("*.png")) if baseline_fauna.is_dir() else []
    guardian_pngs = {p.name for p in baseline_guardians.glob("*.png")} if baseline_guardians.is_dir() else set()

    species_list: list[dict] = []

    # 1. Guardians (10)
    for g in g_cat:
        gid = g["id"]
        arch = g["archetype"]
        ga = g_assess[gid]
        target_name = GUARDIAN_RENAME_TARGETS.get(gid, ga["target_name"])
        sys_tags = list(SYSTEMIC_TAGS.get(gid, []))
        criteria = list(ga["criteria"])
        criteria.append("Telemetry: flat.skin_contact_valid == true, flat.leg_max_sole_penetration_m <= 0.020, flat.fps_median == 30")
        if gid in GUARDIAN_RENAME_TARGETS:
            criteria.insert(
                0,
                f"GuardianCatalog Rename: Name == '{target_name}' (no 'Guardian' placeholder) and Description updated from baseline",
            )
        if gid == "thylacine_fernback":
            criteria.append("IK Clearance: raise sole clearance offset by +0.024 m so leg_max_sole_penetration_m <= 0.012 m (baseline was 0.0353 m)")

        shots_expected = [
            f"guardians/{arch}_closeup.png",
            f"guardians/{arch}_side.png",
            f"guardians/{arch}_feet.png",
            f"guardians/{arch}_feed.png",
        ] + [f"guardians/{arch}_motion_{i}.png" for i in range(6)]
        shots_base = sorted(
            name for name in guardian_pngs if name.startswith(f"{arch}_")
        )

        species_list.append(
            {
                "id": gid,
                "archetype": arch,
                "category": "guardian",
                "section": "Part 1: Guardians",
                "display_name_json": g["name"],
                "display_name_target": target_name,
                "tier": ga["tier"],
                "tier_detail": ga["tier_detail"],
                "has_polish_or_systemic": True,
                "systemic_tags": sys_tags,
                "bioluminescent": False,
                "acceptance_criteria": criteria,
                "lore_notes": f"GuardianCatalog.Description: {g['description']} | Assessment current read: {ga['current_read']}",
                "baseline_shots": shots_base,
                "expected_e2e_shots": shots_expected,
            }
        )

    # 2. Fauna (17)
    fauna_files = sorted((repo_root / "game" / "Content" / "fauna").glob("*.json"))
    if len(fauna_files) != 17:
        raise RuntimeError(f"Expected 17 fauna JSONs, found {len(fauna_files)}")
    for idx, fp in enumerate(fauna_files):
        raw = json.loads(fp.read_text(encoding="utf-8-sig"))
        fid = raw["id"]
        fa = fa_assess[fid]
        sys_tags = list(SYSTEMIC_TAGS.get(fid, []))
        criteria = list(fa["criteria"])
        if "S5" in sys_tags:
            criteria.append("S5 Verification: confirm terrain-conforming spine drape / aquatic pitch clamp across fauna_flat and fauna_slope")
        if "S6" in sys_tags:
            criteria.append("S6 Verification: confirm ventral/limb countershading or tight corneal specular highlight fix")

        prefix = f"{idx:02d}_{fid}_"
        base_shots = [n for n in fauna_pngs if n.startswith(prefix)]
        e2e_shots = [
            f"fauna_flat/{prefix}close_a.png",
            f"fauna_flat/{prefix}close_b.png",
            f"fauna_flat/{prefix}medium.png",
            f"fauna_slope/{prefix}close_a_slope.png",
            f"fauna_slope/{prefix}close_b_slope.png",
            f"fauna_slope/{prefix}medium_slope.png",
        ]
        lore_parts = []
        if raw.get("role"):
            lore_parts.append(f"Role: {raw['role']}")
        if raw.get("description"):
            lore_parts.append(f"Description: {raw['description']}")
        if fa["visual_assessment"]:
            lore_parts.append(f"Assessment: {fa['visual_assessment']}")

        species_list.append(
            {
                "id": fid,
                "visual_model": (raw.get("visual") or {}).get("model", ""),
                "category": "fauna",
                "section": "Part 2: Fauna",
                "display_name_json": raw["name"],
                "display_name_target": fa["target_name"],
                "tier": fa["tier"],
                "tier_detail": f"{fa['tier']}+polish" if fa["tier"] == "PASS" and fa["has_polish"] else fa["tier"],
                "has_polish_or_systemic": (fa["tier"] != "PASS") or fa["has_polish"] or bool(sys_tags),
                "systemic_tags": sys_tags,
                "bioluminescent": False,
                "acceptance_criteria": criteria,
                "lore_notes": " | ".join(lore_parts),
                "baseline_shots": base_shots,
                "expected_e2e_shots": e2e_shots,
            }
        )

    # 3. Flora (125)
    flora_files = sorted((repo_root / "game" / "content" / "flora").glob("*.json"))
    if len(flora_files) != 125:
        raise RuntimeError(f"Expected 125 flora JSONs, found {len(flora_files)}")
    for fp in flora_files:
        raw = json.loads(fp.read_text(encoding="utf-8-sig"))
        fid = raw["id"]
        arch = raw.get("archetype", "plant")
        fl = fl_assess[fid]
        sys_tags = list(SYSTEMIC_TAGS.get(fid, []))
        is_bio = fid in ALLOWED_BIOLUM

        section = fl["section"]
        criteria = list(fl["criteria"])
        tier = fl["tier"]
        has_polish = fl["has_polish"]

        # Lore-safe override for barrowbole!
        lore_parts = []
        if raw.get("role"):
            lore_parts.append(f"JSON role: {raw['role']}")
        if raw.get("description"):
            lore_parts.append(f"JSON description: {raw['description']}")

        if fid == "barrowbole":
            section = "3.9 Fungi & Slime Molds (mislisted under 3.2 in species_assessment.md)"
            criteria = [
                "LORE-SAFE OVERRIDE: Keep barrowbole as a stout bolete fungus (archetype='fungus', CryptogamGraphSpecies.cs); DO NOT rebuild as a woody shrub in WoodyGraphSpecies.cs or add woody twigs/catkins",
                "Bolete Cap Upgrade: heavy burial-mound chestnut-umber cap (Form.Cap) with organic duff/rim asymmetry",
                "Stipe & Pore Face: plump bulbous reticulated bone-cream stipe with fine creamy-olive/bread-textured underside hymenophore pore surface",
                "S1 Ground Attachment: subtle mycelial ground attachment with warm bone-ivory Tissue.PaleFungal (no cyan collar)",
            ]
            lore_parts.append(
                "CRITICAL LORE NOTE: species_assessment.md §3.2 misclassified barrowbole as a woody shrub with root windows/catkins; "
                "barrowbole.json defines archetype='fungus' ('Boletus edulis', heavy brown dome over fat stem with fine cream pore face) in CryptogamGraphSpecies.cs."
            )
        elif fid == "snaptrap":
            lore_parts.append(
                "CRITICAL LORE MANDATE: snaptrap.json ('Latchjaw') requires thick tapering column studded with staggered pairs of red toothed traps on short arms, closing in a scalloped trumpet funnel."
            )
        elif fid == "sootband":
            lore_parts.append(
                "CRITICAL LORE MANDATE: sootband must have NO branchlets at all; 6-12 unbranched ribbed Equisetum shafts with coal-black/ash-white toothed nodal sheaths."
            )
        elif fid == "marrowbloom":
            lore_parts.append(
                "CRITICAL LORE MANDATE: marrowbloom (chlorophyll-free ghost-pipe) must use warm bone-ivory Tissue.PaleFungal stems/necks (S1), never green Tissue.Green."
            )

        if "S1" in sys_tags:
            criteria.append("S1: Warm bone-ivory Tissue.PaleFungal ({0.86,0.83,0.75}) and shrunken/sunk basal mycelial collar (no cyan tint)")
        if "S2" in sys_tags:
            if fid == "starmoss":
                has_polish = True
            criteria.append("S2: Replace flat dark poker-chip understory discs with convex living-green cushions (>=42 organs, feathered rim) and dense fine phyllids")
        if "S3" in sys_tags:
            criteria.append("S3: Ensure authentic lichen/liverwort substrate orientation, thin foliose/3D podetia/crustose morphology, and non-marshmallow coloration")
        if "S4" in sys_tags:
            criteria.append("S4: Ensure monocot/graminoid is excluded from broadleaf Scan() widening and TussockWedgeCard aspect ratio is narrow (halfW <= r * 0.09)")

        if is_bio:
            criteria.append("Night Bioluminescence: verify balanced nocturnal emission in flora_night/<id>_night_growth.png (1 of 7 allowed nocturnal species)")
        else:
            criteria.append("Zero New Bioluminescence: visual.bioluminescenceStrength == 0 and zero EMISSION at night")

        # Baseline shots matching verify_final & verify_final_night
        base_shots = sorted(
            n for n in flora_day_pngs if n.startswith(f"{fid}_") and n.endswith("_growth.png")
        )
        if is_bio:
            night_name = f"{fid}_night_growth.png"
            if night_name in flora_night_pngs:
                base_shots.append(f"night_baseline/{night_name}")
            else:
                base_shots.append(f"night_baseline:NO NIGHT BASELINE ({fid} omitted from verify_final_night)")
        elif f"{fid}_night_growth.png" in flora_night_pngs:
            base_shots.append(f"night_baseline/{fid}_night_growth.png (non-biolum spot-check)")

        # Expected E2E shots
        e2e_shots = [
            f"flora_day/plant_catalog/{fid}_growth.png",
            f"flora_day/plant_catalog/{fid}_side_growth.png",
            f"flora_day/plant_catalog/{fid}_high_growth.png",
        ]
        if arch == "plant" and fid != "fenbead":
            e2e_shots.append(f"flora_day/plant_catalog/{fid}_foliage_growth.png")
        for extra_macro in SPECIAL_FLORA_MACROS.get(fid, []):
            e2e_shots.append(f"flora_day/plant_catalog/{fid}_{extra_macro}_growth.png")
        if is_bio or fid in NIGHT_SPOT_CHECK_NON_BIOLUM:
            e2e_shots.append(f"flora_night/plant_catalog/{fid}_night_growth.png")

        tier_detail = fl["tier_detail"]
        if tier == "PASS" and has_polish:
            tier_detail = "PASS+polish"

        species_list.append(
            {
                "id": fid,
                "archetype": arch,
                "category": "flora",
                "section": section,
                "display_name_json": raw["name"],
                "display_name_target": fl["target_name"],
                "tier": tier,
                "tier_detail": tier_detail,
                "has_polish_or_systemic": (tier != "PASS") or has_polish or bool(sys_tags),
                "systemic_tags": sys_tags,
                "bioluminescent": is_bio,
                "acceptance_criteria": criteria,
                "lore_notes": " | ".join(lore_parts),
                "baseline_shots": base_shots,
                "expected_e2e_shots": e2e_shots,
            }
        )

    counts = {
        "total": len(species_list),
        "guardian": sum(1 for s in species_list if s["category"] == "guardian"),
        "fauna": sum(1 for s in species_list if s["category"] == "fauna"),
        "flora": sum(1 for s in species_list if s["category"] == "flora"),
        "bioluminescent_flora": sum(1 for s in species_list if s["bioluminescent"]),
        "pass_with_polish": sum(1 for s in species_list if s["tier_detail"] == "PASS+polish"),
        "tiers": {
            t: sum(1 for s in species_list if s["tier"] == t)
            for t in ("PASS", "FANTASTICAL UPGRADE", "TUNE", "REWORK")
        },
    }

    return {
        "schema_version": 1,
        "counts": counts,
        "allowed_bioluminescent_species": sorted(ALLOWED_BIOLUM),
        "night_spot_check_non_bioluminescent": sorted(NIGHT_SPOT_CHECK_NON_BIOLUM),
        "species": species_list,
    }


def render_markdown(doc: dict) -> str:
    c = doc["counts"]
    lines = [
        "# Vivarium 152-Species Visual & Lore Acceptance Checklist",
        "",
        f"- **Total Species:** {c['total']} (Guardians: {c['guardian']}, Fauna: {c['fauna']}, Flora: {c['flora']})",
        f"- **Scorecard:** PASS={c['tiers']['PASS']} (incl. {c['pass_with_polish']} PASS+polish), "
        f"FANTASTICAL UPGRADE={c['tiers']['FANTASTICAL UPGRADE']}, TUNE={c['tiers']['TUNE']}, REWORK={c['tiers']['REWORK']}",
        f"- **Allowed Bioluminescent Flora ({c['bioluminescent_flora']}):** {', '.join(doc['allowed_bioluminescent_species'])}",
        "",
        "> **Lore-Safe Overrides:** `barrowbole` is preserved as a bolete fungus (`CryptogamGraphSpecies.cs`, §3.9) rather than §3.2 woody shrub; `snaptrap`, `sootband`, and `marrowbloom` enforce authored JSON lore.",
        "",
    ]

    by_cat = [
        ("Part 1: Guardians (10)", "guardian"),
        ("Part 2: Fauna (17)", "fauna"),
        ("Part 3: Flora (125)", "flora"),
    ]
    for title, cat in by_cat:
        lines.append(f"## {title}")
        lines.append("")
        items = [s for s in doc["species"] if s["category"] == cat]
        for s in items:
            sys_str = f" | Systemic: {','.join(s['systemic_tags'])}" if s["systemic_tags"] else ""
            bio_str = " | BIOLUMINESCENT" if s["bioluminescent"] else ""
            lines.append(
                f"### `{s['id']}` — {s['display_name_target']} (`{s['tier_detail']}`{sys_str}{bio_str})"
            )
            lines.append(f"- **Section:** {s['section']} | **JSON/Catalog Name:** `{s['display_name_json']}` → **Target Name:** `{s['display_name_target']}`")
            if s["lore_notes"]:
                lines.append(f"- **Lore Notes:** {s['lore_notes']}")
            lines.append("- **Acceptance Criteria:**")
            for cr in s["acceptance_criteria"]:
                lines.append(f"  - [ ] {cr}")
            lines.append(f"- **Baseline Shots ({len(s['baseline_shots'])}):** {', '.join(s['baseline_shots']) if s['baseline_shots'] else 'None'}")
            lines.append(f"- **Expected E2E Shots ({len(s['expected_e2e_shots'])}):** {', '.join(s['expected_e2e_shots'])}")
            lines.append("")
    return "\n".join(lines)


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate 152-species visual checklist JSON & MD")
    parser.add_argument("--assessment", type=Path, default=DEFAULT_ASSESSMENT)
    parser.add_argument("--repo-root", type=Path, default=DEFAULT_REPO)
    parser.add_argument("--out-dir", type=Path, default=Path(__file__).resolve().parent)
    args = parser.parse_args()

    doc = build_checklist(
        args.assessment,
        args.repo_root,
        DEFAULT_BASELINE_FLORA_DAY,
        DEFAULT_BASELINE_FLORA_NIGHT,
        DEFAULT_BASELINE_FAUNA,
        DEFAULT_BASELINE_GUARDIANS,
    )
    json_path = args.out_dir / "species_visual_checklist.json"
    md_path = args.out_dir / "species_visual_checklist.md"
    json_path.write_text(json.dumps(doc, indent=2), encoding="utf-8")
    md_path.write_text(render_markdown(doc), encoding="utf-8")
    print(f"Generated {json_path} and {md_path} ({doc['counts']['total']} species)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
