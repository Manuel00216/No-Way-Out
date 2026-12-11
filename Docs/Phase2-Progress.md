# Phase 2 progress report

> **Changed 2026-12-11:** Levels 1-3 no longer end at the ground-floor side exit (that door is removed). The final code opens a barred stair gate and the level finishes when the player walks the stairs into the next level's new area. Level 1: Admission stair gate, up to the second floor. Level 2: third-floor gate on the janitorial stair, up to the third floor. Level 3: basement gate across from Admission, down to underground parking. Codes are unchanged. Scene setup is repeatable with `ExitGateSceneUpdater.Run()`; run it again after rerunning a level installer.

Updated 2026-12-09. Follow the approved [implementation specification](Phase2-Implementation-Spec.md). **All five level routes are implemented locally with automated checks passed. Shared 3D interaction motion is now also installed in Levels 1-4.** Phase 2 still needs owner manual walkthroughs, resource/difficulty tuning and final art/performance review. See [Shared-Animation-Progress.md](Shared-Animation-Progress.md) for the four-level motion/save matrix and all-level regressions. Existing architecture, objectives, gates and collision shapes are preserved; the earlier scene files now include their new presentation bindings.

The current approved cannibal counts and stair patrol routes are **1/2/3/4/6**. Earlier patrol counts and checks recorded later in this report are historical; [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md) is the current route specification.

See [Level5-Progress.md](Level5-Progress.md) for Nightmare's fourteen tasks, 103 3D pickups, animated tools/boards/chains/switches/pickups/hiding, six patrols, gym power, 60-second checkpoint puzzle and final underground pursuit. Its saved scene and existing navigation assets remain unchanged by the shared-animation upgrade.

The owner's approved improvement work starts with [Gameplay-Gap-Audit.md](Gameplay-Gap-Audit.md). Its 2026-12-09 review confirms the saved route/object coverage and prioritizes Level 1's hiding recognition, cover-aware attacks, bounded enemy searching and full live walkthrough. The audit records queued Phase 3 work separately from already implemented Phase 2 features.

See [Level4-Progress.md](Level4-Progress.md) for Extreme's twelve-task route, four-floor access, 97 3D pickups, reusable crowbar, two board obstructions, searchable parking chest, four patrols and underground escape.

See [Level3-Progress.md](Level3-Progress.md) for the ten-task Hard route, 3D climbing tools, scope gates, verification and remaining manual review.

[Level5-Asset-Plan.md](Level5-Asset-Plan.md) records the reuse audit and three generated modeling references. Those designs are now implemented as actual editable geometry; the PNGs remain documentation.

Read [Level2-Progress.md](Level2-Progress.md) for Medium's installed eight-task route, 68 3D collectibles, Finance vault, two patrols, two-floor gates, independent saves, menu access and verification. [Level2-Asset-Plan.md](Level2-Asset-Plan.md) records its asset reuse and reference work. The sections below retain the detailed Easy implementation history.

## Implemented Level 1 route

| Task | Ground-floor route |
| --- | --- |
| 1 | Release wrist ties in Room 101, collect its reusable key, open either door and cross the room boundary |
| 2 | Read Guidance's note; find Administration's key on front Room 102's teacher desk |
| 3 | Hide in the HRM mock hotel closet until the actual patrol has left the area, then leave safely |
| 4 | Read Admission's message, unlock Administration and collect Registrar's key; the service door shares Administration's lock |
| 5 | Unlock Registrar, collect the exit scroll, and read Computer Lab 1's symbol chart |
| 6 | Solve the symbol order, enter the answer at the Admission stair gate and climb to the second floor |

The saved Foundation scene contains 31 unique collectible objects, including all seven required quest pickups. Keys, notes, flashlight, bandages, medical supplies, battery and coins use editable 3D mesh geometry. The clue journal is paginated with J and left/right arrows. The HUD shows the earliest incomplete objective, health and flashlight charge. Early discoveries count later; quest keys are reusable. Every ground-floor room polygon has a quest item or optional reward/supply. Underground and gym activities remain assigned to later levels.

