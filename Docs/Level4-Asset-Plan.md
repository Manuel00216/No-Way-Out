# Level 4 Extreme asset reuse and missing-object references

Initial asset review on 2026-12-09 against the approved twelve-task route in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). The owner requested reuse of existing objects and generation of missing designs, then approved implementation. **The Extreme scene, new 3D objects and gameplay are now implemented locally with automated checks passed; see [Level4-Progress.md](Level4-Progress.md).** The inventory and requirements below retain the preparation audit and design decisions; manual playtesting and final art remain pending.

## Reuse inventory

Existing game objects are assembled 3D scene meshes and procedural builders, not a separate imported FBX/prefab library. Reuse those volumes, materials and working interactions. New key tags, clue titles and quest IDs do not require additional image families.

| Level 4 need | Existing source | Adaptation |
| --- | --- | --- |
| Room 101 chair, desk and wrist ties | GameplayProps.Opening; current corrected opening | Keep contextual E release, accessible starting key and fresh ground-floor spawn |
| Six labelled keys | GameplayProps.Key | Room 101; Dean's Office from rear Room 102; second-floor access from Dean's Office; third-floor access from Room 208; Stock Room from Administration; underground access from Stock Room |
| Notes, records and scrolls | GameplayProps.Note and journal | Guidance, Library route note, Room 301 parking directions, underground vault scroll, Library station order, Registrar maintenance directions, Room 303 exit scroll, Library priorities and Computer Lab 1 priorities; distinct readable titles |
| Finance office vault | Working Level 2 safe body, hinged door and keypad; Level 3 reuse pattern | Return it to Finance; use 6382 and reveal the crowbar; do not retain Hard's Administration tool-vault content |
| Exit keypad and door | Raised numeric keypad, CodeLockInteractable and swinging-door patterns | Underground exit uses 9164; completion requires cleared boards, all evidence and physical crossing |
| Classroom and office doors | Existing building leaves and SwingDoorInteractable | Room 101, Dean's Office and Stock Room receive correct keys. Room 303 uses boards rather than an invented extra classroom key |
| Hiding furniture and ordinary cover | Existing closets/desks and HidingSpotInteractable | Reuse on allowed floors and fit underground cover to existing parking spaces; verify safe exits |
| Supplies and rewards | Existing flashlight, batteries, bandages, medicine, emergency kit and coins | Level-specific placements/IDs and useful coverage in every accessible room and parking search zone |
| Transparent access panels | Existing glass, edge strips, reason labels, second/third-floor panels and both corrected gym barriers | Second, third and underground gates require their current-run keys. Both gym approaches remain blocked throughout Extreme |
| Temporary enemy model and patrol systems | Existing humanoid geometry, perception, footsteps, chase, hiding and damage | Five patrols with navigation over four permitted floors; final character art remains a separate pending delivery |
| Building and parking structure | Existing walls, floors, stairs, ramp, rooms, supports and parking perimeter | Preserve structure; place gameplay props and completion zones inside audited spaces |

Current materials suitable for reuse include Level1_Metal, Level1_Wood, WornDeskWood, Level1_Dark, Level1_Red and Level2_VaultPaint. Existing hinge/keypad geometry and hardware can contribute to new assemblies without duplicating complete model designs.

## Missing object families

Search of Assets/Game's mesh/material inventory, current scenes and prop builders found no reusable crowbar, removable nailed-plank obstruction, or searchable parking chest. A photocopy-shop sign board is an unrelated exterior sign; code variables called container are transform parents, not a storage-container model.

| New object family | Required use | Generated reference |
| --- | --- | --- |
| Compact steel crowbar | Collect from Finance's vault; reuse at both board obstructions | [crowbar-reference-v1.png](Media/Level4References/crowbar-reference-v1.png) |
| Removable timber board set | Separate fitted instances across Room 303 and the underground exit | [removable-boards-reference-v1.png](Media/Level4References/removable-boards-reference-v1.png) |
| Searchable parking container | Covered parking clue location, before the player can obtain the crowbar | [parking-container-reference-v1.png](Media/Level4References/parking-container-reference-v1.png) |

