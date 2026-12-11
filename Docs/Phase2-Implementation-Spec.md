# Phase 2 approved implementation specification

> **Changed 2026-12-11:** Levels 1-3 no longer end at the ground-floor side exit (that door is removed). The final code opens a barred stair gate and the level finishes when the player walks the stairs into the next level's new area. Level 1: Admission stair gate, up to the second floor. Level 2: third-floor gate on the janitorial stair, up to the third floor. Level 3: basement gate across from Admission, down to underground parking. Codes are unchanged. Scene setup is repeatable with `ExitGateSceneUpdater.Run()`; run it again after rerunning a level installer.

Approved by the project owner on 2026-12-08 after reviewing all five level plans and the recommendations. This is an implementation contract. Approval records the intended design, while progress is recorded separately in [Phase2-Progress.md](Phase2-Progress.md).

## Implementation order and document precedence

Implement and verify Level 1 first, then Levels 2, 3, 4, and 5 in order. Later routes stay queued until the current milestone has passed its applicable checks. Phase 3 supplies cannibal behavior and the real enemy-driven encounter events. A level verified in an enemy-free development harness must be reported as a route prototype until its enemy integration passes.

Read this file first, [GameFlow-Objectives.md](GameFlow-Objectives.md) for broader phase context, [Level-Room-Item-Plan.md](Level-Room-Item-Plan.md) for room coverage, and [Phase2-Progress.md](Phase2-Progress.md) for the actual saved state. This specification supersedes earlier proposed route tables, the Room 203 opening, and the PDF's two-floor Easy access. Later explicit user changes take precedence.

Preserve existing walls, slabs, stairs, room proportions, and building structure. Add editable gameplay props, doors, barriers, switches, and components within the existing spaces. Inspect the saved scene before positioning objects. Do not rerun the foundation builder over the manually edited building. Keep unrelated local asset and project-setting changes intact.

## Level definitions

Ground floor and first floor mean the same floor.

| ID | Name | Allowed areas | Main tasks | Final enemy target | Exit |
| --- | --- | --- | --- | --- | --- |
| `l1` | Easy | Ground only | 6 | 2 cannibals | Admission stair gate, up to the second floor |
| `l2` | Medium | Ground and second | 8 | 3 cannibals | Janitorial stair gate, up to the third floor |
| `l3` | Hard | Ground, second, third | 10 | 4 faster cannibals | Basement stair gate, down to parking |
| `l4` | Extreme | Ground, second, third, underground | 12 | 5 cannibals | Underground exit |
| `l5` | Nightmare | Whole building, including gym | 14 | 5-6 faster cannibals | Powered underground exit |

All runs begin in Room 101. Finishing one level unlocks the next. A fresh run has one opening sequence, then continuous travel through its route. Starting a new level resets run inventory and world state. Previously earned level unlocks and eligible persistent rewards remain.

The first live level selector exposes Easy, with later levels locked until earned. An explicitly labelled editor development override may select later routes for verification. Do not reset player progression when using development overrides.

## Objective and item conventions

Use task IDs `l1.task01` through `l5.task14` according to each table. Item IDs below are exact suffixes prefixed by the level ID, for example `l3.deans_office_key`. Display names remain readable room or tool names.

Each objective record contains its ID, displayed text, starting condition, source room, required item or world state, produced items/events, completion condition, and recovery behavior. The route tables define these fields through their preconditions, actions, and completion columns. All tasks use the recovery and early-discovery rules in this document unless an explicit exception is given.

`has(item)` means the player collected that level's item. `read(note)` means the note was collected into the journal. `unlocked(gate)` means the correct interaction opened that access requirement. `opened(vault)` means the correct four-digit code was accepted. `exited` means the player crossed the designated completion zone after all required exit conditions were met.

Persist atomic events as well as the currently displayed objective. Advance the HUD to the earliest incomplete main task whose dependencies are satisfied. Credit early discoveries when their task becomes active. Entering a later room alone never grants a key, a tool, or a completion flag.

## Shared opening and starting inventory

