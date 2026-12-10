using TMPro;
using UnityEngine;

namespace HollowHalls
{
    public sealed class NightmarePresentation : MonoBehaviour
    {
        [SerializeField] TMP_Text circuits, countdown, exitStatus;
        [SerializeField] Light[] powerLights;
        AudioSource buzzer;
        AudioClip sound;
        int lastBeep = -1;
        public void Configure(TMP_Text circuitText, TMP_Text timerText, TMP_Text status, Light[] lights)
        { circuits = circuitText; countdown = timerText; exitStatus = status; powerLights = lights; }
        void Awake()
        {
            buzzer = gameObject.AddComponent<AudioSource>(); buzzer.volume = .2f;
            sound = NightmareMotion.MakeTone("Gym countdown buzzer", 1080, .09f, false);
        }
        public void ApplyState(bool instant)
        {
            var game = LevelOneGame.Instance; if (game == null) return;
            if (circuits != null) circuits.text = Loc.Tr(game.GymPowered ? "CIRCUIT DISPLAY\nGATE = 6    LIGHTS = 3\nEXIT = 2    BELL = 8" : "CIRCUIT DISPLAY\nPOWER OFF");
            if (exitStatus != null) exitStatus.text = Loc.Tr(game.GymPowered ? (game.FinalPuzzleSolved ? "POWERED EXIT\nENTER CIRCUIT ANSWER" : "EXIT POWERED\nSOLVE GYM CIRCUIT") : "EXIT HAS NO POWER\nGYM CONTROL REQUIRED");
            if (instant && powerLights != null) foreach (var light in powerLights) if (light != null) light.intensity = game.GymPowered ? 2.5f : 0;
        }
        void Update()
        {
            var game = LevelOneGame.Instance; if (game == null || !game.Ready || game.Player.Paused || game.Player.RunEnded) return;
            int seconds = Mathf.CeilToInt(game.NightmareSeconds);
            if (countdown != null)
            {
                countdown.text = Loc.Tr(!game.GymPowered ? "READY\nCHECK CLUES BEFORE POWER" : game.FinalPuzzleSolved ? "CIRCUIT ACCEPTED\nRETURN UNDERGROUND" : "GYM CIRCUIT  " + seconds.ToString("00") + "s");
                countdown.color = game.GymPowered && !game.FinalPuzzleSolved && seconds <= 10 ? Color.Lerp(Color.red, Color.white, (Mathf.Sin(Time.time * 8) + 1) * .5f) : new Color(.75f, 1, .85f);
            }
            if (powerLights != null) foreach (var light in powerLights) if (light != null) light.intensity = Mathf.MoveTowards(light.intensity, game.GymPowered ? 2.5f : 0, Time.deltaTime * 5);
            if (game.GymPowered && !game.FinalPuzzleSolved && seconds != lastBeep) { lastBeep = seconds; buzzer.PlayOneShot(sound, seconds <= 10 ? .8f : .35f); }
        }
        void OnDestroy() { if (sound != null) Destroy(sound); }
    }
}
