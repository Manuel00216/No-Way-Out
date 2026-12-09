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
    public static partial class LevelFourInstaller
    {
        public const string ScenePath = "Assets/Game/Scenes/Level4Extreme.unity";
        internal const float ParkingFloor = -2.85f;
        const float Second = 3.78f, Third = 7.28f;
        internal static Vector3 ParkingChestPosition => new Vector3(6.8f, ParkingFloor, 41.7f);
        internal static Vector3 ExitPlane => new Vector3(2.18f, ParkingFloor, 25.62f);

        [MenuItem("No Way Out/Level 4/Install Extreme from Saved Hard Building")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(LevelThreeInstaller.ScenePath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var previous = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            var oldData = new SerializedObject(previous).FindProperty("lockedGymAreas");
            var gymAreas = Enumerable.Range(0, oldData.arraySize).Select(i => oldData.GetArrayElementAtIndex(i).boundsValue).ToArray();
            UseRoot(previous.transform);
            UnityEngine.Object.DestroyImmediate(previous);
            root.name = "Level4_Gameplay";
            foreach (var patrol in root.GetComponentsInChildren<LevelOnePatrol>()) UnityEngine.Object.DestroyImmediate(patrol.gameObject);
            foreach (var item in root.GetComponentsInChildren<PickupInteractable>(true))
            {
                var data = new SerializedObject(item);
                if (data.FindProperty("collectAsClue").boolValue || item.ItemId.Contains("_key") ||
                    item.ItemId == "l3.rope" || item.ItemId == "l3.grappling_hook")
                    UnityEngine.Object.DestroyImmediate(item.gameObject);
                else if (item.ItemId.StartsWith("l3.", StringComparison.Ordinal))
                {
                    data.FindProperty("itemId").stringValue = "l4." + item.ItemId.Substring(3);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var anchor = root.Find("Third-floor climbing anchor");
            if (anchor != null) UnityEngine.Object.DestroyImmediate(anchor.gameObject);
            foreach (var doorEvent in UnityEngine.Object.FindObjectsByType<LevelOneDoorEvent>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(doorEvent);
            foreach (var boundary in root.GetComponentsInChildren<LevelOneEventTrigger>())
            {
                var data = new SerializedObject(boundary);
                data.FindProperty("eventId").stringValue = data.FindProperty("eventId").stringValue.Replace("l3.", "l4.");
                data.FindProperty("requiredItem").stringValue = data.FindProperty("requiredItem").stringValue.Replace("l3.", "l4.");
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var completion in UnityEngine.Object.FindObjectsByType<Phase2ExitTrigger>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(completion.gameObject);
            var oldExit = root.GetComponentsInChildren<CodeLockInteractable>().Single(k => k.FinishesRoute);
            UnityEngine.Object.DestroyImmediate(oldExit.gameObject);
            var oldExitDoor = root.GetComponentsInChildren<SwingDoorInteractable>().Single(d => d.name.Contains("side exit hinge"));
            oldExitDoor.Configure(oldExitDoor.transform, 90, false, null, true);
            foreach (var label in root.GetComponentsInChildren<TMP_Text>().Where(t => t.text == "SIDE EXIT").ToArray()) UnityEngine.Object.DestroyImmediate(label.gameObject);
            Label(root, "GROUND EXIT SEALED\nUSE UNDERGROUND EXIT", new Vector3(11.07f, 1.75f, 22.5f), Quaternion.Euler(0, 180, 0), .4f, 1.5f, .4f);
            ConfigureDoors();
            PlaceQuestFinds();
            var vault = ConfigureFinanceVault();
            var secondGates = root.GetComponentsInChildren<FloorAccessInteractable>().Select(g => g.gameObject).ToArray();
            var thirdGates = Gates("Gate third floor");
            var undergroundGates = Gates("Gate underground");
            ConfigureGateLabels(secondGates, "SECOND FLOOR LOCKED\nFind Dean's second-floor access key");
            ConfigureKeyGates(thirdGates, 3, "THIRD FLOOR LOCKED\nFind Room 208's third-floor access key");
            ConfigureKeyGates(undergroundGates, -1, "UNDERGROUND LOCKED\nFind Stock Room's underground key");
            BuildParkingContainer(ParkingChestPosition);
            var head303 = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Single(r => r.name == "Room 303 frame head").bounds;
            BuildBoards("Room 303 removable boards", new Vector3(head303.center.x - .13f, Third, head303.center.z), Quaternion.Euler(0, 90, 0), head303.size.z + .12f, "l4.room303_boards_removed");
            var exit = BuildUndergroundExit();
            AddRoomLeadsAndParkingCoverage();
            BakeNavigation();
            var enemies = new[] {
                Enemy("Extreme ground patrol (temporary model)", new Vector3(22, .05f, 20), new[] { new Vector3(22,0,20), new Vector3(22,0,9), new Vector3(22,0,39.6f), new Vector3(10,0,29) }, new Vector3(22,0,12)),
                Enemy("Extreme second-floor rear patrol (temporary model)", new Vector3(8.3f,Second,37.2f), new[] { new Vector3(8.3f,Second,37.2f), new Vector3(16,Second,39), new Vector3(25.5f,Second,37.3f), new Vector3(10,Second,28) }, new Vector3(21,Second,39)),
                Enemy("Extreme second-floor front patrol (temporary model)", new Vector3(22,Second,17.5f), new[] { new Vector3(22,Second,17.5f), new Vector3(22,Second,9), new Vector3(20,Second,15.5f), new Vector3(22,Second,20.5f) }, new Vector3(22,Second,8)),
                Enemy("Extreme third-floor patrol (temporary model)", new Vector3(25.45f,Third,22), new[] { new Vector3(25.45f,Third,24), new Vector3(25.45f,Third,15), new Vector3(25.45f,Third,8), new Vector3(25.45f,Third,2.5f) }, new Vector3(25.45f,Third,3)),
                Enemy("Extreme parking patrol (temporary model)", new Vector3(7.9f,ParkingFloor,34), new[] { new Vector3(7.9f,ParkingFloor,34), new Vector3(7.9f,ParkingFloor,40), new Vector3(5.8f,ParkingFloor,40), new Vector3(5.8f,ParkingFloor,34) }, new Vector3(7.9f,ParkingFloor,28))
            };
            var player = GameObject.Find("Player").GetComponent<FirstPersonMotor>();
            player.transform.SetPositionAndRotation(LevelOneGame.Room101Start, Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0));
            var game = root.gameObject.AddComponent<LevelOneGame>();
            game.Configure(player, exit, root.GetComponentsInChildren<PickupInteractable>(true), UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None), enemies, root.Find("Room 101 opening spawn"));
            game.ConfigureExtreme(vault, secondGates, thirdGates, undergroundGates, gymAreas);
            SharedInteractionMotionInstaller.EnsureScene(game);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, ScenePath);
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Level 4] Saved Extreme: twelve tasks, four-floor keys/navigation, reusable 3D crowbar, two removable board sets, searchable chest, five patrols and independent saves.");
        }

        [MenuItem("No Way Out/Level 4/Play Extreme (Development Override)")]
        public static void PlayDevelopment()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath); EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
        }
        static GameObject[] Gates(string prefix) => root.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith(prefix, StringComparison.Ordinal)).Select(c => c.gameObject).ToArray();
        static Vector3 RoomPoint(string room, float floor, float inset = 1.3f) => LevelThreeInstaller.RoomPoint(room, floor, inset);
        static void ConfigureGateLabels(GameObject[] gates, string message)
        { foreach (var gate in gates) foreach (var label in gate.GetComponentsInChildren<TMP_Text>()) label.text = message; }
        static void ConfigureKeyGates(GameObject[] gates, int floor, string message)
        {
            ConfigureGateLabels(gates, message);
            foreach (var gate in gates)
            {
                gate.AddComponent<KeyedAreaAccessInteractable>().Configure(floor);
                var modifier = gate.GetComponent<NavMeshModifier>();
                if (modifier == null) modifier = gate.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
                var obstacle = gate.GetComponent<NavMeshObstacle>();
                if (obstacle == null) obstacle = gate.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one; obstacle.carving = true;
            }
        }
        static void SetDoor(SwingDoorInteractable door, string key, bool open, string eventId = null)
        {
            var data = new SerializedObject(door); var hinge = (Transform)data.FindProperty("hinge").objectReferenceValue;
            bool wasOpen = data.FindProperty("startsOpen").boolValue; float angle = data.FindProperty("openAngle").floatValue;
            if (open != wasOpen) hinge.localRotation *= Quaternion.Euler(0, open ? angle : -angle, 0);
            data.FindProperty("startsOpen").boolValue = open; data.FindProperty("startsLocked").boolValue = false;
            data.FindProperty("requiredKeyId").stringValue = key ?? ""; data.ApplyModifiedPropertiesWithoutUndo();
            if (eventId != null) door.gameObject.AddComponent<LevelOneDoorEvent>().Configure(eventId);
        }
        static void ConfigureDoors()
        {
            foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
            {
                if (door.name.StartsWith("Door_room101", StringComparison.Ordinal)) SetDoor(door, "l4.room101_key", false);
                else if (door.name == "Door_dean hinge") SetDoor(door, "l4.deans_office_key", false, "l4.deans_office_unlocked");
                else if (door.name.StartsWith("Door_stock", StringComparison.Ordinal)) SetDoor(door, "l4.stock_room_key", false, "l4.stock_room_unlocked");
                else if (door.name.StartsWith("Door_L3_", StringComparison.Ordinal))
                {
                    SetDoor(door, null, !door.name.Contains("Room 303"));
                    door.name = door.name.Replace("Door_L3_", "Door_L4_");
                }
            }
        }
        static void PlaceQuestFinds()
        {
            Key("Room 101 key", "l4.room101_key", new Vector3(19.55f,.78f,31.95f), "ROOM 101", paper, "Room 101 key found. Both classroom doors use it.");
            Note("Evacuation note", "l4.opening_note", new Vector3(20.28f,.77f,32.15f), "Guidance has the first upstairs lead. The ground side exit is sealed; evacuation goes through underground parking.");
            Note("Guidance upstairs directions", "l4.guidance_note", new Vector3(14.55f,.845f,12.9f), "Dean's Office holds SECOND-FLOOR ACCESS. Find its office key on the teacher's desk in REAR Room 102 near Admission. Use the upstairs key at either glass stair barrier. The Library gives the next floor-access lead.");
            Key("Dean's Office key", "l4.deans_office_key", new Vector3(5.2f,.82f,34), "DEAN", red, "Dean's Office key found. Its office is at the rear of the ground floor.");
            Key("Second-floor access key", "l4.second_floor_key", new Vector3(18.5f,.82f,44.5f), "2ND FLOOR", brass, "Second-floor access key found. Use it at a glass stair barrier.");
            Note("Library third-floor route directions", "l4.library_route_note", new Vector3(20.13f,4.6f,10.8f), "Room 208 holds the THIRD-FLOOR ACCESS KEY. Administration downstairs keeps Stock Room's key; Stock Room keeps underground access. Room 301 upstairs explains where to search the covered parking area.");
            var upperKey = RoomPoint("Room 208", Second, 2f); upperKey.y = Second;
            Desk("Room 208 access desk", upperKey + Vector3.up * .74f);
            Key("Third-floor access key", "l4.third_floor_key", upperKey + Vector3.up * .82f, "3RD FLOOR", green, "Third-floor access key found. It opens both third-floor stair approaches.");
            Key("Stock Room key", "l4.stock_room_key", new Vector3(26.15f,.86f,12.48f), "STOCK ROOM", red, "Stock Room key found. Search that ground-floor room for underground access.");
            var stock = root.Find("Stock Room hiding desk").position;
            Key("Underground access key", "l4.underground_key", stock + Vector3.up * .08f, "UNDERGROUND", brass, "Underground key found. The interior stair near Admission leads to covered parking; the vehicle ramp is the boarded exit.");
            var room301 = root.Find("Room 301 records desk").position;
            Note("Room 301 parking search directions", "l4.parking_search_note", room301 + Vector3.up * .08f, "Take the interior underground stair near Admission. Follow the parking aisle past the silver car to the BLUE-GRAY METAL CONTAINER near the rear columns. Search it for Finance's vault instructions. Inspect the boarded vehicle-ramp exit near the front of the lot.");
            Note("Library parking station order", "l4.station_order", new Vector3(20.75f,4.6f,10.8f), "FINANCE VAULT STATION ORDER: A, B, C, D. The underground container's scroll supplies each station digit. Join the four digits in this order; the vault contains the crowbar.");
            Note("Registrar maintenance directions", "l4.maintenance_note", new Vector3(14.35f,.845f,24.55f), "MAINTENANCE: the exit instruction scroll is in THIRD-FLOOR ROOM 303. Its door is nailed over. Finance's vault holds the crowbar needed there and at the underground vehicle-ramp exit.");
            var room303 = RoomPoint("Room 303", Third, 3.1f); room303.y = Third;
            Desk("Room 303 exit records desk", room303 + Vector3.up * .74f);
            AddDeskClearance(root.Find("Room 303 exit records desk"));
            Note("Room 303 evacuation exit scroll", "l4.exit_scroll", room303 + Vector3.up * .82f, "UNDERGROUND EXIT: collect the evacuation-priority records in the SECOND-FLOOR LIBRARY and GROUND-FLOOR COMPUTER LAB 1. Arrange priorities 1, 2, 3, 4 and enter their attached digits. Clear the exit boards with the reusable crowbar first.");
            Note("Library evacuation priorities", "l4.library_priorities", new Vector3(20.5f,4.6f,11.08f), "EVACUATION RECORD - LIBRARY\nPriority 1 = digit 9\nPriority 3 = digit 6\nComputer Lab 1 holds priorities 2 and 4. Follow Room 303's ordering rule.");
            Note("Computer Lab 1 evacuation priorities", "l4.lab_priorities", new Vector3(29.2f,.82f,39.35f), "EVACUATION RECORD - LABORATORY\nPriority 2 = digit 1\nPriority 4 = digit 4\nThe Library holds priorities 1 and 3. Follow Room 303's ordering rule.");
        }
        static CodeLockInteractable ConfigureFinanceVault()
        {
            var vault = root.Find("Administration equipment vault"); vault.position = new Vector3(14.8f,Second,22.2f); vault.name = "Finance equipment vault";
            var oldContents = vault.Find("Administration vault climbing tools"); if (oldContents != null) UnityEngine.Object.DestroyImmediate(oldContents.gameObject);
            foreach (var label in vault.GetComponentsInChildren<TMP_Text>()) if (label.text == "ADMINISTRATION EQUIPMENT") label.text = "FINANCE EQUIPMENT";
            var hinge = vault.GetComponentInChildren<SwingDoorInteractable>(); hinge.name = "Finance vault door hinge";
            var contents = Group("Finance vault crowbar contents", vault.position, vault).transform;
            BuildCrowbar(vault.position + new Vector3(0,.56f,0), contents);
            var keypad = vault.GetComponentInChildren<CodeLockInteractable>(); keypad.name = "Finance vault keypad";
            keypad.Configure("6382", "Finance vault keypad", contents.gameObject, false, hinge); contents.gameObject.SetActive(false);
            return keypad;
        }
        static void AddDeskClearance(Transform desk)
        {
            var volume = desk.gameObject.AddComponent<NavMeshModifierVolume>(); volume.center = new Vector3(0,.1f,0); volume.size = new Vector3(1.94f,2,1.34f); volume.area = 1;
        }
        static void BakeNavigation()
        {
            var surface = root.GetComponent<NavMeshSurface>(); surface.RemoveData(); surface.center = new Vector3(15,3,24); surface.size = new Vector3(62,18,72); surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("Extreme four-floor navigation failed.");
            const string path = "Assets/Game/Level4_Navigation.asset";
            var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (old == null) { surface.navMeshData.name = "Level4_Navigation"; AssetDatabase.CreateAsset(surface.navMeshData, path); }
            else { EditorUtility.CopySerialized(surface.navMeshData, old); surface.RemoveData(); surface.navMeshData = old; surface.AddData(); EditorUtility.SetDirty(old); }
        }
    }
}