1. Player begins restrained in Room 101. Show an E interaction to release the restraints. Completing it records `restraints_released` and enables movement.
2. Put `room101_key`, the flashlight, and one bandage on an accessible Room 101 desk. The key becomes reachable after releasing the restraints without another item.
3. Both existing Room 101 doors use the same level-specific `room101_key`. Either may provide the escape route.
4. Record `room101_exited` only after the player unlocks a Room 101 door and crosses its room boundary. Task 1 requires restraint release, the key, and that exit event.
5. Put a readable evacuation note by the key naming Guidance as the first lead. Starting supplies remain available if the player initially overlooks them.

The flashlight and bandage support survival. Their collection does not block the escape objective. Quest keys are reusable and cannot be dropped, sold, or consumed.

## Door and area access contract

The owner clarified the barrier appearance after approval. Use transparent glass-like barrier panels with solid collision and readable world-space lock text at every restricted approach. The panels let the player see the building beyond them while preventing entry. Show a faint glass edge or boundary so the player can understand where collision begins.

This requirement applies to all five levels. Every level milestone must install and verify its own scope barriers and task-dependent access barriers. Easy is the first implementation milestone. The same requirement continues through Medium, Hard, Extreme, and Nightmare, including barriers that remain locked for the entire level and barriers that open only after the active run earns a key, tool, or completed task.

Area access requires the current run's level scope and its earned task/tool condition. Unlocking a later level in the player's profile never opens that later area's barrier during an earlier-level run. Level 1 therefore keeps all upstairs routes blocked even if the player has previously unlocked Level 5.

Use these lock messages when the current level excludes an area:

| Area | Barrier message |
| --- | --- |
| Second floor | Second floor locked - available in Level 2 |
| Third floor | Third floor locked - available in Level 3 |
| Underground parking | Underground parking locked - available in Level 4 |
| Gym | Gym locked - available in Level 5 |

When the current level allows the area but its task is incomplete, display the actual missing requirement, such as "Find the second-floor access key", "Secure the rope and grappling hook", or "Remove the gym boards and chains". Match each message to the current level's gate state. Once access is earned, clear the barrier collider and its glass panel/lock text together. Boarded doors and chained gates keep their tool-specific visuals and interactions.

| Level | Second-floor access | Third-floor access | Underground access | Gym access |
| --- | --- | --- | --- | --- |
| 1 | Locked for this level | Locked for this level | Locked for this level | Locked for this level |
| 2 | `second_floor_key`, Dean's Office | Locked for this level | Locked for this level | Locked for this level |
| 3 | `second_floor_key`, Admission | Rope + grappling hook, installed at stair anchor | Locked for this level | Locked for this level |
| 4 | `second_floor_key`, Dean's Office | `third_floor_key`, Room 208 | `underground_key`, Stock Room | Locked for this level |
| 5 | `second_floor_key`, Dean's Office | `third_floor_key`, Room 208 | `underground_key`, Stock Room | Crowbar + bolt cutters, clear boards and chains |

Required destination locks are as follows. Other main-route rooms start accessible once their floor opens unless the table specifies a lock.

| Level | Locked destination | Key source |
| --- | --- | --- |
| All | Both Room 101 doors | Room 101 desk |
| 1 | Administration Office | Front Room 102 |
| 1 | Registrar | Administration Office |
| 2, 4, 5 | Dean's Office | Rear Room 102 |
| 3 | Dean's Office | Third-floor Room 301 |
| 3 | Room 304 | Second-floor Library |
| 4, 5 | Stock Room | Administration Office |

Vaults accept codes and never require a physical key. A correct code opens the vault even if the player solved it early. Final level completion still requires the mandatory discoveries and encounter conditions in that route. Show the missing objective in ordinary player language when an exit requirement is incomplete.

Audit every route across each area boundary, including `CurvedStair_GroundToSecond`, other ground-to-second stairs, `CurvedStair_SecondToThird`, `Janitorial to Third Floor Court Stair`, underground stairs and ramp, gym approaches, and exterior shortcuts. These are starting inspection landmarks. Record the final scene paths and barrier positions during implementation. Every approach reads the same logical gate state. A player must not bypass a gate through another staircase, railing, gap, or jump.

## Level 1 Easy - 6 main tasks

