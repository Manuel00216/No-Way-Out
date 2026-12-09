# Level 5 Nightmare asset reuse and missing-object references

Initial preparation reviewed 2026-12-09 following the owner's instruction to reuse existing objects and generate missing designs. The owner then approved implementation with animation on usable 3D objects. **Nightmare gameplay, new volumetric meshes and interactions are now implemented locally with automated checks passed; see [Level5-Progress.md](Level5-Progress.md).** The audit and requirements below retain their preparation context. The fourteen-task route in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md) remains authoritative.

## Audited sources and reuse

The current objects are editable 3D scene assemblies and procedural mesh builders. Assets/Game contains no imported FBX, OBJ, Blend, GLTF or GLB model files. Reuse the working geometry and materials; do not interpret an absence of imported models as an absence of 3D objects.

Reviewed Level4Extreme.unity, the Assets/Game mesh/material inventory, GameplayProps in LevelOneProps.cs, LevelTwoProps.cs, LevelFourProps.cs, GroundFloorBuilder.cs and the runtime interaction scripts. The six saved Level 4 custom meshes supply the crowbar and chest handles. Scene names and builders contain no bolt cutters, chain restraint, bell-control box or gym-power box. The existing Torch switch belongs to the flashlight; menu music's bell tones are unrelated to the Nightmare bell objective. No finished scoreboard, buzzer or gym puzzle terminal currently exists.

| Level 5 requirement | Reusable source | Adaptation |
| --- | --- | --- |
| Room 101 opening and restraint props | GameplayProps.Opening and existing restraint interaction | Retain fresh ground-floor spawn and contextual E release |
| Six labelled access keys | GameplayProps.Key, current keyed doors and floor access patterns | Room 101; Dean's Office from rear Room 102; second floor from Dean's Office; Stock Room from Administration; underground from Stock Room; third floor from Room 208 |
| Notes, records and scrolls | GameplayProps.Note, volumetric paper and clue journal | New l5 IDs/text for Guidance, Library route, Room 205 adjustment, parking formula, lab factors, College Faculty bell directions, Room 303 gym directions, Library circuit order, Room 305 final scroll and Registrar exit instructions |
| Finance office vault | LevelTwoProps.BuildVault geometry and Extreme's existing safe/hinge | Keep the safe in Finance; code 0927; fit both tools inside, with separately persisted claimed states |
| Reusable crowbar | LevelFourProps.BuildCrowbar and four saved Level4_Crowbar meshes | Give it l5.crowbar ownership; use at Room 303 and gym boards |
| Removable timber boards | LevelFourProps.BuildBoards and BoardObstructionInteractable pattern | Fit separate Room 303 and gym obstructions; clearing one never clears another |
| Parking clue chest | LevelFourProps.BuildParkingContainer and ParkingContainerInteractable | Keep hand-opened search before tools are obtained; replace the scroll contents, IDs and event ownership for l5 |
| Exit gate, raised keypads and puzzle input | LevelTwoProps.BuildKeypad, CodeLockInteractable and underground gate/crossing geometry | Finance code 0927; gym and powered underground exit use 3862 with their own prerequisites; physical crossing remains required |
| Gym display and terminal housing | Existing Monitor/MonitorStand and simple box-frame geometry, raised keypad and TMP text | Assemble an appropriately sized display and reachable terminal from those existing part designs; add live text, power and puzzle behavior. This is adaptation work, not a finished existing scoreboard |
| Supplies, coins and hiding cover | Existing flashlight, batteries, bandages, medical supplies, coins, desks and closets | Add deliberate reachable coverage on every allowed floor and gym; new l5 pickup IDs and verified hiding exits |
| Glass access panels and reason labels | Existing paired second/third/underground barriers and both gym approaches | Current-run keys govern floors; both gym approaches obey the same board/chain conditions |
| Temporary humanoids and patrol systems | Existing volumetric humanoid geometry, sight/noise/chase/damage/hiding | Reuse for the approved 5-6 faster-enemy target; tune and test. Final owner-supplied character art is still a separate delivery |
| Building, gym, parking and circulation | Existing walls, floors, rooms, doors, gym gate leaves, stairs, ramp and supports | Preserve architecture and dimensions; add gameplay assemblies without rerunning construction builders |

Materials suitable for reuse include Level1_Metal, Level1_Dark, Level1_Red, Level1_Wood, Level1_Green, Level1_Brass and Level2_VaultPaint. Fine scratches shown in references are optional modeling detail; the existing geometry and material style takes priority.

