# Level 3 Hard progress

> **Changed 2026-12-11:** Levels 1-3 no longer end at the ground-floor side exit (that door is removed). The final code opens a barred stair gate and the level finishes when the player walks the stairs into the next level's new area. Level 1: Admission stair gate, up to the second floor. Level 2: third-floor gate on the janitorial stair, up to the third floor. Level 3: basement gate across from Admission, down to underground parking. Codes are unchanged. Scene setup is repeatable with `ExitGateSceneUpdater.Run()`; run it again after rerunning a level installer.

Updated 2026-12-09 following the owner's approval to implement the [Level 3 asset and reuse plan](Level3-Asset-Plan.md). The ten-task route is defined by [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). This report separates installed content from verification.

The current enemy plan supersedes the earlier patrol count: Level 3 has three cannibals covering the curved, Admission and janitorial stair routes. Earlier verification entries below refer to the previous four-patrol layout; see [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md).

## Delivery status

Follow-up: [shared 3D interaction motion](Shared-Animation-Progress.md) now adds pickup, keypad, flashlight/supply, hiding and full limb motion, plus visible rope/hook deployment. The ten-task route, required tools, floor gates and building are preserved.

**Level 3 Hard is implemented and saved locally** in Assets/Game/Scenes/Level3Hard.unity with its mesh, material and navigation dependencies. Its automated route, collision walking, pickup, save/restore, scope and earlier-level regression checks passed. Levels 4 and 5 remain unimplemented.

The main project was launched in Unity 6000.3.23f1 for the owner's review. Play Mode was visually verified at **HARD 1/10**, ground-floor Room 101, with the contextual E release prompt and 100 health. The editor was left running for manual playtesting.

After finishing Medium, choose **Main Menu > Level Select > Level 3 Hard**. For direct review, stop Play Mode and choose **No Way Out > Level 3 > Play Hard (Development Override)**. This retains any existing Hard run save and does not grant or reset profile unlocks. A fresh normal level selection resets only that level's run. Click the Game view, press E to release the opening restraints, then use WASD/mouse, F for the flashlight and J for collected clues.

## Implemented route

| Task | Required action |
| --- | --- |
| 1 | Release restraints in ground-floor Room 101, collect its key, open either classroom door and leave |
| 2 | Read Guidance's directions, collect the second-floor access key in Admission, unlock a stair barrier and physically enter the second floor |
| 3 | Hide in Room 201 until the actual patrols move away, leave safely, then collect High Sage Lab's vault instructions |
| 4 | Read ground-floor Computer Lab 1's first-pair record, open Administration's vault and collect both rope and grappling hook |
| 5 | Secure both tools at the marked second-floor stair anchor and physically climb the existing stairs to the third floor |
| 6 | Collect Dean's Office key in Room 301 and read AVR 1's Library directions |
| 7 | Return to the second-floor Library for Room 304's spare key |
| 8 | Return upstairs, unlock Room 304 and collect its exit scroll |
| 9 | Return to ground-floor Dean's Office for the colour record and Registrar for exit directions |
| 10 | Solve the colour order, unlock the basement gate and walk down to parking; unlock Level 4 |

High Sage supplies the last pair, 68, while Computer Lab 1 supplies the first pair, 30: Administration's code is **3068**. Dean's record gives red=4, blue=5, green=8, yellow=2; Room 304 requests blue, yellow, green, red: the exit code is **5284**. The objective HUD directs investigation without printing the solution. Journal text preserves exact evidence. A correct early vault solution works, while exit completion still requires the full mandatory investigation and hiding encounter.

## Objects, interactions and room use

The saved Hard scene contains 89 unique 3D pickups, including 13 required quest finds. Four labelled keys, papers, supplies, coins, the existing office-vault design, numeric keypads, doors, Room 201 closet and supporting hiding furniture are reused. The vault now sits in Administration at (27.6, 0.02, 9.4); its closed door hides both tools. Ground and second-floor coverage is adapted from Medium, with meaningful quest leads replacing Medium-only evidence. All nine third-floor rooms receive a quest find, supporting clue, reward, supply or hiding role.

Rope, a four-prong grappling hook, the mounting plate/eye/bolts and the secured tool assembly are new editable 3D objects. Curved parts use saved tube meshes with real thickness and materials. The reference PNGs in Media/Level3References remain modeling documentation, not world billboards. Both tools remain reusable inventory items. Installation is idempotent, records anchor_secured, displays the secured hook/rope assembly and opens both third-floor approaches together. Continue reconstructs this state and does not respawn collected vault tools.

The anchor mounts on the existing Finance Office south wall beside the curved stair at approximately (14.50, 4.94, 20.89), facing south. Placement is chosen from reachable standing points and ray-tested existing wall surfaces. Player movement uses the original stairs; no climbing teleport or stair reconstruction was introduced.

Nine existing third-floor room door leaves receive hinges, open/close interaction and door-state persistence. Room 304 is aligned to its actual frame and requires the Library key. Its new clue desk sits farther inside the room, leaving space around the open leaf. New third-floor desks receive navigation clearance volumes, and swinging doors retain dynamic obstacle carving. Dean's separate key stays in Room 301, so Admission's key never opens Dean's Office. The loose Administration office desk shifts one metre east within Hard to clear its obstructed doorway; its coin moves with it. Neither earlier level is changed by that placement adjustment.