| Task | Starting condition | Room and action | Output and completion |
| --- | --- | --- | --- |
| `l1.task01` Escape Room 101 | Run started | Release restraints, collect `room101_key`, open either door and leave | `restraints_released`, key collected, `room101_exited` |
| `l1.task02` Find Administration's key | Room 101 exited | Guidance note names the teacher's desk in front Room 102 | `read(guidance_note)` and `has(administration_key)` |
| `l1.task03` Find shelter | Administration key collected | Guidance also identifies HRM mock hotel's closet. Hide during the introductory patrol encounter | Player enters closet, remains concealed until the introductory patrol has left its encounter area, then leaves safely. Record `intro_hide_complete` |
| `l1.task04` Open the records route | Hiding encounter completed | Read Admission's message about Administration holding Registrar's spare key. Unlock Administration and collect it | `read(admission_note)`, `unlocked(administration)`, `has(registrar_key)` |
| `l1.task05` Solve the exit scroll | Registrar key collected | Unlock Registrar and collect `exit_scroll`. Computer Lab 1 holds `symbol_chart` | `unlocked(registrar)`, `read(exit_scroll)`, `read(symbol_chart)` |
| `l1.task06` Escape | Tasks 1-5 complete | Enter `4816` at the Admission stair gate and climb to the second floor | `side_exit_unlocked`, `exited`, unlock Level 2 |

Registrar scroll asks for lamp, book, shield, door. Computer Lab 1's chart gives lamp=4, book=8, shield=1, door=6. The resulting code is `4816`. Use visible readable symbols or clearly labelled words. All supporting evidence is on the ground floor.

Named quest inventory consists of `room101_key`, `administration_key`, `registrar_key`, `guidance_note`, `admission_note`, `exit_scroll`, and `symbol_chart`. The HRM closet is a world interaction.

## Level 2 Medium - 8 main tasks

Changed 2026-12-11 (all of Levels 2-5): the Admission stair to the second floor is open from the start. The second-floor key unlocks the curved stair near Registrar and the room holding the first upstairs clue (Level 2: Room 205, Level 3: High Sage Lab, Levels 4 and 5: Library). Wherever a task below needs a "second-floor gate unlocked", it now needs the key collected and the second floor entered. See `Game-Redesign-Plan.md`.

| Task | Starting condition | Room and action | Output and completion |
| --- | --- | --- | --- |
| `l2.task01` Escape Room 101 | Run started | Shared opening | Opening events complete |
| `l2.task02` Earn upstairs access | Room 101 exited | Guidance directs the player to rear Room 102 for `deans_office_key`. Unlock Dean's Office and take `second_floor_key` | Guidance note read, Dean's unlocked, both keys collected, second-floor gate unlocked and crossed |
| `l2.task03` Search upstairs | Second floor entered | Hide in Room 201 during the upstairs patrol encounter, then search Room 205 | `upstairs_hide_complete`, `read(vault_scroll)` |
| `l2.task04` Find the laboratory value | Vault scroll collected | Return to ground-floor Computer Lab 1 | `read(lab_factor)` giving 24 |
| `l2.task05` Find the library value | Laboratory value collected | Return upstairs to Library | `read(library_factor)` giving 18 |
| `l2.task06` Open Finance's vault | Puzzle evidence collected | Enter `4320` at Finance Office's vault. Collect its exit scroll | `opened(finance_vault)`, `read(exit_scroll)` |
| `l2.task07` Interpret the exit records | Exit scroll collected | Return to ground-floor Registrar and collect the record sheet | `read(exit_records)` |
| `l2.task08` Escape | Tasks 1-7 complete | Enter `7269` at the janitorial stair's third-floor gate and climb to the third floor | Exit unlocked, `exited`, unlock Level 3 |

Vault scroll instructs multiplication of the laboratory and library values, followed by appending one zero. `24 * 18 = 432`, then `4320`.

Exit scroll asks for record numbers in ascending order, keeping each attached digit. Registrar sheet displays record 40->9, 10->7, 30->6, 20->2. Sorted records yield `7269`.

## Level 3 Hard - 10 main tasks

