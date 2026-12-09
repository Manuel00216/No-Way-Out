# Level 4 Extreme progress

Updated 2026-12-09 after the owner's approval to implement the [Level 4 asset plan](Level4-Asset-Plan.md). The [Phase 2 specification](Phase2-Implementation-Spec.md) defines the twelve-task route. **Level 4 Extreme is implemented and saved locally. Automated flow, physical traversal, save, navigation, earlier-level regression and structure checks passed.** Level 5 is now also implemented; see [Level5-Progress.md](Level5-Progress.md).

The current enemy plan supersedes the earlier patrol count: Level 4 has four cannibals covering the curved, Admission, janitorial and underground stair routes. Earlier verification entries below refer to the previous five-patrol layout; see [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md).

## Run and scope

Follow-up: [shared 3D interaction motion](Shared-Animation-Progress.md) now adds pickup, keypad, flashlight/supply, hiding and enemy-gait animation plus visible crowbar use and falling board copies. Existing quest events, obstruction ownership, collision shapes and the building remain intact. Earlier scene-hash statements below describe the original Extreme milestone.

Normal access is **Main Menu > Level Select > Level 4 Extreme** after finishing Hard. For direct testing, stop Play Mode and choose **No Way Out > Level 4 > Play Extreme (Development Override)**. The override retains any Extreme run save and does not grant/reset profile unlocks. Starting a new Extreme run through the normal selector resets only its own run. All fresh runs begin restrained in ground-floor Room 101; E releases the hands without aiming.

Extreme permits the ground, second, third and underground floors. The gym stays blocked at both entrances, including its stair-side approach. Gameplay additions are under Level4_Gameplay in Assets/Game/Scenes/Level4Extreme.unity. Other levels keep their separate scenes and saves; Nightmare becomes selectable after Extreme's completion.

## Twelve implemented tasks

| Task | Route |
| --- | --- |
| 1 | Escape Room 101; Guidance -> rear Room 102 Dean key -> Dean's Office second-floor key -> unlock upstairs |
| 2 | Second-floor Library route directions -> Room 208 third-floor key |
| 3 | Ground Administration Stock Room key -> unlock Stock Room -> underground key |
| 4 | Unlock a third-floor approach, physically enter, and read Room 301's parking search directions |
| 5 | Unlock underground access, descend the existing interior stairs, search the rear parking container and discover the boarded vehicle-ramp exit |
| 6 | Read Library station order, open Finance's vault and collect the crowbar |
| 7 | Read Registrar's maintenance directions naming Room 303 |
| 8 | Remove Room 303's boards, open its door and collect the exit scroll |
| 9 | Read Library evacuation priorities |
| 10 | Read the remaining priorities in ground-floor Computer Lab 1 |
| 11 | Return underground and remove the exit boards with the same crowbar |
| 12 | Solve the priorities, unlock the underground keypad and physically cross from parking through the gate onto the outgoing ramp; unlock Level 5 |

The opening HUD gives the next missing substep within task 1. Other tasks show the earliest incomplete dependency; earlier discoveries count later. Library route directions, station order and evacuation priorities have distinct readable titles and separate journal entries.

The parking scroll gives A=6, B=3, C=8, D=2; Library specifies A/B/C/D, so Finance's answer is **6382**. Library gives priority 1=9 and 3=6; Computer Lab 1 gives 2=1 and 4=4; Room 303 orders 1/2/3/4, so the exit is **9164**. The HUD never prints an unearned solution. Wrong answers do not consume an item. The exit also requires every mandatory route condition and cleared boards.

## 3D objects and interactions

There are **97 unique 3D pickups**, including **16 mandatory finds**: six keys, nine required documents and the crowbar. Existing keys, papers, safe, keypads, doors, supplies, coins and hiding furniture are reused. Six keys have distinct destinations: Room 101, Dean's Office, second-floor access, third-floor access, Stock Room and underground access.

The crowbar has saved volumetric shaft, curved split claw and pry-bend meshes plus a flattened steel tip. It fits on the existing Finance vault shelf and remains reusable inventory. It is not consumed by either board action. The reference PNGs remain documentation; no flat reference image is used as a world pickup.

Room 303 and the underground exit each have four individually editable thick planks, nail heads, a readable notice, a full opening blocker and a navigation obstacle. Separate removal events govern each set. E requires the crowbar, removes that set's visuals/collision/navigation together and safely ignores repeated use. Opening Room 303's underlying door remains a separate ordinary interaction after clearing its boards.

The parking container is a new hollow blue-gray steel chest with carry handles, separate top lid, hinge details and an existing 3D paper clue inside. It sits near the rear columns at (6.8, -2.85, 41.7). E opens it without a key, code or crowbar. The lid rotates on X over approximately 0.35 seconds, with physical lid collision; its body has navigation clearance. Open state and collected-scroll state are restored separately so Continue neither hides an unclaimed scroll nor respawns a claimed one.

Ground/second/third room rewards and useful hiding roles carry over, with Extreme-specific supporting clues replacing Hard-only directions. Covered parking gains entry, pillar, rear and exit rewards/supplies plus a hiding desk with a clear exit. Mandatory new desks have navigation clearance. Hard's rope/hook gate and Room 304 spare-key quest are removed from Extreme; Dean's key is back in rear Room 102 and the vault is back in Finance.

## Access, parking and escape

