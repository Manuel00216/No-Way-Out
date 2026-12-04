# The Hollow Halls

A first-person, single-player desktop survival horror prototype set in a fictional horror version of STI College Baliuag.

## Open the project

1. Install **Unity 6000.3.23f1** in Unity Hub. All teammates should use this exact version.
2. Install Git and Git LFS, then clone this repository.
3. In Unity Hub, add the folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. Let the initial package import and compilation finish.
5. Open `Assets/Game/Scenes/Foundation.unity` and press Play.

Controls: **WASD** move, **mouse** look, **left Shift** sprint, **F** flashlight, **Escape** pause/resume, **Enter** resume. Losing application focus pauses exploration.

Graphics defaults to **Low**: half-resolution rendering, two additional pixel lights per object, no real-time shadows, and no post-processing. Choose **Hollow Halls > Graphics > Standard** for the original visual effects after hardware rendering works. Use a **1280 x 720** Game view while developing on limited hardware. These are starting settings, not a performance guarantee.

## Phase 1 scope

- Editable ground-floor blockout based on the supplied evacuation plan.
- Rough exterior massing inspired by the supplied school photographs, including blue/yellow accents and a curved front element.
- Reference-based Computer Lab 1 blockout, with perimeter/central desks, green chairs, glazing, screen, projector, fans, curtains, air conditioners and exposed ceiling beams.
- Overcast night sky, blue-gray fog, fluorescent pools of light, emergency accents, post-processing and flashlight.
- First-person movement with collisions and pause controls.
- Git ignore rules, LFS patterns, design notes and source repository.

This is an early spatial prototype. Building dimensions and unseen elevations are estimates. Upper floors are closed exterior massing. The second ground-floor lab is not located on the supplied diagram and is not silently assigned to an existing room.

The enemy, pickups, rope escape, functional hiding, CCTV feeds, final timer, companion rescue, audio and final art belong to the next phases. The lab computers are geometry in Phase 1. Classroom cabinets are placeholders for future interactions.

![Phase 1 entrance](Docs/Media/Phase1-Entrance.png)

![Computer Lab 1 blockout](Docs/Media/Phase1-Lab.png)

## Project structure

`Assets/Game/Scenes` — playable scene.

`Assets/Game/Scripts` — player, shared palette and HUD.

`Assets/Game/Editor` — foundation scene builder. The menu **Hollow Halls > Build Phase 1 Foundation** replaces the scene; save or commit edits first.

`Assets/Game/Materials`, `Textures`, `Shaders`, `Settings` — visual baseline.

`Docs` — architecture, art direction, reference review, credits and phase status.

## Team workflow

Use short feature branches and small commits. Keep each Unity asset with its `.meta` file. Move assets through Unity's Project window. Coordinate scene ownership to avoid editing the same scene together; build reusable furniture as prefabs in later phases. Commit `Assets`, `Packages`, and `ProjectSettings`; generated `Library`, `Temp`, `Logs`, and local reference media stay excluded.

The game is offline and has no player account/backend requirement. Unity Cloud is not linked. The Pipeline package enables local Editor tooling; it is not a gameplay service. Package versions are recorded in `Packages/manifest.json` and `packages-lock.json`.

See [architecture](Docs/Phase0-Architecture.md), [lab reference review](Docs/ComputerLab1-ReferenceReview.md), [art direction](Docs/ArtDirection.md), and [asset credits](Docs/AssetCredits.md). Original source has no open-source license selected yet.
