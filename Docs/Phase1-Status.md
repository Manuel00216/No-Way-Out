# Phase 1 status

The foundation is an editable prototype, not the final school replica or finished game. The latest scene includes the corrected ground-floor plan, updated exterior/courtyard, editable second- and third-floor structures, and stair connections. Exact building measurements and some floor details remain estimates pending full reference review.

## Implemented

- Unity 6000.3.23f1, URP 17.3, Cinemachine 3.1.8 and Input System.
- Ground-floor room/corridor polygons traced from the supplied plan, shared walls with individually positioned openings, and provisional exterior massing.
- Computer Lab 1 representative objects based on the full video frame review, updated to perimeter seating with a clear middle as requested.
- Computer Lab 2 occupies the space labeled 103 on the printed plan.
- First-person movement, sprint, flashlight, pause and resume.
- Overcast sky, fog, palette, fluorescent fixtures and optional post-processing.
- Low and Standard graphics presets; Low is the current default.
- Animated horror main menu, with English and Tagalog language choices saved between launches.
- Public GitHub repository, Unity ignore rules, LFS patterns, architecture and reference notes.

## Checks performed

- Script compilation completed with no compilation failure.
- The Editor entered Play Mode and advanced frames.
- Runtime CharacterController traversal moved down the hallway, stayed grounded and stopped at a wall.
- Pause and resume changed time scale and cursor mode correctly.
- Final sampled Unity console ground truth: zero errors and zero warnings.
- Entrance, lab and exterior captures were visually inspected.
- Automated keyboard/mouse input verification was inconclusive because the Editor lost application focus. No claim is made that those automated checks passed; the input mappings remain available for manual review.

## Performance diagnosis

Earlier measurements below were taken while Unity used **Microsoft Basic Render Driver** instead of the AMD Radeon GPU, with Windows reporting **Code 31** for that adapter. The driver issue has since been repaired. Treat the measurements as historical software-renderer results, not current hardware performance.

Short Editor profiler samples, all on the software renderer:

| Configuration | Median frame time | Approximate FPS |
| --- | ---: | ---: |
| Initial PC renderer, 2560 x 1440 preview | 1018 ms | 1 |
| Low rendering settings, original preview size | 141 ms | 7 |
| Low final preset, 1280 x 720 preview | 76.5 ms | 13 |

These are short development measurements, not a minimum specification or a guaranteed frame rate. They show improvement but do not meet the 60 FPS target. The final preset retains two pixel lights per object so the flashlight can illuminate surfaces; an experimental vertex-light version was quicker but was not kept as the default.

Low uses Forward rendering, 50% render scale, no SSAO renderer feature, no HDR, no real-time shadows, no camera depth/opaque texture, and no post-processing. Standard keeps the original visual effects available. No display driver, system security setting or Windows restart was changed.

Microsoft's [Device Manager error reference](https://support.microsoft.com/en-gb/windows/hardware/drivers/error-codes-in-device-manager-in-windows?nochrome=true) describes Code 31 as a driver loading problem. Microsoft's [DXGI documentation](https://learn.microsoft.com/en-us/windows/desktop/direct3ddxgi/d3d10-graphics-programming-guide-dxgi) explains the Basic Render Driver fallback when a display driver is not functioning.

Recheck frame rate with the repaired driver and adjust the graphics preset if the game still feels slow. Hardware frame-rate acceptance remains pending.

## Current implementation handoff

- Main editable level: `Assets/Game/Scenes/Foundation.unity`. The menu entry scene is `Assets/Game/Scenes/MainMenu.unity`.
- Ground-floor room and hallway geometry is traced from the evacuation plan; the colored hallways and Computer Lab 2 / Room 103 placement were corrected from user references.
- The main exterior includes a courtyard approach, parked vehicles, nearby shopfronts, facade details, and best-effort upper-floor blockouts based on the provided video. Measurements and obscured details remain estimates.
- The second-floor blockout contains plan-based room partitions. The third-floor blockout includes an open court and court markings. The admission winder staircase and the stair connecting the janitorial area toward the court are editable grouped structures; verify their walk paths manually in Unity before extending gameplay.
- High Sage Lab and Room 203 have doorway cuts in the long threshold stripe and curved facade respectively. Their generated cut meshes live in `Assets/Game/Meshes` and are referenced by the Foundation scene.
- Foundation builder code is split across partials in `Assets/Game/Editor` (`BuildFoundation.cs`, `UpperSchoolFloors.cs`, `StreetFront.cs`, `CourtyardParking.cs`, `RoundedTowerBands.cs`, and `RegistrarConcreteWall.cs`). The current Foundation scene is the source of truth for hand adjustments. `Build Phase 1 Foundation` creates a fresh scene and discards scene-only edits. `Update Exterior Building` recreates the full `Exterior_MainBuilding` hierarchy; save and back up first, and expect custom children under that root to be regenerated.
- Unity version: 6000.3.23f1. Keep each Unity asset's `.meta` file with it. Commit project assets, scenes, docs and settings; do not commit `Library`, auto-recovery files or temporary screenshots/backup scenes in `work/`.

## Remaining before Phase 2

Confirm second- and third-floor geometry against the floor plans, check the staircase routes and collisions in Play Mode, and gather the final pickup/objective sequence and CCTV room assignments. Do not treat the current building blockout as a surveyed replica. Once the small ground-floor escape loop is scoped, implement Phase 2 interactions: raycast interaction, pickup/inventory IDs, doors, rope objective and designated hiding spots.

## Phase 2

Next game work after the current blockout review: object interaction, pickups/keys, locked doors, rope escape and designated hiding spots. Enemy AI and functional CCTV follow in their own phases. Final objective ordering, CCTV station assignments, and measurement verification remain pending.

