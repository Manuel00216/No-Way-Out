# Level 5 Nightmare progress

Updated 2026-12-09 following the owner's approval of the [asset reuse plan](Level5-Asset-Plan.md) and request for motion/animation on usable 3D objects. **Nightmare is implemented and saved locally. Route, animation, checkpoint, continuous walking, structure and Levels 1-4 regression checks passed.** The [Phase 2 specification](Phase2-Implementation-Spec.md) remains the route contract.

## Run, access and editing

Follow-up: the reusable motion set is now also applied to Levels 1-4. See [Shared-Animation-Progress.md](Shared-Animation-Progress.md). That upgrade changes their scene presentation bindings while preserving existing geometry/objectives; the byte-identical earlier-scene delivery statements below describe the original Level 5 milestone. Nightmare's saved scene is unchanged by the follow-up.

Normal access: **Main Menu > Level Select > Level 5 Nightmare**, earned by finishing Extreme. For direct testing, stop Play Mode and choose **No Way Out > Level 5 > Play Nightmare (Development Override)**. This opens the saved scene without granting or resetting profile unlocks. Continue retains the Nightmare run; selecting a new Nightmare run resets only its own run slot. Fresh runs begin restrained in Room 101, with E release and the existing assisted pickup targeting.

Scene: Assets/Game/Scenes/Level5Nightmare.unity, GUID 89387a856189abd45b3d8c73a94f5438. Gameplay props are grouped under Level5_Gameplay. Held visual models are under the physical camera. New procedural jaw/link meshes are in Assets/Game/Meshes/Level5_*.asset; ordinary prop parts remain individually editable scene objects. Keep .meta files with assets. The Install Nightmare tool regenerates Nightmare gameplay from the saved Extreme template; back up manual Nightmare edits before reinstalling. It does not call a building construction tool.

Nightmare allows ground, second, third, underground and gym areas after earning their current-run requirements. Eight solid glass panels cover paired second-floor, third-floor, underground and gym approaches. Profile unlock 5 does not supply any run key. Both gym approaches require the shared board-and-chain states and Room 303 bell/gym directions. Height recovery and gym-bound checks guard premature entry and invalid saved locations.

## Fourteen tasks

| Task | Implemented action |
| --- | --- |
| 1 | Release Room 101 restraints, collect its key and leave through either classroom door |
| 2 | Guidance -> rear Room 102 Dean key -> Dean's upstairs key; Administration -> Stock Room key -> underground key |
| 3 | Unlock upstairs; Library route directions -> Room 208 third-floor key; collect Room 205 adjustment |
| 4 | Unlock underground, descend the existing stairs and hand-open the rear parking chest for its vault formula |
| 5 | Read ground Computer Lab 1 factors; solve Finance's vault and collect BOTH reusable tools |
| 6 | Return to ground College Faculty for the bell-maintenance note naming Room 303 |
| 7 | Unlock third-floor access, clear Room 303 boards, open its door, disable the bell and collect gym directions |
| 8 | Return to second-floor Library for final circuit order |
| 9 | Return to third-floor Room 305 for the final scroll |
| 10 | Return to ground Registrar for powered underground-exit instructions |
| 11 | Clear gym boards with crowbar AND chains with cutters, then physically enter the gym |
| 12 | Deliberately activate gym power after all eleven tasks; save pre-power checkpoint and start the 60-second puzzle |
| 13 | Read the now-powered display and submit the circuit answer at the gym terminal before timeout |
| 14 | Return underground under pursuit, enter the same answer at the powered exit and physically cross outward onto the ramp |

The vault combines parking's formula, laboratory factors 46 and 20 and Room 205 adjustment 7: 46 x 20 + 7 = 927, formatted **0927**. The leading zero is preserved as text. The vault requires the collected evidence before code entry. Library orders Lights/Bell/Gate/Exit; the powered display maps Gate=6, Lights=3, Exit=2, Bell=8. Room 305 explains their combination, producing **3862** at the gym terminal and final exit. The unpowered display reveals no digits. Wrong answers neither consume tools nor erase clues. Earlier reachable discoveries count later; the HUD shows the earliest incomplete dependency.

