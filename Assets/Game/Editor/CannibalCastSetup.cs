using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HollowHalls.Editor
{
    // Builds the four student cannibals from ArtSource (skin, skeleton, Mixamo movements)
    // and puts them on the existing patrols of Levels 1-5. Saving a level scene re-applies them,
    // so a level builder that recreates its patrols cannot leave the old mannequins behind.
    [InitializeOnLoad]
    public static class CannibalCastSetup
    {
        const string Folder = "Assets/Game/Characters/Cannibals";
        const string ControllerPath = Folder + "/Cannibal.controller";
        const string VisualName = "Cannibal visual";
        const string OldVisualName = "Chef cannibal visual";
        // BusinessAdmin is the chef the game already had.
        static readonly string[] Cast = { "BusinessAdmin", "IT", "Tourism", "Hospitality" };
        static readonly (string path, int[] cast)[] Scenes =
        {
            ("Assets/Game/Scenes/Foundation.unity", new[] { 0 }),
            ("Assets/Game/Scenes/Level2Medium.unity", new[] { 0, 1 }),
            ("Assets/Game/Scenes/Level3Hard.unity", new[] { 0, 2, 1 }),
            ("Assets/Game/Scenes/Level4Extreme.unity", new[] { 0, 1, 2, 3 }),
            ("Assets/Game/Scenes/Level5Nightmare.unity", new[] { 0, 1, 2, 3, 1, 3 })
        };

        static CannibalCastSetup()
        {
            EditorSceneManager.sceneSaving += (scene, path) =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Dress(scene, path);
            };
        }

        [Serializable]
        class Rig
        {
            public float[] positions, normals, uvs, joints, boneWeights;
            public int[] triangles, boneIndices;
            public string[] boneNames;
        }

        static readonly Dictionary<string, string> Parents = new Dictionary<string, string>
        {
            { "Spine", "Hips" }, { "Chest", "Spine" }, { "UpperChest", "Chest" }, { "Neck", "UpperChest" }, { "Head", "Neck" },
            { "LeftShoulder", "UpperChest" }, { "LeftUpperArm", "LeftShoulder" }, { "LeftLowerArm", "LeftUpperArm" }, { "LeftHand", "LeftLowerArm" },
            { "RightShoulder", "UpperChest" }, { "RightUpperArm", "RightShoulder" }, { "RightLowerArm", "RightUpperArm" }, { "RightHand", "RightLowerArm" },
            { "LeftUpperLeg", "Hips" }, { "LeftLowerLeg", "LeftUpperLeg" }, { "LeftFoot", "LeftLowerLeg" }, { "LeftToes", "LeftFoot" },
            { "RightUpperLeg", "Hips" }, { "RightLowerLeg", "RightUpperLeg" }, { "RightFoot", "RightLowerLeg" }, { "RightToes", "RightFoot" }
        };

        [MenuItem("No Way Out/Characters/Build Cannibal Cast")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the cannibals.");
            var controller = BuildController();
            foreach (var name in Cast) BuildCharacter(name, controller);
            AssetDatabase.SaveAssets();
        }

        static AnimationClip Movement(string file, string clipName, float from, float to, bool loop, bool keepTurning)
        {
            string path = Folder + "/Animations/" + file + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var take = importer.defaultClipAnimations[0];
            take.name = clipName;
            float length = take.lastFrame - take.firstFrame;
            float first = take.firstFrame;
            take.firstFrame = first + length * from;
            take.lastFrame = first + length * to;
            take.loopTime = loop;
            take.loopPose = loop;
            // The NavMeshAgent moves the cannibal, so travel stays out of the pose.
            take.lockRootPositionXZ = false;
            take.lockRootHeightY = true;
            take.heightFromFeet = true;
            take.keepOriginalPositionY = false;
            take.lockRootRotation = keepTurning;
            take.keepOriginalOrientation = false;
            importer.clipAnimations = new[] { take };
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        }

        static AnimatorController BuildController()
        {
            var walk = Movement("ZombieWalk", "Walk", 0, 1, true, false);
            var run = Movement("ZombieRun", "Run", 0, 1, true, false);
            var reach = Movement("ZombieWalkB", "Attack", 0, .5f, false, false);
            // Two quiet stretches of the dance: standing and swaying, then turning to look around.
            var idle = Movement("ZombieDance", "Idle", 0, .24f, true, false);
            var idleCopy = Save(Object.Instantiate(idle), Folder + "/Animations/Idle.anim");
            var search = Movement("ZombieDance", "Search", .3f, .6f, true, true);
            var searchCopy = Save(Object.Instantiate(search), Folder + "/Animations/Search.anim");

            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Search", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            var blend = new BlendTree { name = "Idle walk run", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(idleCopy, 0);
            blend.AddChild(walk, 1.35f);
            blend.AddChild(run, 3.55f);
            var children = blend.children;
            children[1].timeScale = 2f; // the shamble was recorded slower than the patrol moves
            blend.children = children;
            var locomotion = machine.AddState("Locomotion"); locomotion.motion = blend; machine.defaultState = locomotion;
            var looking = machine.AddState("Search"); looking.motion = searchCopy;
            var attack = machine.AddState("Attack"); attack.motion = reach;
            var enter = locomotion.AddTransition(looking); enter.hasExitTime = false; enter.duration = .25f; enter.AddCondition(AnimatorConditionMode.If, 0, "Search");
            var leave = looking.AddTransition(locomotion); leave.hasExitTime = false; leave.duration = .25f; leave.AddCondition(AnimatorConditionMode.IfNot, 0, "Search");
            var strike = machine.AddAnyStateTransition(attack); strike.hasExitTime = false; strike.duration = .1f; strike.canTransitionToSelf = false; strike.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            var recover = attack.AddTransition(locomotion); recover.hasExitTime = true; recover.exitTime = .9f; recover.duration = .2f;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // Replaces an asset's contents but keeps its identity, so references survive rebuilding.
        static T Save<T>(T value, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            value.name = Path.GetFileNameWithoutExtension(path);
            if (existing == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(value);
            return existing;
        }

        static Texture2D ImportTexture(string source, string target, bool normal, bool colour)
        {
            File.Copy(source, target, true);
            AssetDatabase.ImportAsset(target);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = colour;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }

        static void BuildCharacter(string name, AnimatorController controller)
        {
            string folder = Folder + "/" + name;
            Directory.CreateDirectory(folder);
            string art = "ArtSource/Characters/" + name + "/" + name;
            var rig = JsonUtility.FromJson<Rig>(File.ReadAllText(art + "Rig.json"));

            var holder = new GameObject(name + " Cannibal");
            var body = new GameObject("Skeleton");
            body.transform.SetParent(holder.transform, false);
            var bones = new Transform[rig.boneNames.Length];
            var byName = new Dictionary<string, Transform>();
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(rig.boneNames[i]).transform;
                bones[i].position = new Vector3(rig.joints[i * 3], rig.joints[i * 3 + 1], rig.joints[i * 3 + 2]);
                byName[rig.boneNames[i]] = bones[i];
            }
            byName["Hips"].SetParent(body.transform, true);
            foreach (var bone in bones)
                if (Parents.TryGetValue(bone.name, out var parent)) bone.SetParent(byName[parent], true);

            int count = rig.positions.Length / 3;
            Vector3[] Vectors(float[] flat) => Enumerable.Range(0, count).Select(i => new Vector3(flat[i * 3], flat[i * 3 + 1], flat[i * 3 + 2])).ToArray();
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = Vectors(rig.positions);
            mesh.normals = Vectors(rig.normals);
            mesh.uv = Enumerable.Range(0, count).Select(i => new Vector2(rig.uvs[i * 2], rig.uvs[i * 2 + 1])).ToArray();
            mesh.triangles = rig.triangles;
            mesh.boneWeights = Enumerable.Range(0, count).Select(i => new BoneWeight
            {
                boneIndex0 = rig.boneIndices[i * 4], weight0 = rig.boneWeights[i * 4],
                boneIndex1 = rig.boneIndices[i * 4 + 1], weight1 = rig.boneWeights[i * 4 + 1],
                boneIndex2 = rig.boneIndices[i * 4 + 2], weight2 = rig.boneWeights[i * 4 + 2],
                boneIndex3 = rig.boneIndices[i * 4 + 3], weight3 = rig.boneWeights[i * 4 + 3]
            }).ToArray();
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix).ToArray();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh = Save(mesh, folder + "/" + name + "Mesh.asset");

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", ImportTexture(art + "Cannibal.png", folder + "/" + name + "Color.png", false, true));
            material.SetTexture("_BumpMap", ImportTexture(art + "Cannibal_normal.png", folder + "/" + name + "Normal.png", true, false));
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", ImportTexture(art + "Cannibal_gloss.png", folder + "/" + name + "Gloss.png", false, false));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", .8f);
            material.SetFloat("_Cull", 0);
            material.doubleSidedGI = true;
            material = Save(material, folder + "/" + name + ".mat");

            var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(body.transform, false);
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = byName["Hips"];
            skin.sharedMaterial = material;
            skin.localBounds = new Bounds(Vector3.zero, new Vector3(2.2f, 2.6f, 2.2f));

            // The art stands relaxed; Unity's humanoid retargeting is defined from a T-pose.
            var relaxed = bones.Select(b => b.localRotation).ToArray();
            void Aim(string bone, string child, Vector3 direction)
            {
                var from = byName[child].position - byName[bone].position;
                byName[bone].rotation = Quaternion.FromToRotation(from, direction) * byName[bone].rotation;
            }
            foreach (var side in new[] { "Left", "Right" })
            {
                var out_ = side == "Left" ? Vector3.left : Vector3.right;
                Aim(side + "UpperArm", side + "LowerArm", out_);
                Aim(side + "LowerArm", side + "Hand", out_);
                var foot = byName[side + "Foot"];
                Aim(side + "UpperLeg", side + "LowerLeg", Vector3.down);
                Aim(side + "LowerLeg", side + "Foot", Vector3.down);
                foot.rotation = Quaternion.identity;
            }

            var description = new HumanDescription
            {
                human = rig.boneNames.Select(b => new HumanBone { boneName = b, humanName = b, limit = new HumanLimit { useDefaultValues = true } }).ToArray(),
                skeleton = body.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone
                { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(),
                upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .05f, legStretch = .05f, feetSpacing = 0
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(body, description);
            if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Invalid humanoid skeleton for " + name);
            avatar = Save(avatar, folder + "/" + name + "Avatar.asset");
            // A game paused before the first animated frame shows the saved pose, so save the natural one.
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = relaxed[i];

            var animator = body.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            holder.AddComponent<CannibalAnimationDriver>().Configure(animator);
            PrefabUtility.SaveAsPrefabAsset(holder, folder + "/" + name + "Cannibal.prefab");
            Object.DestroyImmediate(holder);
            Debug.Log("[Cannibal cast] built " + name + ": " + count + " vertices.");
        }

        // Gives every patrol of a level scene its cannibal. Leaves correct ones untouched.
        static bool Dress(UnityEngine.SceneManagement.Scene scene, string path)
        {
            var entry = Scenes.FirstOrDefault(s => s.path == path);
            if (entry.cast == null) return false;
            var patrols = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<LevelOnePatrol>(true))
                .OrderBy(p => p.name, StringComparer.Ordinal).ToArray();
            bool changed = false;
            for (int i = 0; i < patrols.Length; i++)
            {
                var name = Cast[entry.cast[i % entry.cast.Length]];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + "/" + name + "Cannibal.prefab");
                if (prefab == null) continue;
                var visual = patrols[i].transform.Find(VisualName);
                if (visual != null && PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject) != prefab)
                {
                    Object.DestroyImmediate(visual.gameObject);
                    visual = null;
                }
                var previous = patrols[i].transform.Find(OldVisualName);
                if (previous != null) { Object.DestroyImmediate(previous.gameObject); changed = true; }
                if (visual == null)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, patrols[i].transform);
                    instance.name = VisualName;
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                    visual = instance.transform;
                    changed = true;
                    Debug.Log("[Cannibal cast] " + scene.name + " / " + patrols[i].name + " -> " + name);
                }
                // The temporary mannequin and its limb animation give way to the character.
                foreach (var renderer in patrols[i].GetComponentsInChildren<Renderer>(true))
                    if (renderer.enabled && !renderer.transform.IsChildOf(visual)) { renderer.enabled = false; changed = true; }
                var gait = patrols[i].GetComponent<NightmareGait>();
                if (gait != null && gait.enabled) { gait.enabled = false; changed = true; }
                var serialized = new SerializedObject(patrols[i]);
                var male = serialized.FindProperty("maleVoice");
                if (male.boolValue != (name == "IT"))
                {
                    male.boolValue = name == "IT";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }
            return changed;
        }

        [MenuItem("No Way Out/Characters/Install Cannibal Cast in All Levels")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before installing the cannibals.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var entry in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(entry.path);
                if (Dress(scene, entry.path)) EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(Scenes[0].path);
        }
    }
}
