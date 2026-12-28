# Pace marker Implementation Plan

**Goal:** Show on each usage bar (5h and 7d) whether the account is being used faster or slower than an even spend across the window, and animate the bars when the panel opens and when the values change.

**Why:** The bar showed only how much was used. The time left stood in a separate column, so the user had to compare the two in their head. The bar color followed the number alone (50 / 80), so 62% with 1h 40m left showed yellow although the pace was fine.

**Design:** mockup "B · Garis + warna laju" in Figma (file DIY, page Claude Meter), chosen by the user on 2026-12-28 out of three designs.

**Spec:** the panel section of `docs/MULTI-ACCOUNT-SPEC.md`, updated in step 6.

---

## Progress

**At the start of every session: read this section, then the first unchecked step.** After each finished step: tick its checkbox (`- [x]`), update this table and commit this file with the step.

| Step | Status | Commit |
|---|---|---|
| 0. Branch and plan in repo | done | (this commit) |
| 1. Core pace and level | done | (this commit) |
| 2. Panel: tick, room and pace color | pending | |
| 3. Bar animation | pending | |
| 4. Tray icon color | pending | |
| 5. Verification | pending | |
| 6. Docs | pending | |

**Next step:** 2. Panel: tick, room and pace color.

**Decisions and findings during implementation** (append, newest last, one line each with date):

- 2026-12-28: Work happens on branch `radit/pace-marker`; no merge and no push without asking.
- 2026-12-28: Step 1: complete, full suite 288/288. The 5h test fixture now resets 2h 30m ahead; before it sat 5h 30m ahead, more than a whole window.

---

## Agreed decisions

- **Pace tick:** a small vertical line on the bar at the place usage would be now if the allowance were spent evenly until the reset. Fill past the tick = spending fast; fill well left of the tick = spending slowly.
- **Bar color follows the pace, not the number** (replaces the 50 / 80 rule of the spec; the user chose this knowing the old rule): green = on or under pace, yellow = faster than the pace, red = limit reached.
- **Room:** the stretch between the end of the fill and the tick is drawn pale green: allowance that could have been used by now.
- **Row height, bar length and columns stay as they are.** No new text.
- **Animation, bars only** (replaces "no animation" in the spec; confirmed by the user on 2026-12-28 after the costs were laid out): on open the fill and the tick grow from zero in about a quarter of a second; when values change while the panel is visible, they move from the old place to the new one. Percent and time texts show their final value at once. No animation of the window itself.
- **The tray icon uses the same color rule** as the 5h bar, so icon and panel cannot disagree.

## Technical decisions

- Pace = `1 − (time left / window length)`, clamped to 0–1, with window lengths of 5 hours and 7 days. Unknown when the reset time is unknown, when usage is unknown, and when the reset is inferred ("≈0% reset"): then no tick.
- Level with a known pace: 100% and above red; more than 10 points above the pace yellow; otherwise green. The fixed 10-point margin also keeps the first minutes of a window quiet (9% used at 3% of the window is green), so no separate "too early" rule is needed.
- Level without a known pace: the old thresholds (under 50 green, 50–79 yellow, 80 and above red), because the number is then the only signal.
- The even-spend line is a rough guide for the 7-day window: real use comes in bursts on working days, so the weekly bar turns yellow early in a working day and recovers overnight. Accepted for now; a smarter weekly baseline is out of scope.
- Tick: 2 × 10 px in the text color, with 1 px of the row color on each side so it reads on any fill. The gaps are left out within 8 px of either end of the bar, where they would cut the fill into a dot.
- Animation: one 16 ms timer that runs only while bars are moving and the panel is visible, and invalidates the meter areas only. Changes under one point snap (the minute tick of the countdown moves the pace by a fraction of a pixel). Off when Windows "Animation effects" is off (`SPI_GETCLIENTAREAANIMATION`).
- The interpolation lives in Core (`Glide`) so it is testable; the panel only samples it.

## Steps

- [x] **0. Branch and plan in repo.** `git switch -c radit/pace-marker`; add this file; commit.

- [x] **1. Core pace and level, test first** — `src/ClaudeMeter/Core/DisplayFormatter.cs`
  - New `Pace(DateTimeOffset? resetsAt, TimeSpan window, DateTimeOffset now)`.
  - New `LevelFor(int percent, double? pace)` with the rules above; the one-argument `LevelFor` stays as the fallback.
  - `BarModel` gains `double? Pace`.
  - Tests: pace at the start, middle and end of a window, past the reset, and unknown; level boundaries around the 10-point margin, at 100%, and without a pace; `BarModel` expectations in `AccountRowTests.cs`.

- [ ] **2. Panel** — `src/ClaudeMeter/UI/MeterPanel.cs`, `src/ClaudeMeter/UI/FluentTheme.cs`
  - `FluentTheme.Room` (OK green at 32% over the track color).
  - `BarRow` draws track, room, fill, tick; takes the color under the bar for the tick gaps (row fill or its hover tint).

- [ ] **3. Bar animation** — `src/ClaudeMeter/Core/Glide.cs`, `MeterPanel.cs`, `NativeMethods.cs`
  - `Glide(From, To)` with `At(progress)` (ease-out cubic) and `Moves` (one point or more); tests.
  - Panel: glides per account and bar, started on open (from zero) and on a model change while visible (from the shown position); timer and partial invalidation as above.

- [ ] **4. Tray icon** — `DisplayFormatter.Icon(state, now)` uses the 5h pace; `TrayApplicationContext` passes the time. Tests for the icon level with a pace.

- [ ] **5. Verification.** Full test suite; Release build without new warnings; screenshots of the real `MeterPanel` in a scratch harness: dark and light, fast / on pace / slow / limit / just reset / unknown / first minutes of a window / tick at both ends, hover, and frames of the open animation.

- [ ] **6. Docs.** `docs/MULTI-ACCOUNT-SPEC.md` (row description, thresholds, performance section), `README.md` features, `docs/aturan-desain.md`.

## Not in this plan

- Sentences under the bars ("Runs out 1h 16m before reset"), design C of the mockup.
- Animation of the panel window.
- Merge, push, release, version bump: ask the user first.
