# Assets and references

Project geometry, materials and procedural sky are created for this prototype. Unity packages retain their respective licenses.

Level 1's collectible meshes, hiding closet, barrier panels, temporary humanoids and footsteps were procedurally assembled for this project. Generated pickup/interactable reference sheets are concept references only; they are not 3D model files. The cannibals in Levels 1–5 use the four characters described under **Cannibal cast** below. See [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md) for each level's patrol routes.

Level 2's office vault was assembled as editable mesh parts. Level 3 reuses that design and adds procedural rope, four-prong hook and stair-anchor geometry. Level 3 modeling references in `Docs/Media/Level3References/` were generated with the built-in image generation tool on 2026-12-09; their exact prompts are included beside the PNGs. These images are documentation, not imported third-party 3D models or in-game billboards.

Level 4 reuses the existing prop/material families and adds procedural volumetric crowbar meshes, removable timber planks with nail details, and a hollow parking chest with an animated hinged lid and carry handles. Level 4 modeling references in `Docs/Media/Level4References/` were generated with the built-in image generation tool on 2026-12-09, with exact prompts saved beside the PNGs. These references are documentation; the in-game objects use editable 3D geometry created for this project. No third-party model pack was added for this milestone. Temporary bright-light renders in `Docs/Media/Level4Review/` document the implemented props without changing gameplay lighting.

Level 5 reuses the existing prop designs and adds procedurally authored extruded cutter jaws, interlocking/severed chain meshes, compound cutter parts and a shared animated bell/gym-power enclosure. Its display/terminal adapts existing monitor/frame/keypad designs. Three built-in image-generation modeling references dated 2026-12-09 are retained in `Docs/Media/Level5References/`, with exact prompts; see `Docs/Level5-Asset-Plan.md` and `Docs/Level5-Progress.md`. PNGs remain documentation; the implemented objects are editable 3D geometry created for the project. No third-party model pack was added. Collection, tool, switch, obstruction, hiding and display animations are procedural prototype motion.

The Main Menu title uses **IM Fell English** by Igino Marini, distributed under the SIL Open Font License 1.1. The font file and license are included in `Assets/Game/Art/Menu/`. The looping horror theme is an original procedurally generated audio asset. The distant wolf calls use **“Wolf howls”** recorded by the U.S. Fish and Wildlife Service; the recording is public domain and is included as `Assets/Game/Audio/WolfHowls.ogg`.

The shared animation follow-up extends existing project-authored mesh motion to Levels 1-4, including temporary collection/cloth/debris copies, flashlight/supply motion, keypad caps, closet/crouch transitions, enemy limb pivots and Hard's rope/hook deployment. It reuses existing models and materials; no third-party model, animation or texture pack was added. See `Docs/Shared-Animation-Progress.md`.

User-supplied school photographs, evacuation plan and COM_LAB_1.MOV are local visual references. Raw video and photographs are not included in this repository. The 73.82-second video was visually sampled from start to finish at three-second intervals; see ComputerLab1-ReferenceReview.md. Dimensions, exact workstation count and unobserved details remain estimates.

The school name identifies the requested fictional setting. This project does not claim school endorsement. Record licensing and credits for any third-party models, audio, textures or fonts before adding them. No open-source license has been selected for original project content yet.

## Free chef character draft

The 2026-12-09 chef draft uses MakeHuman's hm08 base anatomy, default skeleton/weights and adult female macro adjustments, released as CC0 in their data-file notices. Copyright holders include Data Collection AB, Joel Palmius and Jonas Hauquier; target files retain their original notices. Required data, upstream license and hashes are in `Tools/Characters/ThirdParty/MakeHuman`. Source: https://github.com/makehumancommunity/makehuman. The reference turnaround was supplied by the project owner and is retained unchanged in `Docs/Media/CannibalReferences`.

Chef clothing/accessory/hair geometry, UV placement, baked hand pattern and animation scripts were authored locally with free Blender 4.5.9. No paid media-generation job was submitted. This draft is no longer used in the levels; it is kept with its editable source. See `Docs/Chef-Character-Progress.md`.

## Cannibal cast

The Business Administration chef, Information Technology, Tourism Management and Hospitality Management cannibals were added on 2026-12-10.

- **Reference artwork:** turnaround sheets supplied by the project owner.
- **3D shapes:** generated from that artwork with the free TRELLIS image-to-3D tool (Microsoft Research). Textures, skeletons and skin weights were produced locally with project scripts; sources are in `ArtSource/Characters`.
- **Movements:** Adobe Mixamo animations (walk, run, zombie body movement), in `Assets/Game/Characters/Cannibals/Animations`. Mixamo animations may be used inside a game, but the raw files may not be shared on their own; keep the repository private or remove them before publishing it.
- **Voices:** speech lines made with the text-to-speech voices built into Windows (Microsoft George for the male character, Microsoft Zira for the female characters), then processed locally. Growls and the game over scream were synthesized by project scripts.
