"""Static and filesystem verification gates for Vivarium 152-species E2E gate.

Checks:
  - biolum: Zero new bioluminescence across 125 flora JSONs, NightFloraMaterials.cs,
            flora.gdshader, and leaf.gdshader.
  - s8:     Guardian asset cleanup under game/assets/guardians/ (0 *.TMP / *~RF*,
            0 orphaned .import files, 10 guardian.glb files, >=83 non-empty guardian_*.png).
"""
from __future__ import annotations

import argparse
import glob
import json
import os
import re
import sys
from pathlib import Path

ALLOWED_BIOLUM_SPECIES = frozenset({
    "ghostbonnet",
    "glowbriar",
    "lanternsedge",
    "moonfern",
    "siltstars",
    "starmoss",
    "tidebell",
})


def _strip_c_comments(text: str) -> str:
    return re.sub(r"//[^\n]*|/\*.*?\*/", " ", text, flags=re.DOTALL)


def _extract_shader_statements(clean_shader: str) -> list[tuple[str, bool]]:
    """Split comment-stripped shader into (normalized_stmt, in_diag_block) pairs."""
    diag_header_re = re.compile(r"^if\s*\(\s*tissue_material_diagnostic\s*!=\s*0\s*\)$")
    stmts: list[tuple[str, bool]] = []
    buf: list[str] = []
    block_stack: list[bool] = []
    for ch in clean_shader:
        if ch == "{":
            header = " ".join("".join(buf).split())
            buf.clear()
            block_stack.append(bool(diag_header_re.match(header)))
        elif ch == "}":
            rem = " ".join("".join(buf).split())
            buf.clear()
            if rem:
                stmts.append((rem, any(block_stack)))
            if block_stack:
                block_stack.pop()
        elif ch == ";":
            stmt = " ".join("".join(buf).split())
            buf.clear()
            if stmt:
                stmts.append((stmt, any(block_stack)))
        else:
            buf.append(ch)
    tail = " ".join("".join(buf).split())
    if tail:
        stmts.append((tail, any(block_stack)))
    return stmts


