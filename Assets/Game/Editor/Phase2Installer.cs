using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowHalls.Editor
{
    /// <summary>Installs gameplay objects into Foundation without rebuilding its architecture.</summary>
    public static class Phase2Installer
    {
        const string ScenePath = "Assets/Game/Scenes/Foundation.unity";
        const string GameplayRoot = "Phase2_Interactions";
        static Transform root;
        static Material dark, metal, paper, red, green;

        [MenuItem("No Way Out/Install Phase 2 Interactions")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find(GameplayRoot);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            root = new GameObject(GameplayRoot).transform;
            dark = Material("Phase2_Dark", new Color(.075f, .10f, .13f));
            metal = Material("Phase2_Metal", new Color(.45f, .53f, .56f));
            paper = Material("Phase2_Paper", new Color(.78f, .75f, .64f));
            red = Material("Phase2_Red", new Color(.43f, .09f, .08f));
            green = Material("Phase2_Green", new Color(.14f, .37f, .29f));

            var player = GameObject.Find("Player");
            if (player == null) throw new InvalidOperationException("Foundation Player is missing.");
            player.transform.SetPositionAndRotation(new Vector3(20.5f, .06f, 31.15f), Quaternion.Euler(0, 330, 0));
            var inventory = player.GetComponent<PlayerInventory>() ?? player.AddComponent<PlayerInventory>();
            var interactor = player.GetComponent<PlayerInteractor>() ?? player.AddComponent<PlayerInteractor>();
            var interactorSettings = new SerializedObject(interactor);
            interactorSettings.FindProperty("reach").floatValue = PlayerInteractor.DefaultReach;
            interactorSettings.ApplyModifiedPropertiesWithoutUndo();
            if (player.GetComponent<PlayerHealth>() == null) player.AddComponent<PlayerHealth>();
            CreateHUD(player.GetComponent<FirstPersonMotor>());

            WireExistingDoors();
            ConfigureStartingDoors();
            var exitDoor = CreateSideExitDoor();
            CreateClassroomPickups();
            MoveStartingSupplies();
            CreateGroundPickups();
            WireHidingDesk();
            var scroll = Note("Exit Code Scroll", new Vector3(13.15f, 1.025f, 24.6f),
                "exit-scroll", "The side exit code is 4816.", "EXIT 4816");
            var vault = Box("Code-only vault", new Vector3(13.15f, .5f, 24.6f),
                new Vector3(.75f, 1f, .52f), dark);
            Box("Vault steel face", new Vector3(13.15f, .5f, 24.32f),
                new Vector3(.65f, .85f, .035f), metal, vault.transform, false);
            Label(vault.transform, "VAULT", new Vector3(13.15f, .75f, 24.28f), Quaternion.Euler(0, 180, 0), .25f);
            var vaultLock = vault.AddComponent<CodeLockInteractable>();
            vaultLock.Configure("2031", "vault", scroll);
            scroll.transform.SetParent(root, true);
            // Easy uses a direct second-floor scroll. The vault remains available for later route work.
            vault.SetActive(false);
            scroll.SetActive(true);
            scroll.transform.position = new Vector3(28.6f, 4.555f, 1.5f);
            var searchDesk = Box("Room 203 clue desk", new Vector3(28.6f, 4.49f, 1.5f),
                new Vector3(1.3f, .08f, .7f), dark);
            foreach (float x in new[] { 28.03f, 29.17f })
                foreach (float z in new[] { 1.22f, 1.78f })
                    Box("Clue desk leg", new Vector3(x, 4.15f, z),
                        new Vector3(.06f, .66f, .06f), metal, searchDesk.transform);

            var keypad = Box("Side exit keypad", new Vector3(11.05f, 1.35f, 22.65f),
                new Vector3(.22f, .32f, .14f), dark);
            Box("Keypad buttons", new Vector3(11.05f, 1.31f, 22.57f),
                new Vector3(.16f, .18f, .025f), metal, keypad.transform, false);
            Label(keypad.transform, "0 1 2 3\n4 5 6 7\n8 9", new Vector3(11.05f, 1.36f, 22.53f),
                Quaternion.Euler(0, 180, 0), .095f);
            var exitLock = keypad.AddComponent<CodeLockInteractable>();
            exitLock.Configure("4816", "side exit keypad", null, true, exitDoor,
                "exit-scroll", "Search the second-floor classrooms for the exit scroll.");

            var route = new GameObject("Phase 2 Objective Route").AddComponent<Phase2Route>();
            route.transform.SetParent(root, false);
            route.Configure(inventory, null, exitLock);
            var trigger = new GameObject("Side exit completion zone", typeof(BoxCollider), typeof(Phase2ExitTrigger));
            trigger.transform.SetParent(root);
            trigger.transform.position = new Vector3(9.65f, 1f, 23.82f);
            trigger.GetComponent<BoxCollider>().size = new Vector3(1.2f, 2f, 2.0f);
            trigger.GetComponent<BoxCollider>().isTrigger = true;
            trigger.GetComponent<Phase2ExitTrigger>().Configure(route);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[No Way Out] Phase 2 interactions installed in Foundation. Building geometry unchanged.");
        }

        [MenuItem("No Way Out/Validate Phase 2 Interactions")]
        public static void Validate()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var route = UnityEngine.Object.FindFirstObjectByType<Phase2Route>();
            var hud = UnityEngine.Object.FindFirstObjectByType<ExplorationHUD>();
            var pickups = UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            var locks = UnityEngine.Object.FindObjectsByType<CodeLockInteractable>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            var doors = UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            if (player == null || route == null || hud == null || pickups.Length < 5 || locks.Length != 2 || doors.Length < 24)
                throw new InvalidOperationException("Phase 2 scene is missing required gameplay objects.");
            foreach (var pickup in pickups)
                if (pickup.GetComponentInChildren<MeshRenderer>(true) == null ||
                    pickup.GetComponentInChildren<Collider>() == null)
                    throw new InvalidOperationException("Pickup is not a usable 3D object: " + pickup.name);
            foreach (var codeLock in locks)
                if (codeLock.GetComponentInChildren<MeshRenderer>() == null ||
                    codeLock.GetComponentInChildren<Collider>() == null)
                    throw new InvalidOperationException("Code lock is not a usable 3D object: " + codeLock.name);
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            Physics.SyncTransforms();
            var bottom = player.transform.position + Vector3.up * .31f;
            var top = player.transform.position + Vector3.up * 1.49f;
            var overlaps = Physics.OverlapCapsule(bottom, top, .28f)
                .Where(c => !c.transform.IsChildOf(player.transform) &&
                    c.transform.root.name != GameplayRoot).Select(c => c.name).Distinct().ToArray();
            controller.enabled = true;
            if (overlaps.Length > 0)
                throw new InvalidOperationException("Room 101 start intersects architecture: " +
                    string.Join(", ", overlaps));
            if (!Physics.Raycast(player.transform.position + Vector3.up * .3f, Vector3.down,
                    out var groundHit, 1f))
                throw new InvalidOperationException("No walkable floor under the classroom start.");
            if (!Physics.Raycast(new Vector3(11.7f, 1.35f, 22.65f), Vector3.left,
                    out var keypadHit, 1.5f) || keypadHit.collider.name != "Side exit keypad")
                throw new InvalidOperationException("Side exit keypad is obstructed from the interior.");
            Debug.Log("[No Way Out] Phase 2 validation passed: " + pickups.Length + " pickups, " +
                locks.Length + " locks, " + doors.Length + " swinging doors; spawn floor " +
                groundHit.collider.name + ".");
        }

        static Material Material(string name, Color color)
        {
            var path = "Assets/Game/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void CreateHUD(FirstPersonMotor motor)
        {
            if (UnityEngine.Object.FindFirstObjectByType<ExplorationHUD>() != null) return;
            var canvasObject = new GameObject("ExplorationHUD", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(root, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(.02f, .04f, .06f, .94f);
            var pauseText = new GameObject("PauseText", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            pauseText.transform.SetParent(panel.transform, false);
            pauseText.text = "PAUSED\nPress ENTER or ESC to resume";
            pauseText.fontSize = 36;
            pauseText.alignment = TextAlignmentOptions.Center;
            pauseText.color = Color.white;
            var textRect = pauseText.rectTransform;
            textRect.anchorMin = textRect.anchorMax = new Vector2(.5f, .5f);
            textRect.sizeDelta = new Vector2(800, 180);
            panel.SetActive(false);
            canvasObject.AddComponent<ExplorationHUD>().Configure(motor, panel);
        }

        static GameObject Box(string name, Vector3 position, Vector3 scale, Material material,
            Transform parent = null, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent ?? root);
            go.transform.position = position;
            var parentScale = go.transform.parent.lossyScale;
            go.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y,
                scale.z / parentScale.z);
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cylinder(string name, Vector3 position, float diameter, float length,
            Material material, Transform parent = null, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent ?? root);
            go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
            var lossy = go.transform.parent.lossyScale;
            go.transform.localScale = new Vector3(diameter / lossy.x, (length * .5f) / lossy.y,
                diameter / lossy.z);
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Pickup(string name, Vector3 position, string id, string message,
            float targetRadius = .42f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.position = position;
            var pickup = go.AddComponent<PickupInteractable>();
            pickup.Configure(id, message);
            var target = go.GetComponent<SphereCollider>();
            target.radius = targetRadius;
            target.isTrigger = true;
            return go;
        }

        static void Label(Transform parent, string value, Vector3 position, Quaternion rotation, float size)
        {
            var go = new GameObject(value).AddComponent<TextMeshPro>();
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(position, rotation);
            var parentScale = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
            go.text = value;
            go.fontSize = size;
            go.alignment = TextAlignmentOptions.Center;
            go.color = Color.white;
            go.rectTransform.sizeDelta = new Vector2(1.6f, .55f);
        }

        static GameObject Note(string name, Vector3 position, string id, string message, string inscription)
        {
            var note = Pickup(name, position, id, message, .48f);
            Box(name + " paper body", position, new Vector3(.43f, .035f, .29f), paper, note.transform, false);
            Cylinder(name + " rolled edge left", position + new Vector3(-.205f, .012f, 0f), .055f, .31f,
                paper, note.transform, Quaternion.Euler(90, 0, 0));
            Cylinder(name + " rolled edge right", position + new Vector3(.205f, .012f, 0f), .055f, .31f,
                paper, note.transform, Quaternion.Euler(90, 0, 0));
            Label(note.transform, inscription, position + Vector3.up * .035f,
                Quaternion.Euler(90, 0, 0), .12f);
            return note;
        }

        static void CreateClassroomPickups()
        {
            var desk = Box("Room 203 classroom desk", new Vector3(28.6f, 4.49f, 1.5f),
                new Vector3(1.3f, .08f, .7f), dark);
            foreach (float x in new[] { 28.03f, 29.17f })
                foreach (float z in new[] { 1.22f, 1.78f })
                    Box("Classroom desk leg", new Vector3(x, 4.15f, z),
                        new Vector3(.06f, .66f, .06f), metal, desk.transform);
            var hidePoint = new GameObject("Classroom desk hide point").transform;
            hidePoint.SetParent(root);
            hidePoint.position = new Vector3(28.6f, 3.84f, 1.5f);
            desk.AddComponent<HidingSpotInteractable>().Configure(hidePoint);
            var keyPosition = new Vector3(28.15f, 4.57f, 1.28f);
            var key = Pickup("Room 203 3D brass key", keyPosition, "classroom-key",
                "Classroom key found. The door can now be opened.", .38f);
            Box("Key shaft", keyPosition + new Vector3(.045f, .005f, 0), new Vector3(.20f, .035f, .035f), metal, key.transform, false);
            Cylinder("Key bow", keyPosition + new Vector3(-.095f, .005f, 0), .13f, .035f,
                metal, key.transform, Quaternion.Euler(90, 0, 0));
            Box("Key tooth one", keyPosition + new Vector3(.13f, -.026f, 0), new Vector3(.035f, .045f, .035f), metal, key.transform, false);
            Box("Key tooth two", keyPosition + new Vector3(.19f, -.02f, 0), new Vector3(.035f, .035f, .035f), metal, key.transform, false);

            var torchPosition = new Vector3(28.7f, 4.59f, 1.5f);
            var torch = Pickup("3D flashlight", torchPosition, "flashlight",
                "Flashlight found. Press F to switch it on or off.", .4f);
            Cylinder("Flashlight barrel", torchPosition, .10f, .30f, dark, torch.transform, Quaternion.Euler(0, 0, 90));
            Cylinder("Flashlight head", torchPosition + new Vector3(.135f, 0, 0), .14f, .08f, metal, torch.transform, Quaternion.Euler(0, 0, 90));
            Cylinder("Flashlight lens", torchPosition + new Vector3(.18f, 0, 0), .105f, .012f, paper, torch.transform, Quaternion.Euler(0, 0, 90));
            Box("Flashlight grip", torchPosition + new Vector3(-.02f, -.045f, 0), new Vector3(.11f, .035f, .085f), green, torch.transform, false);
            Box("Flashlight switch", torchPosition + new Vector3(-.04f, .052f, 0), new Vector3(.04f, .018f, .035f), red, torch.transform, false);

            var bandagePosition = new Vector3(29.08f, 4.59f, 1.7f);
            var bandage = Pickup("3D bandage pack", bandagePosition, "bandage",
                "Bandage collected. Press H to heal when injured.", .4f);
            Box("Bandage folded pad", bandagePosition, new Vector3(.22f, .09f, .17f), paper, bandage.transform, false);
            Box("Bandage raised cross vertical", bandagePosition + Vector3.up * .05f, new Vector3(.05f, .012f, .14f), red, bandage.transform, false);
            Box("Bandage raised cross horizontal", bandagePosition + Vector3.up * .05f, new Vector3(.15f, .012f, .05f), red, bandage.transform, false);
            Box("Bandage wrap strap", bandagePosition + new Vector3(0, .047f, .073f), new Vector3(.20f, .018f, .025f), metal, bandage.transform, false);
        }

        static void CreateGroundPickups()
        {
            var vaultNote = Note("Vault code note", new Vector3(14.65f, .835f, 24.5f), "vault-note",
                "The vault code is 2031. Look near the registrar's desk.", "VAULT 2031");
            vaultNote.SetActive(false);
            var kitPosition = new Vector3(14.25f, .91f, 24.5f);
            var kit = Pickup("3D emergency medical case", kitPosition, "emergency-kit",
                "Emergency kit collected. Press H to heal when injured.", .48f);
            Box("Kit hard shell", kitPosition, new Vector3(.42f, .24f, .31f), green, kit.transform, false);
            Box("Kit lid seam", kitPosition + Vector3.up * .075f, new Vector3(.43f, .025f, .32f), metal, kit.transform, false);
            Box("Kit raised cross vertical", kitPosition + new Vector3(0, .14f, -.161f), new Vector3(.06f, .10f, .018f), paper, kit.transform, false);
            Box("Kit raised cross horizontal", kitPosition + new Vector3(0, .14f, -.16f), new Vector3(.15f, .055f, .02f), red, kit.transform, false);
            Box("Kit handle", kitPosition + Vector3.up * .18f, new Vector3(.18f, .035f, .045f), dark, kit.transform, false);
            Box("Kit latch", kitPosition + new Vector3(0, -.02f, -.168f), new Vector3(.07f, .055f, .018f), metal, kit.transform, false);
        }

        static void MoveStartingSupplies()
        {
            var supplyNames = new[] { "Room 203 classroom desk", "Classroom desk hide point",
                "Room 203 3D brass key", "3D flashlight", "3D bandage pack" };
            var offset = new Vector3(-8.6f, -3.78f, 30.7f);
            foreach (var name in supplyNames)
            {
                var item = root.Find(name);
                if (item == null) throw new InvalidOperationException("Starting supply is missing: " + name);
                item.position += offset;
                item.name = item.name.Replace("Room 203", "Room 101");
            }
        }

        static void ConfigureStartingDoors()
        {
            foreach (var name in new[] { "Door_room101-north", "Door_room101-south" })
            {
                var doorway = GameObject.Find(name);
                if (doorway == null) throw new InvalidOperationException("Starting doorway is missing: " + name);
                foreach (var door in doorway.GetComponentsInChildren<SwingDoorInteractable>())
                {
                    var properties = new SerializedObject(door);
                    var pivot = (Transform)properties.FindProperty("hinge").objectReferenceValue;
                    if (properties.FindProperty("startsOpen").boolValue)
                        pivot.localRotation *= Quaternion.Euler(0, -properties.FindProperty("openAngle").floatValue, 0);
                    properties.FindProperty("startsOpen").boolValue = false;
                    properties.FindProperty("requiredKeyId").stringValue = "classroom-key";
                    properties.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static SwingDoorInteractable CreateSideExitDoor()
        {
            var hinge = new GameObject("Side exit door hinge").transform;
            hinge.SetParent(root);
            var direction = Vector3.back;
            hinge.SetPositionAndRotation(new Vector3(10.68f, 0f, 24.72f),
                Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up)));
            var leaf = Box("Side exit door leaf", hinge.position + direction * .87f + Vector3.up * 1.15f,
                new Vector3(1.72f, 2.3f, .05f), dark, hinge);
            leaf.transform.rotation = hinge.rotation;
            Box("Side exit handle", hinge.position + direction * 1.52f + Vector3.up * 1.06f,
                new Vector3(.06f, .06f, .14f), metal, leaf.transform, false);
            var door = hinge.gameObject.AddComponent<SwingDoorInteractable>();
            door.Configure(hinge, 90f, false, null, true);
            return door;
        }

        static void WireExistingDoors()
        {
            var doors = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Where(t => t.name.StartsWith("Door_", StringComparison.Ordinal)).ToArray();
            int count = 0;
            foreach (var door in doors)
            {
                var jambs = door.Cast<Transform>().Where(c => c.name == "DoorJamb").ToArray();
                if (jambs.Length < 2) continue;
                var leaves = door.Cast<Transform>().Where(c => c.name == "OpenDoorLeaf").ToArray();
                var handles = door.Cast<Transform>().Where(c => c.name == "DoorHandle").ToArray();
                foreach (var leaf in leaves)
                {
                    if (leaf.GetComponentInParent<SwingDoorInteractable>() != null) continue;
                    var handle = handles.OrderBy(h => Vector3.Distance(h.position, leaf.position)).FirstOrDefault();
                    if (handle == null) continue;
                    var width = leaf.localScale.x;
                    var handleSide = Mathf.Sign(Vector3.Dot(handle.position - leaf.position, leaf.right));
                    var hingePoint = leaf.position - leaf.right * handleSide * width * .5f;
                    var near = jambs.OrderBy(j => Vector3.Distance(j.position, hingePoint)).First();
                    var far = jambs.OrderByDescending(j => Vector3.Distance(j.position, hingePoint)).First();
                    var closedDirection = (far.position - near.position).normalized;
                    var openDirection = (leaf.position - hingePoint).normalized;
                    float angle = Vector3.SignedAngle(closedDirection, openDirection, Vector3.up);
                    var pivot = new GameObject(door.name + " hinge").transform;
                    pivot.SetParent(door);
                    pivot.SetPositionAndRotation(hingePoint, leaf.rotation);
                    leaf.SetParent(pivot, true);
                    handle.SetParent(pivot, true);
                    pivot.gameObject.AddComponent<SwingDoorInteractable>().Configure(pivot, angle, true);
                    count++;
                }
            }
            Debug.Log("[No Way Out] Wired " + count + " existing 3D door leaves.");
        }

        static void WireHidingDesk()
        {
            var desk = GameObject.Find("registrarOfficeDesk");
            if (desk == null) return;
            var point = new GameObject("Registrar desk hide point").transform;
            point.SetParent(root);
            point.SetPositionAndRotation(new Vector3(desk.transform.position.x, .06f,
                desk.transform.position.z), Quaternion.identity);
            (desk.GetComponent<HidingSpotInteractable>() ?? desk.AddComponent<HidingSpotInteractable>()).Configure(point);
        }
    }
}