One temporary 3D humanoid patrol uses ground navigation, sight, nearby running noise, pursuit, last-seen search, footsteps and damage. A witnessed hiding attempt remains unsafe. The closet task requires the patrol to be over eight metres away and out of pursuit for two seconds, followed by a safe exit. The closet is in the main HRM room at (26.85, 0, 46.35), outside the partitioned service area. These are basic Level 1 enemies, not completion of Phase 3's full AI/art requirements. Initial tuning is 35 damage, 1.35 m/s patrol speed, 3.55 m/s chase speed and 120 seconds flashlight capacity; manual balancing remains.

Autosave stores objective events, inventory, clue text, collected items, door states, last safe grounded position, health, flashlight charge and exit unlock. Continue restores that state. Earlier levels restart patrol positions/search timers on reload; Nightmare additionally snapshots their state for its timed checkpoint and ongoing saves. Capture permits a fresh Easy restart; completion records Level 2's profile unlock. The five-level menu enables Medium after Easy, Hard after Medium, Extreme after Hard and Nightmare after Extreme. Nightmare completion records campaign success and retains five-level access.

## Building and restricted approaches

Gameplay additions are grouped under `Level1_Gameplay`. Existing building walls, slabs, stairs, room proportions and furniture are preserved. Room 101 and keyed office doors start closed. The previous `Phase2_Interactions` root is replaced. Original scene-object comparison confirmed no building GameObjects were removed; its physical Room 203 door and desk are retained separately.

Glass-like panels have solid collision, visible edges and one-sided text on each face. They remain locked in Easy regardless of profile unlocks. A vertical-position recovery check also returns a player who leaves the ground-floor range to the last safe grounded position.

| Object under Level1_Gameplay | World centre | Restriction |
| --- | --- | --- |
| Gate upstairs - registrar curved stair | (11.82, 1.74, 20.95) | Second floor, Level 2 |
| Gate upstairs - admission stair | (9.28, 1.74, 30.14) | Second floor, Level 2 |
| Gate underground - admission stair | (9.22, 1.65, 33.06) | Underground, Level 4 |
| Gate underground - vehicle ramp | (2.18, 1.74, 18.28) | Underground, Level 4 |
| Gate third floor - curved upper stair | (11.5, 5.45, 13.3) | Third floor, Level 3 |
| Gate third floor - janitorial stair | (38.65, 5.45, 20.15) | Third floor, Level 3 |
| Gate gym | Existing Open gym gate leaf bounds centre | Gym, Level 5 |

## Verification

Unity 6000.3.23f1 compiled and checked this implementation in an isolated project copy. Static checks cover unique 3D pickups, all seven required items reachable on ground navigation, a clear Room 101 start, closet approach/exit clearance, seven solid readable barriers and two patrol agents. Door obstacles are disabled for the static topology check, since locked doors are intended to block paths until opened.

Scripted Play Mode checks cover restrained pickup denial, both Room 101 locks, both Administration locks, early clues, the six-task sequence, actual patrol departure and safe closet exit, wrong/correct codes, exit prerequisites, completion, Level 2 profile unlock, capture and fresh replay reset. Reload checks cover inventory, journal, collected pickup removal, health, flashlight charge and exit state. The harness restores pre-test save/unlock preferences. Unity also emitted an Editor SearchDatabase indexing exception during an earlier run; gameplay checks completed separately.

These tests use scripted interactions and scene reloads. **A complete manual mouse/keyboard walkthrough, difficulty balancing, audio listening pass, final character art and target-machine performance review remain pending.** Automated success alone does not establish release readiness. Generated reference sheets in `Docs/Media/Level1References` are concept images, not imported 3D models; current objects are procedurally assembled meshes.

## Running, editing and handoff

### Movement and pickup usability audit, 2026-12-08

Walking is intentionally restricted during the approved restraint opening. Previously, release required targeting the small wrist-tie trigger; looking elsewhere could leave the player with no usable prompt. E now performs a contextual self-release from the starting chair, without aiming. The prompt stays visible until release, and holding E also handles the first input after focus returns. The release component only disappears after the release event succeeds. Opening guidance explicitly says E first, then WASD. Clicking an unpaused Game view recaptures an unlocked cursor; Escape/Enter still resume a paused game.