## 3D assets and animation coverage

There are **103 unique volumetric pickups**, including **18 mandatory finds**: six labelled keys, ten documents and two tools. Ground/second/third room coverage and parking search rewards carry over with Nightmare-specific clues. Gym gains a usable hiding/supply desk, bandage, battery and two exploration coins. No reference PNG is used as a flat world pickup.

Existing keys, papers, medical objects, coins, flashlight, safe, chest, crowbar, boards, furniture, keypads and temporary humanoids are reused. New cutters have opposed extruded jaws, compound linkage, pivot bolts, handles and red grips. Gym chain links have actual interlocking oval volumes and severed-link geometry. Bell and gym power reuse one steel enclosure design with separate physical lever pivots, screws, lenses and readable labels. The display/terminal adapt the existing monitor-frame and raised-keypad designs.

| Object/action | Motion implemented |
| --- | --- |
| Every pickup, including keys/documents/coins/supplies/tools | A short-lived copy of its actual mesh travels toward the view, turns and scales out on collection; no idle floating |
| Restraints | Loose 3D cloth copies fall/turn on release |
| Floor panels | Slide clear when the current run earns their key, with lock feedback |
| Ordinary doors, Finance vault and parking lid | Existing collision-bearing hinges; room doors can open/close after their requirements |
| Crowbar use and boards | Visible held tool pries while separate planks/nails tumble clear; collision/navigation obstruction is removed once |
| Cutter use and chains | Held compound cutter arms squeeze; cut links drop and loose ends swing/settle while attachment hardware stays fixed |
| Bell and gym power | Physical lever rotations and exclusive red/green state indicators; bell audio stops when disabled |
| All three keypads | Raised numeric buttons depress and return; their screen mirrors typed digits and accepted state |
| Gym display and power lights | Readable powered evidence, live countdown, last-ten-second warning pulse, buzzer and gradual light activation |
| Closet hiding and player stance | Existing closet leaves open/settle; view height smoothly crouches/stands without moving the furniture |
| Medical/battery use and held flashlight | Reused supply meshes move in view; flashlight has restrained movement sway |
| Six temporary enemies | Existing arm motion plus shoulder/hip pivots and walking/chasing leg swing |

Animations use scaled play time or explicit pause guards. Runtime pickup visual copies have no collision or interaction components. Inventory/event ownership commits immediately, so an animation cannot duplicate or lose a required item when saving, pausing or reloading. Reload reconstructs settled states rather than replaying old collection/removal effects. Fixed building parts and ordinary stationary furniture remain stable.

## Gym circulation, pressure and recovery

The two existing main gym gate assemblies and existing stair-side leaf/handle retain their mesh geometry, dimensions and materials. Added hinge parents provide their locked/open/closed gameplay states. No gym entrance, wall, slab, stair or ramp was rebuilt. A bidirectional navigation link follows the existing stair threshold at (38.75, 7.28, 28.35), connecting the already physical landing and gym nav regions; it is enabled only after gym access is earned. The player walked this threshold in both directions with CharacterController collision, without teleporting.

Navigation is baked for the fully earned topology; live gate/door carving and physical colliders enforce the current run's locks. Six temporary humanoids patrol ground, two second-floor regions, the third corridor, parking and gym. Gym and other locked-floor enemies stop until access is earned. Initial Nightmare speed multiplier is 1.18: approximately 1.59 m/s patrol and 4.19 m/s chase, with the reused 35 damage. These are starting values pending actual difficulty testing.

The gym power lever becomes usable only after the first eleven tasks. Immediately before activation, the checkpoint captures inventory, clues, claimed pickups, door/lock states, all cleared obstructions, bell state, survival values, player position/yaw and the six patrols' positions/search/chase state. Power, puzzle and countdown state are included in ongoing saves; Continue preserves the remaining clock and checkpoint. Timeout reloads the pre-power snapshot, restoring spent supplies/health/charge and prior quest/world progress. Persistent coin claims are outside the run snapshot and cannot pay again.

