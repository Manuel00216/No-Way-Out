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
- **Voices:** speech lines made with the text-to-speech voices built into Windows (Microsoft George for the male character, Microsoft Zira for the female characters), then processed locally. The opening video's narrator (`Resources/Story`, English and Tagalog) was made by the team with TTSMaker (ttsmaker.com) and cut into one file per shot. The wake-up thought, male and female, was also made with TTSMaker. The video's music is `simplesound-horror-trailer-443327`, downloaded by the team and extended by overlapping it with itself. The player's running steps are `freesound_community-running-sounds-6003`, downloaded by the team and cut into a loop. The video's wind, crow, whisper and laugh are by Dragon Studio, downloaded by the team (`dragon-studio-creepy-wind-410541`, `-creepy-crow-caw-322991`, `-creepy-ghost-whisper-410564`, `-creepy-laugh-2-401714`). The whisper over the title is `dragon-studio-i-see-you-creepy-ghost-whisper-401711`. Female growls were synthesized by project scripts. Male growls, and the chase screams were cut from sound effects by Dragon Studio, downloaded by the team (`dragon-studio-zombie-sound-357975`, `-zombie-dying-sound-357974`, `-female-zombie-screams-324744`, `-zombie-scream-324752`). The game over sound is `soulprodmusic-astral-creepy-dark-logo-254198`, downloaded by the team.

## Safety lessons

The lessons and quiz questions are written in our own words, based on search summaries of these pages. Ask a teacher to check them.

- Hiding from danger: <https://www.ready.gov/sites/default/files/2020-03/active-shooter_information-sheet.pdf>, <https://www.cisa.gov/sites/default/files/publications/CISA-Active-Shooter-Pocket-Card-052022-508.pdf>
- First aid for wounds: <https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external>, <https://www.sja.org.uk/first-aid-advice/severe-bleeding/>, <https://who.int/news-room/fact-sheets/detail/animal-bites>
- Emergency go bag: <https://mb.com.ph/2024/7/11/red-cross-recommendations-must-have-essentials-for-your-emergency-go-bag>
- Knowing your way out: <https://www.osha.gov/etools/evacuation-plans-procedures/eap/elements/employees>
- The 911 number in the Philippines: <https://calabarzon.dilg.gov.ph/one-number-for-all-emergencies-unified-911-to-launch-nationwide/>

## Playable students and Ferdie

- **Movements:** the team's Mixamo walk, female walk and run animations. The game shapes the students over that skeleton. These files are not in the repository, because Mixamo files may not be shared on their own: put `MaleWalk.fbx`, `FemaleWalk.fbx` and `Run.fbx` in `Assets/Game/Resources/Body`.
- **Faces and likenesses:** face pictures cut from the team's own photos, and 3D likenesses the team generated from them with the TRELLIS space on Hugging Face, with the real faces fitted on. Ferdie's ID card and security camera picture are made from the same kind of photo. None of these are in the repository: copy `Assets/Game/Resources/Portraits` between team computers by hand.
- **Ferdie's map and star:** drawn by project scripts (`Assets/Game/Resources/Friend`).
- **Gym rescue voices:** what Ferdie and the player say in Level 5, in English and Tagalog, made by the team with TTSMaker (ttsmaker.com) and cut into one file per line. They are not in the repository: copy the `ferdie_*` and `you_*` files in `Assets/Game/Resources/Friend` between team computers by hand. Without them the lines still show as captions.
- **Car ending voices:** zombie moan, dying groan and screams by dragon-studio (Pixabay Content License).
- **Car ending:** the music is `yevhenastafiev-horror-horror-music-647840` and the horn is cut from `freesound_community-car-horn-6408`, both downloaded by the team from Pixabay. The car, its engine, crash, door and spark sounds are built by project code.
