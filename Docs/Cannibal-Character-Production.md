# Cannibal character production

Prepared 2026-12-09 for the owner's request to reproduce four supplied character designs as animated 3D game characters. The source images establish appearance. Walking, running, head movement and expressions will be authored interpretations unless a motion reference is supplied.

Current approved direction: reuse the existing Hospitality Management chef zombie model for every cannibal throughout the building. That rigged draft and its five animations are assigned to 16 cannibals across Levels 1–5, at counts 1/2/3/4/6. Their routes cover the unlocked stair connections and stop at locked transparent barriers. Character-specific work on the blazer woman, yellow-scarf woman and man with glasses is stopped. A blazer look-development draft remains in the project from earlier work, but it is not part of the approved gameplay roster. Four original appearance sheets remain available if the owner resumes character-specific modeling later. No paid generation or rigging was submitted; the owner has no generation-credit budget. See [Chef-Character-Progress.md](Chef-Character-Progress.md) for model details and [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md) for level routes.

## Free local production option

Use Blender for local modeling, clothing, rigging and animation, with an optional MakeHuman core body as the anatomical starting point. Blender is free for commercial use; MakeHuman core graphics assets and exported models use CC0. Check the individual license of any additional community asset before incorporating it. Sources: [Blender](https://www.blender.org/about/) and [MakeHuman](https://www.makehumancommunity.org/about/license.html).

Recreate the chef first from the saved front/side/rear reference, then inspect an actual Unity model and its walk/run cycles before extending the method to the other three characters. Model the clothing, hair and accessories around an anatomical body; add a skeleton and appropriate facial controls. Import FBX with textures and animation into the existing Unity project. Local scripts can assist modeling and animation. Photorealistic facial likeness, clean topology and natural motion require iterative art review; reference images alone do not guarantee those results.

This route has no generation-credit cost. Portable Blender 4.5.9 is now available in the workspace; its official download checksum was verified. A local chef draft and Unity animation preview are saved and checked. Built-in image generation can assist 2D textures or concept references, but does not output a rigged game character. The following fal workflow is retained as a previous option and is inactive under the owner's zero-credit budget.

## Character anchors

| Character | Original appearance to preserve | Source |
| --- | --- | --- |
| Chef | Female face and build, dark bun, tall black chef hat with red trim, black double-breasted jacket, light buttons, red sash, bloodstained pale apron, black trousers and work shoes | [Chef turnaround](Media/CannibalReferences/chef-turnaround.png) |
| Blazer | Female face and build, straight long brown hair, torn dark blazer and skirt, white blouse, red neck detail, lanyard and ID, black heels, existing blood/dirt patterns | [Blazer turnaround](Media/CannibalReferences/blazer-turnaround.png) |
| Yellow scarf | Female face and build, long wavy black hair, white short-sleeved blouse, yellow scarf and trim, grey skirt with slit, belt, lanyard/ID, watch, earrings and black pumps | [Yellow scarf turnaround](Media/CannibalReferences/yellow-scarf-turnaround.png) |
| Glasses | Male face and slim build, short black hair, glasses, grey shirt, dark rolled cuffs, breast pocket, lanyard/ID, belt, black trousers/shoes and existing blood marks | [Glasses turnaround](Media/CannibalReferences/glasses-turnaround.png) |

[The reference manifest](Media/CannibalReferences/reference-manifest.json) records exact source filenames, copied-file hashes, reusable identity descriptions and output status. These are the original user-supplied designs, not generated or approved output meshes. Keep source sheets separate from generated drafts and rejected outputs.

## Mesh and rig workflow

1. Prepare one subject per conditioning view. Each supplied sheet depicts the same character four times; do not treat it as four people in one model. Keep front, side, rear and three-quarter views consistently aligned. Retain the unchanged original files.
2. Generate the chef first and inspect the actual mesh from all sides before dependent rigging or the remaining character work. Check face, hair, hat, uniform, apron, proportions and separate limbs. A thumbnail or model caption alone cannot establish likeness or topology quality.
3. Two live-schema candidates were reviewed: `fal-ai/hunyuan-3d/v3.1/pro/image-to-3d` supports separate front/side/rear inputs and PBR materials; `fal-ai/hyper3d/rodin/v2.5` supports up to five references, a prompt, a riggable T/A pose, PBR textures and quad mesh options. Re-run task recommendation with the actual prepared views after credits become available; choose from verified capability, not catalog position or an assumed price.
4. Inspect geometry before rigging: separated fingers/limbs, workable shoulders/elbows/knees, no duplicated bodies, no floor/background shell, retained costume details, sensible materials and a usable silhouette from the rear and side. Preserve source designs through any repair. Stop dependent work if likeness or anatomy remains uncertain.
5. Rig a usable GLB with `fal-ai/meshy/rigging` or its verified multi-animation endpoint. The live schema supports humanoid body rigging, optional fingers and GLB/FBX output, with basic walking/running outputs. Facial blend shapes are not promised by that schema; jaw, eyelid, eye and expression controls require separate inspection and creation as needed.
6. Import the rigged FBX and textures into a staged Unity character folder. Configure the Avatar, scale and materials; inspect deformation and animation before replacing a saved patrol's visual model. Preserve the patrol root, navigation, perception, route bindings, collision and existing enemy counts.

## Animation requirements

| Motion | Required behavior and review |
| --- | --- |
| Idle | Breathing, subtle weight shifts, stable feet, small head/eye movement and natural hand posture. Avoid repeating large identical twitches. |
| Walk | Coordinated hips, spine, shoulders, opposing arm/leg motion, bent knees, heel/toe contact and speed matched to traveled distance. Respect each costume's silhouette. |
| Run | Forward lean, faster stride and arm action, stable head motion and smooth acceleration/deceleration. Navigation drives translation; animation must not add a second movement source. |
| Turns and search | Anticipating head/upper-body turns, bounded gaze, smooth body follow and planted-foot turns. Look targets must come from legitimate AI perception/last-known locations. |
| Attack | Anticipation, reaching or striking motion, torso rotation and recovery. Match the damage event to the action once attack timing is implemented; cover must still block damage. |
| Facial motion | Eye direction, blinking, jaw motion and expressions appropriate to idle, alert and attack. Confirm usable geometry/controls; a textured face alone does not provide facial animation. |
| Secondary motion | Conservative hair, apron, skirt and lanyard motion with body collision and stable pause behavior. Check clipping at the thighs, hands, chest and hat. |

Use separate bones for hips/spine/chest/neck/head, upper/lower arms, hands/fingers, upper/lower legs, feet and toes where supported. Avoid having the old procedural gait and a new Animator both write the same joints. Include smooth transitions and consistent pause/Continue behavior.

## Unity acceptance

Review front/side/rear likeness in neutral lighting, close facial views, skinning at major joints, walking/running/turning clips, foot sliding, clothing intersections, and head/face control. Record what passes, fails or remains unverified. Check memory/material cost and an appropriate LOD before using several detailed characters together.

Replace visual children of existing enemies only after those checks. The approved patrol counts are 1/2/3/4/6; see [Cannibal-Stair-Patrol-Plan.md](Cannibal-Stair-Patrol-Plan.md). Character appearance work does not complete the pending Phase 3 hiding, search, attack and full-route milestones in [the gameplay audit](Gameplay-Gap-Audit.md).

## Pricing and recovery

Read-only live pricing returned base rates of USD 0.02 per billing unit for Hunyuan Pro, USD 0.40 per generation for Rodin, and USD 0.80 per generation for either reviewed Meshy rigging endpoint. These rates do not establish the final cost of quality options, extra animations or the complete four-character workflow. Rodin's exact-input estimate returned `pricing_not_configured`; a total remains unknown and must not be invented.

No credits were purchased and no paid generation was submitted. The chef upload receipt is retained outside the repository in `C:/Users/Manuel/Documents/Codex/NoWayOut-CharacterWork-2026-12-09/source-upload.json`; do not publish private account receipts. The owner now requires a free solution. Resume this paid workflow only if the owner explicitly changes that budget instruction; retain original jobs/receipts and never duplicate an accepted submission.

