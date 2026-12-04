# Ground-floor corrections

The user's latest floor-plan image and written corrections take priority over the initial rectangular blockout. Room 103 on the printed diagram is Computer Laboratory 2. The green filled regions identify the hallway footprint. The labs use perimeter seating with no center workstation bank.

## Geometry

The single source is `Assets/Game/Editor/GroundFloorPlan.json`: 16 main room polygons, four hallway polygons, 59 shared wall runs and 25 openings, including the small service alcoves and exterior access. `GroundFloorBuilder.cs` generates saved, editable mesh and object assets from these coordinates. Wall runs are split around their openings; neighboring rooms do not generate a second solid wall across the same doorway.

The important corrections are the upper passage and its western leg beside Admission, the cross passage, the side stair approach, and the lower hallway widening/chamfer beside Lab 2. Lab 1's entry is now on its upper west side, not on its south wall. The right-wing rooms open near the top of their west walls; Registrar opens near its lower east corner, Guidance near its upper east corner, and Lab 2 near its lower east corner. The Kitchen door connects to College Faculty as shown. Room 101 preserves the through-route shown by the arrows.

Door gaps and swings are traced from the visible diagram. The source is a photographed evacuation plan with no dimensions, so metre scale, exact leaf widths, and heights remain estimates. Door leaves are static and open for Phase 1; opening/locking interactions remain Phase 2 work.

## Seating

Lab 1 has 11 representative perimeter workstations and Lab 2 has seven. These counts are prototype choices, not measured inventories. Chairs are tucked next to their desks, and the central walking space is clear in both labs. This follows the user's later seating instruction even where the video suggested a central bank.

## Checks

- Unity compiled the layout code without errors.
- All 25 doorway center crossings were unobstructed.
- 341 capsule-route samples across the main corridor, cross corridor, rear passage and Room 101 route had no obstructions or missing floor.
- Lab 1 had no chair seats within the tested center-aisle region; visual review confirmed both lab centers are open.
- The rebuilt scene was saved and reopened in the same Unity project.
- The tool connection closed during the editing session; the project was reopened and checks rerun. Existing graphics-driver and transient Pipeline request-disposal diagnostics are separate from the layout checks. No new layout-code compile failure was found.

Validation snippets stayed in the chat's temporary work folder and are not included in the game scripts. Local package references read for the editing workflow were Pipeline `commands/scripts.md`, `commands/scenes.md` and `commands/capture.md`.

## Review images

![Labeled layout with green hallway highlights](Media/GroundFloor-CorrectedPlan.png)

![Actual Unity top-down capture with ceilings hidden and temporary hallway highlighting](Media/GroundFloor-UnityTopDown.png)

The green in these review images is a layout highlight. The saved gameplay scene keeps its horror tile materials, lighting and Low graphics preset.

![Lab 1 with an open middle](Media/Phase1-Lab.png)

![Lab 2 in former Room 103](Media/Phase1-Lab2.png)
