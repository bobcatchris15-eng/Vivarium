"""Validate Godot review captures (flora_day, flora_night, fauna_flat, fauna_slope, guardians).

Supports validating a full captures root directory (--captures-dir) or any subset
of individual capture directories (--flora-day, --flora-night, --fauna-flat,
--fauna-slope, --guardians) so it can also run directly against baseline directories.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path
from PIL import Image

ALLOWED_BIOLUM = frozenset({
    "ghostbonnet",
    "glowbriar",
    "lanternsedge",
    "moonfern",
    "siltstars",
    "starmoss",
    "tidebell",
})

DEFAULT_NIGHT_SPECIES = [
    "ghostbonnet",
    "glowbriar",
    "lanternsedge",
    "moonfern",
    "siltstars",
    "starmoss",
    "tidebell",
    "dewbonnet",
    "glass_antlers",
    "lanternbrush",
    "snaptrap",
    "veilblade",
    "marrowbloom",
    "ashcomb",
    "sunscald_lichen",
]

EXPECTED_GUARDIAN_RENAMES = {
    "crested_canopy": "Cindercrest",
    "armored_forest": "Bramblecone",
    "canopy_serpent": "Tendrilwyrm",
    "great_ground": "Cragmaw",
    "woodland_omnivore": "Trufflesnout",
    "quilled_arboreal": "Chimequill",
}

ALL_GUARDIAN_ARCHETYPES = [
    "crested_canopy",
    "armored_forest",
    "canopy_serpent",
    "great_ground",
    "woodland_omnivore",
    "quilled_arboreal",
    "fernback",
    "dewhorn",
    "hushbill",
    "ruffleback",
]


def _resolve_plant_catalog_dir(root: Path) -> Path:
    if (root / "plant_catalog" / "report.json").is_file():
        return root / "plant_catalog"
    return root


def _load_expected_ids(repo_root: Path) -> tuple[list[str], list[str]]:
    flora_ids = sorted(p.stem for p in (repo_root / "game" / "content" / "flora").glob("*.json"))
    fauna_ids = sorted(p.stem for p in (repo_root / "game" / "Content" / "fauna").glob("*.json"))
    return flora_ids, fauna_ids


def validate_flora_day(target_dir: Path, expected_species: list[str]) -> dict:
    errors: list[str] = []
    cat_dir = _resolve_plant_catalog_dir(target_dir)
    report_path = cat_dir / "report.json"
    if not report_path.is_file():
        return {"name": "flora_day", "passed": False, "errors": [f"Missing {report_path}"]}

    report = json.loads(report_path.read_text(encoding="utf-8-sig"))
    shots = report.get("shots")
    if not isinstance(shots, list) or not shots:
        errors.append(f"{report_path}: 'shots' must be a non-empty list")
        shots = []

    png_by_name: dict[str, dict] = {}
    missing_pngs: list[str] = []
    empty_pngs: list[str] = []
    for s in shots:
        png = s.get("png")
        if not png:
            errors.append(f"Shot entry missing 'png': {s}")
            continue
        png_by_name[png] = s
        p = cat_dir / png
        if not p.is_file():
            missing_pngs.append(png)
        elif p.stat().st_size <= 0:
            empty_pngs.append(png)

    if missing_pngs:
        errors.append(f"Missing {len(missing_pngs)} PNGs referenced in report.json: {missing_pngs[:10]}")
    if empty_pngs:
        errors.append(f"Empty (0-byte) PNGs in flora_day: {empty_pngs[:10]}")

    missing_species_shots: list[str] = []
    for sid in expected_species:
        for suffix in ("_growth.png", "_side_growth.png", "_high_growth.png"):
            fname = f"{sid}{suffix}"
            if fname not in png_by_name or not (cat_dir / fname).is_file():
                missing_species_shots.append(fname)

    if missing_species_shots:
        errors.append(
            f"Missing {len(missing_species_shots)} expected flora_day shots (first 12): {missing_species_shots[:12]}"
        )

    return {
        "name": "flora_day",
        "passed": len(errors) == 0,
        "report_path": str(report_path),
        "expected_species_count": len(expected_species),
        "shot_count": len(shots),
        "errors": errors,
    }


def _analyze_night_png(png_path: Path) -> dict:
    # Analyze central plant & plinth viewport (350, 180, 1250, 750), avoiding bottom HUD caption
    with Image.open(png_path) as im:
        rgb = im.convert("RGB")
        w, h = rgb.size
        box = (min(350, w // 5), min(180, h // 5), max(w - 350, w * 4 // 5), max(h - 150, h * 4 // 5))
        crop = rgb.crop(box)
        px = list(crop.get_flattened_data())
    lums = [0.2126 * r + 0.7152 * g + 0.0722 * b for r, g, b in px]
    lums.sort()
    max_rgb = max(max(c) for c in px) if px else 0
    bright_sat_px = sum(1 for r, g, b in px if max(r, g, b) > 205 and (max(r, g, b) - min(r, g, b)) > 75)
    neon_px = sum(1 for r, g, b in px if max(r, g, b) > 235)
    return {
        "max_rgb": max_rgb,
        "max_lum": round(lums[-1], 2) if lums else 0.0,
        "p99_9_lum": round(lums[int(len(lums) * 0.999)], 2) if lums else 0.0,
        "bright_sat_px": bright_sat_px,
        "neon_px": neon_px,
    }


def validate_flora_night(target_dir: Path, required_species: list[str]) -> dict:
    errors: list[str] = []
    cat_dir = _resolve_plant_catalog_dir(target_dir)
    report_path = cat_dir / "report.json"
    if not report_path.is_file():
        return {"name": "flora_night", "passed": False, "errors": [f"Missing {report_path}"]}

    report = json.loads(report_path.read_text(encoding="utf-8-sig"))
    shots = report.get("shots")
    if not isinstance(shots, list) or not shots:
        errors.append(f"{report_path}: 'shots' must be a non-empty list")
        shots = []

    night_shots: dict[str, dict] = {}
    for s in shots:
        png = s.get("png", "")
        if png.endswith("_night_growth.png"):
            sid = png[: -len("_night_growth.png")]
            night_shots[sid] = s

    for sid in required_species:
        if sid not in night_shots:
            errors.append(f"Missing night shot in report.json for '{sid}'")

    pixel_metrics: dict[str, dict] = {}
    for sid, s in sorted(night_shots.items()):
        png = s["png"]
        p = cat_dir / png
        if not p.is_file() or p.stat().st_size <= 0:
            errors.append(f"Missing or empty night PNG: {p}")
            continue
        if s.get("day_fraction") != 0.8:
            errors.append(f"{png}: expected day_fraction == 0.8, got {s.get('day_fraction')}")
        if s.get("cycle_seconds") != 960:
            errors.append(f"{png}: expected cycle_seconds == 960, got {s.get('cycle_seconds')}")

        metrics = _analyze_night_png(p)
        metrics["bioluminescent_allowed"] = sid in ALLOWED_BIOLUM
        pixel_metrics[sid] = metrics

        if sid not in ALLOWED_BIOLUM:
            if metrics["neon_px"] > 10 or metrics["bright_sat_px"] > 50:
                errors.append(
                    f"Non-nocturnal species '{sid}' exceeds moonlight floor in {png}: {metrics}"
                )

    return {
        "name": "flora_night",
        "passed": len(errors) == 0,
        "report_path": str(report_path),
        "night_species_captured": sorted(night_shots.keys()),
        "pixel_metrics": pixel_metrics,
        "errors": errors,
    }


def validate_fauna(target_dir: Path, name: str, expected_fauna: list[str], expect_slope: bool | None) -> dict:
    errors: list[str] = []
    spec_path = target_dir / "specimens.json"
    if not spec_path.is_file():
        return {"name": name, "passed": False, "errors": [f"Missing {spec_path}"]}

    doc = json.loads(spec_path.read_text(encoding="utf-8-sig"))
    if doc.get("kind") != "fauna":
        errors.append(f"{spec_path}: expected kind=='fauna', got {doc.get('kind')!r}")
    if expect_slope is not None and doc.get("slope_mode") != expect_slope:
        errors.append(f"{spec_path}: expected slope_mode=={expect_slope}, got {doc.get('slope_mode')!r}")
    if doc.get("skipped"):
        errors.append(f"{spec_path}: non-empty skipped list: {doc.get('skipped')}")

    specimens = doc.get("specimens") or []
    by_id = {sp["id"]: sp for sp in specimens if "id" in sp}
    missing_ids = sorted(set(expected_fauna) - set(by_id.keys()))
    if missing_ids:
        errors.append(f"{name}: missing fauna species in specimens.json: {missing_ids}")

    total_images = 0
    for fid in expected_fauna:
        sp = by_id.get(fid)
        if not sp:
            continue
        imgs = sp.get("images") or []
        if len(imgs) != 3:
            errors.append(f"{name}/{fid}: expected 3 shots, got {len(imgs)}")
        for im_entry in imgs:
            total_images += 1
            fn = im_entry.get("file", "")
            p = target_dir / fn
            if not fn or not p.is_file() or p.stat().st_size <= 0:
                errors.append(f"{name}/{fid}: missing or empty PNG '{fn}'")

    expected_count = len(expected_fauna) * 3
    if doc.get("image_count") != expected_count:
        errors.append(f"{name}: expected image_count=={expected_count}, got {doc.get('image_count')}")

    return {
        "name": name,
        "passed": len(errors) == 0,
        "specimens_path": str(spec_path),
        "species_count": len(by_id),
        "image_count": total_images,
        "errors": errors,
    }


def validate_guardians(target_dir: Path) -> dict:
    errors: list[str] = []
    rev_path = target_dir / "guardian_review.json"
    list_path = target_dir / "guardians.json"
    if not rev_path.is_file():
        return {"name": "guardians", "passed": False, "errors": [f"Missing {rev_path}"]}
    if not list_path.is_file():
        errors.append(f"Missing {list_path}")

    rev = json.loads(rev_path.read_text(encoding="utf-8-sig"))
    missing_arch = [a for a in ALL_GUARDIAN_ARCHETYPES if a not in rev]
    if missing_arch:
        errors.append(f"Missing Guardian archetypes in guardian_review.json: {missing_arch}")

    total_pngs = 0
    telemetry_summary: dict[str, dict] = {}
    for arch in ALL_GUARDIAN_ARCHETYPES:
        entry = rev.get(arch)
        if not entry:
            continue
        disp = entry.get("display_name", "")
        if arch in EXPECTED_GUARDIAN_RENAMES:
            want = EXPECTED_GUARDIAN_RENAMES[arch]
            if disp != want:
                errors.append(f"{arch}: display_name expected '{want}', got '{disp}'")

        flat = entry.get("flat")
        if not isinstance(flat, dict):
            errors.append(f"{arch}: missing 'flat' telemetry block")
        else:
            scv = flat.get("skin_contact_valid")
            sole = flat.get("leg_max_sole_penetration_m")
            fps = flat.get("fps_median")
            telemetry_summary[arch] = {
                "display_name": disp,
                "skin_contact_valid": scv,
                "leg_max_sole_penetration_m": sole,
                "fps_median": fps,
            }
            if scv is not True:
                errors.append(f"{arch}: flat.skin_contact_valid expected true, got {scv!r}")
            if sole is None or isinstance(sole, bool) or not isinstance(sole, (int, float)):
                errors.append(f"{arch}: flat.leg_max_sole_penetration_m={sole!r} is invalid (expected finite number)")
            else:
                sole_f = float(sole)
                if not math.isfinite(sole_f):
                    errors.append(f"{arch}: flat.leg_max_sole_penetration_m={sole!r} is not finite")
                elif sole_f < 0.0:
                    errors.append(f"{arch}: flat.leg_max_sole_penetration_m={sole} is negative (< 0.0 m)")
                elif sole_f > 0.020:
                    errors.append(f"{arch}: flat.leg_max_sole_penetration_m={sole} exceeds 0.020 m")
            if fps != 30:
                errors.append(f"{arch}: flat.fps_median expected 30, got {fps!r}")

        shots = entry.get("screenshots") or []
        if not isinstance(shots, list):
            errors.append(f"{arch}: 'screenshots' must be a list, got {type(shots).__name__}")
            shots = []
        elif len(shots) != 10:
            errors.append(f"{arch}: expected 10 screenshots, got {len(shots)}")
        elif len(set(shots)) != 10:
            errors.append(f"{arch}: expected 10 unique screenshot filenames, got {len(set(shots))} unique")
        for fn in shots:
            if not isinstance(fn, str) or not fn:
                errors.append(f"{arch}: invalid screenshot filename {fn!r}")
                continue
            total_pngs += 1
            p = target_dir / fn
            if not p.is_file() or p.stat().st_size <= 0:
                errors.append(f"{arch}: missing or empty Guardian PNG '{fn}'")

    if list_path.is_file():
        glist = json.loads(list_path.read_text(encoding="utf-8-sig"))
        if glist.get("image_count") != 100:
            errors.append(f"guardians.json: expected image_count == 100, got {glist.get('image_count')}")
        g_images = glist.get("images")
        if not isinstance(g_images, list) or len(g_images) != 100:
            actual_len = len(g_images) if isinstance(g_images, list) else type(g_images).__name__
            errors.append(f"guardians.json: expected 100 entries in 'images', got {actual_len}")
        for idx, im in enumerate(g_images if isinstance(g_images, list) else []):
            if not isinstance(im, dict):
                errors.append(f"guardians.json: images[{idx}] must be an object, got {type(im).__name__}")
                continue
            fn = im.get("file", "")
            if not isinstance(fn, str) or not fn:
                errors.append(f"guardians.json: images[{idx}] missing valid 'file' string")
                continue
            p = target_dir / fn
            if not p.is_file() or p.stat().st_size <= 0:
                errors.append(f"guardians.json: missing or empty PNG '{fn}'")

    return {
        "name": "guardians",
        "passed": len(errors) == 0,
        "review_path": str(rev_path),
        "archetypes_found": len([a for a in ALL_GUARDIAN_ARCHETYPES if a in rev]),
        "png_count": total_pngs,
        "telemetry": telemetry_summary,
        "errors": errors,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate Vivarium E2E capture directories")
    parser.add_argument("--repo-root", type=Path, default=Path(r"e:\Vivarium"))
    parser.add_argument("--captures-dir", type=Path, default=None)
    parser.add_argument("--flora-day", type=Path, default=None)
    parser.add_argument("--flora-night", type=Path, default=None)
    parser.add_argument("--fauna-flat", type=Path, default=None)
    parser.add_argument("--fauna-slope", type=Path, default=None)
    parser.add_argument("--guardians", type=Path, default=None)
    parser.add_argument("--flora-species", default="")
    parser.add_argument("--night-species", default="")
    parser.add_argument("--json-out", type=Path, default=None)
    args = parser.parse_args()

    all_flora, all_fauna = _load_expected_ids(args.repo_root)
    flora_expected = [s.strip() for s in args.flora_species.split(",") if s.strip()] if args.flora_species else all_flora
    night_expected = [s.strip() for s in args.night_species.split(",") if s.strip()] if args.night_species else DEFAULT_NIGHT_SPECIES

    targets = {
        "flora_day": args.flora_day,
        "flora_night": args.flora_night,
        "fauna_flat": args.fauna_flat,
        "fauna_slope": args.fauna_slope,
        "guardians": args.guardians,
    }
    if args.captures_dir:
        for k in list(targets.keys()):
            if targets[k] is None:
                targets[k] = args.captures_dir / k

    if not any(v is not None for v in targets.values()):
        parser.error("Provide --captures-dir or at least one section directory (--flora-day, --guardians, etc.)")

    results: dict[str, dict] = {}
    if targets["flora_day"] is not None:
        results["flora_day"] = validate_flora_day(targets["flora_day"], flora_expected)
    if targets["flora_night"] is not None:
        results["flora_night"] = validate_flora_night(targets["flora_night"], night_expected)
    if targets["fauna_flat"] is not None:
        results["fauna_flat"] = validate_fauna(targets["fauna_flat"], "fauna_flat", all_fauna, False)
    if targets["fauna_slope"] is not None:
        results["fauna_slope"] = validate_fauna(targets["fauna_slope"], "fauna_slope", all_fauna, True)
    if targets["guardians"] is not None:
        results["guardians"] = validate_guardians(targets["guardians"])

    overall = all(r["passed"] for r in results.values())
    payload = {"passed": overall, "results": results}
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps(payload, indent=2), encoding="utf-8")

    for k, res in results.items():
        status = "PASS" if res["passed"] else "FAIL"
        print(f"[{status}] {k}")
        for err in res["errors"]:
            print(f"  - {err}")

    return 0 if overall else 1


if __name__ == "__main__":
    sys.exit(main())
