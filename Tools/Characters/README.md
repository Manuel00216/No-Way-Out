# Free chef modeling tools

`build_chef.py` constructs the editable chef, skeleton, material UVs, baked hand texture and five animation actions in Blender 4.5. It writes the Blender/GLB source files, Unity FBX and posed review renders. `render_chef_motion.py` renders samples of the saved walk/run actions for the review animations.

The builder regenerates these chef assets. Continue manual art work in the saved Blender project rather than rerunning the builder over artist changes.

Run from the repository root in PowerShell:

```powershell
& 'C:\Users\Manuel\Documents\Codex\ToolCache\Blender-4.5.9\blender-4.5.9-windows-x64\blender.exe' --background --threads 4 --python '.\Tools\Characters\build_chef.py' -- --source '.\Tools\Characters\ThirdParty\MakeHuman' --project (Get-Location).Path
```

In Unity, `No Way Out > Characters > Build Chef Preview` imports the FBX and constructs the controller, materials, prefab and independent review scene. `Play Chef Preview` opens that scene in Play Mode. It does not install the character onto the campaign's existing enemies.

`Install Chef in All Levels` is the separate selective installer for the five existing campaign scenes. It assigns the chef visual to all 2/3/4/5/6 existing cannibals, disables their legacy mannequin renderers, and checks that transforms, interactions, collision, route settings and navigation agents stay unchanged. Do not rerun a floor or route generator for a character-only update. `Play Current Level With Chef` reloads the current saved campaign scene before starting normal gameplay; `Play Level 1 With Chef` opens Easy. The installer is idempotent and adds no enemy roots or visual colliders.

The owner reference is retained unchanged at `Docs/Media/CannibalReferences/chef-turnaround.png`. The CC0 MakeHuman mesh, rig, weights and adult female adjustments are vendored in `ThirdParty/MakeHuman`, with original notices, the upstream license and a hash manifest. Sources are from [MakeHuman](https://github.com/makehumancommunity/makehuman). Original cloth/hair/accessory geometry and animation scripts were authored for this project.

No generation credits, API account or paid model download is needed to run this local workflow. The first draft and its remaining art work are recorded in [Chef-Character-Progress.md](../../Docs/Chef-Character-Progress.md).


The second reference has a parallel local builder at Tools/Characters/build_blazer.py. In Unity use No Way Out > Characters > Build Blazer Preview, then Play Blazer Preview. This creates a draft prefab and standalone preview; gameplay assignment awaits review of its appearance.

