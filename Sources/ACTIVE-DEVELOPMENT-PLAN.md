# Active development plan

2026-12-16 JST · The 1.0 priorities and verification stages below replace the [previous roadmap](Archive/ACTIVE-DEVELOPMENT-PLAN-20261215.md) [DEPRECATED]. Use [current state](CURRENT-STATE.md) for open issues and [product requirements](PRODUCT-REQUIREMENTS.md) for scope.

## Shared encounter core and acceptance

Combat, audiovisual presentation, frame time and ordinary full-duty completion are core deliverables. Reuse `Sources/Combat/Rules/cn-2026.10.06/` and `Native/Runtime/AnoMech/Core/Combat/` across duties and training. Select explicit level contracts. Keep timelines, boss HP gates, target windows, incoming snapshots, actor choreography, CN pickup assignments and cues in `Scenarios/<Duty>/`.

The 2026-12-24 JST shared job contract uses one CN 7.x job definition for Lv.100/i735, Lv.90/i605 and i635, and Lv.80/i475. Pass the effective level and equipment through `CombatSyncedJob`. Derive action availability, traits and numerical effects from that contract. At matching level, equipment, party bonuses and target conditions, manual job behavior must agree between training and the duty. Every player skill usable by supported AI must also work manually under the same job, level, equipment, state, time and target conditions. Keep one owner for skill replacement, cooldowns, combos, gauges, status transitions and effect settlement across control changes. AI reservations and scripted timing apply only to AI choices. Honor an eligible player request before scheduling another AI input. Keep proven rotation decisions and timing intact during integration. Cover any missing resource or effect at its shared owner and exercise each relevant entry point.

Use successful positional potency for the actual level, combo and job state. Preserve reach, targetability and mechanic facing. Keep automatic True North out of rotations. Verify proc grant, visible status, eligible spend, one application and status removal. Preserve earned resources and cooldowns across transitions. Check protection and healing on the intended recipients at the relevant snapshot.

## Isshoni roadmap

2027-01-01 CST · The independent Isshoni plugin follows the milestones below. The 1.0 work order remains background for the original project. The shared encounter contract above and verification stages below remain in force.

### 0.2.2 — Player testing in progress

Hold feature work while the group tests the released build. The goal is a small group practicing Dancing Mad Ultimate (Umad) with AI filling the remaining seats. Use the MMW Bird PF strategy as the reference. Keep the inn for duty selection and choose the phase and mechanic inside the arena. Check the following during ordinary play as opportunities arise.

| Player action | What to compare on the host and guest |
| --- | --- |
| Enter and start | Correct human seats, remaining AI seats, manual control, chosen phase, target assignments and shared practice settings. |
| Play a mechanic | Matching targets, boss facing and outcomes. Check a human MT alongside an AI ST, stance changes, Provoke and Shirk. Watch for unexpected AI inactivity or unexplained deaths. |
| Use optional ACT triggers | Each user who enables ACT sees the correct local roster and hears the expected callouts once. Other players can practice without ACT. |
| Make a mistake or wipe | A recoverable mistake is logged without interrupting play. A stop has an immediate reason and a clear next action. Compare the time, role, location and cause in review. |
| Retry or change phase | The host can repeat the selected drill without reconfiguring the party. Everyone starts the same pull. Check fixed and randomized assignments separately. |
| Recover or leave | If a disconnect occurs, check the pause, seat restoration, timeout and the remaining party's state. Check revival and safe return to the inn with normal controls restored. |

