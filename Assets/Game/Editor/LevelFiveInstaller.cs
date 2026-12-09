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
    public static partial class LevelFiveInstaller
    {
        public const string ScenePath = "Assets/Game/Scenes/Level5Nightmare.unity";
        internal const float Second = 3.78f, Third = 7.28f, Parking = -2.85f;
        [MenuItem("No Way Out/Level 5/Install Nightmare from Saved Extreme Building")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(LevelFourInstaller.ScenePath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var old = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            var data = new SerializedObject(old).FindProperty("lockedGymAreas");
            var gymAreas = Enumerable.Range(0, data.arraySize).Select(i => data.GetArrayElementAtIndex(i).boundsValue).ToArray();
            UseRoot(old.transform); UnityEngine.Object.DestroyImmediate(old); root.name = "Level5_Gameplay";
            foreach (var patrol in root.GetComponentsInChildren<LevelOnePatrol>()) UnityEngine.Object.DestroyImmediate(patrol.gameObject);
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true).Concat(UnityEngine.Object.FindObjectsByType<LevelOneDoorEvent>(FindObjectsSortMode.None)).Concat(UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)).Distinct())
            {
                if (component == null) continue;
                var serialized = new SerializedObject(component); var property = serialized.GetIterator();
                while (property.Next(true)) if (property.propertyType == SerializedPropertyType.String && property.stringValue.Contains("l4.")) property.stringValue = property.stringValue.Replace("l4.", "l5.");
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)) if (door.name.StartsWith("Door_L4_")) door.name = door.name.Replace("Door_L4_", "Door_L5_");
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true)) if (label.text.Contains("Extreme")) label.text = label.text.Replace("Extreme", "Nightmare");
            PlaceNightmareNotes();
            var vault = root.GetComponentsInChildren<CodeLockInteractable>(true).Single(k => !k.FinishesRoute);
            var contents = root.Find("Finance equipment vault/Finance vault crowbar contents"); contents.name = "Finance vault reusable tools";
            var pry = Item("crowbar"); pry.transform.position += new Vector3(0, .02f, -.15f);
            var cutters = BuildCutters(new Vector3(14.65f, Second + .58f, 22.36f), contents);
            var safe = root.Find("Finance equipment vault");
            vault.Configure("0927", "Finance equipment vault", contents.gameObject, false, safe.GetComponentInChildren<SwingDoorInteractable>());
            contents.gameObject.SetActive(false);
            var exit = root.GetComponentsInChildren<CodeLockInteractable>(true).Single(k => k.FinishesRoute);
            exit.name = "Nightmare powered underground keypad";
            exit.Configure("3862", "powered underground exit", null, true, root.Find("Extreme underground exit hinge").GetComponent<SwingDoorInteractable>());
            root.Find("Extreme underground exit hinge").name = "Nightmare underground exit hinge";
            foreach (var trigger in root.GetComponentsInChildren<LevelOneEventTrigger>().Where(t => t.name.Contains("Discover boarded"))) UnityEngine.Object.DestroyImmediate(trigger.gameObject);
            foreach (var boards in root.GetComponentsInChildren<BoardObstructionInteractable>(true))
            {
                if (boards.RemovalEvent.Contains("underground_exit")) { UnityEngine.Object.DestroyImmediate(boards.gameObject); continue; }
                var go = boards.gameObject; UnityEngine.Object.DestroyImmediate(boards);
                go.AddComponent<NightmareObstruction>().Configure("l5.room303_boards_removed");
            }
            var gymGates = Gates("Gate gym");
            foreach (var gate in gymGates)
            {
                foreach (var text in gate.GetComponentsInChildren<TMP_Text>()) text.text = "GYM SEALED\nDisable bell; clear boards AND chains\nCrowbar + bolt cutters required";
                var modifier = gate.GetComponent<NavMeshModifier>(); if (modifier == null) modifier = gate.AddComponent<NavMeshModifier>(); modifier.ignoreFromBuild = true;
                var obstacle = gate.GetComponent<NavMeshObstacle>(); if (obstacle == null) obstacle = gate.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one; obstacle.carving = true;
            }
            BuildBoardsAndChains(new Vector3(25.45f, Third, 28.11f), 3.3f, "Main gym");
            BuildBoardsAndChains(new Vector3(38.75f, Third, 28.11f), 2.12f, "Stair-side gym");
            var gymDoors = ConfigureGymDoors();
            var stairLink = Group("Nightmare gym stair threshold navigation",new Vector3(38.75f,Third,28.35f)).AddComponent<NavMeshLink>();
            stairLink.agentTypeID = AgentType; stairLink.startPoint = new Vector3(0,-.14f,-.80f); stairLink.endPoint = new Vector3(0,.01f,.50f); stairLink.width = 1.35f; stairLink.bidirectional = true; stairLink.enabled = false;
            var bellPosition = FindWallNear(new Vector3(30.14f, Third + 1.35f, 12.4f), out var bellRotation);
            BuildSwitch("Room 303 bell control", bellPosition, bellRotation, false);
            BuildSwitch("Gym power control", new Vector3(30, Third + 1.35f, 28.50f), Quaternion.Euler(0,180,0), true);
            var terminal = BuildGymDisplay(out var presentation);
            AddGymCoverage();
            BakeNavigation();
            var enemies = root.GetComponentsInChildren<LevelOnePatrol>();
            enemies = new[] {
                Enemy("Nightmare curved-stair patrol (temporary model)",new Vector3(11.82f,.05f,20.95f),
                    new[]{new Vector3(11.82f,0,20.95f),new Vector3(12.94f,Second,19.98f),new Vector3(12.94f,Third,19.98f)},new Vector3(11.82f,0,20.95f)),
                Enemy("Nightmare admission-stair patrol (temporary model)",new Vector3(9.28f,.05f,30.14f),
                    new[]{new Vector3(9.28f,0,30.14f),new Vector3(9.28f,Second,30.14f)},new Vector3(9.28f,0,30.14f)),
                Enemy("Nightmare janitorial-stair patrol (temporary model)",new Vector3(38.65f,Second+.05f,21.6f),
                    new[]{new Vector3(38.65f,Second,21.6f),new Vector3(38.65f,Third,21.6f)},new Vector3(38.65f,Second,21.6f)),
                Enemy("Nightmare underground parking stair patrol (temporary model)",new Vector3(9.22f,.05f,33.06f),
                    new[]{new Vector3(9.22f,0,33.06f),new Vector3(9.22f,Parking,33.06f)},new Vector3(9.22f,0,33.06f)),
                Enemy("Nightmare gym stair patrol (temporary model)",new Vector3(38.75f,Third,28.35f),
                    new[]{new Vector3(38.75f,Third,28.35f),new Vector3(33f,Third,38f)},new Vector3(38.75f,Third,28.35f)),
                Enemy("Nightmare roaming second-floor patrol (temporary model)",new Vector3(22,Second,17.5f),
                    new[]{new Vector3(22,Second,17.5f),new Vector3(12.94f,Second,19.98f),new Vector3(38.65f,Second,21.6f),new Vector3(9.28f,Second,30.14f)},new Vector3(22,Second,17.5f))
            };
            foreach (var enemy in enemies) { enemy.SetSpeedMultiplier(1.18f); AddGait(enemy); }
            var player = GameObject.Find("Player").GetComponent<FirstPersonMotor>();
            player.transform.SetPositionAndRotation(LevelOneGame.Room101Start, Quaternion.Euler(0,LevelOneGame.Room101Yaw,0));
            var game = root.gameObject.AddComponent<LevelOneGame>();
            game.Configure(player, exit, root.GetComponentsInChildren<PickupInteractable>(true), UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None), enemies, root.Find("Room 101 opening spawn"));
            game.ConfigureNightmare(vault, terminal, Gates("Gate upstairs"), Gates("Gate third floor"), Gates("Gate underground"), gymGates, gymAreas, gymDoors, stairLink);
            BuildHeldMotion(player, pry, cutters);
            foreach (var keypad in root.GetComponentsInChildren<CodeLockInteractable>(true)) if(keypad.GetComponent<NightmareKeypadMotion>()==null)keypad.gameObject.AddComponent<NightmareKeypadMotion>();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene,ScenePath);
            if (!EditorBuildSettings.scenes.Any(s=>s.path==ScenePath)) EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Level 5] Saved Nightmare: fourteen tasks, six patrols covering all stairs and gym access, powered gym puzzle/checkpoint and underground campaign escape.");
        }
        [MenuItem("No Way Out/Level 5/Play Nightmare (Development Override)")]
        public static void PlayDevelopment()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RunSelection.AllowEditorDevelopmentRun(5);
            EditorSceneManager.OpenScene(ScenePath); EditorSceneManager.playModeStartScene=null; EditorApplication.isPlaying=true;
        }
        static PickupInteractable Item(string suffix) => root.GetComponentsInChildren<PickupInteractable>(true).Single(p=>p.ItemId=="l5."+suffix||p.ItemId==suffix);
        static GameObject[] Gates(string prefix) => root.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith(prefix,StringComparison.Ordinal)).Select(c=>c.gameObject).ToArray();
        static void ChangeNote(string oldId, string newId, string title, string text)
        {
            var note=Item(oldId); note.name=title; note.Configure("l5."+newId,text,title,true);
            foreach(var label in note.GetComponentsInChildren<TMP_Text>()) label.text=title.ToUpperInvariant()+"\n[E] READ";
        }
        static void PlaceNightmareNotes()
        {
            ChangeNote("opening_note","opening_note","Room 101 evacuation note","The ground exit is sealed. Guidance explains floor access. Evacuation requires gym power and the underground exit.");
            ChangeNote("guidance_note","guidance_note","Guidance floor-access directions","Rear Room 102 near Admission holds Dean's OFFICE key. Dean's Office holds SECOND-FLOOR ACCESS. Administration keeps Stock Room's key; Stock Room holds UNDERGROUND ACCESS. These are distinct labelled keys.");
            ChangeNote("library_route_note","library_route_note","Library search route","Room 208 holds THIRD-FLOOR ACCESS. Room 205 holds Finance's adjustment note. Search the rear underground parking chest for the vault formula; ground Computer Lab 1 supplies its factors.");
            ChangeNote("room205_note","adjustment_note","Room 205 vault adjustment","FINANCE EQUIPMENT ADJUSTMENT = 7. Use this with the parking formula and ground Computer Lab 1's factors. Format Finance's answer as FOUR DIGITS, including a leading zero if needed.");
            ChangeNote("vault_scroll","vault_scroll","Parking vault formula scroll","FINANCE VAULT FORMULA: multiply the two factors recorded in GROUND COMPUTER LAB 1, then ADD the adjustment from SECOND-FLOOR ROOM 205. Format the result as FOUR DIGITS. The vault holds a crowbar AND bolt cutters.");
            ChangeNote("lab_priorities","lab_factors","Computer Lab 1 vault factors","FINANCE FACTORS: 46 and 20. The parking scroll explains the operation; Room 205 supplies the adjustment. Finance's equipment is on the second floor.");
            ChangeNote("college_note","bell_note","College Faculty bell maintenance","BELL CONTROLS: THIRD-FLOOR ROOM 303. Its doorway is nailed shut; bring Finance's crowbar. Disable the bell and collect the gym access directions beside the switch.");
            ChangeNote("exit_scroll","gym_note","Room 303 gym directions","The gym approaches are boarded AND chained. Reuse the crowbar on boards and BOLT CUTTERS on chains. Both entrances obey the same clearance. Before power: read the Library circuit order, Room 305's final scroll and ground Registrar's exit instructions.");
            ChangeNote("station_order","circuit_order","Library final circuit order","FINAL CIRCUIT ORDER: LIGHTS -> BELL -> GATE -> EXIT. Room 305 explains how this order combines with the powered gym display. Record the order before activating power.");
            ChangeNote("maintenance_note","exit_instructions","Registrar powered evacuation instructions","Gym power supplies the UNDERGROUND VEHICLE-RAMP EXIT. Solve the gym circuit, then enter that SAME four-digit answer at the powered parking keypad. The 60-second clock covers the gym puzzle only; after solving, the return is a pursuit. Walk out through the parking gate.");
            ChangeNote("library_priorities","gym_retry_note","Library power safety notice","Check your clues before gym power activation. A checkpoint is saved immediately before the switch. A missed 60-second gym puzzle restores that checkpoint. ESC pauses; the solved puzzle stops the clock.");
            ChangeNote("parking_search_note","room301_parking_lead","Room 301 parking search lead","The blue-gray chest near the rear parking columns opens by hand. Use the interior stair near Admission. Finance's vault contains both tools needed for the gym and Room 303.");
            ChangeNote("highsage_note","highsage_note","High Sage equipment record","Finance needs the parking formula, Computer Lab 1 factors and Room 205 adjustment. The vault contains reusable cutters and crowbar; no rope or hook is required in this route.");
            ChangeNote("admission_note","admission_note","Admission underground directions","Stock Room keeps underground access. The interior stair opposite Admission reaches covered parking. Search its rear chest before returning to Finance. The ramp keypad needs gym power later.");
            ChangeNote("physics_note","physics_note","Physical Laboratory bell-room lead","College Faculty downstairs records the maintenance location. Room 303 on the third floor contains the bell controls and gym directions; Finance supplies its crowbar.");
            ChangeNote("student_affairs_note","student_affairs_note","Student Affairs gym access notice","Room 303's gym directions name the two tools. Both main and stair-side gym approaches remain blocked until boards AND chains are cleared. Optional supplies cannot replace those tools.");
            ChangeNote("storage_note","storage_note","Storage equipment use notice","Crowbar: pry Room 303 and gym boards. Bolt cutters: cut gym chains. Both tools are reusable and remain in your inventory after use.");
            ChangeNote("janitorial_note","janitorial_note","Janitorial stair access notice","Room 208's key opens both third-floor stair approaches. Gym access is a separate board-and-chain requirement. Do not enter before earning it.");
            ChangeNote("room304_note","room304_note","Room 304 final-circuit hint","Room 305 contains the final scroll. Read Library's circuit order and Registrar's powered-exit instructions before activating the gym switch.");
            ChangeNote("avr_note","avr_note","AVR 1 gym power guidance","The GYM POWER lever is on the gym's south interior wall beside the puzzle terminal and circuit display. Power starts a 60-second puzzle after saving a checkpoint. Solve it, then return underground without that clock.");
            var p=LevelThreeInstaller.RoomPoint("Room 305",Third,3.1f); p.y=Third;
            Desk("Room 305 final records desk",p+Vector3.up*.74f); DeskClearance(root.Find("Room 305 final records desk"));
            Note("Room 305 final circuit scroll","l5.final_scroll",p+Vector3.up*.82f,"After gym POWER ON, the DISPLAY assigns digits to circuit names. Read those digits in the Library's circuit order. Submit the four digits at the gym terminal within 60 seconds, then reuse the same answer at the underground exit.");
        }
        static void DeskClearance(Transform desk)
        { var volume=desk.gameObject.AddComponent<NavMeshModifierVolume>(); volume.center=new Vector3(0,.1f,0); volume.size=new Vector3(1.94f,2,1.34f); volume.area=1; }
        static Vector3 FindWallNear(Vector3 origin, out Quaternion rotation)
        {
            Physics.SyncTransforms();
            var hits=new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left}.Select(direction=>Physics.Raycast(origin,direction,out var hit,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit:default).Where(h=>h.collider!=null&&h.collider.name.Contains("wall",StringComparison.OrdinalIgnoreCase)).OrderBy(h=>h.distance).ToArray();
            if(hits.Length==0) throw new InvalidOperationException("Room 303 switch has no audited wall mounting point.");
            var nearest=hits[0]; rotation=Quaternion.LookRotation(-nearest.normal,Vector3.up); return nearest.point+nearest.normal*.075f;
        }
        static void BakeNavigation()
        {
            // Bake the fully earned topology; live carving/solid collision supplies current-run locks.
            var blockers=Gates("Gate ").Concat(root.GetComponentsInChildren<NightmareObstruction>(true).Select(o=>o.gameObject)).Distinct().ToArray();
            var active=blockers.Select(b=>b.activeSelf).ToArray();
            foreach(var blocker in blockers)blocker.SetActive(false);
            foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
            {
                var modifier=door.GetComponent<NavMeshModifier>();if(modifier==null)modifier=door.gameObject.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;
                foreach(var collider in door.GetComponentsInChildren<BoxCollider>().Where(c=>!c.isTrigger))
                {
                    var obstacle=collider.GetComponent<NavMeshObstacle>();if(obstacle==null)obstacle=collider.gameObject.AddComponent<NavMeshObstacle>();
                    obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;obstacle.carveOnlyStationary=false;
                }
            }
            var surface=root.GetComponent<NavMeshSurface>(); surface.RemoveData(); surface.center=new Vector3(15,3,24); surface.size=new Vector3(62,18,72); surface.BuildNavMesh();
            for(int i=0;i<blockers.Length;i++)blockers[i].SetActive(active[i]);
            if(surface.navMeshData==null)throw new InvalidOperationException("Nightmare navigation failed.");
            const string path="Assets/Game/Level5_Navigation.asset";
            var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(old==null){surface.navMeshData.name="Level5_Navigation";AssetDatabase.CreateAsset(surface.navMeshData,path);}
            else{EditorUtility.CopySerialized(surface.navMeshData,old);surface.RemoveData();surface.navMeshData=old;surface.AddData();EditorUtility.SetDirty(old);}
        }
    }
}
