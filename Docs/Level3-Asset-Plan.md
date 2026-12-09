# Level 3 asset reuse and missing-object references

Reviewed 2026-12-09 against the approved ten-task Hard route in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). This is an asset audit and reference delivery, not a Level 3 implementation report.

The owner subsequently approved implementation on 2026-12-09. The new 3D models and Hard scene are now built locally; [Level3-Progress.md](Level3-Progress.md) records installed content and verification. The audit and implementation contract below describe the preparation baseline.

## Reusable objects

The existing game uses assembled 3D scene meshes and procedural builders, rather than a separate imported FBX/prefab library. Reuse those actual mesh assemblies and materials. New journal content, quest IDs, destination tags and placements do not require new image families.

| Level 3 object | Existing source | Required adaptation |
| --- | --- | --- |
| Room 101 starting chair, desk and wrist ties | GameplayProps.Opening in Assets/Game/Editor/LevelOneProps.cs | Retain corrected ground-floor opening; use Level 3 restraint and exit events |
| Four destination-labelled keys | GameplayProps.Key | Room 101, second-floor access from Admission, Dean's Office from Room 301, Room 304 from Library; use distinct l3 IDs |
| Notes, records and scrolls | GameplayProps.Note | Opening note, Guidance note, High Sage vault instructions, laboratory record, AVR 1 note, Room 304 exit scroll, Dean's colour record, Registrar directions; add supporting room leads |
| Office safe body and hinged door | LevelTwoInstaller.BuildVault in Assets/Game/Editor/LevelTwoProps.cs | Reuse geometry in Administration; parameterize Finance-specific names, l2 IDs, code and scroll contents; place rope and hook inside and gate both pickups until opened |
| Numeric keypads | LevelTwoInstaller.BuildKeypad and CodeLockInteractable | Administration vault 3068; ground side exit 5284; no printed solutions on prop surfaces |
| Room doors | Existing building doors and SwingDoorInteractable | Room 101 doors, Dean's Office and Room 304 receive the correct keys; audit third-floor leaves and add editable gameplay leaves if absent |
| Closets, desks and cover | Existing Room 201/HRM assemblies and HidingSpot | Reuse on permitted floors; author third-floor hiding points with safe entry/exit and real sight blocking |
| Flashlight, batteries, bandages, medicine, emergency kit and coins | Existing collectible meshes and materials | Level 3 placements and stable IDs; deliberate useful coverage in every accessible room |
| Glass barriers, edge strips and reason labels | Existing level scope panels/materials and floor access interaction | Second floor key gate; third floor tool gate; underground and gym remain locked throughout Hard |
| Patrol character geometry | Existing temporary 3D humanoid and patrol components | Four patrols with harder behavior tuning and navigation over three floors; final owner-supplied character art remains pending |
| Walls, floors, stairs and existing room furniture | Current edited building | Preserve architecture and proportions; add gameplay props within it |

The office safe already exists as a working 3D mesh in Medium; a second safe design/reference is unnecessary. Builder reuse still requires code adaptation and scene placement, rather than calling its current Finance-specific implementation unchanged.

## Missing model families

No reusable gameplay rope, grappling-hook or stair-anchor assembly was found in the current game asset files, scene object names or prop builders. Decorative light-rope comments in the street-front builder are not a usable rope pickup or tool system.

| Missing model | Gameplay purpose | Generated reference |
| --- | --- | --- |
| Coiled rope pickup | Retrieved from Administration's vault; one of two required third-floor tools | [rope-reference-v1.png](Media/Level3References/rope-reference-v1.png) |
| Four-prong grappling hook pickup | Retrieved from the same vault; required with the rope | [grappling-hook-reference-v1.png](Media/Level3References/grappling-hook-reference-v1.png) |
| Stair-anchor assembly and installed rope state | Gives the tool installation a visible target and persistent physical feedback | [stair-anchor-reference-v1.png](Media/Level3References/stair-anchor-reference-v1.png) |

Generated with the built-in image generation tool. Exact prompts are saved beside each image as .prompt.txt files. The sheets provide consistent multi-view modeling guidance. These PNGs are reference artwork, not 3D meshes, texture atlases, colliders or implemented interactions. Their fine wear/fiber detail may be simplified to match the existing game's mesh budget.

The rope and hook are inventory tools. The anchor is a world interactable, not a third collectible. Final assembly must visibly account for both required tools; the anchor reference shows the component and a rope-secured state, not every detail of the combined hook-and-rope setup. Fit actual scale and mounting position after inspecting the existing stair approach.

## Implementation still required

- Create editable volumetric rope, hook, anchor and installed rope geometry; do not display reference sheets as in-game pickups.
- Add an E installation interaction that requires both tools, persists anchor_secured and opens all equivalent third-floor barriers together. Keep repeated use safe and preserve the visible secured setup on Continue.
- Keep existing stair geometry and collision intact. No rebuilding the structure, cutting stairs or introducing a teleport is authorized by this reference task.
- Author the Hard scene, ten objectives, exact evidence text, room coverage, door links, third-floor navigation and four patrols.
- Verify pickup reach/visibility, vault reveal and restore, tool-gate alternate routes, physical stair travel, safe hiding, full objective flow, independent saves, Level 4 unlock and Levels 1-2 regressions.

The initial reference audit added only documentation and images. Subsequent approved implementation is recorded separately in Level3-Progress.md. No commit or push was requested.

