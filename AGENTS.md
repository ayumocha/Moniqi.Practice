# Workspace Instructions

Read `README.md`, `Sources/DEVELOPMENT.md`, `Sources/DEVELOPMENT-HANDOFF.md`, and `Sources/ACTIVE-DEVELOPMENT-PLAN.md` before implementation. For native runtime and scenario authoring conventions, also read `Native/Runtime/AGENTS.md`.

## Isshoni development principles

2027-01-01 CST · Keep solo and small-group practice focused on learning mechanics. Check the [Isshoni roadmap](Sources/ACTIVE-DEVELOPMENT-PLAN.md#isshoni-roadmap) and [current handoff](Sources/DEVELOPMENT-HANDOFF.md#isshoni-field-status) before choosing work. The roadmap governs Isshoni priorities alongside the permanent contracts below.

- Optimize for friends entering together, practicing the MMW Bird PF strategy with AI filling empty seats, retrying quickly and returning safely to the inn. Preserve manual control and actual mechanic consequences.
- Start from a reported problem or an explicit request. Name the player-visible outcome and how to verify it. Prefer existing controls and the smallest change at the responsible module. Stop once the outcome and affected regressions pass.
- Use the existing AI damage, AI healing and party reduction controls for practice difficulty. Keep authentic timings and assignments where players rely on them. Never hide incorrect mechanics, lost input or desynchronization by increasing bonuses.
- Defer speculative rewrites, additional realism and unrelated fixes. If diagnosis materially expands scope or runtime, tell the user what changed, why it matters and what remains. Follow the [change-specific checks](Sources/DEVELOPMENT.md#isshoni-change-workflow) and retain the release and safety requirements below.
- The current milestone is player testing of 0.2.2. Wait for the group's feedback or a new explicit request before resuming implementation. A roadmap entry alone does not authorize implementation, game interaction, deployment or publication.

## 1. Encounter Core & Acceptance Contract

For new or changed encounters, follow the permanent **Shared encounter core and acceptance** section at §1 of `Sources/ACTIVE-DEVELOPMENT-PLAN.md`:
- Combat, audiovisual presentation, frame-time performance, and ordinary full-duty completion are core deliverables.
- Reuse the versioned 21-job combat rules (`Sources/Combat/Rules/cn-2026.10.06/`), shared action policies (`Core/Combat/`), shared core regression (`Tools/encounter-validation/test-encounter-core.ps1`), and unified field evidence gate (`Tools/ControlBridgeCli/Verify-EncounterFieldRun.ps1` + `Tools/encounter-validation/audit-continuous-pull.py`) across duties.
- Keep duty-specific timings, boss HP gates, actor choreography, CN pickup strategy assignments, and cues inside the duty's own `Scenarios/<Duty>/` module.

## 2. Upstream & Account Safety Boundaries

- Preserve pinned upstream sources (`Sources/Combat/External/xivintheshell/` at commit `a880ff8721bc1f159bbadb1b8276b428f72a6fd7` and `Native/BossModAdapter/Upstream/`), existing Lv.70 / Lv.80 / Lv.90 standalone behavior, and unowned mechanic-only session behavior.
- Every level-specific combat path (`Lv.70 i375`, `Lv.90 i605`, `Lv.100 i735`) uses an explicit versioned contract.
- Never modify permanent account unlocks, quest progression, inventory items, or permanent learned-action state; any in-arena practice override (`PracticeJobOverride`, `SourceJobGaugeMirror`, max-HP sync) must restore cleanly on run end and zone exit.

## 3. Build, Freeze & Regression Discipline

- Assign one writer per shared file, one build owner, and at most one `testhost` process at a time.
- Always source `Tools/Use-ProjectCache.ps1` before running `dotnet`, `node`, or Python tooling so build/NuGet/temp caches stay off the OS drive.
- Freeze the candidate source manifest and binaries before running the final `test-encounter-core.ps1` and `ControlBridgeTests` verification. Record exact test filters, executed counts (`0` failures, `0` skips), and SHA-256 hashes in `Sources/DEVELOPMENT-HANDOFF.md`. Never label untested working-copy edits as covered by an earlier checkpoint.
- Use `Sources/DEVELOPMENT-HANDOFF.md` for current state; historical candidate numbers and dated entries are scoped historical evidence, not current acceptance.

## 4. Documentation & Language Convention

- Keep all repository technical, architectural, and handoff documentation in **English**, structured hierarchically with explicit dates, modification summaries, and `[DEPRECATED]` / `[REMOVED]` markers. Update canonical documents in place rather than appending unstructured reverse-chronological diaries.
- Communicate with the user in **Chinese**.