## Scope barriers and enemies

Hard allows the ground, second and third floors. Eight transparent solid panels with reason text cover two second-floor approaches, two third-floor approaches, two underground approaches and both gym entrances. Admission's key clears only the second-floor panels. The installed rope/hook state clears only the third-floor panels. Underground and gym panels stay active even with a profile that has unlocked Level 5.

The gym's main panel is aligned to its full actual doorway rather than one open gate leaf. A separate panel closes the far-right stair-side gym entrance. Navigation excludes the gym interior. Recovery volumes derived from the existing gym floor bounds also reject bypass attempts and invalid saved positions there. Vertical recovery prevents premature third-floor access and underground entry.

Four temporary humanoid patrols use existing sight, running-noise investigation, pursuit, search, footsteps, damage and witnessed-hiding logic. Hard uses a 1.15 speed multiplier (1.5525 m/s ordinary patrol, 4.0825 m/s chase). Patrols on later floors remain stopped until that floor is earned. The third-floor patrol stays in the public corridor outside the locked gym. Final character art and difficulty tuning remain pending. Reload restarts patrol positions/search timers.

## Saves, menu and architecture

Hard has its own NoWayOut.Level3.Run.v1 slot. Saves include objective events, keys/tools, journal text, claimed pickups, room doors, vault and exit locks, health, flashlight charge and last safe grounded position. Third-floor positions are eligible only after the tool gate is earned and outside the forbidden gym. Easy and Medium retain separate saves.

The common serialized LevelOneGame component remains in use for compatibility; LevelThreeRoute adds the Hard behavior. Normal selection enables Hard after Medium completion. Level 4's profile unlock is recorded after Hard's physical exit, but Extreme and Nightmare remain unavailable until implemented. The editor development override opens Hard without granting or resetting profile unlocks.

The Hard installer clones Level2Medium into Assets/Game/Scenes/Level3Hard.unity and adds Level3_Navigation. It never rebuilds Foundation or changes its source scene. Building walls, slabs, stairs and room proportions are preserved. Gameplay door configuration and the explicitly documented loose-desk adjustment are the only changes to existing placements in the Hard copy.

## Verification and remaining review

Initial Unity 6000.3.23f1 checks passed the ten-task scripted route, actual four-patrol hiding, destination keys, vault and exit codes, early discovery, independent saves, third-floor Continue, secured tool persistence, physical exit crossing and unlock-aware menu. The first-person placement check exposed the blocked Administration aisle; the loose-desk adjustment resolved it. Pickup checks subsequently confirmed all 89 finds have connected, collision-free approaches and clear views within 3.5 metres, with clear hiding exits. Anchor selection is also checked through the ordinary player targeting method.

Final checks passed:

- Layout and scope: 89 unique 3D pickups, all 13 required finds and nine third-floor rooms connected, eight solid readable panels, four faster patrols with connected routes, and no navigation path into the locked gym.
- Usability: all pickups have connected, collision-free approaches and clear views within 3.5 metres; all hiding exits are clear. The normal first-person targeting method selects the wall-mounted anchor.
- Physical traversal: the actual CharacterController walked from Room 101 into Administration, to the second-floor anchor, third-floor corridor and Room 304, then back through the Library to the ground floor without teleporting. AI was paused only for this walking harness; open third-floor leaf geometry was included in its navigation bake.
- Hard flow: all ten task dependencies, real four-patrol hiding, both tools required, simultaneous stair unlocks, vertical/underground/gym bypass recovery, early discoveries and correct/incorrect codes.
- Persistence/progression: third-floor Continue, installed equipment, hidden claimed vault contents, room-door states, health/flashlight values, independent Easy/Medium saves, physical side-exit crossing, Level 4 unlock, capture/replay and the unlock-aware Hard menu.
- Regressions: Medium's full eight-task route and saves; Easy's full six-task route, stale Room 203 recovery, hiding and save/continue; contextual E release, physical movement, modal movement guards and pickup targeting/obstruction.
- Architecture/delivery: comparison preserved 1,418 existing architectural object groups outside the documented gameplay door/loose-desk adjustments. Foundation and Level2Medium match their pre-Level-3 SHA-256 hashes exactly. All 49 compared delivered scene/navigation/mesh/material/script files match the tested copy. All 19 new scene-reference GUIDs resolve without duplicates.

Evidence summaries and rendered scene reviews are in [Media/Level3Review](Media/Level3Review/). The images use temporary bright review lighting, which was not saved to the game. The verification project uses a distinct product name, NoWayOut-Level3Verify, to keep its PlayerPrefs separate from the owner editor; each harness also backs up/restores its test preferences. Development harnesses live under Editor and do not inject progress into production runs.

A complete manual mouse/keyboard walkthrough, final character art, difficulty/resource balancing, audio listening pass and target-machine performance review remain pending. Automated scripted route checks do not establish release readiness. No commit or push was requested for this implementation.