def check_biolum(repo_root: Path) -> dict:
    errors: list[str] = []
    flora_dir = repo_root / "game" / "content" / "flora"
    json_files = sorted(flora_dir.glob("*.json"))

    if len(json_files) != 125:
        errors.append(f"Expected 125 flora JSON files in {flora_dir}, found {len(json_files)}")

    seen_ids: dict[str, str] = {}
    found_biolum: dict[str, dict] = {}
    for p in json_files:
        with p.open("r", encoding="utf-8-sig") as f:
            data = json.load(f)
        raw_id = data.get("id")
        if not isinstance(raw_id, str) or not raw_id.strip():
            errors.append(f"Flora JSON {p.name} missing valid string 'id'")
            sid = p.stem
        else:
            sid = raw_id
            if sid != p.stem:
                errors.append(f"Flora JSON {p.name} has id '{sid}' != filename stem '{p.stem}'")
            if sid in seen_ids:
                errors.append(f"Duplicate flora id '{sid}' in {seen_ids[sid]} and {p.name}")
            else:
                seen_ids[sid] = p.name
        visual = data.get("visual") or {}
        strength = float(visual.get("bioluminescenceStrength") or 0.0)
        color = visual.get("bioluminescenceColor") or []
        has_nonzero_color = any(float(c) > 0.0 for c in color)
        tags = data.get("tags") or []
        has_tag = "bioluminescent" in tags

        if strength > 0.0 or has_nonzero_color or has_tag:
            found_biolum[sid] = {
                "file": p.name,
                "strength": strength,
                "color": color,
                "has_tag": has_tag,
            }

    found_set = set(found_biolum.keys())
    extra = sorted(found_set - ALLOWED_BIOLUM_SPECIES)
    missing = sorted(ALLOWED_BIOLUM_SPECIES - found_set)
    if extra:
        errors.append(f"Disallowed bioluminescent flora JSONs detected: {extra}")
    if missing:
        errors.append(f"Expected allowed nocturnal flora missing bioluminescence: {missing}")

    for sid in sorted(found_set & ALLOWED_BIOLUM_SPECIES):
        info = found_biolum[sid]
        if info["strength"] <= 0.0:
            errors.append(f"Allowed nocturnal species '{sid}' has bioluminescenceStrength <= 0")
        if not any(float(c) > 0.0 for c in info["color"]):
            errors.append(f"Allowed nocturnal species '{sid}' has zero bioluminescenceColor")

    # Inspect NightFloraMaterials.cs
    night_cs = repo_root / "game" / "Render" / "NightFloraMaterials.cs"
    if not night_cs.is_file():
        errors.append(f"Missing {night_cs}")
    else:
        cs_raw = night_cs.read_text(encoding="utf-8-sig")
        cs_text = _strip_c_comments(cs_raw)
        guard_re = re.compile(
            r"if\s*\(\s*strength\s*<=\s*0\s*\|\|\s*tint\s*==\s*Vector3\.Zero\s*\)\s*return\s*;"
        )
        if not guard_re.search(cs_text):
            errors.append("NightFloraMaterials.cs is missing early-return guard: if (strength <= 0 || tint == Vector3.Zero) return;")

        strength_param_re = re.compile(
            r'SetShaderParameter\(\s*"bioluminescence_strength"\s*,\s*([^;]+?)\)\s*;',
            flags=re.DOTALL,
        )
        raw_calls = re.findall(r'SetShaderParameter\(\s*"bioluminescence_strength"\s*,', cs_text)
        matches = strength_param_re.findall(cs_text)
        normalized_matches = [" ".join(m.split()) for m in matches]
        allowed_strength_re = re.compile(r"^strength\s*\*\s*EmissionGain$")
        if len(raw_calls) != len(matches):
            errors.append(
                f"Unparsed bioluminescence_strength SetShaderParameter call(s) in NightFloraMaterials.cs: "
                f"found {len(raw_calls)} call(s), parsed {len(matches)}"
            )
        if not normalized_matches or any(not allowed_strength_re.match(m) for m in normalized_matches):
            errors.append(f"Unexpected bioluminescence_strength assignment in NightFloraMaterials.cs: {normalized_matches}")

    # Ensure no other C# renderer hardcodes positive bioluminescence_strength
    render_dir = repo_root / "game" / "Render"
    for cs_path in sorted(render_dir.rglob("*.cs")):
        if cs_path.resolve() == night_cs.resolve():
            continue
        text = cs_path.read_text(encoding="utf-8-sig")
        if "bioluminescence_strength" in text or "BioluminescenceStrength" in text:
            # Allow read-only guard checks like `sp.BioluminescenceStrength <= 0`
            for lineno, line in enumerate(text.splitlines(), 1):
                if "bioluminescence_strength" in line:
                    errors.append(
                        f"Unexpected bioluminescence_strength reference outside NightFloraMaterials.cs at {cs_path.name}:{lineno}: {line.strip()}"
                    )

    # Inspect flora.gdshader and leaf.gdshader
    factor_re = re.compile(r"^(?:[A-Za-z_][A-Za-z0-9_]*|\d+(?:\.\d+)?)$")
    emission_assign_re = re.compile(
        r"\bEMISSION\b(?:\s*\.\s*[rgbaRGBAxyzwXYZW]+|\s*\[[^\]]+\])*\s*[+\-*/]?=(?!=)"
    )

    def _is_pure_repr_sky_bounce(stmt: str) -> bool:
        m = re.match(
            r"^if\s*\(\s*repr_skyvis_strength\s*>\s*0\.0\s*\)\s*EMISSION\s*\+=\s*repr_sky_bounce\(",
            stmt,
        )
        if not m:
            return False
        depth = 1
        idx = m.end()
        while idx < len(stmt) and depth > 0:
            ch = stmt[idx]
            if ch == "(":
                depth += 1
            elif ch == ")":
                depth -= 1
            idx += 1
        return depth == 0 and idx == len(stmt)

    def _is_biolum_product(stmt: str) -> tuple[bool, str]:
        m = re.match(r"^EMISSION\s*([+\-*/]?=)\s*(.+)$", stmt)
        if not m:
            return False, ""
        op, rhs = m.group(1), m.group(2).strip()
        if op not in ("=", "+="):
            return False, op
        factors = [f.strip() for f in rhs.split("*")]
        if (
            factors
            and all(factor_re.match(f) for f in factors)
            and "bioluminescence_color" in factors
            and "bioluminescence_strength" in factors
        ):
            return True, op
        return False, op

    for shader_name in ("flora.gdshader", "leaf.gdshader"):
        shader_path = repo_root / "game" / "Shaders" / shader_name
        if not shader_path.is_file():
            errors.append(f"Missing shader {shader_path}")
            continue
        raw_shader = shader_path.read_text(encoding="utf-8-sig")
        clean_shader = _strip_c_comments(raw_shader)
        statements = _extract_shader_statements(clean_shader)
        emission_stmts = [
            (stmt, in_diag) for stmt, in_diag in statements if emission_assign_re.search(stmt)
        ]
        if not emission_stmts:
            errors.append(f"No EMISSION assignment found in {shader_name}")
        else:
            has_primary_gated = False
            for stmt, in_diag in emission_stmts:
                is_prod, op = _is_biolum_product(stmt)
                if is_prod:
                    if op == "=":
                        has_primary_gated = True
                    continue
                if (in_diag and re.fullmatch(r"EMISSION\s*=\s*display", stmt)) or re.fullmatch(
                    r"if\s*\(\s*tissue_material_diagnostic\s*!=\s*0\s*\)\s*EMISSION\s*=\s*display",
                    stmt,
                ):
                    continue
                if _is_pure_repr_sky_bounce(stmt):
                    continue
                errors.append(f"Ungated EMISSION assignment in {shader_name}: {stmt}")
            if not has_primary_gated:
                errors.append(
                    f"{shader_name} lacks primary bioluminescence_color * bioluminescence_strength EMISSION gate"
                )

    return {
        "name": "biolum",
        "passed": len(errors) == 0,
        "flora_json_count": len(json_files),
        "bioluminescent_species": sorted(found_set),
        "allowed_species": sorted(ALLOWED_BIOLUM_SPECIES),
        "errors": errors,
    }


