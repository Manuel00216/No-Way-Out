using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    public static partial class LevelFourInstaller
    {
        static GameObject Tube(string name, IReadOnlyList<Vector3> points, float radius, Material material, Transform parent)
        {
            const int sides = 8;
            var vertices = new Vector3[points.Count * sides]; var indices = new List<int>();
            for (int i = 0; i < points.Count; i++)
            {
                var tangent = (points[Mathf.Min(points.Count - 1, i + 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                var right = Vector3.Cross(tangent, Mathf.Abs(tangent.y) > .9f ? Vector3.forward : Vector3.up).normalized;
                var up = Vector3.Cross(right, tangent).normalized;
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * Mathf.PI * 2 / sides;
                    vertices[i * sides + j] = points[i] + radius * (Mathf.Cos(angle) * right + Mathf.Sin(angle) * up);
                    if (i == points.Count - 1) continue;
                    int a = i * sides + j, b = i * sides + (j + 1) % sides, c = a + sides, d = b + sides;
                    indices.AddRange(new[] { a, c, b, b, c, d });
                }
            }
            for (int j = 1; j < sides - 1; j++)
            { indices.AddRange(new[] { 0, j + 1, j }); int end = (points.Count - 1) * sides; indices.AddRange(new[] { end, end + j, end + j + 1 }); }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = "Assets/Game/Meshes/Level4_" + name.Replace(" ", "_") + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
            else { EditorUtility.CopySerialized(mesh, saved); UnityEngine.Object.DestroyImmediate(mesh); EditorUtility.SetDirty(saved); }
            var go = Group(name, parent.position, parent); go.AddComponent<MeshFilter>().sharedMesh = saved; go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static void BuildCrowbar(Vector3 position, Transform container)
        {
            var pickup = Pickup("Crowbar", "l4.crowbar", position, "Crowbar found. Reuse it on Room 303's boards and the underground exit boards.");
            pickup.transform.SetParent(container, true);
            Tube("Crowbar painted hex shaft", new[] { new Vector3(-.20f, .035f, 0), new Vector3(.20f, .035f, 0) }, .019f, red, pickup.transform);
            for (int fork = -1; fork <= 1; fork += 2)
            {
                var curve = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                { float a = i * Mathf.PI * .8f / 12; curve.Add(new Vector3(-.20f - Mathf.Sin(a) * .075f, .035f + (1 - Mathf.Cos(a)) * .065f, fork * .014f)); }
                Tube("Crowbar fork " + (fork < 0 ? "left" : "right"), curve, .011f, metal, pickup.transform);
            }
            Tube("Crowbar pry bend", new[] { new Vector3(.19f,.035f,0), new Vector3(.235f,.015f,0), new Vector3(.27f,.008f,0) }, .016f, metal, pickup.transform);
            var tip = Box("Flattened pry tip", position + new Vector3(.28f,.008f,0), new Vector3(.08f,.012f,.046f), metal, pickup.transform, false);
            tip.transform.rotation = Quaternion.Euler(0,0,8);
            pickup.GetComponent<SphereCollider>().radius = .32f;
        }

        internal static BoardObstructionInteractable BuildBoards(string name, Vector3 position, Quaternion rotation, float width, string eventId)
        {
            var group = Group(name, position).transform;
            float[] heights = { .32f, 1.22f, 1.85f, 1.05f };
            float[] angles = { 0, 7, -3, 32 };
            for (int i = 0; i < heights.Length; i++)
            {
                var center = position + new Vector3(0, heights[i], -.07f - i * .012f);
                var plank = Box("Removable timber plank " + (i + 1), center, new Vector3(width, .19f, .065f), wood, group, false);
                plank.transform.rotation = Quaternion.Euler(0, 0, angles[i]);
                foreach (float side in new[] { -1f, 1f })
                    Cylinder("Plank nail head", center + plank.transform.right * (side * (width * .5f - .075f)) + Vector3.back * .04f,
                        .025f, .012f, metal, group, Quaternion.Euler(90, 0, 0));
            }
            var collider = group.gameObject.AddComponent<BoxCollider>(); collider.center = Vector3.up * 1.1f; collider.size = new Vector3(width, 2.22f, .20f);
            var boards = group.gameObject.AddComponent<BoardObstructionInteractable>(); boards.Configure(eventId);
            group.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var obstacle = group.gameObject.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box; obstacle.center = collider.center; obstacle.size = collider.size; obstacle.carving = true;
            Box("Board notice backing", position + new Vector3(0, .72f, -.21f), new Vector3(Mathf.Min(width - .1f, .95f),.24f,.025f), dark, group, false);
            Label(group, "NAILED SHUT\n[E] CROWBAR REQUIRED", position + new Vector3(0,.72f,-.235f), Quaternion.identity, .4f, Mathf.Min(width-.12f,.9f), .22f);
            group.rotation = rotation;
            return boards;
        }

        static void BuildParkingContainer(Vector3 position)
        {
            var chest = Group("Covered parking clue container", position).transform;
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level2_VaultPaint.mat");
            Box("Container floor", position + Vector3.up * .055f, new Vector3(.95f,.11f,.62f), paint, chest);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Container side wall", position + new Vector3(side * .46f,.26f,0), new Vector3(.04f,.43f,.62f), paint, chest);
                Box("Container end wall", position + new Vector3(0,.26f,side * .29f), new Vector3(.91f,.43f,.04f), paint, chest);
                var handlePoints = new[] { new Vector3(side*.49f,.30f,-.10f), new Vector3(side*.55f,.23f,-.10f), new Vector3(side*.55f,.23f,.10f), new Vector3(side*.49f,.30f,.10f) };
                Tube("Container carry handle " + (side < 0 ? "left" : "right"), handlePoints, .012f, metal, chest);
            }
            var hinge = Group("Container top-lid hinge", position + new Vector3(0,.48f,-.30f), chest).transform;
            Box("Thick hinged container lid", position + new Vector3(0,.49f,0), new Vector3(.99f,.055f,.65f), paint, hinge);
            foreach (float x in new[] { -.30f, .30f }) Cylinder("Container hinge barrel", position + new Vector3(x,.47f,-.315f), .045f, .11f, metal, chest, Quaternion.Euler(0,0,90));
            hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var contents = Group("Parking container clue contents", position, chest).transform;
            Note("Underground parking station scroll", "l4.vault_scroll", position + new Vector3(0,.14f,0),
                "FINANCE VAULT STATION DIGITS\nStation A = 6\nStation B = 3\nStation C = 8\nStation D = 2\nThe SECOND-FLOOR LIBRARY holds the station-order record. Finance's vault contains a crowbar for the boarded classroom and parking exit.");
            var scroll = root.GetComponentsInChildren<PickupInteractable>(true).Single(p => p.ItemId == "l4.vault_scroll"); scroll.transform.SetParent(contents, true);
            contents.gameObject.SetActive(false);
            var interaction = chest.gameObject.AddComponent<BoxCollider>(); interaction.center = Vector3.up * .35f; interaction.size = new Vector3(1.15f,.8f,.85f); interaction.isTrigger = true;
            chest.gameObject.AddComponent<ParkingContainerInteractable>().Configure(hinge, contents.gameObject);
            var volume = chest.gameObject.AddComponent<NavMeshModifierVolume>(); volume.center = Vector3.up * .8f; volume.size = new Vector3(1.59f,2,1.26f); volume.area = 1;
            Box("Container label backing", position + new Vector3(0,.32f,.325f), new Vector3(.65f,.17f,.015f), dark, chest, false);
            Label(chest, "PARKING RECORDS\n[E] SEARCH", position + new Vector3(0,.32f,.34f), Quaternion.Euler(0,180,0), .35f, .62f, .16f);
        }

        static CodeLockInteractable BuildUndergroundExit()
        {
            var pivot = new Vector3(.42f, ParkingFloor, ExitPlane.z);
            var hinge = Group("Extreme underground exit hinge", pivot).transform;
            var leaf = Box("Underground evacuation gate leaf", pivot + new Vector3(1.75f,1.1f,0), new Vector3(3.5f,2.2f,.065f), dark, hinge);
            Box("Underground exit pull handle", pivot + new Vector3(3.10f,1.05f,.07f), new Vector3(.22f,.055f,.07f), metal, hinge, false);
            var door = hinge.gameObject.AddComponent<SwingDoorInteractable>(); door.Configure(hinge, -90, false, null, true);
            hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var obstacle = leaf.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one; obstacle.carving = true; obstacle.carveOnlyStationary = false;
            BuildBoards("Underground exit removable boards", ExitPlane + Vector3.forward * .18f, Quaternion.Euler(0,180,0), 3.85f, "l4.underground_exit_boards_removed");
            Box("Underground keypad post", new Vector3(4.55f,ParkingFloor+1.05f,26.05f), new Vector3(.12f,2.1f,.12f), metal);
            var keypad = LevelTwoInstaller.BuildKeypad("Extreme underground exit keypad", new Vector3(4.55f,ParkingFloor+1.4f,26.13f), Quaternion.Euler(0,180,0));
            keypad.Configure("9164", "underground exit keypad", null, true, door, "l4.exit_scroll", "Find Room 303's exit scroll and the evacuation records first.");
            Box("Underground exit sign backing", new Vector3(2.18f,ParkingFloor+2.24f,25.94f), new Vector3(3.1f,.22f,.025f), dark, null, false);
            Label(root, "UNDERGROUND EVACUATION EXIT", new Vector3(2.18f,ParkingFloor+2.24f,25.96f), Quaternion.Euler(0,180,0), .45f, 3f, .2f);
            var finish = Group("Extreme directional underground exit zone", new Vector3(2.18f,ParkingFloor+1f,ExitPlane.z));
            var trigger = finish.AddComponent<BoxCollider>(); trigger.size = new Vector3(3.85f,2.6f,2f); trigger.isTrigger = true;
            finish.AddComponent<UndergroundExitTrigger>();
            Trigger("Discover boarded underground exit", new Vector3(2.18f,ParkingFloor+1f,27.4f), new Vector3(5,2.2f,3.1f), "l4.underground_exit_discovered", false, "l4.underground_key");
            return keypad;
        }

        static void Battery(Vector3 p, string id)
        {
            var parent = Pickup("Spare battery", id, p, "Spare battery found. F uses a battery when the flashlight is empty.").transform;
            Cylinder("Battery casing", p, .065f,.17f,dark,parent); Cylinder("Battery terminal", p + Vector3.up * .09f,.026f,.015f,brass,parent);
        }
        static void Coin(Vector3 p, string id, string name)
        {
            var parent = Pickup("Coin - " + name, id, p, "Exploration token found. Each token is rewarded once.").transform;
            Cylinder("Reward coin",p,.12f,.018f,brass,parent);
        }
        static void ParkingHideDesk(Vector3 p)
        {
            Desk("Parking hiding desk", p + Vector3.up * .74f); var desk = root.Find("Parking hiding desk");
            var hidden = Group("Parking concealed point",p+Vector3.up*.02f,desk).transform;
            Physics.SyncTransforms();
            var offsets = new[] { Vector3.forward*1.1f,Vector3.back*1.1f,Vector3.right*1.2f,Vector3.left*1.2f };
            var offset = offsets.FirstOrDefault(o => !Physics.CheckCapsule(p+o+Vector3.up*.3f,p+o+Vector3.up*1.5f,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
            if (offset == Vector3.zero) throw new InvalidOperationException("Parking hiding desk has no clear exit.");
            var leave = Group("Parking clear hiding exit",p+offset+Vector3.up*.06f,desk).transform;
            desk.gameObject.AddComponent<HidingSpotInteractable>().Configure(hidden,false,leave);
            Label(desk,"[E] HIDE",p+new Vector3(0,.81f,-.25f),Quaternion.Euler(90,0,0),.4f,.5f,.15f);
            AddDeskClearance(desk);
        }
        static void AddRoomLeadsAndParkingCoverage()
        {
            Note("Front Room 102 guidance lead", "l4.front102_note", new Vector3(27.6f,.82f,3.2f), "Guidance explains upstairs access. Dean's spare key is in REAR Room 102, near Admission, not this front classroom.");
            Note("Admission staircase notice", "l4.admission_note", new Vector3(14.5f,.82f,34.9f), "The interior stair opposite Admission descends to underground parking. Stock Room keeps its access key. The vehicle-ramp evacuation exit is boarded.");
            Note("College Faculty parking lead", "l4.college_note", new Vector3(11.5f,.82f,44.8f), "Room 301 upstairs identifies a blue-gray parking container near the rear columns. Its record belongs with the Library's station-order sheet.");
            Note("High Sage station-record hint", "l4.highsage_note", root.Find("High Sage instruction desk").position + Vector3.up*.08f, "Finance's vault uses station digits and their specified order. One record is in underground parking; the other is in the Library.");
            Note("Room 205 vault reminder", "l4.room205_note", RoomPoint("Room 205",Second,1.5f), "Finance's equipment vault contains the crowbar. Join station digits in the Library's order; this route uses no multiplication.");
            Note("Physical Laboratory evacuation hint", "l4.physics_note", RoomPoint("Room 209 - Physical Laboratory",Second), "Room 303's scroll orders evacuation priorities. The Library supplies priorities 1 and 3; ground-floor Computer Lab 1 supplies 2 and 4.");
            Note("Student Affairs maintenance lead", "l4.student_affairs_note", RoomPoint("Student Affairs Office",Second), "Registrar on the ground floor keeps the maintenance directions for the boarded classroom upstairs. Bring Finance's crowbar.");
            Note("Storage Room crowbar guide", "l4.storage_note", RoomPoint("Storage Room",Second,1.8f), "A crowbar is reusable. Clearing one nailed opening does not clear another. Remove Room 303's boards and the parking exit boards separately.");
            Note("Janitorial floor-access reminder", "l4.janitorial_note", new Vector3(38.4f,Second+.82f,20.6f), "Room 208's key opens the third-floor stair approaches. The gym entrances remain locked until Level 5; use the public corridor for Room 301 and Room 303.");
            Note("Room 304 priority hint", "l4.room304_note", root.Find("Room 304 exit records desk").position+Vector3.up*.08f, "Priority numbers describe order, not the final digit itself. Combine both evacuation records using Room 303's instructions.");
            Note("AVR 1 underground return reminder", "l4.avr_note", root.Find("AVR 1 directions desk").position+Vector3.up*.08f, "The underground exit is the boarded vehicle-ramp gate near the front of the lot. Discover it before searching the upstairs vault; the crowbar serves both obstructions.");
            var adminCoin = root.GetComponentsInChildren<PickupInteractable>(true).Single(p=>p.ItemId=="l4.coin.admin"); adminCoin.transform.position=new Vector3(26.65f,.85f,12.45f);
            Coin(new Vector3(7.8f,ParkingFloor+.085f,29.8f),"l4.coin.parking_entry","parking entry");
            Coin(new Vector3(6.3f,ParkingFloor+.085f,35.2f),"l4.coin.parking_pillars","parking pillars");
            Coin(new Vector3(8.5f,ParkingFloor+.085f,42.7f),"l4.coin.parking_rear","rear parking");
            Coin(new Vector3(3.4f,ParkingFloor+.085f,27.0f),"l4.coin.parking_exit","parking exit");
            Battery(new Vector3(8.2f,ParkingFloor+.09f,29.7f),"l4.supply.battery.parking_entry");
            Battery(new Vector3(6.1f,ParkingFloor+.09f,42.8f),"l4.supply.battery.parking_rear");
            Bandage(new Vector3(12.9f,ParkingFloor+.09f,41.8f),"l4.supply.bandage.parking_rear");
            ParkingHideDesk(new Vector3(6.0f,ParkingFloor,37.2f));
        }
    }
}