| Task | Starting condition | Room and action | Output and completion |
| --- | --- | --- | --- |
| `l3.task01` Escape Room 101 | Run started | Shared opening | Opening events complete |
| `l3.task02` Earn upstairs access | Room 101 exited | Follow Guidance's note to Admission Office's access key | `read(guidance_note)`, `has(second_floor_key)`, upstairs gate unlocked and crossed |
| `l3.task03` Find vault instructions | Second floor entered | Hide in Room 201, then collect the scroll in High Sage Lab | `upstairs_hide_complete`, `read(vault_scroll)` |
| `l3.task04` Retrieve climbing tools | Vault instructions collected | Return to Computer Lab 1 for its record, then Administration's vault | `read(lab_record)`, `opened(administration_vault)` using `3068`, `has(rope)`, `has(grappling_hook)` |
| `l3.task05` Secure third-floor access | Both tools collected | Return to second-floor stair approach and attach rope and hook at the designated anchor | `anchor_secured`, third-floor gate unlocked and crossed |
| `l3.task06` Find Dean's key | Third floor entered | Room 301 contains `deans_office_key`. AVR 1's note names Library's Room 304 spare key | Key collected and `read(avr_note)` |
| `l3.task07` Obtain the classroom key | AVR note found | Return to second-floor Library | `has(room304_key)` |
| `l3.task08` Find the exit scroll | Room 304 key collected | Return to third floor, unlock Room 304 and search it | `unlocked(room304)`, `read(exit_scroll)` |
| `l3.task09` Return to Dean's Office | Dean's key and exit scroll found | Return to ground floor, unlock Dean's Office, read its record and Registrar's exit directions | `unlocked(deans_office)`, `read(deans_records)`, `read(exit_directions)` |
| `l3.task10` Escape | Tasks 1-9 complete | Enter `5284` at the basement gate and go down to parking | Exit unlocked, `exited`, unlock Level 4 |

High Sage Lab scroll gives the last code pair, 68, and directs the player to Computer Lab 1's first pair, 30. Vault code is `3068`.

Dean's record gives red=4, blue=5, green=8, yellow=2. Room 304's scroll asks for blue, yellow, green, red. Exit code is `5284`. Registrar names the keypad.

Admission supplies upstairs access, so Dean's Office can stay locked until its distinct key is found on the third floor. Securing the rope records a reusable access state and leaves a visible attached rope. It never requires altering the existing stair geometry.

## Level 4 Extreme - 12 main tasks

| Task | Starting condition | Room and action | Output and completion |
| --- | --- | --- | --- |
| `l4.task01` Escape and earn upstairs access | Run started | Shared opening. Guidance names rear Room 102's Dean's key. Dean's Office holds upstairs key | Opening complete, `read(guidance_note)`, Dean's unlocked, `has(second_floor_key)`, upstairs gate unlocked |
| `l4.task02` Prepare third-floor access | Second floor available | Library points to Room 208 | `read(library_route_note)`, `has(third_floor_key)` |
| `l4.task03` Find underground access | Third-floor key found | Return downstairs. Administration holds `stock_room_key`. Unlock Stock Room and take `underground_key` | Stock Room unlocked, both keys collected |
| `l4.task04` Investigate upstairs | Third-floor key collected | Open a third-floor access gate and search Room 301 | Third floor entered, `read(parking_search_note)` |
| `l4.task05` Search underground | Underground key and parking note found | Unlock underground access and search a designated covered parking container. Discover the boarded exit landmark | `read(vault_scroll)`, `underground_exit_discovered` |
| `l4.task06` Obtain the crowbar | Vault scroll found | Return to second floor. Library's station-order record supports Finance's vault | `read(station_order)`, vault opened using `6382`, `has(crowbar)` |
| `l4.task07` Find the boarded room | Crowbar collected | Return to ground Registrar for maintenance directions naming Room 303 | `read(maintenance_note)` |
| `l4.task08` Retrieve the exit scroll | Crowbar and directions available | Return to third-floor Room 303, remove its boards, and enter | `room303_boards_removed`, `read(exit_scroll)` |
| `l4.task09` Find the first records | Exit scroll found | Return to second-floor Library | `read(library_priorities)` |
| `l4.task10` Complete the evidence | Library priorities found | Return to ground Computer Lab 1 | `read(lab_priorities)` |
| `l4.task11` Clear the exit | Crowbar available and puzzle evidence found | Return underground and remove exit boards | `underground_exit_boards_removed` |
| `l4.task12` Escape | Tasks 1-11 complete | Enter `9164` at underground keypad and cross outside | Exit unlocked, `exited`, unlock Level 5 |

Underground scroll gives station A=6, B=3, C=8, D=2. Library's station-order record specifies A, B, C, D. Vault code is `6382`.

