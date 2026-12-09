using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using static HollowHalls.Editor.GameplayProps;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HollowHalls.Editor
{
    public static partial class LevelOneInstaller
    {
        const string ScenePath = "Assets/Game/Scenes/Foundation.unity";
        const string RootName = "Level1_Gameplay";

        [MenuItem("No Way Out/Level 1/Play Easy")]
        public static void PlayEasy()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            if (UnityEngine.Object.FindFirstObjectByType<LevelOneGame>() == null)
                throw new InvalidOperationException("The saved scene has no Level 1 controller. Install the approved Easy route first.");
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("No Way Out/Level 1/Install Easy Route")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before installing Level 1.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var existingPlayerMotor = UnityEngine.Object.FindObjectsByType<FirstPersonMotor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (existingPlayerMotor == null)
                throw new InvalidOperationException("Foundation must contain its existing FirstPersonMotor before the Level 1 route can be reinstalled. No scene objects were removed.");
            // Keep the older prototype's physical Room 203 furniture/door in the edited building.
            var legacy = GameObject.Find("Phase2_Interactions");
            if (legacy != null)
            {
                foreach (var childName in new[] { "Room 203 door hinge", "Room 203 classroom desk" })
                {
                    var existing = legacy.transform.Find(childName);
                    if (existing != null) existing.SetParent(null, true);
                }
            }
            // The player is parented under the generated gameplay root in the saved
            // Foundation scene. Preserve it before replacing that root on reinstall.
            var existingPlayer = existingPlayerMotor.gameObject;
            var existingGameplayRoot = GameObject.Find(RootName);
            if (existingPlayer != null && existingGameplayRoot != null &&
                existingPlayer.transform.IsChildOf(existingGameplayRoot.transform))
                existingPlayer.transform.SetParent(null, true);
            foreach (var name in new[] { "Phase2_Interactions", RootName })
            {
                var old = GameObject.Find(name);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }
            foreach (var spot in UnityEngine.Object.FindObjectsByType<HidingSpotInteractable>(FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(spot);
            root = new GameObject(RootName).transform;
            wood = Material("Wood", new Color(.23f, .17f, .105f));
            metal = Material("Metal", new Color(.29f, .34f, .37f));
            brass = Material("Brass", new Color(.65f, .47f, .20f));
            paper = Material("Paper", new Color(.75f, .72f, .60f));
            dark = Material("Dark", new Color(.045f, .065f, .075f));
            red = Material("Red", new Color(.36f, .065f, .05f));
            green = Material("Green", new Color(.07f, .19f, .14f));
            glass = Material("BarrierGlass", new Color(.18f, .65f, .77f, .11f));
            glass.SetFloat("_Surface", 1);
            glass.SetFloat("_Blend", 0);
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;

            var player = existingPlayerMotor;
            player.transform.SetPositionAndRotation(LevelOneGame.Room101Start, Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0));
            var spawn = Group("Room 101 opening spawn", LevelOneGame.Room101Start).transform;
            spawn.rotation = Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0);
            var inventory = player.GetComponent<PlayerInventory>() ?? player.gameObject.AddComponent<PlayerInventory>();
            if (player.GetComponent<PlayerHealth>() == null) player.gameObject.AddComponent<PlayerHealth>();
            if (player.GetComponent<PlayerInteractor>() == null) player.gameObject.AddComponent<PlayerInteractor>();
            ConfigureDoors();
            CreateHUD(player);
            Opening();

            Key("Room 101 key", "l1.room101_key", new Vector3(19.55f, .78f, 31.95f), "ROOM 101", paper,
                "Room 101 key. Check the evacuation note before leaving.");
            Note("Evacuation note", "l1.opening_note", new Vector3(20.28f, .77f, 32.15f),
                "The Guidance Office keeps a note for survivors. Start there. Its door is on the ground floor.");
            Flashlight(new Vector3(20f, .83f, 32.32f));
            Bandage(new Vector3(20.37f, .81f, 32.35f), "bandage");
            Note("Guidance survivor note", "l1.guidance_note", new Vector3(14.55f, .845f, 12.9f),
                "Administration's spare key is on the teacher's desk in Room 102 near the front entrance. " +
                "If you hear footsteps, the HRM mock hotel at the rear has a hiding closet. Stay inside until the footsteps fade.");
            Desk("Front Room 102 teacher desk", new Vector3(27.6f, .74f, 3.2f));
            Key("Administration Office key", "l1.administration_key", new Vector3(27.6f, .82f, 3.15f), "ADMIN", red,
                "Administration key found. Find the HRM mock hotel's hiding closet before continuing.");
            Desk("Admission records desk", new Vector3(14.5f, .74f, 34.9f));
            Note("Admission records message", "l1.admission_note", new Vector3(14.5f, .82f, 34.8f),
                "Registrar's spare key is held in Administration, in the office opposite Guidance. " +
                "Use the labelled Administration key. The Registrar keeps the evacuation scroll.");
            Key("Registrar key", "l1.registrar_key", new Vector3(25.25f, .85f, 12.45f), "REGISTRAR", brass,
                "Registrar key found. The evacuation scroll is inside Registrar on the ground floor.");
            Note("Exit puzzle scroll", "l1.exit_scroll", new Vector3(14.35f, .845f, 24.55f),
                "The side exit follows the evacuation order: LAMP, BOOK, SHIELD, DOOR. " +
                "Find the symbol chart in Computer Lab 1 and use the four matching digits.");
            Desk("Lab 1 emergency records desk", new Vector3(29.2f, .74f, 39.35f));
            Note("Computer Lab 1 symbol chart", "l1.symbol_chart", new Vector3(29.2f, .82f, 39.3f),
                "EVACUATION SYMBOL CHART\nLamp = 4\nBook = 8\nShield = 1\nDoor = 6\n" +
                "Read the order specified by the Registrar scroll. The keypad is at the ground-floor side exit.");
            Closet();
            OptionalRoomCoverage();
            Barriers();

            var exitDoor = SideExitDoor();
            var keypadObject = Box("Level 1 exit keypad", new Vector3(11.05f, 1.35f, 22.65f), new Vector3(.25f, .36f, .14f), metal);
            for (int i = 0; i < 10; i++)
            {
                float x = i == 9 ? 11.05f : 10.98f + i % 3 * .07f;
                float y = i == 9 ? 1.23f : 1.43f - i / 3 * .07f;
                Box("Keypad raised button", new Vector3(x, y, 22.565f), new Vector3(.052f, .05f, .025f), dark, keypadObject.transform, false);
                Label(keypadObject.transform, ((i + 1) % 10).ToString(), new Vector3(x, y, 22.548f), Quaternion.Euler(0, 180, 0), .22f, .06f, .03f);
            }
            var keypad = keypadObject.AddComponent<CodeLockInteractable>();
            keypad.Configure("4816", "side exit keypad", null, true, exitDoor, "l1.exit_scroll", "Find the Registrar's exit scroll.");
            Label(root, "SIDE EXIT", new Vector3(11.07f, 1.75f, 22.5f), Quaternion.Euler(0, 180, 0), .7f, .7f, .15f);
            var completion = new GameObject("Level 1 exit completion zone", typeof(BoxCollider), typeof(Phase2ExitTrigger));
            completion.transform.SetParent(root);
            completion.transform.position = new Vector3(9.65f, 1f, 23.82f);
            completion.GetComponent<BoxCollider>().size = new Vector3(1.2f, 2f, 1.7f);
            completion.GetComponent<BoxCollider>().isTrigger = true;
            Trigger("Room 101 boundary", new Vector3(20.04f, 1.1f, 32.46f), new Vector3(7.1f, 2.2f, 8.7f),
                "l1.room101_exited", true, "l1.room101_key");

            BakeNavigation();
            var enemies = new[] {
                Enemy("Cannibal patrol 1 (stair watch)", new Vector3(11.82f, .05f, 20.95f),
                    new[] { new Vector3(11.82f,0,20.95f), new Vector3(9.28f,0,30.14f),
                        new Vector3(22,0,20), new Vector3(22,0,39.6f) }, new Vector3(11.82f,0,20.95f))
            };
            root.gameObject.AddComponent<LevelOneGame>().Configure(player, keypad,
                root.GetComponentsInChildren<PickupInteractable>(true),
                UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None), enemies, spawn);
            SharedInteractionMotionInstaller.EnsureScene(root.GetComponent<LevelOneGame>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Level 1] Installed six-task Easy route, pickups, door locks, closet, barriers, one stair-watching patrol and navigation.");
        }

        static void ConfigureDoors()
        {
            foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
            {
                var so = new SerializedObject(door);
                var hinge = (Transform)so.FindProperty("hinge").objectReferenceValue;
                string name = hinge.parent != null ? hinge.parent.name : hinge.name;
                string required = name.StartsWith("Door_room101", StringComparison.Ordinal) ? "l1.room101_key" :
                    name.StartsWith("Door_admin", StringComparison.Ordinal) ? "l1.administration_key" :
                    name == "Door_registrar" ? "l1.registrar_key" : "";
                bool wasOpen = so.FindProperty("startsOpen").boolValue;
                if (required.Length > 0 && wasOpen)
                    hinge.localRotation *= Quaternion.Euler(0, -so.FindProperty("openAngle").floatValue, 0);
                so.FindProperty("requiredKeyId").stringValue = required;
                if (required.Length > 0) so.FindProperty("startsOpen").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                var modifier = hinge.GetComponent<NavMeshModifier>() ?? hinge.gameObject.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
                foreach (var leaf in hinge.GetComponentsInChildren<BoxCollider>())
                {
                    var obstacle = leaf.GetComponent<NavMeshObstacle>();
                    if (obstacle == null) obstacle = leaf.gameObject.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Box;
                    obstacle.size = new Vector3(1f, 1f, 2f);
                    obstacle.carving = true;
                    obstacle.carveOnlyStationary = false;
                }
                if (required == "l1.administration_key" || required == "l1.registrar_key")
                {
                    var link = door.GetComponent<LevelOneDoorEvent>() ?? door.gameObject.AddComponent<LevelOneDoorEvent>();
                    link.Configure(required == "l1.administration_key" ? "l1.administration_unlocked" : "l1.registrar_unlocked");
                }
            }
        }

        static void BakeNavigation()
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = AgentType;
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(15f, 1.2f, 24f);
            surface.size = new Vector3(62f, 3.2f, 72f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = .07f;
            surface.BuildNavMesh();
            string path = "Assets/Game/Level1_Navigation.asset";
            if (surface.navMeshData == null) throw new InvalidOperationException("Ground-floor NavMesh did not build.");
            var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (old == null) AssetDatabase.CreateAsset(surface.navMeshData, path);
            else
            {
                EditorUtility.CopySerialized(surface.navMeshData, old);
                surface.RemoveData();
                surface.navMeshData = old;
                surface.AddData();
                EditorUtility.SetDirty(old);
            }
        }
    }
}