## Three missing model families

| New family | Purpose | Generated reference |
| --- | --- | --- |
| Compact compound-action bolt cutters | Collect alongside the crowbar in Finance's vault; reuse to cut the gym chains | [bolt-cutters-reference-v1.png](Media/Level5References/bolt-cutters-reference-v1.png) |
| Cuttable steel chain restraint | Block gym access until the player uses the cutters; show an intact chain and clearly separated cut ends | [cuttable-gate-chain-reference-v1.png](Media/Level5References/cuttable-gate-chain-reference-v1.png) |
| Shared wall lever-switch box | Bell control in Room 303 and power activation in the gym, with different labels and states | [utility-switch-box-reference-v1.png](Media/Level5References/utility-switch-box-reference-v1.png) |

All three sheets were generated with the built-in image generation tool. Exact prompts are saved beside each PNG as .prompt.txt files. These are raster views of 3D designs for modeling, not Unity meshes, prefabs, colliders, textures or implemented interactions. The switch sheet supplies one enclosure design with BELL and GYM POWER label variants. The chain sheet's cropped bars are context only; use the existing gym gate and frame rather than replacing them.

No additional image is needed for the gym display/terminal: its simple frame, screen and numeric buttons can be assembled directly from the existing monitor/keypad part designs. A timed buzzer is an audio/behavior requirement, not an additional pickup or modeled object. Do not add locks, padlocks, fuses, batteries or extra puzzle requirements to these designs.

## Required later 3D and interaction work

- Build the cutters as volumetric, separately editable jaws, compound linkage, pivot bolts, handles and grips. Fit the whole object within the existing Finance shelf space beside the crowbar, leaving an easy, visible pickup approach. Reuse red/dark/steel materials. Cutter ownership is reusable; a successful cut never consumes the tool.
- Build actual interlocking oval chain links with alternating planes and a separate cleared state. The cut action must remove blocking collision and navigation consistently, with a visible gap or loose ends. No invented padlock key is required. Removing gym boards alone must not clear chain access, and cutting chains alone must not clear boards.
- Reuse one switch enclosure model with separate animated lever pivots, readable labels and state indicators. Room 303's bell starts enabled; disabling it records the task and silences its own bell source. The gym power starts off. Do not treat the flashlight's cosmetic switch or menu soundtrack as the bell/power system.
- Fit the gym board/chain obstructions to existing entrances. Both main and stair-side approaches must follow the same earned gym access; test alternate approaches and saved positions. Do not retain Extreme's permanent gym guard after Nightmare gym access is earned.
- Reuse the monitor/box and keypad geometry for the gym display and terminal. The circuit display becomes readable after power activation: Gate=6, Lights=3, Exit=2, Bell=8. The Library orders Lights/Bell/Gate/Exit; Room 305 explains how to combine them. The countdown needs readable state and a buzzer, separate from the numeric puzzle clues.
- The power switch activates only after the first eleven tasks and required evidence. Snapshot the pre-power run before activation; then start the approved 60-second puzzle. Pause freezes the countdown. Timeout restores the checkpoint consistently, without duplicating persistent rewards. Correct submission stops the puzzle clock; the final underground pursuit has no additional 60-second deadline.
- Adapt the underground keypad to require power, solved gym puzzle, final evidence and code 3862, then a real parking-to-ramp crossing. Nightmare does not inherit an extra mandatory underground-board-removal task from Extreme; follow its fourteen-task contract.
- Author l5 item/event/save ownership separately. Existing Level 4 chest and board interactions contain l4-specific event assumptions and require level-aware adaptation; copying their meshes does not implement Nightmare persistence automatically.
- Keep existing approachable pickup targeting, line-of-sight rules, reusable keys/tools and journal clarity. Separate Library's route note from its circuit-order record. Preserve leading zeros in 0927 as text.

## Next implementation milestone and checks

Build a separate Nightmare scene from the saved building, then add only the approved Level 5 placements and behaviors. The new systems are chain cutting, bell control, gym power/display, timed puzzle, checkpoint restoration and final pursuit. Verify every required find, all room coverage, both gym entrances, four-floor-plus-gym navigation, actual walking, independent saves, menu/campaign completion, and Levels 1-4 regressions.

At the initial asset-preparation step, only documentation/reference images were added; no scripts, scenes or player progress changed. The later approved implementation is recorded separately in Level5-Progress.md. Reference images and exact prompts remain in this repository, with the originals retained in the generated-image folder. No commit or push was requested.