Room 303's scroll asks for evacuation priorities 1 through 4. Library gives priority 1=9 and 3=6. Computer Lab 1 gives priority 2=1 and 4=4. Exit code is `9164`.

Each boarded door has individually editable boards grouped under one obstruction ID. The crowbar removes that obstruction permanently for the run. Revealing the underground exit early gives the later crowbar a visible destination.

## Level 5 Nightmare - 14 main tasks

| Task | Starting condition | Room and action | Output and completion |
| --- | --- | --- | --- |
| `l5.task01` Escape Room 101 | Run started | Shared opening | Opening events complete |
| `l5.task02` Unlock search areas | Room 101 exited | Guidance -> rear Room 102 Dean's key -> Dean's upstairs key. Administration holds Stock Room key -> Stock Room underground key | `read(guidance_note)`, named keys collected, Dean's and Stock Room unlocked |
| `l5.task03` Prepare third-floor access | Second-floor key available | Open upstairs gate. Library points to Room 208's third-floor key. Room 205 contains adjustment note | Upstairs entered, `read(library_route_note)`, `has(third_floor_key)`, `read(adjustment_note)` |
| `l5.task04` Find the vault scroll | Underground key available | Open underground gate and search designated parking container | `read(vault_scroll)` |
| `l5.task05` Obtain both tools | Vault scroll found | Ground Computer Lab 1 holds factors. Return upstairs to Finance's vault | `read(lab_factors)`, vault opened using `0927`, `has(crowbar)`, `has(bolt_cutters)` |
| `l5.task06` Locate bell controls | Tools collected | Return to ground College Faculty for its maintenance note naming Room 303 | `read(bell_note)` |
| `l5.task07` Disable the bell | Third-floor key, crowbar, and bell note available | Unlock third-floor access. Remove Room 303 boards. Turn off bell switch and collect gym note | `room303_boards_removed`, `bell_disabled`, `read(gym_note)` |
| `l5.task08` Learn final puzzle order | Gym note found | Return to second-floor Library | `read(circuit_order)` |
| `l5.task09` Find the final scroll | Library note found | Return to third-floor Room 305 | `read(final_scroll)` |
| `l5.task10` Identify escape destination | Final scroll found | Return to ground Registrar. Read that gym power activates the underground exit | `read(exit_instructions)` |
| `l5.task11` Enter the gym | Crowbar, cutters, and gym directions available | Cut gym gate chains and remove its boards | `gym_chains_cut`, `gym_boards_removed`, gym entered |
| `l5.task12` Restore power | Tasks 1-11 complete and required notes collected | Deliberately activate gym wall switch | Snapshot saved immediately before activation. Then `gym_power_on`, lights/display activated, 60-second buzzer started |
| `l5.task13` Solve under pressure | Gym power active | Read powered display and enter answer at gym puzzle terminal | Correct `3862` accepted before deadline, `final_puzzle_solved` |
| `l5.task14` Survive the return | Puzzle solved and gym power active | Return underground under pursuit, enter final code, and cross exit | Powered keypad accepts `3862`, `exited`, campaign completion recorded |

Room 205 adjustment is 7. Computer Lab 1 factors are 46 and 20. Underground vault scroll asks for product plus adjustment, formatted as four digits. `46 * 20 + 7 = 927`, so Finance's vault code is `0927`. Preserve leading zeros as strings.

Library specifies Lights -> Bell -> Gate -> Exit. Gym display appears when power is activated and shows Gate=6, Lights=3, Exit=2, Bell=8. Room 305 scroll directs the player to combine that powered display with Library's circuit order. Final answer is `3862`.

On timeout, restore the pre-power checkpoint and allow another attempt. Preserve quest discoveries and the snapshot's state of unlocked doors, cleared boards, cut chains, bell switch, supplies, player position, and inventory. Restore enemy state when Phase 3 is integrated. Power, puzzle success, countdown, and pursuit state reset to their checkpoint values. Already claimed persistent coin IDs cannot be rewarded twice. The timed gym puzzle ends on valid submission. The trip underground continues as a pursuit without the 60-second puzzle clock.

## Puzzle answer registry

