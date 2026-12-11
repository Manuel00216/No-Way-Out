using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HollowHalls.Editor
{
    public static class ChefCharacterSetup
    {
        const string Folder = "Assets/Game/Characters/Chef";
        const string Model = Folder + "/Models/ChefCannibal.fbx";
        const string Preview = "Assets/Game/Scenes/ChefCharacterPreview.unity";

        [MenuItem("No Way Out/Characters/Build Chef Preview")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before preparing character assets.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Folder + "/Materials");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            if (importer == null) throw new InvalidOperationException("Chef FBX is missing.");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.globalScale = 1;
            var definitions = importer.defaultClipAnimations;
            foreach (var clip in definitions)
            {
                string[] names = { "Idle", "Walk", "Run", "Search", "Attack" };
                var found = names.FirstOrDefault(n => clip.name.EndsWith("Chef_" + n, StringComparison.Ordinal));
                if (found == null) continue;
                clip.name = found;
                clip.loopTime = found != "Attack";
                clip.loopPose = found == "Walk" || found == "Run";
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
            }
            importer.clipAnimations = definitions;
            importer.SaveAndReimport();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            AnimationClip Clip(string name) => clips.Single(c => c.name == name);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/Chef.controller");
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Chef.controller");
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
            foreach (var previous in AssetDatabase.LoadAllAssetsAtPath(Folder + "/Chef.controller").OfType<BlendTree>().ToArray()) Object.DestroyImmediate(previous, true);
            foreach (var item in controller.parameters.ToArray()) controller.RemoveParameter(item);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Search", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            var blend = new BlendTree { name = "Idle walk run", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(Clip("Idle"), 0);
            blend.AddChild(Clip("Walk"), 1.35f);
            blend.AddChild(Clip("Run"), 3.55f);
            var locomotion = machine.AddState("Locomotion"); locomotion.motion = blend; machine.defaultState = locomotion;
            var search = machine.AddState("Search"); search.motion = Clip("Search");
            var attack = machine.AddState("Attack"); attack.motion = Clip("Attack");
            var enterSearch = locomotion.AddTransition(search); enterSearch.duration = .18f; enterSearch.AddCondition(AnimatorConditionMode.If, 0, "Search");
            var leaveSearch = search.AddTransition(locomotion); leaveSearch.duration = .18f; leaveSearch.AddCondition(AnimatorConditionMode.IfNot, 0, "Search");
            var attackTransition = machine.AddAnyStateTransition(attack); attackTransition.duration = .10f; attackTransition.canTransitionToSelf = false; attackTransition.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            var recover = attack.AddTransition(locomotion); recover.hasExitTime = true; recover.exitTime = .96f; recover.duration = .15f;
            EditorUtility.SetDirty(controller);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Chef Cannibal");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            model.transform.SetParent(root.transform, false);
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = root.AddComponent<CannibalAnimationDriver>(); driver.Configure(animator);
            var reference = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/ChefReference.png");
            var hands = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/ChefHands.png");
            if (reference == null || hands == null) throw new InvalidOperationException("Chef source and baked hand textures are required.");
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                {
                    string name = source == null ? "Unknown" : source.name;
                    string path = Folder + "/Materials/" + string.Join("_", name.Split(Path.GetInvalidFileNameChars())) + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
                    material.color = source == null ? Color.gray : source.color;
                    material.SetFloat("_Smoothness", name.Contains("shoe") ? .22f : .1f);
                    material.SetFloat("_Cull", 0);
                    if (name.Contains("original face") || name.Contains("reference projection") || name.Contains("original reference"))
                    { material.SetTexture("_BaseMap", reference); material.color = Color.white; }
                    if (name.Contains("dried blood")) { material.SetTexture("_BaseMap", hands); material.color = Color.white; }
                    EditorUtility.SetDirty(material);
                    return material;
                }).ToArray();
            }
            var bounds = new Bounds(); bool started = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) { if (!started) { bounds = renderer.bounds; started = true; } else bounds.Encapsulate(renderer.bounds); }
            if (bounds.size.y < 1.65f || bounds.size.y > 2.1f) throw new InvalidOperationException("Unexpected imported chef scale: " + bounds);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "/ChefCannibal.prefab");
            RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.32f, .34f, .38f);
            var light = new GameObject("Character key light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.6f; light.transform.rotation = Quaternion.Euler(35, 150, 0);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Preview ground";
            floor.transform.localScale = Vector3.one;
            var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); floorMaterial.color = new Color(.12f, .14f, .17f);
            string floorPath = Folder + "/Materials/PreviewGround.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(floorPath) == null) AssetDatabase.CreateAsset(floorMaterial, floorPath); else { Object.DestroyImmediate(floorMaterial); floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(floorPath); }
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.backgroundColor = new Color(.065f, .075f, .095f); camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(1, 1.02f, 3); camera.transform.LookAt(new Vector3(0, .95f, 0)); camera.nearClipPlane = .03f;
            camera.gameObject.AddComponent<AudioListener>(); camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            root.AddComponent<ChefCharacterPreview>().Configure(animator, camera.transform);
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, Preview);
            Debug.Log("[Chef import] PASS: five imported animation clips, " + root.GetComponentsInChildren<SkinnedMeshRenderer>().Length + " skinned meshes, actual height " + bounds.size.y.ToString("F3") + " m; textured prefab and review scene saved.");
        }

        public static void Review()
        {
            Build();
            var root = Object.FindFirstObjectByType<ChefCharacterPreview>();
            var animator = root.GetComponentInChildren<Animator>();
            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers.Length != 1) throw new InvalidOperationException("Chef should use one combined skinned renderer.");
            if (renderers[0].bones.Length < 70) throw new InvalidOperationException("Body/hand/facial skeleton was not imported.");
            var mesh = new Mesh();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ChefCharacterReview"); Directory.CreateDirectory(folder);
            var camera = Camera.main; camera.orthographic = true; camera.orthographicSize = 1.02f;
            camera.transform.position = new Vector3(1.2f, 1.03f, 3); camera.transform.LookAt(new Vector3(0, .94f, 0));
            foreach (var clip in clips)
            {
                clip.SampleAnimation(animator.gameObject, 0); renderers[0].BakeMesh(mesh); var before = mesh.vertices;
                clip.SampleAnimation(animator.gameObject, clip.length * .34f); renderers[0].BakeMesh(mesh); var after = mesh.vertices;
                float maximum = 0; for (int i = 0; i < before.Length; i++) maximum = Mathf.Max(maximum, Vector3.Distance(before[i], after[i]));
                if (maximum < .00005f) throw new InvalidOperationException("Imported skin does not move for " + clip.name);
                if (after.Any(v => !float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z))) throw new InvalidOperationException("Non-finite animated vertex.");
                var target = new RenderTexture(900, 1100, 24); target.Create();
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                var image = new Texture2D(900, 1100, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 900, 1100), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(folder, "chef-unity-" + clip.name.ToLowerInvariant() + ".png"), image.EncodeToPNG());
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(image); Object.DestroyImmediate(target);
                Debug.Log("[Chef motion] PASS: " + clip.name + " duration=" + clip.length.ToString("F3") + "s actual skinned vertex displacement=" + maximum.ToString("F4") + "m.");
            }
            Object.DestroyImmediate(mesh);
            Debug.Log("[Chef review] PASSED: actual imported skin animates in all five clips; one skinned renderer, textured geometry and review renders. No gameplay scene or build setting modified.");
        }

        [MenuItem("No Way Out/Characters/Play Chef Preview")]
        public static void Play()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Preview); UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
        }
    }
}
