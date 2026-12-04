# Phase 1 status

The foundation is implemented and the ground-floor layout has been corrected from the user's marked plan. Smooth play on this machine is still blocked by a graphics-driver problem. This phase is an editable prototype, not the final school replica or finished game.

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

## Phase 2

Next game work: object interaction, pickups/keys, locked doors, rope escape and designated hiding spots. Enemy AI and functional CCTV follow in their own phases. Final objectives, exact measurements, CCTV lab assignments and upper-floor plans remain pending.