The saved scene's ordinary interaction reach was still 2.5 metres. Pickups now use their own 3.5-metre reach and 0.65-metre aim-assistance sweep, independent of that older serialized door-interaction setting. A center reticle, brighter selected-item tint, and priority for a nearby visible item over a door behind it make selection clearer. Among nearby items, selection favours the item closest to the reticle. Walls, closed doors, and the range limit continue to block collection.

Unity's isolated Play Mode checks verified E release while looking away, 1.07 metres of actual CharacterController walking after release, pause/journal/end movement blocking, and continued walking after save/reload. Targeting checks verified off-centre selection, 3.5-metre reach and its limit, reticle priority, item-versus-door priority, and wall/closed-door obstruction. E was injected through Unity's Input System; walking used the same collision movement method called by WASD. These are automated component checks, not a full manual keyboard walkthrough. The harness restores the user's run preferences and its input settings. No building geometry was changed for these fixes.

Restart Play Mode to load the scripts. Click the Game view, press Enter if paused, press E to free your hands, then use WASD. Aim near a visible item and press E when its pickup prompt appears.

### Room 203 startup audit, 2026-12-08

The owner's reported upstairs start was reproduced in the saved scene: Player was at `(29.1, 3.84, 0.45)`, the legacy `Phase2_Interactions` root was present, and there was no `LevelOneGame` component. This was a stale scene setup, not the approved ground-floor route. The latest edited scene was backed up outside the repository before reinstalling gameplay into an isolated copy. Its existing Room 203 physical door and desk were preserved when replacing the obsolete prototype.

The repaired scene has an explicit `Room 101 opening spawn` at `(20.5, 0.06, 31.15)`, yaw 330. Runtime startup applies this marker before loading a save; unreleased restraints cannot restore a position in another room. Valid progress after restraint release still resumes normally. Validation now rejects an upstairs Player, a missing/misplaced spawn marker, or an active legacy prototype route. The Play Mode regression harness checks an upstairs Player plus stale Room 203 save, and a restrained save located in another ground-floor room.

Both startup regression cases and the six-task Play Mode checks passed after the repair. A comparison against the pre-fix scene verified that building objects and transforms were preserved, except the intended player start, keyed door closing rotations, and parenting of the retained prototype door/desk (world positions preserved). Unity was opened on the main project and the actual Game view confirmed Easy 1/6, Room 101's starting desk and opening objective. This verifies live startup; the full manual route walkthrough remains pending. Evidence is saved in `Docs/Media/Level1Review/Room101StartupChecks.txt`. Existing run preferences and profile unlocks were restored after automated testing.

Use `No Way Out > Level 1 > Play Easy` to open the saved approved scene directly. It preserves the current run save; use MainMenu's New Game when intentionally starting over.

Open `Assets/Game/Scenes/MainMenu.unity`, press Play and select New Game. Continue resumes the Easy autosave. Controls: WASD/mouse, Shift sprint, E interact, J journal, left/right journal pages, F flashlight, H heal, Escape pause, Enter resume. At capture/completion, Enter restarts Easy and M returns to the menu.

Edit gameplay props under `Level1_Gameplay` in the Hierarchy. `No Way Out > Level 1 > Install Easy Route` regenerates that root and resets gameplay placements/door requirements; back up manual gameplay edits before using it. It does not invoke the foundation builder. `Validate Easy Route` opens the saved Foundation scene and checks its layout. Never run the Phase 1 foundation builder over the owner's building edits.

Levels 2 Medium (8 tasks), 3 Hard (10), 4 Extreme (12) and 5 Nightmare (14) are implemented locally; their separate progress reports record checks and remaining manual review. Nightmare includes the new meshes, animated interactions, gym systems, timed checkpoint and real temporary-patrol pursuit. Preserve each level's scope/task gates, room coverage and acceptance checks during manual fixes and later-phase integration. Keep unrelated font, graphics and quality-setting changes intact. Local work is not committed or pushed unless explicitly requested.
