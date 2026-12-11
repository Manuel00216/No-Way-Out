using System;
using System.Reflection;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Isolated Play Mode regression for the opening soft lock and physical character movement.
[InitializeOnLoad]
public static class LevelOneMovementCheck
{
    const string Active = "LevelOneMovementCheck.Active";
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static Keyboard keyboard;
    static int stage;
    static bool finished;
    static bool inputSettingsChanged;
    static InputSettings.UpdateMode previousUpdateMode;
    static InputSettings.BackgroundBehavior previousBackgroundBehavior;
    static LevelOneMovementCheck()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += StateChanged;
    }
    public static void Run()
    {
        HollowHalls.Editor.LevelOneInstaller.Validate();
        SessionState.SetBool(Active + ".hasSave", PlayerPrefs.HasKey(LevelOneGame.SaveKey));
        SessionState.SetString(Active + ".save", PlayerPrefs.GetString(LevelOneGame.SaveKey, ""));
        SessionState.SetBool(Active + ".hasFlag", PlayerPrefs.HasKey("HollowHalls.HasSave"));
        SessionState.SetInt(Active + ".flag", PlayerPrefs.GetInt("HollowHalls.HasSave", 0));
        SessionState.SetBool(Active + ".hasLevel", PlayerPrefs.HasKey("NoWayOut.ActiveRunLevel"));
        SessionState.SetInt(Active + ".level", PlayerPrefs.GetInt("NoWayOut.ActiveRunLevel", 1));
        SessionState.SetBool(Active, true);
        PlayerPrefs.SetString(LevelOneGame.SaveKey, JsonUtility.ToJson(new LevelOneGame.RunSave()));
        EditorSceneManager.OpenScene("Assets/Game/Scenes/Foundation.unity");
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool value, string reason) { if (!value) throw new Exception(reason); }
    static void Move(FirstPersonMotor motor, Vector2 input, int steps = 20)
    {
        for (int i = 0; i < steps; i++)
            typeof(FirstPersonMotor).GetMethod("MovePlayer", Private).Invoke(motor, new object[] { input, false, 1f / 60f });
    }
    static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || finished) return;
        var game = LevelOneGame.Instance;
        if (game == null || !game.Ready) return;
        try
        {
            var motor = game.Player;
            motor.SetPaused(false);
            if (stage == 0)
            {
                Need(motor.Restrained, "Opening did not begin restrained");
                var start = motor.transform.position;
                Move(motor, Vector2.down);
                Need(Distance(start, motor.transform.position) < .01f, "Player walked while restrained");

                // Face away: pressing E must free the player's own hands without aiming at a tiny prop.
                Camera.main.transform.rotation = Quaternion.Euler(-35, 180, 0);
                previousUpdateMode = InputSystem.settings.updateMode;
                previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
                inputSettingsChanged = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                keyboard = InputSystem.AddDevice<Keyboard>("Level 1 movement test keyboard");
                keyboard.MakeCurrent();
                InputSystem.Update();
                _ = keyboard.eKey.wasPressedThisFrame; // Start edge tracking before injecting the press.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                InputSystem.Update();
                Debug.Log("[Movement input audit] E=" + keyboard.eKey.isPressed + " pressedThisFrame=" + keyboard.eKey.wasPressedThisFrame +
                    " current=" + (Keyboard.current == keyboard) + " canRelease=" + UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().CanRelease(motor.GetComponent<PlayerInventory>()));
                typeof(PlayerInteractor).GetMethod("Update", Private).Invoke(motor.GetComponent<PlayerInteractor>(), null);
                Need(!motor.Restrained && game.HasEvent("l1.restraints_released"), "E did not release restraints while looking away");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Need(motor.GetComponent<CharacterController>().enabled, "Controller stayed disabled after release");
                Move(motor, Vector2.down);
                float walked = Distance(start, motor.transform.position);
                Need(walked > .6f, "Character did not physically walk after release: " + walked);
                Need(motor.transform.position.y > -.3f && motor.transform.position.y < .4f, "Player left ground floor while walking");
                Debug.Log("[Level 1 movement] PASS: E releases hands while looking away; actual CharacterController walked " + walked.ToString("F2") + " metres.");

                var stopped = motor.transform.position;
                motor.SetPaused(true); Move(motor, Vector2.down);
                Need(Distance(stopped, motor.transform.position) < .01f, "Paused player moved");
                motor.SetPaused(false); motor.ReadingClues = true; Move(motor, Vector2.down);
                Need(Distance(stopped, motor.transform.position) < .01f, "Journal did not block movement");
                motor.ReadingClues = false; motor.RunEnded = true; Move(motor, Vector2.down);
                Need(Distance(stopped, motor.transform.position) < .01f, "Ended run moved");
                motor.RunEnded = false;
                CheckPickupTargeting(motor.GetComponent<PlayerInteractor>());
                game.Save();
                InputSystem.RemoveDevice(keyboard); keyboard = null;
                stage = 1;
                SceneManager.LoadScene("Foundation");
            }
            else
            {
                Need(!motor.Restrained && game.HasEvent("l1.restraints_released"), "Continue restrained the player again");
                var before = motor.transform.position;
                Move(motor, Vector2.down);
                Need(Distance(before, motor.transform.position) > .6f, "Continue did not restore walking");
                Debug.Log("[Level 1 movement] PASSED: release without aim, physical walking, pause/journal/end guards, save/reload and continued walking. Test injected the E keyboard event; movement used the same collision movement method as WASD.");
                Finish(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void CheckPickupTargeting(PlayerInteractor interactor)
    {
        var origin = new Vector3(100, 1.6f, 100);
        var pickupObject = new GameObject("QA pickup", typeof(PickupInteractable));
        var pickup = pickupObject.GetComponent<PickupInteractable>();
        pickup.Configure("qa.pickup", name: "Test key");
        pickup.GetComponent<SphereCollider>().radius = .12f;
        pickupObject.transform.position = origin + new Vector3(.72f, 0, 2);
        var find = typeof(PlayerInteractor).GetMethod("FindTarget", Private);
        Interactable Target() { Physics.SyncTransforms(); return (Interactable)find.Invoke(interactor, new object[] { origin, Vector3.forward }); }
        Need(Target() == pickup, "Off-centre item was not selectable");

        var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.transform.position = origin + new Vector3(.36f, 0, 1);
        obstacle.transform.localScale = new Vector3(1.8f, 2, .15f);
        Need(Target() != pickup, "Pickup passed through a wall");
        UnityEngine.Object.DestroyImmediate(obstacle);

        pickupObject.transform.position = origin + Vector3.forward * 1.2f;
        var doorObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorObject.SetActive(false);
        doorObject.transform.position = origin + Vector3.forward * 2.4f;
        doorObject.transform.localScale = new Vector3(1, 2, .15f);
        var door = doorObject.AddComponent<SwingDoorInteractable>();
        door.Configure(doorObject.transform, 90);
        doorObject.SetActive(true);
        Need(Target() == pickup, "Door behind the item stole its prompt");
        doorObject.transform.position = origin + Vector3.forward * .7f;
        Need(Target() != pickup, "Pickup passed through a closed door");
        UnityEngine.Object.DestroyImmediate(doorObject);

        pickupObject.transform.position = origin + Vector3.forward * 3.4f;
        Need(Target() == pickup, "Item inside 3.5m pickup range was unreachable");
        pickupObject.transform.position = origin + Vector3.forward * 3.8f;
        Need(Target() != pickup, "Item outside pickup range was selected");

        pickupObject.transform.position = origin + new Vector3(.5f, 0, 2);
        var second = new GameObject("QA item near reticle", typeof(PickupInteractable));
        second.GetComponent<PickupInteractable>().Configure("qa.second");
        second.GetComponent<SphereCollider>().radius = .12f;
        second.transform.position = origin + new Vector3(.1f, 0, 2.4f);
        Need(Target() == second.GetComponent<PickupInteractable>(), "Reticle priority selected the wrong nearby item");
        UnityEngine.Object.DestroyImmediate(second);
        UnityEngine.Object.DestroyImmediate(pickupObject);
        Debug.Log("[Level 1 pickups] PASSED: off-centre selection, 3.5m reach, range limit, reticle priority, door-behind-item priority and wall/closed-door obstruction.");
    }
    static void Finish(int exitCode)
    {
        finished = true;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (inputSettingsChanged)
        {
            InputSystem.settings.updateMode = previousUpdateMode;
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        }
        // Prevent the test scene's quit callback from overwriting the restored user save.
        if (LevelOneGame.Instance != null) LevelOneGame.Instance.enabled = false;
        SessionState.SetInt(Active + ".exit", exitCode);
        EditorApplication.isPlaying = false;
    }
    static void StateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
        if (SessionState.GetBool(Active + ".hasSave", false)) PlayerPrefs.SetString(LevelOneGame.SaveKey, SessionState.GetString(Active + ".save", ""));
        else PlayerPrefs.DeleteKey(LevelOneGame.SaveKey);
        if (SessionState.GetBool(Active + ".hasFlag", false)) PlayerPrefs.SetInt("HollowHalls.HasSave", SessionState.GetInt(Active + ".flag", 0));
        else PlayerPrefs.DeleteKey("HollowHalls.HasSave");
        PlayerPrefs.Save();
        if (SessionState.GetBool(Active + ".hasLevel", false)) PlayerPrefs.SetInt("NoWayOut.ActiveRunLevel", SessionState.GetInt(Active + ".level", 1));
        else PlayerPrefs.DeleteKey("NoWayOut.ActiveRunLevel");
        PlayerPrefs.Save();
        SessionState.SetBool(Active, false);
        EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