Correct gym submission stops the puzzle clock and alerts the real patrols to the final return. The underground trip has no new 60-second clock. The exit requires power, solved puzzle, all evidence, its code and a parking-to-ramp crossing; approaching from outside does not finish. Campaign completion records NoWayOut.CampaignComplete and retains unlock 5 without creating a sixth level. Replay/capture reset only Nightmare's run; earlier saves and earned campaign/profile progress are retained.

## Verification and remaining work

Unity 6000.3.23f1 compiled and checked the implementation in the isolated Phase2UnityVerify project using a distinct NoWayOut-Level5Verify product name. Harnesses back up/restore their test preferences. Static validation passed all 103 3D pickups, 18 mandatory items, eight access panels, five tool obstructions, three animated keypads, two animated switches and six connected animated patrols.

The complete flow check passed initial scope isolation; both room/key chains; opened/unclaimed chest Continue; four-digit vault handling; reusable independent tool actions; animated switches and gym entry; power prerequisites; pause/Continue/countdown timeout; checkpoint inventory/world/survival restoration without duplicate coin rewards; final numeric-entry handler; real parking sight/chase/damage; directional physical escape; campaign/profile completion; normal menu entry and capture/replay. Optional closet-door/crouch and supply-use motion also passed. The numeric handler called by keyboard Update was exercised directly because a hidden Editor routes synthetic hardware events to a separate input buffer. **A full manual keyboard/mouse walkthrough remains separate.**

Pickup visibility checks found connected, collision-free approaches and clear views within 3.5 m for all 103 objects; all hiding exits are clear. The actual CharacterController walked twenty continuous legs through Dean/Stock, Room 303/305, Library, both gym approaches, power/terminal, interior parking stairs, chest and vehicle ramp in both directions, returning to Room 101 without teleporting. AI was paused only for this walking harness. Quest collection/travel in the separate flow check was scripted.

The structure comparison passed **1,373 existing architectural object groups** and separately checked original gym/stair door-part geometry, dimensions and materials. Nine rendered views cover the [vault tools](Media/Level5Review/finance-vault-two-tools.png), [cutter geometry](Media/Level5Review/bolt-cutters-geometry.png), [main gym obstruction](Media/Level5Review/gym-main-boards-chains.png), [stair-side obstruction](Media/Level5Review/gym-stair-boards-chains.png), [bell on](Media/Level5Review/room303-bell-on.png), [bell off](Media/Level5Review/room303-bell-off.png), [power off](Media/Level5Review/gym-power-terminal-off.png), [power on](Media/Level5Review/gym-power-terminal-on.png) and [cleared gate](Media/Level5Review/gym-cleared-open.png). Temporary bright lighting and posed review states were not saved over gameplay lighting.

Regression checks passed Easy, Medium, Hard and Extreme's full objective routes, saves/Continue, exit prerequisites and replay/menu behavior. Easy's contextual release, actual walking and pickup reach/priority/obstruction checks also passed. Extreme's fixed-step walking fixture now waits for its real-time exit hinge before crossing and checks both unearned and earned Nightmare menu states. No earlier scene file was rebuilt or copied back from the verification project.

Saved evidence: [static validation](Media/Level5Review/level5-validation-checks.txt), [complete flow and animations](Media/Level5Review/level5-playcheck-checks.txt), [continuous walking](Media/Level5Review/level5-traversal-checks.txt), [structure/render review](Media/Level5Review/level5-review-checks.txt), regressions for [Easy](Media/Level5Review/level1-nightmare-regression-checks.txt), [Easy movement/pickups](Media/Level5Review/level1-movement-nightmare-regression-checks.txt), [Medium](Media/Level5Review/level2-nightmare-regression-checks.txt), [Hard](Media/Level5Review/level3-nightmare-regression-checks.txt), [Extreme](Media/Level5Review/level4-nightmare-regression-checks.txt), and [saved-file delivery](Media/Level5Review/level5-delivery-checks.txt).

Remaining work: owner manual walkthrough, pacing/resource/difficulty tuning, final owner-supplied character models/rigs and animations, audio listening, accessibility/readability in actual dark gameplay, and target-machine performance checks. Basic temporary patrol integration does not complete Phase 3's final enemy/art scope. This is an implemented and automatically checked prototype route, not release readiness. No commit or push was requested.
