using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    [DefaultExecutionOrder(-50)]
    public sealed partial class LevelOneGame : MonoBehaviour
    {
        // Bump when level content changes in a way old saves cannot represent (new rooms, items, events).
        // Saves live in PlayerPrefs, which every copy of the project on this computer shares, so a save from an
        // older revision would otherwise be restored into newer content. Old keys are simply never read.
        const string ContentRevision = "r2";
        public static readonly string SaveKey = "NoWayOut.Level1.Run." + ContentRevision;
        public static string SaveKeyForLevel(int level) => level == 1 ? SaveKey : "NoWayOut.Level" + level + ".Run." + ContentRevision;
        public static string SceneForLevel(int level) => level == 5 ? "Level5Nightmare" : level == 4 ? "Level4Extreme" : level == 3 ? "Level3Hard" : level == 2 ? "Level2Medium" : "Foundation";
        [SerializeField, Range(1, 5)] int levelNumber = 1;
        [SerializeField] CodeLockInteractable vaultKeypad;
        [SerializeField] GameObject[] secondFloorBarriers = Array.Empty<GameObject>();
        public int LevelNumber => levelNumber;
        public string Id(string suffix) => "l" + levelNumber + "." + suffix;
        string CurrentSaveKey => SaveKeyForLevel(levelNumber);
        public static LevelOneGame Instance { get; private set; }
        [SerializeField] FirstPersonMotor player;
        [SerializeField] Transform openingSpawn;
        public static readonly Vector3 Room101Start = new Vector3(20.5f, .06f, 31.15f);
        public const float Room101Yaw = 330f;
        [SerializeField] CodeLockInteractable exitKeypad;
        [SerializeField] PickupInteractable[] pickups;
        [SerializeField] SwingDoorInteractable[] doors;
        [SerializeField] LevelOnePatrol[] patrols;
        readonly HashSet<string> events = new HashSet<string>();
        readonly HashSet<string> collected = new HashSet<string>();
        PlayerInventory inventory;
        PlayerHealth health;
        ExplorationHUD hud;
        Vector3 safePosition;
        float safeYaw;
        float nextSave;
        float safeHideTime;
        bool ready;
        bool ended;
        bool escaped;
        bool inIntroCloset;
        bool sceneAccessAuthorized;
        public bool Ready => ready;
        public bool CanAcceptPlayerInteractions => sceneAccessAuthorized && ready && !ended;
        public bool HasEvent(string id) => events.Contains(id);
        public bool HidingSafe => inIntroCloset && safeHideTime >= 2f;
        public FirstPersonMotor Player => player;
        public int TaskIndex
        {
            get
            {
                if (levelNumber == 5) return NightmareTaskIndex;
                if (levelNumber == 4) return ExtremeTaskIndex;
                if (levelNumber == 3) return HardTaskIndex;
                if (levelNumber == 2) return MediumTaskIndex;
                if (!HasEvent("l1.restraints_released") || !HasEvent("l1.room101_exited") || !HasEvent("l1.room101_key")) return 0;
                if (!HasEvent("l1.guidance_note") || !HasEvent("l1.administration_key")) return 1;
                if (!HasEvent("l1.intro_hide_complete")) return 2;
                if (!HasEvent("l1.admission_note") || !HasEvent("l1.administration_unlocked") || !HasEvent("l1.registrar_key")) return 3;
                if (!HasEvent("l1.registrar_unlocked") || !HasEvent("l1.exit_scroll") || !HasEvent("l1.symbol_chart")) return 4;
                return escaped ? 6 : 5;
            }
        }
        public bool CanUnlockExit => ready && !ended && TaskIndex >= (levelNumber == 5 ? 13 : levelNumber == 4 ? 11 : levelNumber == 3 ? 9 : levelNumber == 2 ? 7 : 5);
        string LevelName => levelNumber == 5 ? "Nightmare" : levelNumber == 4 ? "Extreme" : levelNumber == 3 ? "Hard" : levelNumber == 2 ? "Medium" : "Easy";

        [Serializable] public sealed class DoorState { public string id; public bool unlocked; public bool open; }
        [Serializable] public sealed class LockState { public string id; public bool unlocked; }
        [Serializable] public sealed class RunSave
        {
            public int version = 1;
            public int level = 1;
            public LockState[] locks = Array.Empty<LockState>();
            public string[] events = Array.Empty<string>();
            public string[] collected = Array.Empty<string>();
            public string[] items = Array.Empty<string>();
            public string[] clueTitles = Array.Empty<string>();
            public string[] clueTexts = Array.Empty<string>();
            public DoorState[] doors = Array.Empty<DoorState>();
            public Vector3 position;
            public float yaw;
            public int health = 100;
            public bool exitUnlocked;
            public float flashlightCharge = 120f;
            public float countdown = 60f;
            public string checkpoint;
            public LevelOnePatrol.PatrolState[] enemies = Array.Empty<LevelOnePatrol.PatrolState>();
        }

        public void Configure(FirstPersonMotor motor, CodeLockInteractable keypad,
            PickupInteractable[] worldPickups, SwingDoorInteractable[] worldDoors, LevelOnePatrol[] enemies, Transform startPoint = null)
        {
            player = motor;
            openingSpawn = startPoint;
            exitKeypad = keypad;
            pickups = worldPickups;
            doors = worldDoors;
            patrols = enemies;
        }

        void Awake()
        {
            var activeScene = SceneManager.GetActiveScene();
            sceneAccessAuthorized = RunSelection.CanLoadLevelScene(levelNumber, activeScene.name);
            if (!sceneAccessAuthorized)
            {
                Debug.LogWarning("[Level access] Blocked locked or mismatched scene " + activeScene.name + " (configured level " + levelNumber + "). Returning to the level menu.");
                foreach (var sceneRoot in activeScene.GetRootGameObjects()) sceneRoot.SetActive(false);
                SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
                return;
            }
            Instance = this;
        }
        // What the player is after, said once at the start of a new run.
        static readonly string[] OpeningLines =
        {
            "Use WASD to walk and the mouse to look. Find Room 101's key.",
            "You fell back to Room 101 to plan. This time, search upstairs for the way out.",
            "Back in Room 101. Search every floor, up to the third, for the way out.",
            "Back in Room 101. There may be a way out through the underground parking.",
            "One last try from Room 101. Get out of this school tonight."
        };

        void Start()
        {
            if (!sceneAccessAuthorized) return;
            inventory = player.GetComponent<PlayerInventory>();
            health = player.GetComponent<PlayerHealth>();
            hud = FindFirstObjectByType<ExplorationHUD>();
            // A fresh run must not inherit a Player transform left upstairs during scene editing.
            safePosition = openingSpawn != null ? openingSpawn.position : Room101Start;
            safeYaw = openingSpawn != null ? openingSpawn.eulerAngles.y : Room101Yaw;
            Teleport(safePosition, safeYaw);
            LockClueRoom();
            // Before the save is read, so supplies already taken stay taken.
            pickups = ExtraSupplies.Place(this, pickups);
            pickups = FriendTrail.Place(this, pickups);
            pickups = SafetyLessons.Place(this, pickups);
            pickups = StoryPages.Place(this, pickups);
            pickups = FriendRescue.Place(this, pickups);
            if (!Restore())
            {
                // A save that failed halfway leaves doors, locks and health partly applied. Load the level clean.
                SceneManager.LoadScene(SceneForLevel(levelNumber));
                return;
            }
            // The player starts untied. The route rules and older saves still use this event.
            bool fresh = events.Add(Id("restraints_released"));
            ApplySecondFloorAccess();
            ApplyThirdFloorAccess();
            ApplyExtremeWorldState(true);
            ApplyNightmareWorldState(true);
            ApplyExitGate();
            player.Restrained = false;
            inventory.ItemAdded += ItemAdded;
            inventory.Changed += InventoryChanged;
            exitKeypad.Unlocked += ExitUnlocked;
            if (vaultKeypad != null) vaultKeypad.Unlocked += VaultUnlocked;
            if (nightmareTerminal != null) nightmareTerminal.Unlocked += NightmarePuzzleUnlocked;
            ApplyLevelObjectVisibility();
            ready = true;
            RefreshObjective();
            hud.SetMessage(fresh ? OpeningLines[Mathf.Clamp(levelNumber, 1, 5) - 1] : "Progress restored. Press J to reread your clues.", 7f);
            Save();
            // A new game from the menu: the opening video, then waking up.
            if (WakeUpOpening.Pending && fresh && levelNumber == 1) OpeningVideo.Play(player, () => WakeUpOpening.Play(player, hud));
            WakeUpOpening.Pending = false;
            if (CarEnding.Previewing)
            {
                ended = true;
                player.RunEnded = true;
                StartCoroutine(PreviewEnding());
            }
        }

        void ItemAdded(string id) => RecordEvent(id);
        void InventoryChanged() => Save();
        void ExitUnlocked(CodeLockInteractable codeLock)
        {
            RecordEvent(Id(levelNumber >= 4 ? "underground_exit_unlocked" : "side_exit_unlocked"));
            ApplyExitGate();
            if (exitGate != null) hud.SetMessage("The gate is open. Take the stairs.");
        }
        void VaultUnlocked(CodeLockInteractable codeLock) => RecordEvent(Id(levelNumber == 3 ? "administration_vault_opened" : "finance_vault_opened"));
        public void RecordEvent(string id)
        {
            if (!CanAcceptPlayerInteractions || string.IsNullOrWhiteSpace(id) || !IsContentIdAllowed(id)) return;
            if (id == Id("room101_exited") && (!HasEvent(Id("restraints_released")) ||
                !HasEvent(Id("room101_key")) || !doors.Any(d => d.name.StartsWith("Door_room101", StringComparison.Ordinal) && d.IsUnlocked))) return;
            if (id == Id("second_floor_entered") && !SecondFloorUnlocked) return;
            if (id == Id("third_floor_entered") && !ThirdFloorUnlocked) return;
            if ((id == Id("underground_entered") || id == Id("underground_exit_discovered")) && !UndergroundUnlocked) return;
            if (!events.Add(id)) return;
            ApplyExtremeWorldState(false);
            ApplyNightmareWorldState(false);
            RefreshObjective();
            Save();
        }
        public void PickupCollected(PickupInteractable pickup)
        {
            if (!CanAcceptPlayerInteractions || pickup == null || !IsContentIdAllowed(pickup.ItemId)) return;
            collected.Add(pickup.ItemId);
            if (pickup.ItemId.StartsWith(Id("coin."), StringComparison.Ordinal))
            {
                string claim = "NoWayOut.CoinClaim." + pickup.ItemId;
                if (!PlayerPrefs.HasKey(claim))
                {
                    PlayerPrefs.SetInt(claim, 1);
                    PlayerPrefs.SetInt("NoWayOut.Coins", PlayerPrefs.GetInt("NoWayOut.Coins", 0) + 1);
                }
            }
            Save();
        }

        public bool IsContentIdAllowed(string id)
        {
            if (!sceneAccessAuthorized || string.IsNullOrWhiteSpace(id)) return false;
            if (!TryGetContentLevel(id, out int contentLevel)) return true;
            return contentLevel == levelNumber;
        }

        public static bool TryGetContentLevel(string id, out int contentLevel)
        {
            contentLevel = 0;
            if (string.IsNullOrEmpty(id) || char.ToLowerInvariant(id[0]) != 'l') return false;
            int digitEnd = 1;
            while (digitEnd < id.Length && id[digitEnd] >= '0' && id[digitEnd] <= '9') digitEnd++;
            if (digitEnd == 1 || digitEnd >= id.Length || id[digitEnd] != '.') return false;
            // Only l1.-l5. are valid. Treat malformed multi-digit prefixes as an invalid owner
            // (rather than as unscoped content) so they cannot bypass the level filter.
            if (digitEnd - 1 != 1) return true;
            contentLevel = id[1] - '0';
            return true;
        }

        void ApplyLevelObjectVisibility()
        {
            foreach (var sceneRoot in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var pickup in sceneRoot.GetComponentsInChildren<PickupInteractable>(true))
                    if (pickup != null && !IsContentIdAllowed(pickup.ItemId)) pickup.gameObject.SetActive(false);
        }

        public void BeginHiding(bool introCloset)
        {
            inIntroCloset = introCloset;
            safeHideTime = 0;
            if (!introCloset || !IntroHidingAvailable || HasEvent(IntroHideEvent)) return;
            foreach (var patrol in patrols) patrol.LeaveIntroArea();
            hud.SetMessage("Stay concealed. Listen until the patrol footsteps have moved away.", 6f);
        }
        public void EndHiding()
        {
            if (HidingSafe && IntroHidingAvailable) RecordEvent(IntroHideEvent);
            inIntroCloset = false;
            safeHideTime = 0;
        }

        // The vehicle ramp dips below ground but is open to walk, as far as the gate at its foot.
        static bool OnVehicleRamp(Vector3 position) =>
            position.x > .2f && position.x < 4.15f && position.z > 18f && position.z < 25.45f && position.y > -3.1f;

        void Update()
        {
            if (!ready) return;
            if (ended)
            {
                if (CarEnding.Playing || CarEnding.Previewing || CureCard.Open || SafetyQuizScreen.Open) return;
                var keyboard = Keyboard.current;
                if (keyboard == null) return;
                if (keyboard.enterKey.wasPressedThisFrame) { if (!escaped) TryAgain(); else if (levelNumber < 5) NextLevel(); else Restart(); }
                else if (escaped && keyboard.rKey.wasPressedThisFrame) Restart();
                else if (keyboard.mKey.wasPressedThisFrame) OpenMainMenu();
                return;
            }
            if (player.Paused) return;
            if (health.CurrentHealth <= 0) { Capture(); return; }
            if (IsNightmare && UpdateNightmareTimer()) return;
            if (inIntroCloset && player.IsHiding)
            {
                bool safe = patrols.All(p => p != null && !p.Chasing && Vector3.Distance(p.transform.position, player.transform.position) > 8f);
                safeHideTime = safe ? safeHideTime + Time.deltaTime : 0f;
                hud.SetInteractionPrompt(HidingSafe ? "Footsteps have faded. [E] Leave the closet" : "Stay hidden. [E] Leave closet");
            }
            if (!player.IsHiding && !player.Restrained)
            {
                var controller = player.GetComponent<CharacterController>();
                // The physical panels are the primary gates. This catches falls and bypasses too.
                // The open exit gate also allows the stairs it leads to.
                if (controller.isGrounded && ReachedNewArea(player.transform.position.y)) { TryEscape(); return; }
                float highestAllowed = ThirdFloorUnlocked || ExitGateOpen && levelNumber == 2 ? 8.15f :
                    SecondFloorUnlocked || ExitGateOpen && levelNumber == 1 ? 4.65f : 1.15f;
                float lowestAllowed = UndergroundUnlocked || ExitGateOpen && levelNumber == 3 ? -3.5f : -.65f;
                if (player.transform.position.y > highestAllowed || player.transform.position.y < lowestAllowed && !OnVehicleRamp(player.transform.position) ||
                    InLockedGym(player.transform.position))
                {
                    Teleport(safePosition, safeYaw);
                    hud.SetMessage(levelNumber == 1 ? "This area is locked. Level 1 takes place on the ground floor." :
                        levelNumber == 5 ? "This route is locked. Earn its floor key, or clear the gym boards and chains with both tools." :
                        levelNumber == 4 ? "This area is locked. Earn its access key; the gym opens in Level 5." :
                        levelNumber == 3 ? (ThirdFloorUnlocked ? "Underground parking and the gym are locked in Hard." : SecondFloorUnlocked ? "Secure the rope and grappling hook at the stair anchor before entering the third floor." : "Find Admission's second-floor access key and unlock a stair barrier first.") :
                        SecondFloorUnlocked ? "Third floor and underground are locked in Medium." : "Find the second-floor access key and unlock a stair barrier first.");
                }
                else if (controller.isGrounded && ((levelNumber < 4 || player.transform.position.y >= -.4f) && player.transform.position.y < .35f ||
                    SecondFloorUnlocked && player.transform.position.y > 3.5f && player.transform.position.y < 4.25f ||
                    ThirdFloorUnlocked && player.transform.position.y > 7.1f && player.transform.position.y < 7.8f ||
                    UndergroundUnlocked && IsParkingFloor(player.transform.position.y)))
                {
                    safePosition = player.transform.position;
                    safeYaw = player.transform.eulerAngles.y;
                    if (SecondFloorUnlocked && player.transform.position.y > 3.5f && player.transform.position.y < 4.25f) RecordEvent(Id("second_floor_entered"));
                    if (ThirdFloorUnlocked && player.transform.position.y > 7.1f) RecordEvent(Id("third_floor_entered"));
                    if (UndergroundUnlocked && IsParkingFloor(player.transform.position.y)) RecordEvent(Id("underground_entered"));
                    if (IsNightmare && GymUnlocked && InsideGym(player.transform.position)) RecordEvent(Id("gym_entered"));
                }
            }
            if (Time.unscaledTime >= nextSave) { Save(); nextSave = Time.unscaledTime + 5f; }
        }

        // "Watch ending" in the main menu: the film plays in the Level 5 school, then returns to the menu.
        IEnumerator PreviewEnding()
        {
            // The street and the cast build themselves in the first frames.
            yield return null;
            yield return null;
            hud.SetInteractionPrompt(string.Empty);
            CarEnding.Play(player, () => CureCard.Show(() => { CarEnding.Previewing = false; SceneManager.LoadScene("MainMenu"); }));
        }

        public void TryEscape()
        {
            if (!CanUnlockExit || !exitKeypad.IsUnlocked) return;
            escaped = ended = true;
            player.RunEnded = true;
            PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", Mathf.Max(Mathf.Min(5, levelNumber + 1), PlayerPrefs.GetInt("NoWayOut.UnlockedLevel", 1)));
            if (IsNightmare) PlayerPrefs.SetInt("NoWayOut.CampaignComplete", 1);
            PlayerPrefs.DeleteKey(CurrentSaveKey);
            PlayerPrefs.SetInt("HollowHalls.HasSave", 0);
            PlayerPrefs.Save();
            hud.SetObjective(IsNightmare ? "NIGHTMARE COMPLETE\nYou escaped. Campaign complete." : "Level " + levelNumber + " complete. Level " + (levelNumber + 1) + " unlocked.");
            hud.SetInteractionPrompt(string.Empty);
            // Each level ends with its safety quiz, then the finish screen. The last one shows the car film first.
            void Quiz() => SafetyQuizScreen.Show(this, () => LevelCompleteScreen.Show(this));
            if (IsNightmare) CarEnding.Play(player, () => CureCard.Show(Quiz));
            else Quiz();
        }
        public void NextLevel()
        {
            if (!escaped || levelNumber >= 5) return;
            ready = false;
            int next = levelNumber + 1;
            // A run already started on that level is resumed rather than thrown away.
            PlayerPrefs.SetInt("NoWayOut.ActiveRunLevel", next);
            PlayerPrefs.SetInt("HollowHalls.HasSave", PlayerPrefs.HasKey(SaveKeyForLevel(next)) ? 1 : 0);
            PlayerPrefs.Save();
            player.SetPaused(false);
            SceneManager.LoadScene(SceneForLevel(next));
        }
        public void OpenMainMenu()
        {
            player.SetPaused(false);
            SceneManager.LoadScene("MainMenu");
        }
        // The patrol that landed the latest hit; the game over screen shows it.
        public LevelOnePatrol LastAttacker { get; set; }
        public void Capture()
        {
            if (ended) return;
            ended = true;
            player.RunEnded = true;
            hud.SetMessage("You were caught.\nENTER  Restart " + LevelName + "     M  Main menu", 3600f);
            hud.SetInteractionPrompt(string.Empty);
            var killer = LastAttacker != null ? LastAttacker : patrols.Where(p => p != null)
                .OrderBy(p => Vector3.Distance(p.transform.position, player.transform.position)).FirstOrDefault();
            var music = Resources.Load<AudioClip>("Cannibal/gameover_music");
            if (music != null) gameObject.AddComponent<AudioSource>().PlayOneShot(music, .8f);
            GameOverScreen.Show(this, killer, Loc.Tr(LevelName));
        }
        public void RestartLevel() => Restart();
        // Caught once the gym checkpoint exists: return to it, as a timeout does.
        public void TryAgain()
        {
            if (IsNightmare && HasNightmareCheckpoint) RestorePrePowerCheckpoint();
            else Restart();
        }
        void Restart()
        {
            // Stop autosaves from recreating the deleted run before the scene reloads.
            ready = false;
            PlayerPrefs.DeleteKey(CurrentSaveKey);
            PlayerPrefs.SetInt("HollowHalls.HasSave", 0);
            PlayerPrefs.Save();
            player.SetPaused(false);
            SceneManager.LoadScene(SceneForLevel(levelNumber));
        }
        void RefreshObjective()
        {
            if (hud == null) return;
            if (levelNumber == 5) { RefreshNightmareObjective(); return; }
            if (levelNumber == 4) { RefreshExtremeObjective(); return; }
            if (levelNumber == 3) { RefreshHardObjective(); return; }
            if (levelNumber == 2) { RefreshMediumObjective(); return; }
            string[] descriptions = {
                "Search the desk for Room 101's key and escape the classroom.",
                "Read Guidance's note. Find Administration's key on the front Room 102 desk.",
                "Reach the HRM mock hotel closet. Hide until the footsteps fade, then leave safely.",
                "Read Admission's message. Unlock Administration and find Registrar's spare key.",
                "Unlock Registrar for the exit scroll. Find the symbol chart in Computer Lab 1. Press J to read clues.",
                "Solve the scroll's symbol order. Enter the answer at the stair gate across from Admission and go up." };
            int task = TaskIndex;
            if (task < descriptions.Length) hud.SetObjective("EASY  " + (task + 1) + "/6\n" + descriptions[task]);
        }

        public void Save()
        {
            // Watching the ending from the menu must leave the saves as they were.
            if (!ready || ended || CarEnding.Previewing) return;
            PlayerPrefs.SetString(CurrentSaveKey, JsonUtility.ToJson(CreateRunSave()));
            PlayerPrefs.SetInt("NoWayOut.ActiveRunLevel", levelNumber);
            PlayerPrefs.SetInt("HollowHalls.HasSave", 1);
            PlayerPrefs.Save();
        }
        RunSave CreateRunSave(bool includeCheckpoint = true)
        {
            return new RunSave {
                level = levelNumber,
                locks = GetComponentsInChildren<CodeLockInteractable>(true).Select(k => new LockState { id = k.name, unlocked = k.IsUnlocked }).ToArray(),
                events = events.ToArray(), collected = collected.Union(inventory.ItemIds).ToArray(),
                items = inventory.ItemIds.ToArray(), clueTitles = inventory.Clues.Keys.ToArray(),
                clueTexts = inventory.Clues.Values.ToArray(), position = safePosition, yaw = safeYaw,
                health = health.CurrentHealth, exitUnlocked = exitKeypad.IsUnlocked, flashlightCharge = player.FlashlightCharge,
                doors = doors.Select(d => new DoorState { id = d.name, unlocked = d.IsUnlocked, open = d.IsOpen }).ToArray(),
                countdown = IsNightmare ? nightmareSeconds : 60f,
                checkpoint = IsNightmare && includeCheckpoint ? nightmareCheckpoint : null,
                enemies = IsNightmare ? patrols.Select(p => p.CaptureState()).ToArray() : Array.Empty<LevelOnePatrol.PatrolState>()
            };
        }
        // False when a save existed but could not be applied; the save is deleted and the level must reload.
        bool Restore()
        {
            if (!PlayerPrefs.HasKey(CurrentSaveKey)) return true;
            try
            {
                var save = JsonUtility.FromJson<RunSave>(PlayerPrefs.GetString(CurrentSaveKey));
                if (save == null || save.version != 1 || save.level != levelNumber || save.events == null || save.items == null ||
                    save.collected == null || save.clueTitles == null || save.clueTexts == null || save.doors == null ||
                    save.clueTitles.Length != save.clueTexts.Length || save.clueTitles.Any(string.IsNullOrWhiteSpace) ||
                    save.doors.Any(d => d == null || string.IsNullOrWhiteSpace(d.id)))
                    throw new InvalidOperationException("Unsupported run save.");
                foreach (var id in save.events) if (IsContentIdAllowed(id)) events.Add(id);
                RestoreNightmareRun(save);
                foreach (var id in save.collected) if (IsContentIdAllowed(id)) collected.Add(id);
                inventory.Restore(save.items, save.clueTitles, save.clueTexts);
                foreach (var state in save.locks ?? Array.Empty<LockState>())
                {
                    var codeLock = GetComponentsInChildren<CodeLockInteractable>(true).FirstOrDefault(k => k.name == state.id);
                    if (codeLock != null) codeLock.RestoreUnlocked(state.unlocked);
                }
                exitKeypad.RestoreUnlocked(save.exitUnlocked);
                foreach (var state in save.doors)
                {
                    var door = doors.FirstOrDefault(d => d.name == state.id);
                    if (door != null) door.RestoreState(state.unlocked, state.open);
                }
                ApplyExtremeWorldState(true);
                ApplyNightmareWorldState(true);
                foreach (var pickup in pickups) if (collected.Contains(pickup.ItemId)) pickup.gameObject.SetActive(false);
                health.RestoreHealth(save.health);
                player.FlashlightCharge = Mathf.Clamp(save.flashlightCharge, 0, 120f);
                // Saves from before the free start that never got untied begin again at Room 101.
                if (HasEvent(Id("restraints_released")) && float.IsFinite(save.position.x) && float.IsFinite(save.position.z) &&
                    (save.position.y >= -.4f && save.position.y < .6f || SecondFloorUnlocked && save.position.y > 3.5f && save.position.y < 4.25f ||
                    ThirdFloorUnlocked && save.position.y > 7.1f && save.position.y < 7.8f || UndergroundUnlocked && IsParkingFloor(save.position.y)) &&
                    !InLockedGym(save.position) && Physics.Raycast(save.position + Vector3.up * .4f, Vector3.down, 1f))
                {
                    safePosition = save.position;
                    safeYaw = save.yaw;
                    Teleport(safePosition, safeYaw);
                }
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Level " + levelNumber + "] Starting fresh because the run save could not be restored: " + error.Message);
                ready = false;
                PlayerPrefs.DeleteKey(CurrentSaveKey);
                PlayerPrefs.SetInt("HollowHalls.HasSave", 0);
                PlayerPrefs.Save();
                return false;
            }
        }
        void Teleport(Vector3 position, float yaw)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            controller.enabled = true;
        }
        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
        void OnDestroy()
        {
            if (inventory != null) { inventory.ItemAdded -= ItemAdded; inventory.Changed -= InventoryChanged; }
            if (exitKeypad != null) exitKeypad.Unlocked -= ExitUnlocked;
            if (vaultKeypad != null) vaultKeypad.Unlocked -= VaultUnlocked;
            if (nightmareTerminal != null) nightmareTerminal.Unlocked -= NightmarePuzzleUnlocked;
            if (Instance == this) Instance = null;
        }
    }
}
