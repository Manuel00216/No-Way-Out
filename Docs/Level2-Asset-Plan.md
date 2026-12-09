# Level 2 asset reuse and reference plan

Reviewed 2026-12-09 following the owner's instruction to reuse existing objects and generate images for missing types. The approved eight-task route remains defined in Phase2-Implementation-Spec.md. This records the initial asset-preparation review. The route and 3D vault are now implemented; see [Level2-Progress.md](Level2-Progress.md).

## Reuse inventory

Existing objects are assembled 3D scene meshes and procedural definitions in `Assets/Game/Editor/LevelOneProps.cs`; they are not an imported FBX/prefab library. Reuse these forms and materials, extracting shared builders/prefabs during implementation where useful. Preserve the working Level 1 scene, movement, contextual restraint release, pickup targeting, highlighting and journal behavior.

| Level 2 need | Existing source | Level 2 changes |
| --- | --- | --- |
| Room 101, Dean's Office and second-floor keys | Key ring, bow, shaft, teeth and destination-tag geometry | Three readable destination tags and level-specific quest IDs |
| Opening note, Guidance note, vault instructions, laboratory record, Library record, exit scroll, Registrar record sheet | Thick paper, curled edge and world label model | Seven distinct documents with approved text and individual journal entries |
| Flashlight, battery, bandage, medicine, emergency kit, coins | Existing Level 1 collectible meshes and materials | Level-specific placements and stable reward IDs; tune quantities during playtesting |
| Starting chair, wrist ties and desk | Existing Room 101 opening objects | Reuse the corrected ground-floor opening and E self-release |
| Room 201 hiding closet and supporting hiding spots | Existing HRM closet model and hiding interaction | Audit Room 201 fit, entry/exit collision and sight blocking; author the upstairs encounter |
| Keyed room doors and side exit | Existing building doors and swinging-door interaction | Dean's Office and both Room 101 doors receive the correct keys; preserve building geometry |
| Vault keypad and exit keypad | Existing raised keypad geometry and CodeLockInteractable | Different labels, links, codes and contents; vault accepts a code without a physical key |
| Transparent floor barriers | Existing glass material, solid panels, edge strips and two-sided reason labels | Shared second-floor unlock state; third floor, underground and gym remain restricted |
| Three patrol characters | Existing temporary Level 1 3D humanoid | Reuse as development characters until final owner-supplied 3D art is available; Level 2 behavior and navigation still need implementation |

## Missing object reference

No usable Finance vault model or prefab was found in the current saved scene or asset library. Its earlier prototype is no longer installed. Existing keypad and lock logic can be reused, but the safe body and hinged door require a Level 2 mesh.

Generated `Media/Level2References/finance-vault-reference-v1.png` with the built-in image generation tool. The exact prompt is saved beside it as `finance-vault-reference-v1.prompt.txt`.

The reference shows one consistent worn blue-gray office safe in closed, open and front views. It includes a four-dash display, complete numeric keypad, turn handle, hinges, door bolts and interior shelf, without a keyhole or visible puzzle solution. Dimensions must be fitted to the existing Finance Office after its scene audit. The image guides modeling; it is not a 3D mesh, texture atlas, collider or implemented vault.

## Implementation constraints

- Reuse existing 3D object types before creating additional art. Different clue content and key tags do not require new model families or generated images.
- Keep all physical collectibles as editable 3D geometry. Use journal text for exact readable puzzle evidence.
- Build the missing vault as separate body, hinged door, keypad, handle and interior parts, with collision and scroll visibility linked to its lock state.
- Preserve existing walls, floors, stairs, room proportions and unrelated edits. No building changes were made during this asset review.
- The preparation step did not install objects. The subsequent Level 2 milestone installed the reused props and new vault mesh; its report records verification. No commit or push was requested.