| Puzzle ID | Destination | Answer | Evidence |
| --- | --- | --- | --- |
| `l1.exit` | Admission stair gate | `4816` | Registrar scroll + Computer Lab 1 symbol chart |
| `l2.vault` | Finance vault | `4320` | Room 205 scroll + laboratory 24 + library 18 |
| `l2.exit` | Janitorial stair, third-floor gate | `7269` | Finance exit scroll + Registrar sorted records |
| `l3.vault` | Administration vault | `3068` | High Sage 68 + laboratory 30 |
| `l3.exit` | Basement stair gate | `5284` | Room 304 order + Dean's colour record |
| `l4.vault` | Finance vault | `6382` | Parking station digits + Library order |
| `l4.exit` | Underground exit | `9164` | Room 303 scroll + Library and laboratory priorities |
| `l5.vault` | Finance vault | `0927` | Parking formula + laboratory factors + Room 205 adjustment |
| `l5.final` | Gym terminal and powered underground exit | `3862` | Library order + Room 305 instructions + powered gym display |

These answers are approved initial content. Future changes require editing the evidence, journal text, puzzle solution, and route checks together. The HUD directs investigation and never prints an unearned answer. Player-facing messages use room names rather than internal IDs or development-phase labels.

## 3D objects and interaction behavior

- All world pickups are actual editable 3D props with readable volume and materials. Preserve the existing named pickup prompts, aiming highlight, enlarged interaction targets, 3.1 m reach, and line-of-sight checks.
- Required pickups include named keys, scrolls/notes, flashlight, rope, grappling hook, crowbar, and bolt cutters. Optional pickups include batteries, bandages, emergency kits, medicine, and coins.
- World interactables include keyed doors, vaults, keypads, closets, designated desk hiding spots, removable boards, cuttable chains, rope anchors, bell and gym switches, scoreboard, and final puzzle terminal.
- Display the exact destination on keys. Every quest key in the scene must name an existing usable lock. An extra key with no defined destination must be replaced by the room's assigned useful supply or reward.
- Place required finds on reachable desks, shelves, or containers, with clear separation from surrounding props. Verify them from the first-person camera. Clues remain readable in the journal.
- Focus highlights restore the original material state on loss of focus, collection, scene transition, or disabling the player. Trigger-based interaction targets never allow collection through walls or extend the actual reach.
- Code locks show incorrect-code feedback and allow correction/cancellation. Movement and unrelated interactions must not disrupt keypad input or journal reading. Pausing stops enemy, timer, and interaction progress.
- A required door interaction gives visible state change and feedback. Opening/closing must respect player collision, hinges, and nearby geometry. Hiding must offer a clear exit interaction and a safe return position.

## Every-room coverage

Use the coverage tables in [Level-Room-Item-Plan.md](Level-Room-Item-Plan.md) for all accessible rooms, underground zones, and gym. The task tables in this specification define required item placements and take priority over older generic table entries.

Main tasks use selected rooms. Every other accessible room has a deliberate supply, reward, readable supporting lead, or usable hiding role. Keep the inventory of room coverage visible to reviewers. The ME label is taken from the saved scene and must not be expanded into an assumed room function. Underground search zones use the existing parking spaces, walls, supports, stairs, and ramp. Document their final scene paths instead of inventing additional rooms.

Verify room coverage separately for each level. Do not put a required note in a later locked floor or keep a marker pointing to a room excluded by the level scope. Optional supplies may vary only among approved reachable spots. Required keys and puzzle evidence remain at their authored locations during initial implementation.

## Recovery, persistence, and encounter rules

- Save persistent level unlocks only after the successful exit event. A fresh Easy run must remain selectable even after later levels unlock.
- Run-state restores retain inventory, collected clue text, consumed supplies, claimed pickup IDs, open/closed and unlocked door states, removed obstacles, switches, puzzle state, and objective events consistently. Do not respawn quest items already in inventory.
- Keys and tools cannot be lost by death animation, failed interaction, repeated button input, or checkpoint restore. Retry actions are idempotent.
- Nightmare's pre-power checkpoint is approved. Implement that checkpoint first. Additional checkpoint locations remain tuning decisions.
- Optional health and coin pickups support the existing survival/progression plan. Final pickup counts, enemy speeds, damage, flashlight drain, prices, and upgrade caps remain balancing work. Avoid making a mandatory quest fail merely because an optional supply ran out.
- Final enemy targets come from the level-definition table. Enemies need sight/sound warnings, usable escape paths, and encounter layouts that do not permanently camp required items or narrow gates. Exact patrol routes and timings are Phase 3 work.
- A hiding encounter completes from the real patrol/visibility state when enemies are integrated. A clearly labelled editor harness may inject encounter events to verify route wiring. Keep that harness out of normal player progression and production success checks.

