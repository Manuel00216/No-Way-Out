# Level 2 Medium implementation report

> **Changed 2026-12-11:** Levels 1-3 no longer end at the ground-floor side exit (that door is removed). The final code opens a barred stair gate and the level finishes when the player walks the stairs into the next level's new area. Level 1: Admission stair gate, up to the second floor. Level 2: third-floor gate on the janitorial stair, up to the third floor. Level 3: basement gate across from Admission, down to underground parking. Codes are unchanged. Scene setup is repeatable with `ExitGateSceneUpdater.Run()`; run it again after rerunning a level installer.

Implemented 2026-12-09 against the approved eight-task route in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). Level 2 uses `Assets/Game/Scenes/Level2Medium.unity`. Easy remains in `Foundation.unity`; its scene was repaired and resaved on 2026-12-10 after Unity failed to load the previous Foundation asset.

The current enemy plan supersedes the earlier patrol count: Level 2 has two cannibals on the ground-to-second-floor stair routes. Earlier verification entries below refer to the previous three-patrol layout; see [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md).

## Play and progression

Follow-up: [shared 3D interaction motion](Shared-Animation-Progress.md) now adds pickup, keypad, flashlight/supply, hiding and full limb motion. The eight-task route, keys, floor limits and building are preserved; the scene now saves these additional presentation bindings.

Complete Easy to earn Medium, then use MainMenu > Level Select > Level 2 Medium. Continue selects the current saved level. Each level has an independent run slot, so Medium does not overwrite an existing Easy run. Profile unlocks and coin claims remain persistent.

For direct development testing, use **No Way Out > Level 2 > Play Medium (Development Override)**. This opens the saved Medium scene without granting or resetting profile unlocks. Starting through that editor option can save a development Medium run; the normal menu still requires its earned profile unlock.

All Medium runs begin at the ground-floor Room 101 chair. E releases the restraints without precise aiming. WASD movement, 3.5-metre pickup reach, aim assistance, highlighting, reticle, journal pages, healing and flashlight behavior carry over from Level 1.

## Installed route and placements

| Task | Location and implemented requirement | Principal placement |
| --- | --- | --- |
| 1 | Free hands, collect Room 101's reusable key, open either classroom door and leave | Player spawn (20.5, 0.06, 31.15); key (19.55, 0.78, 31.95) |
| 2 | Read Guidance, retrieve Dean's key in rear Room 102, unlock Dean's Office, collect the separate upstairs key, unlock a stair approach and enter the second floor | Guidance (14.55, 0.845, 12.9); Dean's key (5.2, 0.82, 34); upstairs key (18.5, 0.82, 44.5) |
| 3 | Hide safely in Room 201 until patrols leave, then exit; collect Room 205's vault scroll | Closet (3.7, 3.78, 34.6); scroll (29, 4.6, 29.6) |
| 4 | Return downstairs for Computer Lab 1's laboratory record | (29.2, 0.82, 39.35), value 24 |
| 5 | Return upstairs for the Library record | (20.5, 4.6, 10.8), value 18 |
| 6 | Open Finance's code vault and collect its exit scroll | Vault body origin (14.8, 3.78, 22.2); code 4320 |
| 7 | Return to ground-floor Registrar for the exit record sheet | (14.35, 0.845, 24.55) |
| 8 | Solve the records, unlock the janitorial stair's third-floor gate and climb to the third floor | Keypad on the wall beside that gate; code 7269; completion unlocks Level 3 |

The HUD displays the earliest incomplete objective and gives leads without revealing answers. Early evidence is retained. Finance's vault accepts its correct code before all clues are collected, but final completion still requires the mandatory discoveries and safe hiding encounter. Room keys are reusable.

## 3D assets and room coverage

The scene contains **68 distinct 3D collectible objects**, including nine mandatory quest finds, the opening note, supporting clues, survival supplies and exploration coins. Existing key, paper, flashlight, supply, door, keypad, barrier and closet geometry is reused. New destination tags and journal text identify Level 2's items. Every ground-floor room polygon and all 17 named second-floor rooms receive a quest, clue, reward, supply or hiding purpose.

The Finance vault is an actual editable mesh assembly based on the generated reference: a hollow body, roof, sides, floor, shelf, thick hinged door, hinge barrels, locking bolts, rivets, turn handle, four-dash display and ten-button keypad. Its interior scroll is unavailable while locked and does not respawn after collection and Continue. The modeling image is documentation, not an in-game billboard. Surface wear and final art polish remain future work.

Twenty additional second-floor door leaves support opening and closing; they start open and unlocked where no special room key is required. Existing physical Room 203 door/furniture and building geometry are preserved. Eight hiding spots include the required Room 201 closet and optional cover in HRM, Guidance, Stock Room, Conference Room, Children Theater and Fire CR, plus the Janitorial desk. Desk hiding exits choose clear adjacent space during installation.

