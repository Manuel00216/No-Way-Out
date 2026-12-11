# Gameplay flow audit and implementation plan

Audit date: 2026-12-11. Scope: Levels 1-5 (objectives, puzzles, interactions, completion, unlocking and transitions).

## Verdict

The puzzle and progression design works. The problems are about **losing progress**, not about wrong tasks or answers.

## How it was checked

- Codes, clue text, keys, locks and task events were read from the five saved scenes and the route code.
- The project's automated play checks were run in the Editor. They use scripted interactions, so they do not replace a hand play-through.

## Results per level

| Level | Tasks | Codes (match the design) | Automated play-through |
| --- | ---: | --- | --- |
| 1 Easy | 6 | `4816` | Passed: exit, Level 2 unlock, save and continue, capture and replay |
| 2 Medium | 8 | `4320`, `7269` | Passed: exit and Level 3 unlock |
| 3 Hard | 10 | `3068`, `5284` | Passed: exit and Level 4 unlock |
| 4 Extreme | 12 | `6382`, `9164` | Passed: exit and Level 5 unlock |
| 5 Nightmare | 14 | `0927`, `3862` | Passed: checkpoint, timeout, final return and campaign completion |

Every clue chain leads to its code. Every locked door has its key, and every task event has something that produces it.

What happens after a level: **You Escaped** screen, the next level unlocks, then Next Level, Replay or Main Menu. Next Level loads it directly. Each level starts again in Room 101 with locked floors, as the design requires.

## Problems found

### Fixed and retested

1. **New Game and Play Level erased a saved run without asking.** A "Start over?" screen now asks first (`ConfirmNewRunScreen`).
2. **Level 5: being caught after the gym power restarted all 14 tasks**, although a checkpoint is saved at the lever. Try Again now returns to that checkpoint, also when caught a second time (`LevelOneGame.TryAgain`).
3. **The play checks were outdated** and closed the Editor when they finished. They now match the current cannibal routes and menu, and close Unity only in batch mode.

### Needs your decision

4. **Being caught is inconsistent.** Try Again wipes the level, but Main Menu then Continue resumes from a few seconds before the capture.
5. **There is no scoring.** Coins are counted and never shown. There is no shop.

### Minor

6. After finishing a level, choosing Main Menu leaves Continue greyed out (or pointing at an older run).
7. `Phase2-Implementation-Spec.md` still lists 2/3/4/5/5-6 cannibals; the levels follow the newer 1/2/3/4/6 plan.

## Implementation plan

| Step | Work | Done when |
| --- | --- | --- |
| 1. Verify (done) | All five play checks, "Start over?" and the Level 5 checkpoint retry | Passed on 2026-12-11 |
| 2. Play by hand | Finish Level 1 to 5 using Next Level | No stuck points, unfair hiding or confusing objectives |
| 3. Capture rule | Apply your choice for problem 4 | Try Again and Continue behave the same way |
| 4. Finish screen | Show time taken, times caught and coins found; keep the best time per level | The numbers survive a restart |
| 5. Continue | After finishing a level, Continue starts the next one | Continue is never greyed out mid-campaign |
| 6. Balance | Review the Level 5 gym: all six cannibals can now arrive within about 27 of the 60 seconds | The puzzle is tense but winnable |
| 7. Later | Decide what coins buy, then Phase 4 (CCTV) | Per `GameFlow-Objectives.md` |

## Recommendations

- **Capture rule:** save a checkpoint each time a floor unlocks, and have Try Again return to it. Longer levels (10-14 tasks) are the ones where a full restart hurts. The simpler alternative is to erase the run on capture, which is harsher but consistent.
- **Scoring:** time, times caught and coins are enough. A quiz or points system would be a new design to agree first.
- **Level 5:** if the gym is unfair, send only the nearest two or three cannibals to the alarm before changing their speed.

## Best practices

- Use **one session or tool in Unity at a time**. Two working on one project can overwrite files and saved progress.
- Commit after each working change, and keep separate features in separate commits.
- Run the play checks before pushing, then play by hand the level you changed.
- Pull before starting, and agree with Ferdie who edits which scene: scene files are hard to merge.
- Keep the design documents current when you change a count, code or rule.