Offline passes establish a baseline. Track unresolved live observations in the [handoff](DEVELOPMENT-HANDOFF.md#isshoni-field-status). Unobserved cases stay open.

### 0.2.3 — Multiplayer stability

Use field reports to choose fixes. Prioritize unsafe exits, stuck sessions, lost control and divergent outcomes, then problems that interrupt retries, feedback or callouts. Reproduce each issue, fix its cause and replay the affected flow. Retain pause and reconnect unless evidence shows that this prevents useful practice. No automatic AI takeover is planned.

### 0.3.0 — Practice tools

After the group can enter, play, retry and leave reliably, concentrate on three outcomes.

1. Import FFLogs healing and mitigation timelines, align them to phase and drill starts, and let players save, share and optionally display personal reminders.
2. Make post-pull review explain who failed, when, where and why. Show an expected position only when the mechanic and assignment support it. Keep live play free of forced coaching.
3. Reduce repeated setup and improve UI layout where player reports show friction. Maintain the detailed Bird PF guide and the existing update path.

**Deferred.** Perfect AI rotations, exact retail damage and enmity simulation, exhaustive mitigation optimization, scoring and mastery dashboards, new live routing overlays, another UI rewrite, broad expansion to other duties and speculative architecture changes. Preserve working features. Revisit an item when a concrete practice problem or a new request warrants it.

## 1.0 work order

1. **Manual combat.** Keep the Lv.90 Scholar uninterrupted cast sequence and the late-response tests as regressions. Retain the 21-job samples for Lv.90 presets, Lv.90 equipment fixtures and Lv.100. Prioritize remaining action replacements, timed grants, recast recovery, area recipients and live gear capture. Check Bunshin single-target and area behavior together before enabling separate shadow hits. Verify native hotbar and gauge timing on the same manual sequences. Track input, recipient effects, numerical results and visible feedback separately for each job and level. Preserve existing supported AI behavior.
2. **Shared integration.** Compare the same job at matching levels across training and the affected duty. Check job and equipment selection, the action owner, target binding, gauge publication and restoration. Resolve differences in the shared path or its wiring. Never port a job back into training as a separate implementation.
3. **Multiplayer and performance.** Trace a guest action from local input through shared settlement and display. Check independent control, smooth motion, synchronized events, local ACT/cactbot and alias privacy. Compare host and guest frame times and input delay as seats fill. Keep console additions compatible with this work.
4. **Preserve completed encounter work.** No current clear reruns, AI roster expansion or retuning of proven parties. Retain the recommended P1 route as the release reference. Keep prior failures as regression examples, not an automatic queue of tasks.

## Verification by change and stage

2026-12-17 JST · Choose by the requested deliverable, not by how many files are dirty. A development build, an install and formal qualification are distinct. For one candidate batch related checks, remove overlap from optional selections only, and keep both mandatory release suites intact. Do not count overlapping suites as unique cases. Report blockers and untested layers explicitly.

| Stage | What to check |
| --- | --- |
| Documentation | Check links, decisions and consistency. No build or game run. |
| Development | Reproduce the affected action or interaction. Check the smallest relevant tests and a nearby regression case. Distinguish model, simulation and live evidence. |
| Integration | For shared changes exercise another consuming context at the same contract and affected lower levels. For console or room changes check both ends, retry and cleanup. Use focused in-client checks for native HUD, audio or performance claims. |
| Local install (only when requested) | Match intended source snapshot, plugin, console and target before writing; preserve rollback and active sessions. Verify disk and running identities afterward, including the build ID. Stop on drift from the chosen snapshot, refusal or user takeover. Installing an explicitly selected earlier snapshot does not verify the working tree. Never infer publication. |
| Formal release | Freeze source manifest and binaries before final `Tools/encounter-validation/test-encounter-core.ps1` and `Tools/ControlBridgeTests` verification. Record identities, filters, SHA-256 and executed, failed and skipped counts in [the ledger](DEVELOPMENT-HANDOFF.md). Require zero failures and zero skips. |

When formal duty acceptance resumes, use the [field procedure](ENCOUNTER-ACCEPTANCE.md), `Tools/ControlBridgeCli/Verify-EncounterFieldRun.ps1` and `Tools/encounter-validation/audit-continuous-pull.py`. Keep manual-job evidence distinct from an automated clear. An isolated phase or an earlier candidate does not certify the current release.
