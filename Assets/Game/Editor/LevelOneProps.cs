using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace HollowHalls.Editor
{
    internal static class GameplayProps
    {
        internal const int AgentType = 1729128188;
        internal static Transform root;
        internal static Material wood, metal, brass, paper, dark, red, green, glass;
        internal static void UseRoot(Transform parent)
        {
            root = parent;
            wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Wood.mat");
            metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Metal.mat");
            brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Brass.mat");
            paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Paper.mat");
            dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Dark.mat");
            red = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Red.mat");
            green = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_Green.mat");
            glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level1_BarrierGlass.mat");
        }
        internal static Material Material(string name, Color color, string prefix = "Level1")
        {
            string path = "Assets/Game/Materials/" + prefix + "_" + name + ".mat";
            var value = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (value == null)
            {
                value = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(value, path);
            }
            value.SetColor("_BaseColor", color);
            value.SetFloat("_Smoothness", .23f);
            if (name == "Metal" || name == "Brass") value.SetFloat("_Metallic", .65f);
            EditorUtility.SetDirty(value);
            return value;
        }
        internal static GameObject Group(string name, Vector3 position, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? root, false);
            go.transform.position = position;
            return go;
        }
        internal static GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 size,
            Material material, Transform parent, bool collision)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent ?? root, true);
            go.transform.position = position;
            var scale = go.transform.parent.lossyScale;
            go.transform.localScale = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        internal static GameObject Box(string name, Vector3 position, Vector3 size, Material material,
            Transform parent = null, bool collision = true) => Shape(name, PrimitiveType.Cube, position, size, material, parent, collision);
        internal static GameObject Cylinder(string name, Vector3 position, float width, float height,
            Material material, Transform parent, Quaternion? rotation = null)
        {
            var go = Shape(name, PrimitiveType.Cylinder, position, new Vector3(width, height * .5f, width), material, parent, false);
            go.transform.rotation = rotation ?? Quaternion.identity;
            return go;
        }
        internal static TMP_Text Label(Transform parent, string text, Vector3 position, Quaternion rotation,
            float fontSize, float width, float height)
        {
            var label = new GameObject("Label " + text.Split('\n')[0]).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, true);
            label.transform.SetPositionAndRotation(position, rotation);
            var scale = parent.lossyScale;
            label.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            label.font = TMP_Settings.defaultFontAsset;
            const string textMaterialPath = "Assets/Game/Materials/Level1_WorldText.mat";
            var textMaterial = AssetDatabase.LoadAssetAtPath<Material>(textMaterialPath);
            if (textMaterial == null)
            {
                textMaterial = new Material(label.fontSharedMaterial);
                // World labels are paired on glass barriers; hide each label's mirrored back face.
                textMaterial.SetFloat("_CullMode", 2);
                AssetDatabase.CreateAsset(textMaterial, textMaterialPath);
            }
            label.fontSharedMaterial = textMaterial;
            label.fontSize = fontSize;
            label.color = new Color(.9f, .93f, .91f);
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, height);
            label.raycastTarget = false;
            return label;
        }
        internal static PickupInteractable Pickup(string name, string id, Vector3 position, string message, bool clue = false)
        {
            var go = Group(name, position);
            var pickup = go.AddComponent<PickupInteractable>();
            pickup.Configure(id, message, name, clue);
            var target = go.GetComponent<SphereCollider>();
            target.radius = .27f;
            target.isTrigger = true;
            return pickup;
        }
        internal static void Key(string name, string id, Vector3 position, string tag, Material tagMaterial, string message)
        {
            var pickup = Pickup(name, id, position, message);
            var parent = pickup.transform;
            // An open ring, bow, shaft, teeth and tagged destination read as a real key in 3D.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2 / 12;
                var segment = Box("Key ring segment", position + new Vector3(Mathf.Cos(angle) * .06f, 0, Mathf.Sin(angle) * .06f),
                    new Vector3(.034f, .013f, .013f), brass, parent, false);
                segment.transform.rotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg + 90, 0);
            }
            Cylinder("Key bow", position + new Vector3(.08f, 0, 0), .075f, .022f, brass, parent);
            Box("Key shaft", position + new Vector3(.17f, 0, 0), new Vector3(.16f, .02f, .022f), brass, parent, false);
            for (int i = 0; i < 3; i++)
                Box("Key tooth", position + new Vector3(.20f + i * .023f, 0, .021f), new Vector3(.014f, .021f, .038f), brass, parent, false);
            Box("Key destination tag", position + new Vector3(-.11f, -.004f, 0), new Vector3(.15f, .015f, .08f), tagMaterial, parent, false);
            Label(parent, tag, position + new Vector3(-.11f, .006f, 0), Quaternion.Euler(90, 0, 0), .19f, .14f, .065f);
        }
        internal static void Note(string name, string id, Vector3 position, string contents)
        {
            var parent = Pickup(name, id, position, contents, true).transform;
            Box("Folded note paper", position, new Vector3(.36f, .018f, .25f), paper, parent, false);
            Cylinder("Curled paper edge", position + new Vector3(-.18f, .012f, 0), .04f, .26f, paper, parent, Quaternion.Euler(90, 0, 0));
            Box("Old red paper stain", position + new Vector3(.12f, .01f, .07f), new Vector3(.045f, .002f, .026f), red, parent, false);
            Label(parent, name.ToUpperInvariant() + "\n[E] READ", position + Vector3.up * .012f,
                Quaternion.Euler(90, 0, 0), .22f, .30f, .18f);
        }
        internal static void Desk(string name, Vector3 center)
        {
            var parent = Group(name, center).transform;
            Box("Wood desktop", center, new Vector3(1.3f, .08f, .70f), wood, parent);
            foreach (float x in new[] { -.56f, .56f })
                foreach (float z in new[] { -.27f, .27f })
                      Box("Steel desk leg", new Vector3(center.x + x, center.y - .38f, center.z + z), new Vector3(.055f, .70f, .055f), metal, parent);
        }
        internal static void Opening()
        {
            Desk("Room 101 starting desk", new Vector3(20f, .70f, 32.2f));
            var chair = Group("Room 101 starting chair", new Vector3(20.5f, 0, 31.15f)).transform;
            Box("Chair seat", chair.position + Vector3.up * .45f, new Vector3(.48f, .07f, .47f), wood, chair, false);
            Box("Chair back", chair.position + new Vector3(0, .9f, -.22f), new Vector3(.47f, .6f, .055f), wood, chair, false);
            foreach (float x in new[] { -.2f, .2f })
                foreach (float z in new[] { -.19f, .19f })
                    Box("Chair leg", chair.position + new Vector3(x, .22f, z), new Vector3(.04f, .44f, .04f), metal, chair, false);
            var restraint = Group("Loosen wrist ties", new Vector3(20.25f, 1.12f, 31.7f));
            restraint.AddComponent<RestraintInteractable>();
            var collider = restraint.AddComponent<SphereCollider>();
            collider.radius = .36f;
            collider.isTrigger = true;
            foreach (float x in new[] { -.14f, .14f })
            {
                Cylinder("Cloth wrist loop", restraint.transform.position + new Vector3(x, 0, 0), .11f, .05f, paper, restraint.transform, Quaternion.Euler(90, 0, 0));
                Box("Loose cloth end", restraint.transform.position + new Vector3(x, -.05f, .05f), new Vector3(.045f, .12f, .012f), paper, restraint.transform, false);
            }
        }
        internal static void Flashlight(Vector3 p)
        {
            var parent = Pickup("Flashlight", "flashlight", p, "Flashlight collected. F switches it on and off.").transform;
            Cylinder("Torch body", p, .10f, .30f, dark, parent, Quaternion.Euler(0, 0, 90));
            Cylinder("Torch head", p + Vector3.right * .16f, .14f, .08f, metal, parent, Quaternion.Euler(0, 0, 90));
            Cylinder("Torch lens", p + Vector3.right * .205f, .11f, .01f, paper, parent, Quaternion.Euler(0, 0, 90));
            Box("Torch switch", p + Vector3.up * .06f, new Vector3(.045f, .02f, .04f), red, parent, false);
        }
        internal static void Bandage(Vector3 p, string id)
        {
            var parent = Pickup("Bandage", id, p, "Bandage collected. H uses a medical supply when injured.").transform;
            Cylinder("Gauze roll", p, .14f, .16f, paper, parent, Quaternion.Euler(0, 0, 90));
            Box("Gauze loose flap", p + new Vector3(.04f, -.05f, .07f), new Vector3(.15f, .025f, .18f), paper, parent, false);
        }
        internal static void OptionalRoomCoverage(string prefix = "l1")
        {
            var plan = GroundFloorPlan.Load();
            foreach (var room in plan.rooms)
            {
                if (room.id == "room101") continue;
                var points = room.points.Select(p => plan.World(p)).ToArray();
                var center = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Length;
                var position = new Vector3(center.x, .085f, center.z);
                var parent = Pickup("Coin - " + room.label, prefix + ".coin." + room.id, position,
                    "Escape token found. Each token is rewarded once.").transform;
                Cylinder("Reward coin", position, .12f, .018f, brass, parent);
                Label(parent, "N", position + Vector3.up * .012f, Quaternion.Euler(90, 0, 0), .3f, .08f, .08f);
            }
            Desk("Clinic medicine trolley", new Vector3(27.2f, .74f, 23.1f));
            var kitPos = new Vector3(27.1f, .94f, 23.1f);
            var kit = Pickup("Emergency kit", "emergency-kit", kitPos, "Emergency kit collected. H heals when injured.").transform;
            Box("Medical case", kitPos, new Vector3(.34f, .23f, .25f), green, kit, false);
            Box("Medical case handle", kitPos + Vector3.up * .16f, new Vector3(.16f, .035f, .04f), metal, kit, false);
            Box("Case lid", kitPos + Vector3.up * .09f, new Vector3(.35f, .025f, .26f), dark, kit, false);
            Box("Medical cross", kitPos + Vector3.back * .13f, new Vector3(.12f, .035f, .02f), paper, kit, false);
            Box("Medical cross", kitPos + Vector3.back * .131f, new Vector3(.035f, .12f, .02f), paper, kit, false);
            var bottlePos = new Vector3(27.5f, .93f, 23.1f);
            var bottle = Pickup("Medicine", "medicine", bottlePos, "Medicine collected. H uses a medical supply when injured.").transform;
            Cylinder("Medicine bottle", bottlePos, .095f, .18f, brass, bottle);
            Cylinder("Bottle cap", bottlePos + Vector3.up * .10f, .1f, .035f, paper, bottle);
            var batteryPos = new Vector3(17.1f, .2f, 4.4f);
            var battery = Pickup("Spare batteries", "battery", batteryPos, "Spare batteries collected.").transform;
            Cylinder("Battery casing", batteryPos, .065f, .17f, dark, battery);
            Cylinder("Battery terminal", batteryPos + Vector3.up * .09f, .026f, .015f, brass, battery);
            Bandage(new Vector3(4.8f, .15f, 45.2f), prefix + ".kitchen_bandage");
            Bandage(new Vector3(25.7f, .85f, 18), prefix + ".faculty_bandage");
            Note("Stock Room survival note", prefix + ".stock_note", new Vector3(22.7f, .12f, 44.8f),
                prefix == "l1" ? "You can search quieter rooms for supplies. Read the label on every key. " +
                "Administration and Registrar need different keys. Optional supplies do not unlock restricted floors." :
                "Spare supplies can keep you alive on the return journeys. The Clinic has medicine. " +
                "Dean's upstairs access key opens second-floor stair barriers; it does not open the third floor or underground.");
        }
        internal static HidingSpotInteractable Closet(Vector3? position = null, string name = "HRM hiding closet", bool intro = true)
        {
            var p = position ?? new Vector3(26.85f, 0, 46.35f);
            var parent = Group(name, p).transform;
            Box("Closet back", p + new Vector3(0, 1.1f, .42f), new Vector3(1.25f, 2.2f, .07f), wood, parent);
            foreach (float x in new[] { -.60f, .60f })
                Box("Closet side", p + new Vector3(x, 1.1f, 0), new Vector3(.07f, 2.2f, .9f), wood, parent);
            Box("Closet top", p + Vector3.up * 2.2f, new Vector3(1.28f, .08f, .95f), wood, parent);
            Box("Closet base", p + Vector3.up * .07f, new Vector3(1.28f, .10f, .95f), wood, parent);
            // Leave a visible opening and slats so a hidden player can watch the hallway.
            Box("Closet left door", p + new Vector3(-.35f, 1.1f, -.47f), new Vector3(.50f, 2.1f, .06f), dark, parent);
            Box("Closet right door", p + new Vector3(.43f, 1.1f, -.47f), new Vector3(.30f, 2.1f, .06f), dark, parent);
            Box("Closet handle", p + new Vector3(-.15f, 1.05f, -.52f), new Vector3(.035f, .13f, .035f), brass, parent, false);
            var target = parent.gameObject.AddComponent<BoxCollider>();
            target.center = new Vector3(0, 1, -.2f);
            target.size = new Vector3(1.2f, 2, 1f);
            target.isTrigger = true;
            var point = Group("Closet concealed point", p + new Vector3(0, .1f, -.03f), parent).transform;
            point.rotation = Quaternion.Euler(0, 180, 0);
            var leave = Group("Closet clear exit", p + new Vector3(0, .06f, -1.25f), parent).transform;
            var spot = parent.gameObject.AddComponent<HidingSpotInteractable>();
            spot.Configure(point, intro, leave);
            spot.SetPrompt("Hide inside the closet");
            Label(parent, "HIDING CLOSET\n[E]", p + new Vector3(0, 1.7f, -.52f), Quaternion.identity, .9f, .9f, .3f);
            return spot;
        }
        internal static void Trigger(string name, Vector3 position, Vector3 size, string id, bool onExit = false, string required = null)
        {
            var go = Group(name, position);
            var collider = go.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            go.AddComponent<LevelOneEventTrigger>().Configure(id, onExit, required);
        }
        internal static GameObject Barrier(string name, Vector3 position, float width, float yaw, string message)
        {
            var panel = Box(name, position, new Vector3(width, 3.65f, .14f), glass);
            panel.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var right = panel.transform.right;
            foreach (float x in new[] { -width * .5f, width * .5f })
                Box("Barrier edge", position + right * x, new Vector3(.035f, 3.65f, .035f), metal, panel.transform, false);
            foreach (float side in new[] { -1f, 1f })
            {
                var normal = panel.transform.forward * side;
                Label(panel.transform, message, position + normal * .09f,
                    Quaternion.LookRotation(-normal), 1.3f, Mathf.Max(width - .15f, 1.1f), .8f);
            }
            return panel;
        }
        internal static void Barriers()
        {
            Barrier("Gate upstairs - registrar curved stair", new Vector3(11.82f, 1.74f, 20.95f), 2.5f, 0,
                "SECOND FLOOR LOCKED\nAvailable in Level 2");
            Barrier("Gate upstairs - admission stair", new Vector3(9.28f, 1.74f, 30.14f), 1.85f, 90,
                "SECOND FLOOR LOCKED\nAvailable in Level 2");
            Barrier("Gate underground - admission stair", new Vector3(9.22f, 1.65f, 33.06f), 1.9f, 90,
                "UNDERGROUND LOCKED\nAvailable in Level 4");
            Barrier("Gate underground - vehicle ramp", new Vector3(2.18f, 1.74f, 18.28f), 4.25f, 0,
                "UNDERGROUND LOCKED\nAvailable in Level 4");
            Barrier("Gate third floor - curved upper stair", new Vector3(11.5f, 5.45f, 13.3f), 3.1f, 0,
                "THIRD FLOOR LOCKED\nAvailable in Level 3");
            Barrier("Gate third floor - janitorial stair", new Vector3(38.65f, 5.45f, 20.15f), 2.5f, 0,
                "THIRD FLOOR LOCKED\nAvailable in Level 3");
            var gym = GameObject.Find("Open gym gate leaf")?.GetComponent<Renderer>();
            if (gym != null) Barrier("Gate gym", gym.bounds.center, Mathf.Max(2.8f, gym.bounds.size.x), 0,
                "GYM LOCKED\nAvailable in Level 5");
        }
        internal static SwingDoorInteractable SideExitDoor()
        {
            var hinge = Group("Level 1 side exit hinge", new Vector3(10.68f, 0, 24.72f)).transform;
            hinge.rotation = Quaternion.Euler(0, 90, 0);
            var leaf = Box("Side exit door leaf", new Vector3(10.68f, 1.15f, 23.86f), new Vector3(1.72f, 2.3f, .06f), dark, hinge);
            leaf.transform.rotation = hinge.rotation;
            Box("Exit handle", new Vector3(10.75f, 1.1f, 23.23f), new Vector3(.12f, .04f, .12f), brass, leaf.transform, false);
            var door = hinge.gameObject.AddComponent<SwingDoorInteractable>();
            door.Configure(hinge, 90f, false, null, true);
            return door;
        }
        internal static LevelOnePatrol Enemy(string name, Vector3 position, Vector3[] patrolPoints, Vector3 retreat)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas)) throw new InvalidOperationException("Enemy spawn not walkable: " + name);
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (!NavMesh.SamplePosition(patrolPoints[i], out var waypoint, 2f, NavMesh.AllAreas) ||
                    Mathf.Abs(waypoint.position.y - patrolPoints[i].y) > .7f)
                    throw new InvalidOperationException("Stair patrol waypoint is not on the intended floor: " + name + " point " + i + " at " + patrolPoints[i]);
                patrolPoints[i] = waypoint.position;
            }
            var parent = Group(name, hit.position);
            var agent = parent.AddComponent<NavMeshAgent>();
            agent.agentTypeID = AgentType;
            agent.radius = .28f; agent.height = 1.8f; agent.speed = 1.35f;
            agent.angularSpeed = 160; agent.acceleration = 9; agent.stoppingDistance = .45f;
            var skin = Material("EnemySkin", new Color(.35f, .32f, .27f));
            var cloth = Material("EnemyCloth", new Color(.16f, .13f, .11f));
            var body = Shape("Temporary humanoid torso", PrimitiveType.Capsule, hit.position + Vector3.up * 1.1f,
                new Vector3(.46f, .38f, .30f), cloth, parent.transform, false);
            Shape("Temporary head", PrimitiveType.Sphere, hit.position + Vector3.up * 1.68f,
                new Vector3(.26f, .31f, .25f), skin, parent.transform, false);
            foreach (float x in new[] { -.12f, .12f })
                Shape("Temporary leg", PrimitiveType.Capsule, hit.position + new Vector3(x, .4f, 0),
                    new Vector3(.15f, .40f, .17f), dark, parent.transform, false);
            var left = Shape("Temporary left arm", PrimitiveType.Capsule, hit.position + new Vector3(-.3f, 1.1f, 0),
                new Vector3(.14f, .36f, .14f), skin, parent.transform, false);
            var right = Shape("Temporary right arm", PrimitiveType.Capsule, hit.position + new Vector3(.3f, 1.1f, 0),
                new Vector3(.14f, .36f, .14f), skin, parent.transform, false);
            var source = parent.AddComponent<AudioSource>();
            source.spatialBlend = 1; source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1; source.maxDistance = 16; source.playOnAwake = false;
            var patrol = parent.AddComponent<LevelOnePatrol>();
            patrol.Configure(patrolPoints, retreat, left.transform, right.transform);
            return patrol;
        }
        internal static void CreateHUD(FirstPersonMotor player)
        {
            var go = Group("ExplorationHUD", Vector3.zero);
            go.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(go.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(.02f, .04f, .06f, .95f);
            var text = new GameObject("PauseText").AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(panel.transform, false);
            text.text = "PAUSED\nENTER or ESC to resume\nProgress is saved automatically.";
            text.fontSize = 30; text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, .5f);
            text.rectTransform.sizeDelta = new Vector2(800, 180);
            panel.SetActive(false);
            go.AddComponent<ExplorationHUD>().Configure(player, panel);
        }
    }
}
