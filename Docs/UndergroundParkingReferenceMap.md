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
- The stair descends beside the right wall of the Admission stair bay. The opening spans `x=5.84–9.24`, `z=30.82–33.68`. Enter from the ground hallway near `x=9.4, z=33.06`, turn on the intermediate landing, and follow the return flight into the garage near `z=31.49`.
- The first descending flight reuses the existing Admission flight geometry, treads, nosings, soffit, glass, handrail and walkable collider at full size. The return flight keeps the 1.20 m width and matching tread and rail details. It uses five risers to meet the existing garage floor at `y=-2.85`.
- The tiled Room 102 floor, courtyard substrate and garage roof have matching openings in both their visible surfaces and collision. The crossing beam is fitted around the opening. A flush tiled threshold, enclosing walls and glass edge guards protect the route through the cut.

## Editing workflow

Open `Assets/Game/Scenes/Foundation.unity` and find `ReferenceVideo_BasementParking` in the hierarchy. Use **No Way Out → Refit Underground Stairwell** to regenerate the stair and slab cuts from `UndergroundParkingStairwell.cs`. **No Way Out → Update Underground Parking Only** regenerates the garage as well. Save custom stair or garage edits before regenerating the corresponding group.

The placement and depth are estimates because the clip provides no measured survey or complete plan for the basement. The video supports the architectural components and approximate arrangement, not exact structural dimensions or a full inventory of vehicles.
