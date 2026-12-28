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
| 0. Branch and plan in repo | done | 6c7b3e3 |
| 1. Core pace and level | done | f151994 |
| 2. Panel: tick, room and pace color | done | 7a59676 |
| 3. Bar animation | done | 7a59676 |
| 4. Tray icon color | done | 9625865 |
| 5. Verification | done; the user tried the real app | bea89aa |
| 6. Docs | done | bea89aa |
| 7. Refresh replays the opening animation | done | 6a05894 |
| 8. Merge | done | 0083bf5 |
| 9. Release v2.1.0 | tag on this commit | (this commit) |

**Next step:** None. The feature is merged to master and released as v2.1.0.

**Decisions and findings during implementation** (append, newest last, one line each with date):

- 2026-12-28: Work happens on branch `radit/pace-marker`; no merge and no push without asking.
- 2026-12-28: Step 1: complete, full suite 288/288. The 5h test fixture now resets 2h 30m ahead; before it sat 5h 30m ahead, more than a whole window.
- 2026-12-28: Steps 2 and 3: built together in `MeterPanel.cs`, one commit. Full suite 299/299.
- 2026-12-28: Step 2: Finding: the tick and its gaps are drawn with smoothing off (`FillCrisp`). The anti-aliased `FillRectangle` shifted them by half a pixel: one white pixel with a grey one on each side instead of two white ones.
- 2026-12-28: Step 3: The animation takes 250 ms. In the real window the timer starts on open and on a change, stops by itself, and does not start when the same values come again; about 10 paints per animation.
- 2026-12-28: Step 4: Ruling: the icon is also drawn again when the panel opens and at each countdown tick, so icon and panel agree while the panel is on screen. With the panel closed the icon's color follows the pace only at each poll (every 10 minutes) — cost if wrong: the color changes up to 10 minutes late.
- 2026-12-28: Ruling: the pace is taken at the current time, while the usage is the last fetched one. For a live account that favors "under pace" by at most 3 points on the 5h bar, inside the 10-point margin. For an account that is not live the tick shows today's pace against the last known usage, and the status line gives its age — cost if wrong: an account used elsewhere looks slower than it is until its next fetch.
- 2026-12-28: Step 5: Full suite 303/303, Release build 0 warnings. Screenshots of the real `MeterPanel` in a scratch harness: dark and light; fast, on pace, slow, limit, over 100%, just reset, unknown usage, no reset time, first and last minute of a window, hover; frames of the open animation and of a change; 125%, 150% and 200% scale (DPI set by hand in the harness). Not verified: a run of the real app, the tray icon on the taskbar, and the switch "Animation effects" off.
- 2026-12-28: Step 6: complete (README, both specs, `docs/aturan-desain.md`).
- 2026-12-28: Added at the user's request: a click on Refresh replays the opening animation. The bars grow from zero at the click, not when the data arrives, because that is also the order on open: last known values first, then a move to the new ones. Automatic polls do not replay it. Checked by clicking the button in the real `MeterPanel` in a scratch harness; full suite 303/303, Release build 0 warnings. The user tried it in the real app and approved it.
- 2026-12-28: Merge: at the user's request, fast-forward merge to master and push.
- 2026-12-28: Release: the user asked for a release from master. v2.1.0, because it adds the pace marker and the reset countdown and breaks nothing. Release tests 303/303 and the self-contained publish passed locally before the tag.

---

## Agreed decisions

- **Pace tick:** a small vertical line on the bar at the place usage would be now if the allowance were spent evenly until the reset. Fill past the tick = spending fast; fill well left of the tick = spending slowly.
- **Bar color follows the pace, not the number** (replaces the 50 / 80 rule of the spec; the user chose this knowing the old rule): green = on or under pace, yellow = faster than the pace, red = limit reached.
- **Room:** the stretch between the end of the fill and the tick is drawn pale green: allowance that could have been used by now.
- **Row height, bar length and columns stay as they are.** No new text.
- **Animation, bars only** (replaces "no animation" in the spec; confirmed by the user on 2026-12-28 after the costs were laid out): on open the fill and the tick grow from zero in about a quarter of a second; when values change while the panel is visible, they move from the old place to the new one. Percent and time texts show their final value at once. No animation of the window itself.
- **The tray icon uses the same color rule** as the 5h bar, so icon and panel agree.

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

- [x] **2. Panel** — `src/ClaudeMeter/UI/MeterPanel.cs`, `src/ClaudeMeter/UI/FluentTheme.cs`
  - `FluentTheme.Room` (OK green at 32% over the track color).
  - `BarRow` draws track, room, fill, tick; takes the color under the bar for the tick gaps (row fill or its hover tint).

- [x] **3. Bar animation** — `src/ClaudeMeter/Core/Glide.cs`, `MeterPanel.cs`, `NativeMethods.cs`
  - `Glide(From, To)` with `At(progress)` (ease-out cubic) and `Moves` (one point or more); tests.
  - Panel: glides per account and bar, started on open (from zero) and on a model change while visible (from the shown position); timer and partial invalidation as above.

- [x] **4. Tray icon** — `DisplayFormatter.Icon(state, now)` uses the 5h pace; `TrayApplicationContext` passes the time. Tests for the icon level with a pace.

- [x] **5. Verification.** Full test suite; Release build without new warnings; screenshots of the real `MeterPanel` in a scratch harness: dark and light, fast / on pace / slow / limit / just reset / unknown / first minutes of a window / tick at both ends, hover, and frames of the open animation.

- [x] **6. Docs.** `docs/MULTI-ACCOUNT-SPEC.md` (row description, thresholds, performance section), `README.md` features, `docs/aturan-desain.md`.

## Not in this plan

- Sentences under the bars ("Runs out 1h 16m before reset"), design C of the mockup.
- Animation of the panel window.
- Merge, push, release, version bump: ask the user first.
