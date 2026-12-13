# Cities: Skylines Local Co-Op Constitution

## Core Principles

### I. Humble Object & Pure Core Architecture

All domain and orchestration logic in both the Nucleus Co-Op Handler (JS/TS) and the Companion Mod
(C#) MUST live in pure, framework-independent modules separated from runtime APIs. Nucleus Co-Op
hooks (`Game.*`, `ProtoInput`), Win32 calls, Unity/ICities entry points, and Harmony patches MUST
remain thin, passive adapters ("Humble Objects") containing no branching business logic.

*Rationale:* Nucleus Co-Op and *Cities: Skylines 1* run exclusively on Windows/Unity and cannot be
executed inside fast automated unit tests on Linux or CI. Isolating pure logic guarantees full
testability and deterministic behavior before manual Windows verification.

### II. UB-Mode & Test-First Discipline (NON-NEGOTIABLE)

Every code change MUST follow `.agents/skills/ub-mode/SKILL.md`: **First Make it Work**, **Then
Make it Right**, and **Follow Practice**.

- **Strict TDD:** A failing behavioral test MUST be written and observed failing for the expected
  reason before implementing production code. If an honest automated test is impractical for a
  thin runtime adapter, do NOT write a fake or tautological test; instead, keep the adapter trivial
  and verify it via an explicit Windows smoke-test checklist.
- **Test Behavior, Not Implementation:** Tests MUST exercise public interfaces the way callers do
  and assert observable outputs or state transitions.
- **Boundary & Type Discipline:** Untrusted external inputs (CLI arguments, JSON/config files,
  environment variables, filesystem paths) MUST be parsed and validated once at the boundary into
  domain structures that make illegal states unrepresentable.
- **One Decision, One Place:** Configuration defaults, port allocations, contract keys, and state
  rules MUST NOT be duplicated across files or components.

### III. Explicit JS-to-C# Bridge Contract

Communication between the Nucleus Co-Op Handler (JS) and the Companion Mod (C#) MUST use a single,
versioned, documented contract (e.g., per-instance JSON launch manifest and/or deterministic CLI
flags) specifying role (`host` or `client`), bind/target endpoint (`127.0.0.1:<port>`), unique
player identity, viewport/HUD hints, and schema version.

- Both sides MUST validate the contract at startup and fail loudly with actionable diagnostics on
  schema mismatch or missing required fields.
- Any breaking change to the contract MUST increment its schema version and update contract tests
  on both the JS/TS and C# sides in the same change set.

### IV. Decoupled Multiplayer Adapter (CSM-First)

City state synchronization MUST rely on **CSM (*Cities: Skylines Multiplayer*)** over `127.0.0.1`
(`localhost`) as the primary multiplayer engine rather than reimplementing game simulation sync.
All calls into CSM (`CSM.API`, Harmony patches, or CSM config files) MUST sit behind an internal
adapter interface (`IMultiplayerBridge` or equivalent).

*Rationale:* Isolating CSM protects the Companion Mod from upstream CSM API changes and allows
swapping to a community fork (e.g., Tango) without modifying core co-op orchestration logic.

### V. Idempotent, Isolated Multi-Instance Lifecycle

Every instance launched by the Nucleus Co-Op Handler MUST execute in an isolated profile/save/log
scope so concurrent writers never corrupt shared files, configs, or CSM state.

- Launching, re-launching after a crash, or cleanly terminating a co-op session MUST be idempotent:
  running the setup twice or recovering from a mid-launch failure MUST converge to the same clean
  state without orphaned locks, stale ports, or broken symlinks.
- Shared mutable state across instances MUST be eliminated first; where unavoidable (e.g., local
  host discovery or port binding), a single authoritative writer MUST be enforced structurally.

### VI. Two-Instance Cap, Lean Runtime & Structured Observability

This project is strictly scoped to **exactly 2 concurrent instances** (1 Host + 1 Client,
`MaxPlayers = 2`) to stay viable within typical single-PC CPU and RAM limits when running
*Cities: Skylines 1*.

- **Hard 2-Instance Cap:** The Nucleus Handler, JS↔C# contract, layouts, and Companion Mod MUST
  target 2 instances only and MUST NOT introduce N-player (`>2`) abstractions, dynamic multi-client
  orchestration, or 3–4 player UI layouts.
- **Lean Runtime:** Features MUST minimize CPU/RAM overhead, avoid polling loops where events
  exist, and support lean graphic/mod profiles per instance.
- **Structured Observability:** Both the Nucleus Handler and the Companion Mod MUST emit concise,
  structured, per-instance logs (including instance ID, role, target port, and state transitions)
  so Windows runtime issues can be diagnosed quickly without attaching a live debugger.
- **YAGNI:** Prefer the smallest design that solves the 2-player local co-op requirement over
  speculative generalizations.

## Technical & Environment Constraints

- **Target Game:** *Cities: Skylines* (2015 / CS1) on Windows (`Cities.exe`, Unity engine,
  `CitiesHarmony` + `CSM`).
- **Local Co-Op Bridge:** Nucleus Co-Op `.js` handler strictly capped at 2 players (`MaxPlayers = 2`)
  with **ProtoInput** (`ForceFocus`, `SupportsMultipleKeyboardsAndMice`, cursor/window hooks) and
  Paradox Launcher bypass.
- **Dual-Stack Repository:**
  - **Handler Subsystem (JS/TS):** Authored as modular, strictly-typed/linted, unit-tested source
    that builds/bundles into a clean, self-contained `.js` handler file compatible with Nucleus
    Co-Op's Jint/JS runtime.
  - **Companion Mod Subsystem (C#):** Pure `.NET` core library (unit-testable on Linux/Windows)
    paired with a thin CS1/Unity/Harmony mod assembly compiled against CS1's target framework.
- **Cross-Platform Development Workflow:** Authoring, static analysis, contract verification, and
  automated TDD suites MUST run cleanly on Linux (this workspace). Live multi-instance execution,
  ProtoInput hooks, and in-game CSM verification occur on Windows via reproducible build artifacts
  and a documented manual test matrix.

## Development Workflow & Quality Gates

1. **Spec-Driven Delivery:** Every feature MUST progress through SpecKit artifacts (`spec.md` →
   `plan.md` → `tasks.md`) before implementation begins. Unresolved ambiguities in the JS↔C#
   contract or CSM integration MUST be clarified prior to coding.
2. **Small Verifiable Units:** Implementation MUST proceed in small, ordered increments. Each unit
   MUST pass all automated tests before moving to the next.
3. **UB-Mode Quality Gates:**
   - Keep function complexity low (target CRAP < 10 by splitting functions and covering branches).
   - Eliminate structural duplication (target similarity < 0.8) across handler modules and C# core.
   - Verify test strength through thorough edge-case and mutation-minded assertions; delete dead
     code instead of commenting it out.
   - When `crapper`, `dryer`, or `mutator` are installed for the active stack, they MUST pass
     before marking a feature complete.
4. **Root-Cause Fixes Only:** Bugs discovered during Windows testing MUST be reproduced, traced to
   their root cause, and locked down with a regression test in the pure core (wherever possible)
   rather than hidden behind silent catch-all guards.
5. **Commit Discipline:** Commit frequently in small, logical commits documenting *why*, *what
   changed*, and *how it was verified*. Maintain an action log per UB-mode Practice guidelines.

## Governance

- **Supremacy:** This Constitution supersedes ad-hoc conventions and tool defaults. Every
  `plan.md`, `tasks.md`, and code review MUST include an explicit Constitution Check verifying
  adherence to Principles I–VI.
- **Complexity Justification:** Any deviation from a principle (such as adding a direct runtime
  coupling or introducing a new external dependency) MUST be documented with explicit rationale
  and rejected alternatives in the feature's `plan.md`.
- **Amendment Procedure:** Amendments require a documented change to `.specify/memory/constitution.md`
  with an updated Sync Impact Report, user approval, and a migration note if existing code or
  specs are affected.
- **Versioning Policy (SemVer):**
  - **MAJOR:** Backward-incompatible removal or redefinition of a core principle or governance rule.
  - **MINOR:** Addition of a new principle/section or material expansion of mandatory guidance.
  - **PATCH:** Clarifications, wording improvements, or non-semantic refinements.
- **Runtime Guidance:** Operational coding practices are governed by
  `.agents/skills/ub-mode/SKILL.md` in conjunction with this Constitution.

**Version**: 1.1.1 | **Ratified**: 2026-12-13 | **Last Amended**: 2026-12-13
