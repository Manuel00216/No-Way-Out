# NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED

A first-person, single-player desktop survival horror prototype set in a fictional horror version of STI College Baliuag. The game title is **NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED**.

## Current Phase 2 handoff

Read the [approved Phase 2 implementation specification](Docs/Phase2-Implementation-Spec.md) before continuing gameplay work. Implement and verify Level 1 first, then Levels 2-5 in order. It defines the approved objectives, room and item dependencies, area gates, puzzle answers, recovery rules, and acceptance checks.

The [Phase 2 progress report](Docs/Phase2-Progress.md) records actual local implementation and remaining work. The [room coverage plan](Docs/Level-Room-Item-Plan.md) assigns a gameplay purpose to each accessible room, underground area, and gym. The Phase 1 scope below is a historical foundation snapshot.

## Open the project

1. Install **Unity 6000.3.23f1** in Unity Hub. All teammates should use this exact version.
2. Install Git and Git LFS, then clone this repository.
3. In Unity Hub, add the folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. Let the initial package import and compilation finish.
5. Press Play. The game starts at the main menu whichever scene is open (**No Way Out > Play Starts at Main Menu** turns this off; **No Way Out > Play Open Scene** plays the scene being edited). Choose **New Game** to start Easy in Room 101; **Continue** resumes the current saved level. Complete Easy to earn **Level Select > Level 2 Medium**, complete Medium to earn **Level 3 Hard**, complete Hard to earn **Level 4 Extreme**, then complete Extreme to earn **Level 5 Nightmare**.

Controls: **WASD** move, **mouse** look, **left Shift** sprint, **E** interact, **J** clue journal, **left/right arrows** journal pages, **F** flashlight, **H** heal, **Escape** pause/resume, **Enter** resume. Losing application focus pauses exploration. At capture or completion, Enter restarts the current level and M opens the menu.

All five routes are implemented locally with automated checks passed. Shared 3D pickup, keypad, flashlight/supply, hiding and enemy-gait motion now covers Levels 1-4 too; Hard animates rope/hook deployment and Extreme animates crowbar use/falling boards. Nightmare adds fourteen tasks over all floors and the gym, 103 volumetric pickups, cutters/chains/switches, six temporary patrols, a 60-second checkpoint puzzle and final underground pursuit. Architecture, objective content and access rules are preserved. See [shared animation progress](Docs/Shared-Animation-Progress.md) and the [Level 5](Docs/Level5-Progress.md), [Level 4](Docs/Level4-Progress.md), [Level 3](Docs/Level3-Progress.md) and [Level 2](Docs/Level2-Progress.md) reports. Stop Play Mode before using the No Way Out > Level 1/2/3/4/5 development play commands for direct testing; they retain that level's run and do not grant profile unlocks. The levels use four animated cannibals (Business Administration, IT, Tourism and Hospitality) with voices and a game over screen; saving a level scene re-applies them. Full manual keyboard/mouse walkthroughs, balancing and target-machine performance review remain pending.

Graphics defaults to **Low**: half-resolution rendering, two additional pixel lights per object, no real-time shadows, and no post-processing. Choose **No Way Out > Graphics > Standard** for the original visual effects after hardware rendering works. Use a **1280 x 720** Game view while developing on limited hardware. These are starting settings, not a performance guarantee.

## Phase 1 scope

- Editable ground-floor blockout traced from the supplied evacuation plan, including the green hallway shapes and drawn door locations.
- Playable 3D front-facade recreation based on the supplied exterior reference: the blue and gold bands, rounded glass corner, canopy, balcony rails, shutters and STI signs. Exact dimensions and unseen elevations remain estimates.
- Computer Lab 1 with perimeter desks and tucked chairs, glazing, screen, projector, fans, curtains, air conditioning and exposed beams; the middle aisle is clear.
- Computer Lab 2 in the room marked 103 on the printed plan, with perimeter workstations and a clear center.
- Overcast night sky, blue-gray fog, fluorescent pools of light, emergency accents, post-processing and flashlight.
- First-person movement with collisions and pause controls.
- Git ignore rules, LFS patterns, design notes and source repository.
- Animated horror main menu with the IM Fell English title font, an original looping horror theme, distant wolf calls, rain and lightning; the menu offers English and Tagalog, with the choice saved between launches.

This is an early spatial prototype. Building dimensions, door sizes and unseen elevations are estimates. Door positions follow the visible drawing. The second- and third-floor structures, stairs, and third-floor court are now editable blockouts in progress; they still need review against the supplied plans and footage. The door leaves are static; interaction logic belongs to Phase 2.

At the end of Phase 1 the enemy, pickups, interactions, hiding and gameplay audio did not exist yet; they were added in later phases (see the progress reports above).

![Main menu](Docs/Media/MainMenu-Preview.png)

![Main menu options in Tagalog](Docs/Media/MainMenu-Tagalog-Preview.png)

![Menu hover animation and lightning-triggered window-light flicker](Docs/Media/MainMenu-Hover-Preview.png)

![Phase 1 entrance](Docs/Media/Phase1-Entrance.png)

![Computer Lab 1 blockout](Docs/Media/Phase1-Lab.png)

![Corrected ground floor: green shows hallways in this review diagram](Docs/Media/GroundFloor-CorrectedPlan.png)

## Project structure

`Assets/Game/Scenes` — playable scene.

`Assets/Game/Scripts` — player, shared palette and HUD.

`Assets/Game/Editor` — foundation scene builder. The menu **No Way Out > Build Phase 1 Foundation** replaces the scene; save or commit edits first.

`Assets/Game/Editor/GroundFloorPlan.json` — room polygons, hallway polygons, shared walls and door openings traced in image coordinates. The builder uses this data directly. `Docs/Media/GroundFloor-CorrectedPlan.png` provides a comparison view; the green highlight is for reviewing the hallways.

`Assets/Game/Materials`, `Textures`, `Shaders`, `Settings` — visual baseline.

`Docs` — architecture, art direction, reference review, credits and phase status.

## Team workflow

Use short feature branches and small commits. Keep each Unity asset with its `.meta` file. Move assets through Unity's Project window. Coordinate scene ownership to avoid editing the same scene together; build reusable furniture as prefabs in later phases. Commit `Assets`, `Packages`, and `ProjectSettings`; generated `Library`, `Temp`, `Logs`, and local reference media stay excluded.

The game is offline and has no player account/backend requirement. Unity Cloud is not linked. The Pipeline package enables local Editor tooling; it is not a gameplay service. Package versions are recorded in `Packages/manifest.json` and `packages-lock.json`.

For current gameplay state, read [Phase 2 progress](Docs/Phase2-Progress.md) and [Level 5 progress](Docs/Level5-Progress.md). [Phase 1 status](Docs/Phase1-Status.md) records the historical building work and safe architecture workflow. The editor menu **No Way Out > Build Phase 1 Foundation** replaces the entire foundation scene; **Update Exterior Building** replaces the main exterior and its children. Back up the scene before running either builder.

See [game flow and objective plan](Docs/GameFlow-Objectives.md), [architecture and roadmap](Docs/Phase0-Architecture.md), [exterior reference map](Docs/ExteriorReferenceMap.md), [lab reference review](Docs/ComputerLab1-ReferenceReview.md), [art direction](Docs/ArtDirection.md), and [asset credits](Docs/AssetCredits.md). Original source has no open-source license selected yet.