Optional Administration and SHS coins are on accessible office desks. The service-area battery is placed in the reachable HRM area beside its partition rather than an inaccessible service enclosure. The Janitorial coin is before the third-floor barrier. These placements were corrected after the pickup visibility audit.

Three temporary humanoid patrols use the existing perception, running-noise investigation, pursuit, last-seen search, footsteps, damage and witnessed-hiding behavior. Two patrol upstairs and one on the ground floor. One initially proposed upstairs position was moved off a disconnected navigation section. All final patrol points and retreat destinations have connected paths. Final owner-supplied 3D character art, animation polish and broader Phase 3 AI work remain pending.

## Access rules

Both ground-to-second approaches start blocked by transparent solid panels with reason text. Using the separate second-floor access key at either approach removes both panels, their colliders and messages together. Dean's room key alone cannot unlock them. Earning later profile unlocks does not bypass Medium's active-run gate requirements.

Underground stairs/ramp, both third-floor stair approaches and the gym remain blocked throughout Medium. Third-floor barriers are positioned at the approaches reachable in Medium, including the curved flight entrance and the Janitorial flight. A floor-range recovery check rejects falls into underground or attempts to climb beyond the allowed floor range. Second-floor grounded safe positions are eligible for Continue only after that run earns upstairs access.

## Saves and technical handoff

- `NoWayOut.Level1.Run.v1` remains Easy's existing save key; Medium uses `NoWayOut.Level2.Run.v1`.
- `NoWayOut.ActiveRunLevel` identifies the preferred Continue slot. The menu only exposes saved Medium runs when Medium is earned in the profile.
- The serialized `LevelOneGame` component remains the shared run controller for compatibility. Its `levelNumber` is 1 in Foundation and 2 in Medium. Medium-specific objectives/access behavior are in `LevelTwoRoute.cs`.
- Saves include level ID, objective events, inventory, clues, collected objects, door states, vault/exit lock states, health, flashlight charge and last safe grounded position. Unlocking gates and collecting vault contents survive reload. Patrol positions/search timers restart on reload.
- Shared model helpers now use `GameplayProps` in `LevelOneProps.cs`. The installers select a parent context rather than duplicating prop definitions.
- Supply consumption recognizes distinct per-room battery/medical pickup IDs, allowing multiple separately placed supplies to be useful.
- `LevelTwoInstaller` creates Medium from the current Foundation building, writes a separate scene and navigation asset, and adds it to Build Settings. It never invokes the Phase 1 foundation builder.

The two scenes currently contain copies of the same building. Future architectural edits in Foundation do not automatically propagate to Medium. Re-running **Install Medium from Current Building** refreshes that copy and regenerates Medium gameplay, so preserve manual Medium gameplay edits before using it. Edit `Level2_Gameplay` for this level's props and interactions.

## Verification

Unity 6000.3.23f1 compiled and verified the work in an isolated copy before delivery:

- Layout: correct Room 101 start, 68 unique 3D pickups, connected paths to all nine required finds, clear Room 201 approach/exit, seven access panels, three agents and connected patrol/retreat points.
- Medium Play Mode: all eight objective dependencies, early discovery/early vault solution, actual three-patrol departure and hiding completion, Dean/stair keys, simultaneous stair unlock, later-profile scope isolation and final exit requirements.
- Completion: actual CharacterController crossing of the unlocked side-exit trigger, Level 3 profile unlock and Medium-only save cleanup.
- Persistence: upstairs Continue position, inventory/journal, health/flashlight charge, open gates, vault state and collected-scroll removal; a sentinel Easy save remained untouched.
- Menu/recovery: earned and locked Medium selection, later unimplemented levels disabled, capture/replay reset, and correct Medium scene loading.
- Usability/traversal: every collectible has a connected, collision-free approach with a clear view within 3.5 metres; all hiding exits clear. The real CharacterController walked from Room 101 through an existing staircase to the second floor without teleporting. AI was paused only for this traversal harness; the separate hiding test used active patrols.
- Easy regression: six-task route, Room 203 stale-start recovery, save/continue, E self-release, physical walking and pickup assistance/obstruction checks all passed with the shared changes.

Test harnesses restore the owner's saved runs and profile preferences. Quest pickups in the route test are scripted. A full manual keyboard/mouse walkthrough, audio listening, difficulty balancing and target-machine performance review remain pending. Automated checks establish the implemented behaviors above, not final release readiness.

This milestone is saved locally. No commit or push was requested for it. Levels 3-5 remain queued.
