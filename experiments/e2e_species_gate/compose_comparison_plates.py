"""Compose before/after comparison plates against the Nov 22 / Nov 25 baselines.

Plates generated:
  - flora_day:   Batched via experiments/plant_catalog_test/compose_before_after.py
  - flora_night: PIL side-by-side plates vs verify_final_night (annotates NO NIGHT BASELINE
                 for lanternsedge, siltstars, starmoss, and spot-check species without night baselines)
  - fauna:       PIL side-by-side plates (close_a, close_b, medium) vs fauna_gallery (+ fauna_slope)
  - guardians:   PIL side-by-side plates (closeup, side, feet, feed, motion_0, motion_3) vs guardian_latest
"""
from __future__ import annotations

import argparse
import json
import shutil
import subprocess
import sys
import tempfile
from contextlib import nullcontext
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

FONT_PATH = Path("C:/Windows/Fonts/segoeui.ttf")

DEFAULT_BASE_FLORA_DAY = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\19a03025-50c2-4cab-a403-833415876e8d\scratch\verify_final\plant_catalog"
)
DEFAULT_BASE_FLORA_NIGHT = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\19a03025-50c2-4cab-a403-833415876e8d\scratch\verify_final_night\plant_catalog"
)
DEFAULT_BASE_FAUNA = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\e4247bee-0dee-419f-8712-5a90c8567bca\fauna_gallery"
)
DEFAULT_BASE_GUARDIANS = Path(
    r"C:\Users\Chris\.gemini\antigravity\brain\fc04ef32-9657-4d73-80aa-17c4171086e1\scratch\guardian_latest"
)
COMPOSE_SCRIPT = Path(r"e:\Vivarium\experiments\plant_catalog_test\compose_before_after.py")

GUARDIAN_SHOTS = ["closeup", "side", "feet", "feed", "motion_0", "motion_3"]