The parking audit confirmed the existing floor at **-2.85 m**, usable headroom and connected interior stairs/ramp. The original building, slab opening, stair flights, supports, roof, parking perimeter and ramp geometry are reused. No foundation or parking construction tool was rerun.

Eight transparent solid panels provide readable restrictions: two second-floor approaches, two third-floor approaches, two underground approaches and two permanent gym panels. Current-run keys control each paired area. A later profile unlock never substitutes for those keys. Height recovery protects premature floor entry, and existing gym-bound volumes reject gym bypasses and invalid saved gym positions.

The underground evacuation gate is an added gameplay door at the existing ramp mouth, centred near (2.18, -2.85, 25.62). Its boards face the parking lot. The keypad is mounted beside the opening. The old ground side exit remains physically locked and its completion trigger/keypad are removed from Extreme.

The underground exit samples the player's actual controller centre inside a directional crossing volume. It arms from the parking side and finishes only after crossing toward the outgoing ramp with all objectives complete and the code accepted. Approaching from outside does not award completion. It does not depend on CharacterController trigger-stay callbacks, which were unreliable in the initial flow test. The existing interior stairs provide initial parking access while the ramp exit remains boarded.

Five temporary humanoid patrols cover ground, rear second floor, front second floor, public third-floor corridor and parking. They reuse sight, running-noise investigation, chase/search, footsteps, damage and witnessed hiding. Patrols on unearned floors stay stopped. Third-floor patrol points stay outside the gym. Current reused tuning is 1.35 m/s patrol, 3.55 m/s chase and 35 damage; manual difficulty tuning and final owner-supplied character art remain pending. There is no additional mandatory hiding task beyond the approved twelve-task route.

## Saves and verification

Extreme uses NoWayOut.Level4.Run.v1. Its save includes current-level events, inventory/tools, journal, claimed objects, door and lock states, opened chest, both cleared obstructions, survival values and last safe grounded position. Parking positions are eligible only after underground access. Opening the chest or clearing a board set reconstructs state from saved events; the normal menu and Continue select the correct level without overwriting earlier slots. Capture/replay resets only the Extreme run. Completion awards Level 5's profile unlock, enabling the now-implemented Nightmare route.

Core Unity 6000.3.23f1 checks passed: all 97 pickups have connected collision-free approaches and unobstructed views within 3.5 metres; all hiding exits are clear; all 16 required finds and five patrol routes are connected over four floors; both gym approaches remain blocked. The actual CharacterController walked thirteen route legs through Dean's Office, Stock Room, third-floor Room 303, Library, the interior parking stairs and the vehicle ramp in both directions, then back to Room 101 without teleporting. AI was paused only for this traversal harness.

The separate scripted flow check passed all twelve tasks, distinct access keys, a tool-free opened/unclaimed chest reload, both board sets' independent/idempotent removal, reusable crowbar, all evidence, parking save/continue, claimed-content persistence, wrong/correct codes, a real parking-patrol sight/damage encounter, directional physical exit, Level 5 unlock, capture/replay and menu gating. Quest collection and most room travel were scripted in that flow check; actual walking was verified separately.

Earlier-level regressions passed the complete Easy, Medium and Hard routes, including their separate saves, replay/completion and menu unlocks. Easy's E-release, actual walking, pickup reach/priority and wall/closed-door obstruction checks also passed. These are automated checks, not owner walkthroughs.

The structure comparison passed **1,378 existing architectural object groups**, preserving their hierarchy, transforms, geometry and materials. Gameplay door lock/open states are configured separately. The main project's Foundation, Level2Medium and Level3Hard scene hashes remain identical to their pre-Level-4 values. Delivered source, metadata, Extreme scene, navigation and new meshes were compared against the verified project; new scene GUID references resolve uniquely, and the enabled build entry retains its scene GUID. The [delivery checks](Media/Level4Review/level4-delivery-checks.txt) record these results.

Six rendered reviews cover the [closed vault](Media/Level4Review/finance-vault-closed.png), [vault and crowbar](Media/Level4Review/finance-vault-crowbar.png), [closed chest](Media/Level4Review/parking-container-closed.png), [open chest and scroll](Media/Level4Review/parking-container-open.png), [Room 303 boards](Media/Level4Review/room303-boarded.png) and [underground exit](Media/Level4Review/underground-boarded-exit.png). Review lighting was temporarily brightened; it was not saved to the gameplay scene. Nail-head proportions were corrected after the visual review, then the scene was rebuilt, statically validated and rendered again.

Saved evidence includes [static validation](Media/Level4Review/level4-validation-checks.txt), [physical traversal](Media/Level4Review/level4-traversal-checks.txt), [twelve-task flow](Media/Level4Review/level4-playcheck-checks.txt), [structure review](Media/Level4Review/level4-review-checks.txt), and regressions for [Easy](Media/Level4Review/level1-extreme-regression-checks.txt), [Easy movement/pickups](Media/Level4Review/level1-movement-extreme-regression-checks.txt), [Medium](Media/Level4Review/level2-extreme-regression-checks.txt) and [Hard](Media/Level4Review/level3-extreme-regression-checks.txt). Verification runs use the distinct NoWayOut-Level4Verify product name and restore their test preferences, keeping owner progress separate. Editor-only harnesses do not inject objective events into production runs.

A complete manual mouse/keyboard walkthrough, resource/difficulty balancing, audio listening, final character art and target-machine performance checks remain pending. Automated success is not release readiness. No commit or push was requested.