def check_s8(repo_root: Path) -> dict:
    errors: list[str] = []
    guardians_dir = repo_root / "game" / "assets" / "guardians"
    if not guardians_dir.is_dir():
        return {
            "name": "s8",
            "passed": False,
            "errors": [f"Missing guardians directory: {guardians_dir}"],
        }

    all_rel_files: set[str] = set()
    tmp_files: list[str] = []
    import_files: list[str] = []
    glb_files: list[str] = []
    empty_glbs: list[str] = []
    guardian_pngs: list[str] = []
    empty_guardian_pngs: list[str] = []

    for dirpath, _, filenames in os.walk(guardians_dir):
        for fname in filenames:
            full = Path(dirpath) / fname
            rel = str(full.relative_to(guardians_dir)).replace("\\", "/")
            all_rel_files.add(rel)
            upper = fname.upper()
            if upper.endswith(".TMP") or "~RF" in upper:
                tmp_files.append(rel)
            if fname.endswith(".import"):
                import_files.append(rel)
            if fname == "guardian.glb":
                glb_files.append(rel)
                if full.stat().st_size <= 0:
                    empty_glbs.append(rel)
            if fname.startswith("guardian_") and fname.endswith(".png"):
                guardian_pngs.append(rel)
                if full.stat().st_size <= 0:
                    empty_guardian_pngs.append(rel)

    orphaned_imports = sorted(
        imp for imp in import_files if imp[:-len(".import")] not in all_rel_files
    )

    if tmp_files:
        errors.append(f"Found {len(tmp_files)} temporary/conflict files (*.TMP / *~RF*): {sorted(tmp_files)}")
    if orphaned_imports:
        errors.append(f"Found {len(orphaned_imports)} orphaned .import files: {orphaned_imports}")
    if len(glb_files) != 10:
        errors.append(f"Expected 10 guardian.glb files, found {len(glb_files)}: {sorted(glb_files)}")
    if empty_glbs:
        errors.append(f"Found empty guardian.glb files: {sorted(empty_glbs)}")
    if len(guardian_pngs) < 83:
        errors.append(f"Expected >= 83 guardian_*.png files, found {len(guardian_pngs)}")
    if empty_guardian_pngs:
        errors.append(f"Found empty guardian_*.png files: {sorted(empty_guardian_pngs)}")

    return {
        "name": "s8",
        "passed": len(errors) == 0,
        "tmp_files": sorted(tmp_files),
        "orphaned_imports": orphaned_imports,
        "glb_count": len(glb_files),
        "empty_glbs": sorted(empty_glbs),
        "guardian_png_count": len(guardian_pngs),
        "empty_guardian_pngs": sorted(empty_guardian_pngs),
        "errors": errors,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Static E2E checks (biolum, s8)")
    parser.add_argument("--repo-root", default=r"e:\Vivarium")
    parser.add_argument("--check", choices=["all", "biolum", "s8"], default="all")
    parser.add_argument("--json-out", default="")
    args = parser.parse_args()

    repo_root = Path(args.repo_root)
    results: dict[str, dict] = {}

    if args.check in ("all", "biolum"):
        results["biolum"] = check_biolum(repo_root)
    if args.check in ("all", "s8"):
        results["s8"] = check_s8(repo_root)

    all_passed = all(r["passed"] for r in results.values())
    payload = {"passed": all_passed, "checks": results}

    if args.json_out:
        out_path = Path(args.json_out)
        out_path.parent.mkdir(parents=True, exist_ok=True)
        out_path.write_text(json.dumps(payload, indent=2), encoding="utf-8")

    for name, res in results.items():
        status = "PASS" if res["passed"] else "FAIL"
        print(f"[{status}] {name}")
        for err in res["errors"]:
            print(f"  - {err}")

    return 0 if all_passed else 1


if __name__ == "__main__":
    sys.exit(main())