def _load_font(size: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    if FONT_PATH.is_file():
        return ImageFont.truetype(str(FONT_PATH), size)
    return ImageFont.load_default()


def _resolve_plant_catalog_parent_and_dir(p: Path) -> tuple[Path, Path]:
    if (p / "plant_catalog").is_dir():
        return p, p / "plant_catalog"
    return p.parent, p


def _fit_tile(img_path: Path, size: tuple[int, int], crop_plant: bool = False) -> Image.Image:
    with Image.open(img_path) as im:
        rgb = im.convert("RGB")
        if crop_plant and rgb.size == (1600, 900):
            rgb = rgb.crop((200, 80, 1400, 800))
        return rgb.resize(size, Image.Resampling.LANCZOS)


def _placeholder_tile(size: tuple[int, int], text: str, bg: str = "#2a2d34") -> Image.Image:
    im = Image.new("RGB", size, bg)
    draw = ImageDraw.Draw(im)
    font = _load_font(18)
    draw.rectangle([2, 2, size[0] - 3, size[1] - 3], outline="#6d7480", width=2)
    draw.multiline_text((18, size[1] // 2 - 20), text, font=font, fill="#e6d6a8")
    return im


def compose_flora_day(after_dir: Path, base_dir: Path, out_dir: Path, batch_size: int, species_filter: list[str] | None) -> list[Path]:
    after_parent, after_cat = _resolve_plant_catalog_parent_and_dir(after_dir)
    needs_staging = not (after_dir / "plant_catalog").is_dir() and after_dir.name != "plant_catalog"
    if species_filter:
        ids = species_filter
    else:
        ids = sorted(
            p.name[: -len("_growth.png")]
            for p in after_cat.glob("*_growth.png")
            if not p.name.endswith(("_side_growth.png", "_high_growth.png", "_foliage_growth.png", "_night_growth.png",
                                    "_base_growth.png", "_junction_growth.png", "_branch_join_growth.png",
                                    "_seedhead_growth.png", "_berries_growth.png", "_burls_growth.png", "_cavity_growth.png"))
        )

    out_sub = out_dir / "flora_day"
    out_sub.mkdir(parents=True, exist_ok=True)
    generated: list[Path] = []
    cm = tempfile.TemporaryDirectory(prefix="compose_flora_day_") if needs_staging else nullcontext(None)
    with cm as tmp_dir:
        if tmp_dir is not None:
            after_parent = Path(tmp_dir)
            staged_cat = after_parent / "plant_catalog"
            staged_cat.mkdir(parents=True, exist_ok=True)
            for sid in ids:
                src_png = after_cat / f"{sid}_growth.png"
                if src_png.is_file():
                    shutil.copy2(src_png, staged_cat / src_png.name)

        for i in range(0, len(ids), batch_size):
            chunk = ids[i : i + batch_size]
            pairs = []
            for sid in chunk:
                b_png = base_dir / f"{sid}_growth.png"
                if b_png.is_file() and (after_cat / f"{sid}_growth.png").is_file():
                    pairs.append(f"{sid}={b_png}")
            if not pairs:
                continue
            plate_path = out_sub / f"plate_flora_day_{i // batch_size + 1:02d}.jpg"
            title = f"Flora Daylight Before/After — Batch {i // batch_size + 1} ({chunk[0]}..{chunk[-1]})"
            cmd = [sys.executable, str(COMPOSE_SCRIPT), str(plate_path), title, str(after_parent)] + pairs
            subprocess.run(cmd, check=True)
            generated.append(plate_path)
    return generated


def compose_flora_night(after_dir: Path, base_dir: Path, out_dir: Path, batch_size: int) -> list[Path]:
    _, after_cat = _resolve_plant_catalog_parent_and_dir(after_dir)
    night_pngs = sorted(after_cat.glob("*_night_growth.png"))
    ids = [p.name[: -len("_night_growth.png")] for p in night_pngs]
    if not ids:
        return []

    out_sub = out_dir / "flora_night"
    out_sub.mkdir(parents=True, exist_ok=True)
    font_hdr = _load_font(28)
    font_lbl = _load_font(20)
    tile_w, tile_h = 480, 288
    row_h = 330
    generated: list[Path] = []

    for i in range(0, len(ids), batch_size):
        chunk = ids[i : i + batch_size]
        sheet = Image.new("RGB", (1400, 72 + row_h * len(chunk)), "#161b22")
        draw = ImageDraw.Draw(sheet)
        draw.text(
            (24, 16),
            f"Flora Night Before/After — Batch {i // batch_size + 1} ({len(chunk)} spp.)",
            font=font_hdr,
            fill="#f0eee4",
        )
        for row_idx, sid in enumerate(chunk):
            y = 72 + row_idx * row_h
            draw.text((24, y + 40), sid, font=font_lbl, fill="#f0eee4")
            b_png = base_dir / f"{sid}_night_growth.png"
            if b_png.is_file():
                b_tile = _fit_tile(b_png, (tile_w, tile_h), crop_plant=True)
            else:
                b_tile = _placeholder_tile((tile_w, tile_h), f"NO NIGHT BASELINE\n({sid})")
            a_tile = _fit_tile(after_cat / f"{sid}_night_growth.png", (tile_w, tile_h), crop_plant=True)
            sheet.paste(b_tile, (280, y + 28))
            sheet.paste(a_tile, (820, y + 28))
            draw.text((280, y + 4), "BEFORE (night)", font=font_lbl, fill="#b7c0ce")
            draw.text((820, y + 4), "AFTER (night)", font=font_lbl, fill="#a8e6cf")

        plate_path = out_sub / f"plate_flora_night_{i // batch_size + 1:02d}.jpg"
        sheet.save(plate_path, quality=90, subsampling=0)
        generated.append(plate_path)
    return generated


def compose_fauna(after_flat: Path, after_slope: Path | None, base_dir: Path, out_dir: Path, batch_size: int) -> list[Path]:
    spec_flat = json.loads((after_flat / "specimens.json").read_text(encoding="utf-8-sig"))
    base_spec = json.loads((base_dir / "specimens.json").read_text(encoding="utf-8-sig"))
    base_by_id = {sp["id"]: sp for sp in base_spec.get("specimens", [])}
    slope_by_id: dict[str, dict] = {}
    if after_slope and (after_slope / "specimens.json").is_file():
        spec_slope = json.loads((after_slope / "specimens.json").read_text(encoding="utf-8-sig"))
        slope_by_id = {sp["id"]: sp for sp in spec_slope.get("specimens", [])}

    fauna_items = spec_flat.get("specimens", [])
    out_sub = out_dir / "fauna"
    out_sub.mkdir(parents=True, exist_ok=True)
    font_hdr = _load_font(26)
    font_lbl = _load_font(18)
    tile_w, tile_h = 320, 180
    has_slope = bool(slope_by_id)
    cols = 9 if has_slope else 6
    row_h = 230
    width = 240 + cols * (tile_w + 12)
    generated: list[Path] = []

    for i in range(0, len(fauna_items), batch_size):
        chunk = fauna_items[i : i + batch_size]
        sheet = Image.new("RGB", (width, 70 + row_h * len(chunk)), "#1e2329")
        draw = ImageDraw.Draw(sheet)
        draw.text(
            (20, 14),
            f"Fauna Before/After — Batch {i // batch_size + 1} ({chunk[0]['id']}..{chunk[-1]['id']})",
            font=font_hdr,
            fill="#f0eee4",
        )
        for r_idx, sp in enumerate(chunk):
            fid = sp["id"]
            y = 70 + r_idx * row_h
            draw.text((16, y + 30), f"{fid}\n({sp.get('name', '')})", font=font_lbl, fill="#f0eee4")
            b_imgs = (base_by_id.get(fid) or {}).get("images", [])
            a_imgs = sp.get("images", [])
            s_imgs = (slope_by_id.get(fid) or {}).get("images", [])

            groups = [("BEFORE", base_dir, b_imgs), ("AFTER_FLAT", after_flat, a_imgs)]
            if has_slope:
                groups.append(("AFTER_SLOPE", after_slope, s_imgs))

            col = 0
            for tag, folder, imgs in groups:
                for shot_idx in range(3):
                    x = 230 + col * (tile_w + 12)
                    if shot_idx < len(imgs) and folder is not None:
                        img_p = folder / imgs[shot_idx]["file"]
                        tile = _fit_tile(img_p, (tile_w, tile_h)) if img_p.is_file() else _placeholder_tile((tile_w, tile_h), "MISSING")
                        shot_lbl = imgs[shot_idx]["file"].split(f"{fid}_", 1)[-1].replace(".png", "")
                    else:
                        tile = _placeholder_tile((tile_w, tile_h), "N/A")
                        shot_lbl = f"slot_{shot_idx}"
                    sheet.paste(tile, (x, y + 28))
                    draw.text((x, y + 4), f"{tag}: {shot_lbl}", font=font_lbl, fill="#cbd5e1")
                    col += 1

        plate_path = out_sub / f"plate_fauna_{i // batch_size + 1:02d}.jpg"
        sheet.save(plate_path, quality=90, subsampling=0)
        generated.append(plate_path)
    return generated


def compose_guardians(after_dir: Path, base_dir: Path, out_dir: Path) -> list[Path]:
    rev_path = after_dir / "guardian_review.json"
    rev = json.loads(rev_path.read_text(encoding="utf-8-sig")) if rev_path.is_file() else {}
    base_rev_path = base_dir / "guardian_review.json"
    base_rev = json.loads(base_rev_path.read_text(encoding="utf-8-sig")) if base_rev_path.is_file() else {}

    archetypes = list(rev.keys()) if rev else sorted(
        {p.name.split("_closeup.png")[0] for p in after_dir.glob("*_closeup.png")}
    )

    out_sub = out_dir / "guardians"
    out_sub.mkdir(parents=True, exist_ok=True)
    font_hdr = _load_font(26)
    font_lbl = _load_font(18)
    tile_w, tile_h = 360, 202
    cols = len(GUARDIAN_SHOTS)
    width = 40 + cols * (tile_w + 12)
    height = 70 + 2 * (tile_h + 44)
    generated: list[Path] = []

    for arch in archetypes:
        sheet = Image.new("RGB", (width, height), "#1c2026")
        draw = ImageDraw.Draw(sheet)
        a_info = rev.get(arch, {})
        b_info = base_rev.get(arch, {})
        a_flat = a_info.get("flat") or {}
        b_flat = b_info.get("flat") or {}
        title = (
            f"Guardian {arch} | BEFORE: {b_info.get('display_name', '?')} "
            f"(sole={b_flat.get('leg_max_sole_penetration_m', '?')}m) "
            f"-> AFTER: {a_info.get('display_name', '?')} "
            f"(sole={a_flat.get('leg_max_sole_penetration_m', '?')}m, fps={a_flat.get('fps_median', '?')})"
        )
        draw.text((20, 14), title, font=font_hdr, fill="#f0eee4")

        for row_idx, (row_lbl, folder) in enumerate((("BEFORE", base_dir), ("AFTER", after_dir))):
            y = 66 + row_idx * (tile_h + 44)
            for c_idx, shot in enumerate(GUARDIAN_SHOTS):
                x = 20 + c_idx * (tile_w + 12)
                img_p = folder / f"{arch}_{shot}.png"
                tile = _fit_tile(img_p, (tile_w, tile_h)) if img_p.is_file() else _placeholder_tile((tile_w, tile_h), f"MISSING\n{img_p.name}")
                sheet.paste(tile, (x, y + 24))
                draw.text((x, y), f"{row_lbl}: {shot}", font=font_lbl, fill="#d7e0ea")

        plate_path = out_sub / f"plate_guardian_{arch}.jpg"
        sheet.save(plate_path, quality=90, subsampling=0)
        generated.append(plate_path)
    return generated


def main() -> int:
    parser = argparse.ArgumentParser(description="Compose before/after comparison plates")
    parser.add_argument("--captures-dir", type=Path, default=None)
    parser.add_argument("--flora-day", type=Path, default=None)
    parser.add_argument("--flora-night", type=Path, default=None)
    parser.add_argument("--fauna-flat", type=Path, default=None)
    parser.add_argument("--fauna-slope", type=Path, default=None)
    parser.add_argument("--guardians", type=Path, default=None)
    parser.add_argument("--base-flora-day", type=Path, default=DEFAULT_BASE_FLORA_DAY)
    parser.add_argument("--base-flora-night", type=Path, default=DEFAULT_BASE_FLORA_NIGHT)
    parser.add_argument("--base-fauna", type=Path, default=DEFAULT_BASE_FAUNA)
    parser.add_argument("--base-guardians", type=Path, default=DEFAULT_BASE_GUARDIANS)
    parser.add_argument("--out-dir", type=Path, default=None)
    parser.add_argument("--batch-size", type=int, default=8)
    parser.add_argument("--flora-species", default="")
    parser.add_argument("--only", choices=["all", "flora_day", "flora_night", "fauna", "guardians"], default="all")
    args = parser.parse_args()

    flora_day = args.flora_day or (args.captures_dir / "flora_day" if args.captures_dir else None)
    flora_night = args.flora_night or (args.captures_dir / "flora_night" if args.captures_dir else None)
    fauna_flat = args.fauna_flat or (args.captures_dir / "fauna_flat" if args.captures_dir else None)
    fauna_slope = args.fauna_slope or (args.captures_dir / "fauna_slope" if args.captures_dir else None)
    guardians = args.guardians or (args.captures_dir / "guardians" if args.captures_dir else None)

    out_dir = args.out_dir or ((args.captures_dir / "plates") if args.captures_dir else Path(r"e:\Vivarium\build\e2e_species_gate\plates"))
    out_dir.mkdir(parents=True, exist_ok=True)
    species_filter = [s.strip() for s in args.flora_species.split(",") if s.strip()] or None

    all_plates: list[Path] = []
    if args.only in ("all", "flora_day") and flora_day and flora_day.is_dir():
        all_plates.extend(compose_flora_day(flora_day, args.base_flora_day, out_dir, args.batch_size, species_filter))
    if args.only in ("all", "flora_night") and flora_night and flora_night.is_dir():
        all_plates.extend(compose_flora_night(flora_night, args.base_flora_night, out_dir, args.batch_size))
    if args.only in ("all", "fauna") and fauna_flat and fauna_flat.is_dir():
        all_plates.extend(compose_fauna(fauna_flat, fauna_slope if (fauna_slope and fauna_slope.is_dir()) else None, args.base_fauna, out_dir, min(args.batch_size, 5)))
    if args.only in ("all", "guardians") and guardians and guardians.is_dir():
        all_plates.extend(compose_guardians(guardians, args.base_guardians, out_dir))

    print(f"Composed {len(all_plates)} comparison plate(s) under {out_dir}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