Generated with the built-in image generation tool. Exact prompts are saved next to each PNG as .prompt.txt files. The images are multi-view modeling references, not imported meshes, colliders, finished textures or implemented gameplay. Fine wear and grain can be simplified to match existing game geometry. The generic door silhouette in the board sheet provides context; implementation uses the existing game door and frame. Container annotations are modeling notes, not in-game text.

The crowbar should fit inside the existing vault's usable interior. Model it as actual 3D geometry with a curved fork, shaft and flattened pry end. Reuse steel/red materials rather than generating another complete safe or tool collection.

The board set is one model family placed twice. Give each plank visible thickness, separate editable geometry and nail details. Fit plank length to each existing opening rather than resizing the building or doors.

The parking container is an ordinary hand-opened storage chest: no added lock, code, padlock, chains or crowbar requirement. Its hollow body, separate lid, hinges and clue must remain visible 3D parts. The approved underground scroll is needed to find the crowbar later, so requiring that tool to search this container would create a dependency cycle.

## Interaction and persistence requirements for implementation

- Crowbar: stable l4.crowbar quest item, easy pickup target, line-of-sight enforcement, clear display name and reusable ownership. Neither obstruction consumes it.
- Room 303 boards: one obstruction event, l4.room303_boards_removed, governs all boards/nails, the blocking collider and navigation obstacle for this opening. Removing boards permits normal door entry. The task also requires collecting the exit scroll.
- Underground exit boards: separate l4.underground_exit_boards_removed event with the same removal behavior. Clearing Room 303 never clears the exit automatically.
- Removal checks the crowbar, gives readable missing-tool feedback, persists per run and safely ignores repeated use. Cleared geometry, collision and navigation must remain cleared on Continue.
- Parking container: E opens/searches an unlocked lid and exposes the vault scroll. Existing SwingDoorInteractable rotates about Y, so a top-hinged lid requires an appropriate lid-axis interaction/adaptation. Do not pretend the current room-door configuration already implements this.
- Persist container opened/search state and the claimed scroll separately. Restore must not duplicate a collected clue when exposing an already opened container.
- Vault: 6382, from parking station A=6/B=3/C=8/D=2 plus Library A/B/C/D order. Save the open state and collected crowbar consistently.
- Exit: 9164, from Library priorities 1=9/3=6 and laboratory priorities 2=1/4=4. The underground keypad must not complete the route before physical crossing.
- Keep Library's route directions, vault ordering and evacuation-priority records distinct in their prop names and journal entries.
- Author all Level 4 IDs and locks separately. Third-floor access uses Room 208's key; Hard's rope/hook gate and Library Room 304 key are not required in Extreme. Dean's key belongs in rear Room 102, not Room 301.
- Ground, second and third-floor progress, underground access and both gym barriers must follow the current run, even on a profile that has unlocked Level 5. The old ground side exit must not finish Extreme.

## Scope and next implementation work

Level 4 requires a separate Extreme scene, twelve objective dependencies, a four-floor navigation bake, five patrols, new 3D meshes/interactions, underground clue/exit placements and separate run saves. Room and parking-zone coverage follows Level-Room-Item-Plan.md. Do not build the gym objectives or Nightmare's timed puzzle during this milestone.

Audit real underground floor height, headroom, ramp/stair approach, safe container search space and the exit before placement. Verify walking in both directions, accessible pickup views, door/board collision, cleared-obstruction navigation, all key gates and alternate routes, save/continue, Level 5 unlock and Levels 1-3 regressions.

This preparation adds documentation and reference PNGs only. No game scene, building structure, live Unity state, player save or progression was changed. No commit or push was requested.

