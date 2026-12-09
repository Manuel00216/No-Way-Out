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
    public static partial class LevelThreeInstaller
    {
        public const string ScenePath = "Assets/Game/Scenes/Level3Hard.unity";
        const float Third = 7.28f;
        static readonly string[] ThirdRooms = { "Room 301", "Room 302", "Room 303", "Room 304", "Room 305", "AVR 1", "AVR 2", "Male CR", "Female CR" };
        [MenuItem("No Way Out/Level 3/Install Hard from Current Building")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(LevelTwoInstaller.ScenePath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var previous = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            var gameplay = previous.transform;
            UnityEngine.Object.DestroyImmediate(previous);
            gameplay.name = "Level3_Gameplay"; UseRoot(gameplay);
            foreach (var patrol in gameplay.GetComponentsInChildren<LevelOnePatrol>()) UnityEngine.Object.DestroyImmediate(patrol.gameObject);
            foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => c is PickupInteractable || c is SwingDoorInteractable || c is LevelOneDoorEvent || c is LevelOneEventTrigger))
            {
                var data = new SerializedObject(component); var property = data.GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.String && property.stringValue.StartsWith("l2.", StringComparison.Ordinal))
                        property.stringValue = "l3." + property.stringValue.Substring(3);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var player = GameObject.Find("Player").GetComponent<FirstPersonMotor>();
            player.transform.SetPositionAndRotation(LevelOneGame.Room101Start, Quaternion.Euler(0, LevelOneGame.Room101Yaw, 0));
            // The loose desk sits immediately behind the office doorway. Clear a walking aisle in Hard only.
            var administrationDesk = GameObject.Find("adminOfficeDesk");
            if (administrationDesk != null) administrationDesk.transform.position += Vector3.right * 1.0f;
            Find("coin.admin").transform.position += Vector3.right * 1.0f;
            ReconfigureFinds();
            var vault = ReuseAdministrationVault();
            AddThirdFloorDoors();
            PopulateThirdFloor();
            foreach (var desk in root.Cast<Transform>().Where(t => t.name.EndsWith("desk", StringComparison.Ordinal) && t.position.y > 7.7f))
            {
                var volume = desk.gameObject.AddComponent<NavMeshModifierVolume>();
                volume.center = new Vector3(0, .1f, 0); volume.size = new Vector3(1.94f, 2f, 1.34f); volume.area = 1;
            }
            var secondGates = root.GetComponentsInChildren<FloorAccessInteractable>().Select(g => g.gameObject).ToArray();
            var thirdGates = root.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("Gate third floor", StringComparison.Ordinal)).Select(c => c.gameObject).ToArray();
            foreach (var gate in thirdGates)
            {
                foreach (var text in gate.GetComponentsInChildren<TMP_Text>()) text.text = "THIRD FLOOR LOCKED\nSecure the rope and grappling hook\nat the marked stair anchor";
                gate.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var obstacle = gate.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = Vector3.one; obstacle.carving = true;
            }
            var gymHead = GameObject.Find("Gym gate head").GetComponent<Renderer>().bounds;
            var gymGate = GameObject.Find("Gate gym").transform;
            gymGate.position = new Vector3(gymHead.center.x, Third + 1.74f, gymHead.center.z);
            gymGate.localScale = new Vector3(gymHead.size.x + .12f, 3.65f, .14f);
            var stairHead = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(r => r.name == "Stairs frame head" && r.bounds.center.y > 9).bounds;
            Barrier("Gate gym - far-right stair door", new Vector3(stairHead.center.x, Third + 1.74f, stairHead.center.z), stairHead.size.x + .12f, 0, "GYM LOCKED\nAvailable in Level 5");
            var gymAreas = new[] { "Blue gym floor on former rear gallery", "Gym floor infill beside existing split deck" }.Select(name => {
                var bounds = GameObject.Find(name).GetComponent<Renderer>().bounds;
                return new Bounds(new Vector3(bounds.center.x, Third + 1.5f, bounds.center.z), new Vector3(bounds.size.x - .12f, 3.5f, bounds.size.z - .12f));
            }).ToArray();
            var mount = FindAnchorMount();
            var installed = BuildClimbingAnchor(mount.point + mount.normal * .04f);
            installed.transform.parent.rotation = Quaternion.LookRotation(-mount.normal);
            Debug.Log("[Level 3 anchor] Mounted on " + mount.collider.name + " at " + installed.transform.parent.position + " facing " + mount.normal);
            var exit = root.GetComponentsInChildren<CodeLockInteractable>().Single(k => k.FinishesRoute);
            var exitDoor = root.GetComponentsInChildren<SwingDoorInteractable>().Single(d => d.name.Contains("side exit hinge"));
            exit.name = "Level 3 side exit keypad"; exitDoor.name = "Level 3 side exit hinge";
            exit.Configure("5284", "side exit keypad", null, true, exitDoor, "l3.exit_scroll", "Find Room 304's exit scroll first.");
            GameObject.Find("Level 2 exit completion zone").name = "Level 3 exit completion zone";
            BakeNavigation();
            var enemies = new[] {
                Enemy("Hard ground patrol (temporary model)", new Vector3(22, .05f, 20),
                    new[] { new Vector3(22,0,20), new Vector3(22,0,9), new Vector3(22,0,39.6f), new Vector3(10,0,29) }, new Vector3(22,0,12)),
                Enemy("Hard upstairs rear patrol (temporary model)", new Vector3(8.3f, 3.78f, 37.2f),
                    new[] { new Vector3(8.3f,3.78f,37.2f), new Vector3(16,3.78f,39), new Vector3(25.5f,3.78f,37.3f), new Vector3(10,3.78f,28) }, new Vector3(21,3.78f,39)),
                Enemy("Hard upstairs front patrol (temporary model)", new Vector3(22, 3.78f, 17.5f),
                    new[] { new Vector3(22,3.78f,17.5f), new Vector3(22,3.78f,9), new Vector3(20,3.78f,15.5f), new Vector3(22,3.78f,20.5f) }, new Vector3(22,3.78f,8)),
                Enemy("Hard third-floor patrol (temporary model)", new Vector3(25.45f, Third, 22),
                    new[] { new Vector3(25.45f,Third,24), new Vector3(25.45f,Third,15), new Vector3(25.45f,Third,8), new Vector3(25.45f,Third,2.5f) }, new Vector3(25.45f,Third,3))
            };
            foreach (var enemy in enemies) enemy.SetSpeedMultiplier(1.15f);
            var game = root.gameObject.AddComponent<LevelOneGame>();
            game.Configure(player, exit, root.GetComponentsInChildren<PickupInteractable>(true),
                UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None), enemies, root.Find("Room 101 opening spawn"));
            game.ConfigureHard(vault, secondGates, thirdGates, installed, gymAreas);
            SharedInteractionMotionInstaller.EnsureScene(game);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, ScenePath);
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Level 3] Saved Hard: ten tasks, three floors, rope and hook access, Administration vault, four faster temporary patrols and independent run save.");
        }
        [MenuItem("No Way Out/Level 3/Play Hard (Development Override)")]
        public static void PlayDevelopment()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath); EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
        }
        static PickupInteractable Find(string id) => root.GetComponentsInChildren<PickupInteractable>(true).Single(p => p.ItemId == "l3." + id);
        static void Document(string oldId, string newId, string name, string text)
        {
            var item = Find(oldId); item.name = name; item.Configure("l3." + newId, text, name, true);
            var label = item.GetComponentInChildren<TMP_Text>(); if (label != null) label.text = name.ToUpperInvariant() + "\n[E] READ";
        }
        static void ReconfigureFinds()
        {
            Document("opening_note", "opening_note", "Evacuation note", "Guidance has the first lead. Admission Office holds the second-floor access key for this route.");
            Document("guidance_note", "guidance_note", "Guidance upstairs directions", "Admission Office on the ground floor keeps the SECOND-FLOOR ACCESS KEY. Use it at either glass stair barrier. Upstairs, Room 201's closet offers cover. High Sage Lab holds the instructions for Administration's code vault.");
            UnityEngine.Object.DestroyImmediate(Find("deans_office_key").gameObject);
            Note("Rear Room 102 archive note", "l3.rear102_note", new Vector3(5.2f,.82f,34), "Dean's spare key was moved to third-floor Room 301. Admission's access key is separate. Recover climbing equipment from Administration's code vault before attempting the third-floor stairs.");
            Find("second_floor_key").transform.position = new Vector3(14.5f,.83f,34.9f);
            Find("second_floor_key").Configure("l3.second_floor_key", "Second-floor access key found. Use it at a glass stair barrier.", "Second-floor access key");
            Document("admission_note", "admission_note", "Admission access notice", "The tagged key on this desk opens both second-floor stair approaches. Dean's Office stays locked until its separate key is recovered upstairs.");
            root.Find("Admission access notice").position += Vector3.right * .43f;
            Document("front102_note", "front102_note", "Front Room 102 supply directions", "Clinic keeps medical supplies. Guidance and Admission explain upstairs access. Dean's key is no longer kept in Room 102.");
            Document("college_note", "college_note", "College Faculty vault location", "The equipment vault is inside Administration Office on the GROUND FLOOR. High Sage Lab upstairs keeps its combination instructions.");
            Document("vault_scroll", "vault_scroll", "Administration vault instruction scroll", "ADMINISTRATION EQUIPMENT VAULT: the FIRST pair comes from the record in ground-floor Computer Lab 1. The LAST pair is 68. Join the pairs in that order. The vault contains a ROPE and GRAPPLING HOOK for the third-floor stair anchor.");
            var target = RoomPoint("High Sage Lab",3.78f,1.5f); target.y=3.78f;
            var desk = root.Find("Room 205 instruction desk"); desk.position = target + Vector3.up * .74f; desk.name = "High Sage instruction desk";
            Find("vault_scroll").transform.position = target + Vector3.up * .82f;
            Document("lab_factor", "lab_record", "Laboratory vault pair record", "ADMINISTRATION VAULT - FIRST PAIR: 30. High Sage Lab supplies the last pair and explains their order. Join both pairs; do not multiply them.");
            UnityEngine.Object.DestroyImmediate(Find("library_factor").gameObject);
            Key("Room 304 key", "l3.room304_key", new Vector3(20.5f,4.6f,10.8f), "ROOM 304", green, "Room 304 spare key found. Return to the third floor and unlock its classroom door.");
            Document("exit_records", "exit_directions", "Registrar side-exit directions", "Use the GROUND-FLOOR SIDE EXIT beside Registrar's curved staircase. Room 304's scroll specifies a colour order; Dean's Office record gives the matching digits. Complete the investigation before leaving.");
            Document("room208_note", "room208_note", "Room 208 climbing route hint", "Secure BOTH rope and grappling hook at the marked anchor beside the curved stair on this floor. The equipment is inside Administration's vault downstairs. Installation clears both third-floor stair approaches.");
            Document("physics_note", "physics_note", "Physical Laboratory puzzle hint", "Keep the digits in the order specified by the records. Coloured exit information comes from Dean's Office and Room 304; arithmetic is not needed for this route.");
            Document("highsage_note", "highsage_note", "High Sage equipment notice", "The instruction scroll here belongs to Administration's equipment vault on the ground floor. Take both climbing tools after opening it.");
            Find("highsage_note").transform.position += Vector3.right * .55f;
            Document("student_affairs_note", "student_affairs_note", "Student Affairs Room 301 lead", "Dean's Office spare key is in third-floor Room 301. First collect the climbing equipment and secure the stair anchor. AVR 1 holds the next classroom-key lead.");
            Document("conference_note", "conference_note", "Conference Room records lead", "High Sage Lab holds Administration's vault instructions. Room 201's closet can conceal you when the patrol has not seen you enter.");
            Note("Dean's colour record", "l3.deans_records", new Vector3(18.5f,.82f,44.5f), "DEAN'S EXIT COLOUR RECORD\nRed = 4\nBlue = 5\nGreen = 8\nYellow = 2\nUse the order on Room 304's exit scroll. Registrar identifies the correct exit.");
            Note("Stock Room rope-use note", "l3.rope_hint", new Vector3(22.7f,.85f,44.8f), "Carry both the rope and grappling hook from Administration's vault to the marked second-floor stair anchor. Secure them with E; then use the existing stairs.");
        }
        static CodeLockInteractable ReuseAdministrationVault()
        {
            var vault = root.Find("Finance code vault"); vault.position = new Vector3(27.6f,.02f,9.4f); vault.name = "Administration equipment vault";
            UnityEngine.Object.DestroyImmediate(Find("exit_scroll").gameObject);
            foreach(var label in vault.GetComponentsInChildren<TMP_Text>()) if(label.text=="FINANCE RECORDS") label.text="ADMINISTRATION EQUIPMENT";
            var hinge = vault.GetComponentsInChildren<SwingDoorInteractable>().Single(); hinge.name="Administration vault door hinge";
            var contents = Group("Administration vault climbing tools",vault.position,vault).transform;
            RopePickup(vault.position + new Vector3(-.21f,.60f,0),contents);
            HookPickup(vault.position + new Vector3(.22f,.60f,.02f),contents);
            var keypad=vault.GetComponentInChildren<CodeLockInteractable>(); keypad.name="Administration vault keypad";
            keypad.Configure("3068","Administration vault keypad",contents.gameObject,false,hinge); contents.gameObject.SetActive(false);
            return keypad;
        }
        internal static Vector3 RoomPoint(string room,float floor,float inset=1.3f)
        {
            var signs=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t=>(t.name==room||t.name==room+" sign")&&Mathf.Abs(t.transform.position.y-(floor+1.7f))<1.5f).ToArray();
            var head=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r=>(r.name==room+" door head"||r.name==room+" frame head")&&Mathf.Abs(r.bounds.center.y-(floor+2.1f))<.3f).First();
            var sign=signs.OrderBy(t=>Vector3.Distance(t.transform.position,head.bounds.center)).First();
            var outside=sign.transform.position-head.bounds.center; outside.y=0;
            var p=head.bounds.center-outside.normalized*inset;p.y=floor+.08f;return p;
        }
        static void AddThirdFloorDoors()
        {
            foreach(var room in ThirdRooms)
            {
                var leaves=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name==room+" door leaf"&&r.bounds.center.y>7).ToArray();
                foreach(var leaf in leaves)
                {
                    var existing=leaf.GetComponentInParent<SwingDoorInteractable>();
                    if(existing!=null) throw new InvalidOperationException("Audit existing interactive third-floor door before rebuilding: "+room);
                    var b=leaf.bounds;
                    var head=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(r=>r.name==room+" frame head"&&r.bounds.center.y>9);
                    float width=Mathf.Max(b.size.x,b.size.z);var center=head.bounds.center;
                    var closed=Quaternion.Euler(0,90,0);
                    var pivot=new Vector3(center.x,Third,center.z+width*.5f);
                    var hinge=Group("Door_L3_"+room,pivot).transform;hinge.rotation=closed;
                    leaf.transform.SetPositionAndRotation(new Vector3(center.x,b.center.y,center.z),closed);
                    leaf.transform.SetParent(hinge,true);
                    foreach(var handle in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name==room+" door handle"&&Vector3.Distance(r.bounds.center,b.center)<2))
                    {handle.transform.SetPositionAndRotation(pivot+closed*new Vector3(width*.8f,1.04f,-.06f),closed);handle.transform.SetParent(hinge,true);}
                    var sign=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Single(t=>t.name==room+" sign");
                    float angle=sign.transform.position.x>center.x?90:-90;
                    bool locked=room=="Room 304";
                    if(!locked)hinge.rotation=closed*Quaternion.Euler(0,angle,0);
                    var door=hinge.gameObject.AddComponent<SwingDoorInteractable>();door.Configure(hinge,angle,!locked,locked?"l3.room304_key":null);
                    if(locked)hinge.gameObject.AddComponent<LevelOneDoorEvent>().Configure("l3.room304_unlocked");
                    IgnoreDoorForBake(hinge);
                }
            }
        }
        static void IgnoreDoorForBake(Transform hinge)
        {
            if(hinge.GetComponent<NavMeshModifier>()==null)hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            foreach(var collider in hinge.GetComponentsInChildren<BoxCollider>())
            {var o=collider.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.size=Vector3.one;o.carving=true;o.carveOnlyStationary=false;}
        }
        static void PopulateThirdFloor()
        {
            var key=RoomPoint("Room 301",Third,1.5f);Desk("Room 301 records desk",key+Vector3.up*.66f);
            Key("Dean's Office key","l3.deans_office_key",key+Vector3.up*.74f,"DEAN",red,"Dean's Office key found. The office is on the ground floor; first follow AVR 1's classroom lead.");
            var avr=RoomPoint("AVR 1",Third,1.5f);Desk("AVR 1 directions desk",avr+Vector3.up*.66f);
            Note("AVR 1 spare-key directions","l3.avr_note",avr+Vector3.up*.74f,"Room 304 contains the exit instruction scroll. Its spare key is on the SECOND-FLOOR LIBRARY records desk. Return there, then bring the key upstairs to Room 304.");
            var scroll=RoomPoint("Room 304",Third,3.1f);Desk("Room 304 exit records desk",scroll+Vector3.up*.66f);
            Note("Room 304 exit instruction scroll","l3.exit_scroll",scroll+Vector3.up*.74f,"EXIT COLOUR ORDER: BLUE, YELLOW, GREEN, RED. Dean's Office on the ground floor holds the matching colour-to-digit record. Registrar identifies the side exit.");
            foreach(var room in ThirdRooms)
            {
                var p=RoomPoint(room,Third,1f);var coin=Pickup("Coin - "+room,"l3.coin.third_"+room.ToLowerInvariant().Replace(" ","_"),p,"Exploration token found. Each token is rewarded once.").transform;
                Cylinder("Reward coin",p,.12f,.018f,brass,coin);
                if(room=="Room 302"||room=="Room 305")Battery(p+Vector3.right*.5f,"l3.supply.battery."+room.Replace(" ","_"));
                if(room=="AVR 2"||room.Contains("CR"))Bandage(p+Vector3.right*.5f,"l3.supply.bandage."+room.Replace(" ","_"));
            }
            var hint=RoomPoint("Room 303",Third,1.7f);Note("Room 303 colour hint","l3.room303_note",hint,"Match the colours to Dean's record before entering the four-digit answer. Room 304 tells the order; the record supplies the digits.");
            ThirdHideDesk("Room 302 hiding desk",RoomPoint("Room 302",Third,2.4f));
            ThirdHideDesk("AVR 2 hiding desk",RoomPoint("AVR 2",Third,2.4f));
        }
        static void Battery(Vector3 p,string id)
        {var parent=Pickup("Spare battery",id,p,"Spare battery found. F uses a battery when the flashlight is empty.").transform;Cylinder("Battery casing",p,.065f,.17f,dark,parent);Cylinder("Battery terminal",p+Vector3.up*.09f,.026f,.015f,brass,parent);}
        static void ThirdHideDesk(string name,Vector3 p)
        {
            p.y=Third;Desk(name,p+Vector3.up*.74f);var desk=root.Find(name);var hidden=Group("Concealed point",p+Vector3.up*.02f,desk).transform;
            Physics.SyncTransforms();
            var offsets=new[]{Vector3.forward*1.1f,Vector3.back*1.1f,Vector3.left*1.2f,Vector3.right*1.2f};
            var offset=offsets.FirstOrDefault(o=>!Physics.CheckCapsule(p+o+Vector3.up*.3f,p+o+Vector3.up*1.5f,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&Physics.Raycast(p+o+Vector3.up*.4f,Vector3.down,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
            if(offset==Vector3.zero)throw new InvalidOperationException("No clear hiding exit: "+name);
            var leave=Group("Clear hiding exit",p+offset+Vector3.up*.06f,desk).transform;desk.gameObject.AddComponent<HidingSpotInteractable>().Configure(hidden,false,leave);
            Label(desk,"[E] HIDE",p+new Vector3(0,.81f,-.25f),Quaternion.Euler(90,0,0),.4f,.5f,.15f);
        }
        static void BakeNavigation()
        {
            var surface=root.GetComponent<NavMeshSurface>();surface.RemoveData();surface.center=new Vector3(15,5,24);surface.size=new Vector3(62,12,72);surface.BuildNavMesh();
            if(surface.navMeshData==null)throw new InvalidOperationException("Hard navigation failed to build.");
            const string path="Assets/Game/Level3_Navigation.asset";var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(old==null){surface.navMeshData.name="Level3_Navigation";AssetDatabase.CreateAsset(surface.navMeshData,path);}
            else{EditorUtility.CopySerialized(surface.navMeshData,old);surface.RemoveData();surface.navMeshData=old;surface.AddData();EditorUtility.SetDirty(old);}
        }
    }
}
