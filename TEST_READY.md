# E2E Test Suite Ready — Vivarium E2E Testing Track (Iteration 4)

## Test Runner
- Commands:
  - `python e:\Vivarium\experiments\e2e_species_gate\verify_checklist.py`
  - `python e:\Vivarium\experiments\e2e_species_gate\verify_static_and_sim.py --check all`
  - `powershell -NoProfile -ExecutionPolicy Bypass -File e:\Vivarium\experiments\e2e_species_gate\run_sequential_captures.ps1 -DryRun`
- Expected: Exit code `0` across all checks.

## Coverage Summary
| Tier | Count | Description |
|------|------:|-------------|
| 1. Feature Coverage | 20+ | Feature inventory coverage across species checklist, biolum, guardian captures |
| 2. Boundary & Corner | 20+ | Boundary value analysis on penetration depths, uniqueness, shader regex guards |
| 3. Cross-Feature | ✓ | Pairwise interaction verification between checklist tags, JSON ID stem matching, and shader statements |
| 4. Real-World Application | 5 | End-to-end simulation verification harnesses (`biolum`, `s8`, checklist parity, dry-run capture pipeline) |
| **Total** | **50+** | Plus 27 adversarial probes passing |
