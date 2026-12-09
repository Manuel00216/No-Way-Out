using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    public static partial class LevelTwoInstaller
    {
        public const string ScenePath = "Assets/Game/Scenes/Level2Medium.unity";
        const float Floor = 3.78f;
        static readonly string[] UpperRooms = { "Room 201", "Room 203", "Room 205", "Room 206", "Room 208",
            "Room 209 - Physical Laboratory", "Computer Lab 2", "High Sage Lab", "Children Theater Agency Lab",
            "Library", "Conference Room", "Finance Office", "Student Affairs Office", "Storage Room", "Janitorial", "ME", "Fire CR" };

        [MenuItem("No Way Out/Level 2/Install Medium from Current Building")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Foundation.unity");
            // Save a separate scene before removing any Easy gameplay. Foundation stays untouched.
            EditorSceneManager.SaveScene(scene, ScenePath);
            foreach (var name in new[] { "Level1_Gameplay", "Level2_Gameplay", "Phase2_Interactions" })
            {
                var old = GameObject.Find(name);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }
            foreach (var old in UnityEngine.Object.FindObjectsByType<LevelOneDoorEvent>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(old);
            UseRoot(new GameObject("Level2_Gameplay").transform);
            var player = GameObject.Find("Player").GetComponent<FirstPersonMotor>();
            player.transform.SetPositionAndRotation(LevelOneGame.Room101Start, Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0));
            var spawn = Group("Room 101 opening spawn", LevelOneGame.Room101Start).transform;
            spawn.rotation = Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0);
            ConfigureDoors();
            AddUpperDoors();
            CreateHUD(player);
            Opening();
            Key("Room 101 key", "l2.room101_key", new Vector3(19.55f, .78f, 31.95f), "ROOM 101", paper, "Room 101 key found. Both classroom doors use this key.");
            Note("Evacuation note", "l2.opening_note", new Vector3(20.28f, .77f, 32.15f), "Guidance keeps the route upstairs. Search its ground-floor office first.");
            Flashlight(new Vector3(20, .83f, 32.32f));
            Bandage(new Vector3(20.37f, .81f, 32.35f), "bandage");
            Note("Guidance upstairs directions", "l2.guidance_note", new Vector3(14.55f, .845f, 12.9f),
                "Dean's Office holds the second-floor access key. Its spare office key is on the teacher's desk in REAR Room 102, near Admission. " +
                "Use the upstairs key at a glass stair barrier. Room 201 upstairs has a hiding closet; wait there until the patrol footsteps fade.");
            Desk("Rear Room 102 teacher desk", new Vector3(5.2f, .74f, 34));
            Key("Dean's Office key", "l2.deans_office_key", new Vector3(5.2f, .82f, 34), "DEAN", red,
                "Dean's Office key found. The office is at the rear of the ground floor.");
            Desk("Dean's access records desk", new Vector3(18.5f, .74f, 44.5f));
            Key("Second-floor access key", "l2.second_floor_key", new Vector3(18.5f, .82f, 44.5f), "2ND FLOOR", brass,
                "Second-floor key found. Press E at either stair barrier to unlock both approaches.");
            Closet(new Vector3(3.7f, Floor, 34.6f), "Room 201 hiding closet", true);
            Desk("Room 205 instruction desk", new Vector3(29, Floor + .74f, 29.6f));
            Note("Finance vault instruction scroll", "l2.vault_scroll", new Vector3(29, Floor + .82f, 29.6f),
                "Finance's vault requires two records: the laboratory value in GROUND-FLOOR COMPUTER LAB 1 and the supporting value in the SECOND-FLOOR LIBRARY. " +
                "Multiply the two values, then append one zero. Finance is on the second floor.");
            Desk("Computer Lab 1 emergency records desk", new Vector3(29.2f, .74f, 39.35f));
            Note("Laboratory factor record", "l2.lab_factor", new Vector3(29.2f, .82f, 39.35f),
                "LABORATORY VALUE: 24. The supporting record is in the second-floor Library. Follow Room 205's vault instructions.");
            Desk("Library supporting records desk", new Vector3(20.5f, Floor + .74f, 10.8f));
            Note("Library factor record", "l2.library_factor", new Vector3(20.5f, Floor + .82f, 10.8f),
                "LIBRARY VALUE: 18. Use the laboratory value and Room 205's multiplication rule. The code-operated vault is in Finance Office upstairs.");
            var vault = BuildVault(new Vector3(14.8f, Floor, 22.2f));
            Note("Registrar exit records", "l2.exit_records", new Vector3(14.35f, .845f, 24.55f),
                "EXIT RECORDS\nRecord 40 -> digit 9\nRecord 10 -> digit 7\nRecord 30 -> digit 6\nRecord 20 -> digit 2\n" +
                "The Finance vault's exit scroll explains the required order. The keypad is at the ground-floor side exit.");
            OptionalRoomCoverage("l2");
            SupportingRoomCoverage();
            var gates = InstallBarriers();
            var exitDoor = SideExitDoor();
            exitDoor.name = "Level 2 side exit hinge";
            var exit = BuildKeypad("Level 2 side exit keypad", new Vector3(11.05f, 1.35f, 22.65f), Quaternion.identity);
            exit.Configure("7269", "side exit keypad", null, true, exitDoor, "l2.exit_scroll", "Find Finance's exit scroll first.");
            Label(root, "SIDE EXIT", new Vector3(11.07f, 1.75f, 22.5f), Quaternion.Euler(0, 180, 0), .7f, .7f, .15f);
            var finish = Group("Level 2 exit completion zone", new Vector3(9.65f, 1, 23.82f));
            finish.AddComponent<BoxCollider>().size = new Vector3(1.2f, 2, 1.7f);
            finish.GetComponent<BoxCollider>().isTrigger = true;
            finish.AddComponent<Phase2ExitTrigger>();
            Trigger("Room 101 boundary", new Vector3(20.04f, 1.1f, 32.46f), new Vector3(7.1f, 2.2f, 8.7f), "l2.room101_exited", true, "l2.room101_key");
            BakeNavigation();
            var enemies = new[] {
                Enemy("Medium ground patrol (temporary model)", new Vector3(22, .05f, 20),
                    new[] { new Vector3(22,0,20), new Vector3(22,0,9), new Vector3(22,0,39.6f), new Vector3(10,0,29) }, new Vector3(22,0,12)),
                Enemy("Medium upstairs rear patrol (temporary model)", new Vector3(8.3f, Floor, 37.2f),
                    new[] { new Vector3(8.3f,Floor,37.2f), new Vector3(16,Floor,39), new Vector3(25.5f,Floor,37.3f), new Vector3(10,Floor,28) }, new Vector3(21,Floor,39)),
                Enemy("Medium upstairs front patrol (temporary model)", new Vector3(22, Floor, 17.5f),
                    new[] { new Vector3(22,Floor,17.5f), new Vector3(22,Floor,9), new Vector3(20,Floor,15.5f), new Vector3(22,Floor,20.5f) }, new Vector3(22,Floor,8))
            };
            var game = root.gameObject.AddComponent<LevelOneGame>();
            game.Configure(player, exit, root.GetComponentsInChildren<PickupInteractable>(true),
                UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None), enemies, spawn);
            game.ConfigureMedium(vault, gates);
            SharedInteractionMotionInstaller.EnsureScene(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Level 2] Saved Medium: eight tasks, scoped stair gates, 3D Finance vault, three patrols and independent run save.");
        }

        [MenuItem("No Way Out/Level 2/Play Medium (Development Override)")]
        public static void PlayDevelopment()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }
        static void ConfigureDoors()
        {
            foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
            {
                var data = new SerializedObject(door);
                var hinge = (Transform)data.FindProperty("hinge").objectReferenceValue;
                string name = hinge.parent != null ? hinge.parent.name : hinge.name;
                string required = name.StartsWith("Door_room101", StringComparison.Ordinal) ? "l2.room101_key" :
                    name == "Door_dean" ? "l2.deans_office_key" : "";
                if (required.Length > 0 && data.FindProperty("startsOpen").boolValue)
                    hinge.localRotation *= Quaternion.Euler(0, -data.FindProperty("openAngle").floatValue, 0);
                data.FindProperty("requiredKeyId").stringValue = required;
                if (required.Length > 0) data.FindProperty("startsOpen").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
                IgnoreDoorForBake(hinge);
                if (required == "l2.deans_office_key") door.gameObject.AddComponent<LevelOneDoorEvent>().Configure("l2.deans_office_unlocked");
            }
        }
        static void IgnoreDoorForBake(Transform hinge)
        {
            var modifier = hinge.GetComponent<NavMeshModifier>();
            if (modifier == null) modifier = hinge.gameObject.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
            foreach (var collider in hinge.GetComponentsInChildren<BoxCollider>())
            {
                var obstacle = collider.GetComponent<NavMeshObstacle>();
                if (obstacle == null) obstacle = collider.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one;
                obstacle.carving = true; obstacle.carveOnlyStationary = false;
            }
        }
        static void AddUpperDoors()
        {
            var heads = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.name.EndsWith(" door head", StringComparison.Ordinal) && r.bounds.center.y > 5.8f && r.bounds.center.y < 6 &&
                    UpperRooms.Contains(r.name.Substring(0, r.name.Length - 10)) && !r.name.StartsWith("Room 203", StringComparison.Ordinal))
                .OrderBy(r => r.name).ThenBy(r => r.bounds.center.x).ThenBy(r => r.bounds.center.z).ToArray();
            int index = 0;
            foreach (var head in heads)
            {
                var bounds = head.bounds;
                string room = head.name.Substring(0, head.name.Length - 10);
                bool alongX = bounds.size.x > bounds.size.z;
                float width = (alongX ? bounds.size.x : bounds.size.z) - .12f;
                var pivot = alongX ? new Vector3(bounds.min.x + .04f, Floor, bounds.center.z) : new Vector3(bounds.center.x, Floor, bounds.max.z - .04f);
                var hinge = Group("Door_L2_" + room + "_" + index++, pivot).transform;
                Quaternion closed = Quaternion.Euler(0, alongX ? 0 : 90, 0);
                var sign = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t.name == room)
                    .OrderBy(t => Vector3.Distance(t.transform.position, bounds.center)).FirstOrDefault();
                float outside = sign == null ? 1 : alongX ? sign.transform.position.z - bounds.center.z : sign.transform.position.x - bounds.center.x;
                float angle = outside >= 0 ? 90 : -90;
                hinge.rotation = closed;
                var leaf = Box("Door leaf - " + room, pivot + closed * new Vector3(width * .5f, 1.06f, 0), new Vector3(width, 2.12f, .055f), wood, hinge);
                leaf.transform.rotation = closed;
                var handle = Box("Door handle", leaf.transform.position + closed * new Vector3(width * .32f, 0, -.06f), new Vector3(.12f, .04f, .05f), brass, hinge, false);
                handle.transform.rotation = closed;
                hinge.rotation = closed * Quaternion.Euler(0, angle, 0);
                hinge.gameObject.AddComponent<SwingDoorInteractable>().Configure(hinge, angle, true);
                IgnoreDoorForBake(hinge);
            }
        }
        static GameObject[] InstallBarriers()
        {
            var gates = new[] {
                Barrier("Gate upstairs - registrar curved stair", new Vector3(11.82f, 1.74f, 20.95f), 2.5f, 0, "SECOND FLOOR LOCKED\nFind the second-floor access key"),
                Barrier("Gate upstairs - admission stair", new Vector3(9.28f, 1.74f, 30.14f), 1.85f, 90, "SECOND FLOOR LOCKED\nFind the second-floor access key") };
            foreach (var gate in gates)
            {
                gate.AddComponent<FloorAccessInteractable>();
                gate.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var obstacle = gate.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one; obstacle.carving = true;
            }
            Barrier("Gate underground - admission stair", new Vector3(9.22f, 1.65f, 33.06f), 1.9f, 90, "UNDERGROUND LOCKED\nAvailable in Level 4");
            Barrier("Gate underground - vehicle ramp", new Vector3(2.18f, 1.74f, 18.28f), 4.25f, 0, "UNDERGROUND LOCKED\nAvailable in Level 4");
            Barrier("Gate third floor - curved upper stair", new Vector3(12.94f, 5.5f, 19.98f), 2.65f, 90, "THIRD FLOOR LOCKED\nAvailable in Level 3");
            Barrier("Gate third floor - janitorial stair", new Vector3(38.65f, 5.8f, 21.6f), 2.5f, 0, "THIRD FLOOR LOCKED\nAvailable in Level 3");
            var gym = GameObject.Find("Open gym gate leaf")?.GetComponent<Renderer>();
            if (gym != null) Barrier("Gate gym", gym.bounds.center, Mathf.Max(2.8f, gym.bounds.size.x), 0, "GYM LOCKED\nAvailable in Level 5");
            return gates;
        }
        static void BakeNavigation()
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = AgentType; surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(15, 3.1f, 24); surface.size = new Vector3(62, 7.5f, 72);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surface.overrideVoxelSize = true; surface.voxelSize = .06f;
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("Medium navigation failed to build.");
            const string path = "Assets/Game/Level2_Navigation.asset";
            var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (old == null) { surface.navMeshData.name = "Level2_Navigation"; AssetDatabase.CreateAsset(surface.navMeshData, path); }
            else { EditorUtility.CopySerialized(surface.navMeshData, old); surface.RemoveData(); surface.navMeshData = old; surface.AddData(); old.name = "Level2_Navigation"; EditorUtility.SetDirty(old); }
        }
    }
}