## Level-by-level implementation milestones

### Milestone 1 - Easy

Audit ground-floor doors and all area boundaries. Reuse current interaction, inventory, HUD, journal, and door components. Move the Easy exit scroll from second-floor Room 203 to ground-floor Registrar. Install the opening, required key chain, Admission clue, laboratory chart, HRM closet, keyed room doors, and all restricted-area barriers. Wire the six objective records and the ground exit. Give every ground-floor room its coverage role. Verify the full route through the normal menu entry. Report enemy-free route checks separately from the two-cannibal hiding encounter, which is completed with Phase 3 integration.

### Milestones 2-5

After the prior route milestone passes, add only the next level's definition and placements using the shared verified systems. Each milestone must include transparent collision barriers, reason text, and alternate-route checks for every area excluded by that level or awaiting a run requirement. Medium adds the two-floor vault chain, Hard adds rope/hook and the Dean's Office return, Extreme adds underground and crowbar obstructions, and Nightmare adds chains, bell control, power, timed puzzle, checkpoint restoration, and final pursuit integration.

Implement only the shared features required by the active milestone. Do not populate all five routes simultaneously or declare later milestones complete because their definitions exist.

## Acceptance checklist per level

1. A new player enters through the menu, starts in Room 101, and can complete the restraint and door opening.
2. All required items, clues, tools, locks, evidence, and exit conditions match the current level table.
3. Every restricted-area approach has its transparent glass-style collision barrier and readable reason text before access is earned. It permits passage only when both the current level's scope and the run requirement allow it. Test an earlier-level run using a profile that has already unlocked all later levels.
4. The required dependency graph is solvable with an empty initial quest inventory. No key or tool is behind its own gate.
5. Every reachable early discovery is credited later, with accurate journal text and objective state.
6. Every accessible room has its planned purpose. Required pickups are reachable and readable with the real player camera and collision.
7. Code-only vaults require only their answer. Leading-zero codes work. Wrong answers have feedback and do not consume items.
8. Picking up through walls, bypassing floor gates, repeatedly collecting an item, or reopening a cleared obstacle cannot skip required state.
9. Final escape requires all mandatory route conditions, the correct exit, and crossing its completion zone. Finishing unlocks the next level once.
10. Reentering or retrying creates/restores the correct world state and prevents duplicate persistent rewards.
11. Nightmare additionally passes power, timer, cancellation/pause, timeout checkpoint, success, and final-return checks.
12. Record automated checks, live walkthrough findings, unresolved issues, and enemy integration status. Review pacing after actual playtesting. Task counts and codes can be revised with the owner based on those findings.

## Next-agent entry point

Project root is `C:/Users/Manuel/Documents/Codex/No-Way-Out`. Unity version is `6000.3.23f1`. Saved gameplay scenes are `Assets/Game/Scenes/Foundation.unity` (Easy), `Level2Medium.unity` (Medium), `Level3Hard.unity` (Hard), `Level4Extreme.unity` (Extreme) and `Level5Nightmare.unity` (Nightmare). Existing systems are under `Assets/Game/Scripts/Player` and `Assets/Game/Scripts/UI`. The existing Phase2Installer is prototype tooling and must be reviewed before reusing it.

Read Phase2-Progress.md, Shared-Animation-Progress.md and the individual Level2-Progress.md, Level3-Progress.md, Level4-Progress.md and Level5-Progress.md reports before choosing the next work. All five routes are implemented locally with automated checks passed. Reusable 3D interaction motion is now applied to Levels 1-4 as well, including Hard's tool deployment and Extreme's crowbar/debris. Nightmare retains its timed checkpoint and temporary-patrol pursuit. Manual walkthroughs, balancing, final character art/rigging and later-phase integration remain pending. These reports record actual installed content, verification and remaining work; the route tables above are the approved design contract. Do not restart Milestone 1, duplicate a completed route or regenerate the building. Consult the current git diff before editing. Existing script/scene modifications and untracked assets are local work, with unrelated font and graphics-setting edits alongside them. Never claim approval or saved documentation means a feature is implemented without corresponding code, scene content and verification.
