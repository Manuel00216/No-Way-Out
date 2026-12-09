# Free chef character draft

Saved locally on 2026-12-09. The first chef character is now an actual rigged 3D model with five authored animations, an editable Blender workfile, FBX/GLB exports, and a textured Unity prefab and review scene. The work used free local Blender tools and CC0 anatomical data; no paid generation was submitted.

This is a free first reconstruction of the Hospitality Management reference, not an exact photographic copy. The owner approved reusing this same chef zombie across the building in place of making the other supplied character designs. All 20 existing cannibals across Levels 1–5 use the chef draft; old mannequin renderers are disabled. Character-specific modeling of the other three zombies is stopped under the current plan.

## Delivered files

| Deliverable | Location |
| --- | --- |
| Editable Blender project with packed image textures and actions | [ChefCannibal.blend](../ArtSource/Characters/Chef/ChefCannibal.blend) |
| Portable animated GLB | [ChefCannibal.glb](../ArtSource/Characters/Chef/ChefCannibal.glb) |
| Unity FBX with imported animation takes | [ChefCannibal.fbx](../Assets/Game/Characters/Chef/Models/ChefCannibal.fbx) |
| Textured, animated character prefab | [ChefCannibal.prefab](../Assets/Game/Characters/Chef/ChefCannibal.prefab) |
| Standalone Unity review scene | [ChefCharacterPreview.unity](../Assets/Game/Scenes/ChefCharacterPreview.unity) |
| Walk preview from actual Blender animation | [chef-walk.gif](Media/ChefCharacterReview/chef-walk.gif) |
| Run preview from actual Blender animation | [chef-run.gif](Media/ChefCharacterReview/chef-run.gif) |
| Unity Play Mode view | [chef-unity-runtime-idle.png](Media/ChefCharacterReview/chef-unity-runtime-idle.png) |
| Unity verification evidence | [unity-checks.txt](Media/ChefCharacterReview/unity-checks.txt) |
| Character in actual Level 1 geometry | [chef-in-level1.png](Media/ChefCharacterReview/chef-in-level1.png) |
| All-level installation and live gameplay checks | [gameplay-checks.txt](Media/ChefCharacterReview/gameplay-checks.txt) |

## Model and motion

The model includes a black chef jacket, standing collar, raised buttons/seams, red sash and bow, pleated hat with red piping, apron, trousers, leather shoe geometry, hair cap/bun, articulated hands, separate eyes and jaw controls. The source turnaround supplies projected appearance textures; the hand blood pattern is locally authored and baked into a portable texture.

The editable topology has 27,691 vertices and 27,255 polygons before export triangulation and UV splitting. The 166-bone skeleton includes body, fingers and facial controls. Geometry is combined into one skinned renderer, with separate material slots. Further LOD and material consolidation remain possible before populating a whole level.

| Clip | Duration | Current content |
| --- | --- | --- |
| Idle | 3.0 seconds, loop | Breathing, relaxed hands, small eye/jaw movement and blink channels |
| Walk | 0.8 seconds, loop | Coordinated arms and legs, knee solving, planted/swing foot phases and apron follow-through |
| Run | About 0.567 seconds, loop | Faster stride, bent elbows, forward posture and stronger body motion |
| Search | 3.0 seconds, loop | Head/neck scanning and breathing |
| Attack | 1.1 seconds | Reaching, torso movement, jaw opening and recovery |

Locomotion is in place. The character driver reads its existing parent NavMeshAgent's actual velocity; navigation continues to control translation. The existing attack damage event triggers the reaching animation, and the current lost-sight/stopped state selects search motion. Pause freezes the rig. Attack timing and cover checks still need the separate Phase 3 behavior work; this visual integration preserves existing damage timing.

## Review controls

In Unity, choose **No Way Out > Characters > Play Chef Preview**, or open the standalone review scene and press Play. Use **1–5** or the buttons for idle/walk/run/search/attack, **right mouse drag** to orbit, **wheel** to zoom and **Space** to pause the character animation.

For actual gameplay, choose **No Way Out > Characters > Play Current Level With Chef** while stopped. This reloads the saved current campaign scene and starts its normal gameplay. **Play Level 1 With Chef** opens the Easy route. **Install Chef in All Levels** repairs the visual assignment on all existing cannibals without rebuilding the building or adding enemies.

The prefab and Blender file remain editable. Source scripts and rebuild instructions are in [Tools/Characters](../Tools/Characters/README.md). The portable Blender executable is under `C:/Users/Manuel/Documents/Codex/ToolCache/Blender-4.5.9/blender-4.5.9-windows-x64/blender.exe`.

## Verification and remaining work

Blender completed the rig build, FBX/GLB export, nine posed review renders and 24 walk/run frames. Unity 6000.3.23f1 compiled the new scripts, imported all five clips and saved the prefab/controller/review scene in the isolated verification project. Each imported clip moved actual baked skin vertices. A separate real Play Mode check exercised the Animator transitions: walk/run/search/attack selected the correct active clips and changed the skin from idle; the search head rotated about 34 degrees in the sampled pose.

Delivered Unity assets match the verified copy. The selective visual installer updated all five campaign scenes and verified every existing world transform, interaction setting, collider setting, enemy configuration and navigation-agent configuration before saving. Enemy counts remain 2/3/4/5/6. All five navigation asset hashes and build settings remain unchanged. No foundation/route generator was run. The gameplay check backed up and restored its save and progression preferences.

The live Level 1 check verified the Room 101 restrained opening, both moving cannibals driving their walk animation, disabled mannequin renderers, actual sight/chase acceleration, real damage triggering the Attack clip, and stable pause. The existing Level 1 regression also passed its six-task sequence, physical hiding state, save/reload, exit and capture/retry checks with the earlier single-chef installation. Automated interactions do not replace a manual walkthrough or performance review of the populated levels.

These checks establish a working animation draft, not final visual quality. Full-cycle visual review, facial likeness, eyelids/expressions, texture seams, shoes, foot contact, cloth intersections, performance/LOD and the remaining enemy behavior work remain. Motion was authored from the still references and has no supplied original video to match.

The next character step is to review this chef's appearance and motion, refine the visible differences, then build the other three designs using the same free workflow. Phase 3's pending enemy behavior work is recorded separately in [Gameplay-Gap-Audit.md](Gameplay-Gap-Audit.md). Local work has not been committed or pushed.
