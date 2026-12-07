# Underground parking reference and scene map

Reference: `HALLWAY_REGISTRAR_AND_UNDERGROUND_PARKING.MOV` in the client's [Drive link](https://drive.google.com/file/d/1UgJY7Hf76rmztQrpFDE_DcePCSvM2rEm/view?usp=sharing). The reference is a moving, unmeasured video, so dimensions below are visual estimates in the project's existing metre scale.

## Observed in the video

- 0:12–0:20: white hallway with a blue lower wall band, chairs and a metal gate at the descent.
- 0:20–0:40: compact descending stairwell, white concrete walls, gray steps and metal handrails. A landing turns the stair before it reaches parking level.
- 0:42–1:18: a low covered garage with white square columns and beams, exposed ceiling services, fluorescent lamps, motorcycles along the sides, at least one parked car, and a barred storage area farther inside.
- 1:22–1:35: the vehicle ramp rises from the garage between blue retaining walls; yellow edge lines, a striped side wall and a threshold drain are visible.

## Audit before this update

- The vehicle ramp was already modeled at `x=0.305–4.055`, `z=18.4–25.45`, descending from approximately `y=0` to `y=-2.85`.
- The garage only had a `3.75 m × 5.05 m` covered floor from `z=25.45–30.5`, a right wall, two motorcycles and a solid wall at `z=30.5`. That wall made the rest of the basement inaccessible.
- The ramp, gate, drain and warning markings were already present. The existing Admission Office staircase is separately grouped under `SchoolEnvironment/Admission_WinderStaircase` and is left untouched.

## Implemented layout

- `SchoolEnvironment/Exterior_MainBuilding/Courtyard_UndergroundParking/ReferenceVideo_BasementParking` is an editable scene hierarchy. Its floor spans approximately `x=0.305–16.2`, `z=25.45–43.7`, at `y=-2.85`.
- The original ramp and its exterior details remain. The narrow garage floor, right wall and end blocker are disabled; the larger garage adds columns, beams, services, lights, side parked motorcycles, a car and a rear grille.
- The ground-to-basement stair is inside the open right side of the existing Admission stair bay, as shown in the client's screenshot. Its opening is approximately `x=5.85–9.18`, `z=31.04–33.60`. Two straight flights and a 180-degree landing descend beside and below the intact upward stair. The player enters near `x=9.1, z=31.73` and exits directly into the basement near `x=9.0, z=32.94`.
- The stair uses concrete structure, the Admission stair's charcoal tread finish, clear guard glass, and brushed stainless handrail material. The below-floor enclosure continues the white walls and blue skirting of the existing bay.
- The Room 102 floor mesh and garage roof each have a matching opening for the descent. The original Room 102 floor is retained disabled, with a fitted replacement mesh. The courtyard paving is intact; other floors and their stairs are not rebuilt by this update.

## Editing workflow

Open `Assets/Game/Scenes/Foundation.unity` and expand the `ReferenceVideo_BasementParking` group to edit positions and proportions. The source builder is `Assets/Game/Editor/UndergroundParkingReconstruction.cs`; menu **No Way Out → Update Underground Parking Only** reapplies it to the current scene. Reapplying replaces the generated basement group, so manually moved children in that group should be documented in source first.

The placement and depth are estimates because the clip provides no measured survey or complete plan for the basement. The video supports the architectural components and approximate arrangement, not exact structural dimensions or a full inventory of vehicles.
