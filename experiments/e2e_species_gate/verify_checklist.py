"""Verify 1:1 parity and completeness of species_visual_checklist.json and .md."""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

EXPECTED_ALLOWED_BIOLUM = {
    "ghostbonnet",
    "glowbriar",
    "lanternsedge",
    "moonfern",
    "siltstars",
    "starmoss",
    "tidebell",
}

EXPECTED_PASS_POLISH = {
    "prismhopper",
    "rainspine",
    "banksorrow",
    "fenforge",
    "lacemantle",
    "mirespire",
    "shiverleaf",
    "hookthicket",
    "miremyrtle",
    "emberbracken",
    "mirrorstrap_fern",
    "rainshield",
    "starmoss",
}

EXPECTED_GUARDIAN_TARGETS = {
    "hoatzin_crested": "Cindercrest",
    "pangolin_armored": "Bramblecone",
    "serpent_canopy": "Tendrilwyrm",
    "monitor_great": "Cragmaw",
    "coati_woodland": "Trufflesnout",
    "porcupine_quilled": "Chimequill",
}


def main() -> int:
    parser = argparse.ArgumentParser(description="Verify species_visual_checklist parity & rules")
    parser.add_argument("--repo-root", type=Path, default=Path(r"e:\Vivarium"))
    parser.add_argument("--gate-dir", type=Path, default=Path(__file__).resolve().parent)
    args = parser.parse_args()

    json_path = args.gate_dir / "species_visual_checklist.json"
    md_path = args.gate_dir / "species_visual_checklist.md"
    errors: list[str] = []

    if not json_path.is_file():
        print(f"FAIL: missing {json_path}")
        return 1
    if not md_path.is_file():
        print(f"FAIL: missing {md_path}")
        return 1

    doc = json.loads(json_path.read_text(encoding="utf-8"))
    md_text = md_path.read_text(encoding="utf-8")
    species = doc.get("species", [])

    # Load ground-truth IDs from codebase
    flora_ids = {p.stem for p in (args.repo_root / "game" / "content" / "flora").glob("*.json")}
    fauna_ids = {p.stem for p in (args.repo_root / "game" / "Content" / "fauna").glob("*.json")}
    g_text = (args.repo_root / "src" / "Vivarium.Sim" / "Guardians" / "GuardianCatalog.cs").read_text(encoding="utf-8-sig")
    const_map = dict(re.findall(r'public const string (\w+)\s*=\s*"([^"]+)";', g_text))
    guardian_ids = {
        const_map.get(m.group(1).strip(), m.group(1).strip('"'))
        for m in re.finditer(r"new GuardianDef\(\s*Id:\s*([^,]+),", g_text)
    }

    if len(flora_ids) != 125:
        errors.append(f"Expected 125 flora JSONs, found {len(flora_ids)}")
    if len(fauna_ids) != 17:
        errors.append(f"Expected 17 fauna JSONs, found {len(fauna_ids)}")
    if len(guardian_ids) != 10:
        errors.append(f"Expected 10 GuardianCatalog entries, found {len(guardian_ids)}")

    checklist_by_id: dict[str, dict] = {}
    for item in species:
        sid = item["id"]
        if sid in checklist_by_id:
            errors.append(f"Duplicate checklist id: {sid}")
        checklist_by_id[sid] = item

    if len(species) != 152:
        errors.append(f"Expected 152 total checklist items, found {len(species)}")

    chk_flora = {s["id"] for s in species if s["category"] == "flora"}
    chk_fauna = {s["id"] for s in species if s["category"] == "fauna"}
    chk_guard = {s["id"] for s in species if s["category"] == "guardian"}

    if chk_flora != flora_ids:
        errors.append(f"Flora ID mismatch: missing={sorted(flora_ids - chk_flora)}, extra={sorted(chk_flora - flora_ids)}")
    if chk_fauna != fauna_ids:
        errors.append(f"Fauna ID mismatch: missing={sorted(fauna_ids - chk_fauna)}, extra={sorted(chk_fauna - fauna_ids)}")
    if chk_guard != guardian_ids:
        errors.append(f"Guardian ID mismatch: missing={sorted(guardian_ids - chk_guard)}, extra={sorted(chk_guard - guardian_ids)}")

    # Check required fields & criteria non-empty
    required_keys = {
        "id", "category", "section", "display_name_json", "display_name_target",
        "tier", "systemic_tags", "bioluminescent", "acceptance_criteria",
        "lore_notes", "baseline_shots", "expected_e2e_shots",
    }
    for item in species:
        sid = item.get("id", "<unknown>")
        missing_k = required_keys - set(item.keys())
        if missing_k:
            errors.append(f"{sid}: missing keys {sorted(missing_k)}")
        if not item.get("acceptance_criteria"):
            errors.append(f"{sid}: empty acceptance_criteria")
        if not item.get("expected_e2e_shots"):
            errors.append(f"{sid}: empty expected_e2e_shots")
        if f"### `{sid}`" not in md_text:
            errors.append(f"{sid}: missing heading in species_visual_checklist.md")

    # Bioluminescence parity
    bio_ids = {s["id"] for s in species if s.get("bioluminescent")}
    if bio_ids != EXPECTED_ALLOWED_BIOLUM:
        errors.append(f"Bioluminescent set mismatch: {sorted(bio_ids)} vs {sorted(EXPECTED_ALLOWED_BIOLUM)}")

    # 13 PASS+polish species preserved & exact scorecard tier counts
    polish_found = {s["id"] for s in species if s.get("tier_detail") == "PASS+polish"}
    if polish_found != EXPECTED_PASS_POLISH:
        errors.append(
            f"PASS+polish mismatch: missing={sorted(EXPECTED_PASS_POLISH - polish_found)}, "
            f"extra={sorted(polish_found - EXPECTED_PASS_POLISH)}"
        )
    tier_counts = doc.get("counts", {}).get("tiers", {})
    expected_tiers = {"PASS": 47, "FANTASTICAL UPGRADE": 18, "TUNE": 50, "REWORK": 37}
    if tier_counts != expected_tiers:
        errors.append(f"Scorecard tier count mismatch: {tier_counts} vs {expected_tiers}")
    actual_tiers: dict[str, int] = {}
    for item in species:
        t = item.get("tier")
        actual_tiers[t] = actual_tiers.get(t, 0) + 1
    if actual_tiers != expected_tiers or actual_tiers != tier_counts:
        errors.append(
            f"Recounted species[*]['tier'] mismatch: actual={actual_tiers} vs counts.tiers={tier_counts} vs expected={expected_tiers}"
        )
    for pid in EXPECTED_PASS_POLISH:
        item = checklist_by_id.get(pid)
        if not item or not item.get("has_polish_or_systemic"):
            errors.append(f"PASS+polish species '{pid}' lacks has_polish_or_systemic=True")

    # Guardian rename targets
    for gid, tgt in EXPECTED_GUARDIAN_TARGETS.items():
        item = checklist_by_id.get(gid)
        if not item or item.get("display_name_target") != tgt:
            errors.append(f"Guardian '{gid}' target name mismatch: expected '{tgt}', got {item.get('display_name_target') if item else None}")

    # Lore-safe barrowbole check
    bb = checklist_by_id.get("barrowbole")
    if not bb:
        errors.append("Missing barrowbole")
    else:
        joined = " ".join(bb["acceptance_criteria"]) + " " + bb["lore_notes"]
        if "bolete" not in joined.lower() or "CryptogamGraphSpecies" not in joined:
            errors.append("barrowbole missing lore-safe bolete fungus / CryptogamGraphSpecies note")
        neg_prefix_re = re.compile(
            r"\b(?:do\s+not|don't|never|must\s+not|should\s+not|not|forbid(?:s|den|ding)?|avoid|no)\b(?:\s+[a-z]+){0,4}\s*$"
        )
        for idx, crit in enumerate(bb["acceptance_criteria"]):
            low = crit.lower()
            for m in re.finditer(r"\bwoody\s+shrub\b", low):
                clause_start = max(
                    low.rfind(".", 0, m.start()),
                    low.rfind(";", 0, m.start()),
                    low.rfind(",", 0, m.start()),
                    low.rfind("\n", 0, m.start()),
                ) + 1
                prefix = low[clause_start : m.start()]
                if not neg_prefix_re.search(prefix):
                    errors.append(
                        f"barrowbole acceptance_criteria[{idx}] must forbid §3.2 woody shrub rebuild"
                    )
                    break

    # Night baseline gap annotation check for lanternsedge, siltstars, starmoss
    for nmiss in ("lanternsedge", "siltstars", "starmoss"):
        item = checklist_by_id.get(nmiss)
        if not item or not any("NO NIGHT BASELINE" in b for b in item["baseline_shots"]):
            errors.append(f"{nmiss}: expected NO NIGHT BASELINE annotation in baseline_shots")

    if errors:
        print(f"CHECKLIST VERIFY FAILED ({len(errors)} errors):")
        for e in errors:
            print(f"  - {e}")
        return 1

    print(
        f"CHECKLIST VERIFY PASSED: 152/152 species (10 Guardians, 17 Fauna, 125 Flora), "
        f"7 bioluminescent, {len(polish_found)} PASS+polish, lore-safe barrowbole verified."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
