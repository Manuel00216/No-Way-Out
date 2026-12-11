using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowHalls
{
    // After a level is escaped: three questions on its safety lesson, each with four choices,
    // then a star rating and the coins. Nothing here can fail the level, and it can be skipped.
    // The drawing, sounds and movement are in SafetyQuizScreen.Look.cs.
    public sealed partial class SafetyQuizScreen : MonoBehaviour
    {
        public static SafetyQuizScreen Current { get; private set; }
        public static bool Open => Current != null;

        const int Total = 3;

        Action done;
        int level, question, picked = -1, score, earned, lastReward;
        bool finished, reading;
        float opened, shown;
        // Which of the lesson's choices sits in each place; shuffled so a replay is not memory of places.
        int[][] order;
        // 0 not yet answered, 1 right, 2 wrong.
        readonly int[] marks = new int[Total];

        public int Question => question;
        public bool Reading => reading;
        public bool Answered => picked >= 0;
        public bool ShowingScore => finished;
        public int Score => score;
        public int Earned => earned;
        // The place, 0 to 3, of the right answer to the question on screen.
        public int RightPlace => Array.IndexOf(order[question], Asked.Right);

        SafetyLessons.Lesson Lesson => SafetyLessons.For(level);
        SafetyLessons.Question Asked => Lesson.Questions[question];

        public static void Show(LevelOneGame game, Action then)
        {
            // Hide the gameplay HUD, as the finish screen does.
            foreach (var other in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) other.enabled = false;
            var screen = new GameObject("SafetyQuizScreen").AddComponent<SafetyQuizScreen>();
            Current = screen;
            screen.done = then;
            screen.level = game.LevelNumber;
            screen.opened = Time.unscaledTime;
            screen.order = Enumerable.Range(0, Total)
                .Select(_ => Enumerable.Range(0, 4).OrderBy(i => UnityEngine.Random.value).ToArray()).ToArray();
            // Someone who walked past the leaflet gets to read it before being asked about it.
            screen.reading = !SafetyLessons.Found(screen.level);
            screen.BuildCanvas();
            screen.Draw();
        }

        public void StartQuestions()
        {
            if (!reading) return;
            reading = false;
            SafetyLessons.Remember(level);
            Play(Swish);
            Draw();
        }

        public void Answer(int place)
        {
            if (reading || finished || Answered || place < 0 || place > 3) return;
            picked = place;
            lastReward = 0;
            bool right = order[question][place] == Asked.Right;
            marks[question] = right ? 1 : 2;
            if (right)
            {
                score++;
                lastReward = SafetyLessons.Reward(level, question);
                earned += lastReward;
            }
            Play(right ? (Func<AudioClip>)Chime : Buzz);
            if (lastReward > 0) Play(Coin, .28f);
            Draw();
        }

        public void Next()
        {
            if (reading) { StartQuestions(); return; }
            if (finished) { Skip(); return; }
            if (!Answered) return;
            if (question < Total - 1) { question++; picked = -1; }
            else finished = true;
            Play(Swish);
            Draw();
        }

        // Leaves the quiz for the finish screen.
        public void Skip()
        {
            if (done == null) return;
            var then = done;
            done = null;
            Current = null;
            // Gone before the finish screen turns the other canvases off.
            gameObject.SetActive(false);
            Destroy(gameObject);
            then();
        }

        void Update()
        {
            // Escape or a focus change may lock the cursor again; the buttons need it.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Animate();
            var keys = Keyboard.current;
            // A moment's grace, so a key still held from the level or the film answers nothing.
            if (keys == null || Time.unscaledTime - opened < .6f || Time.unscaledTime - shown < .15f) return;
            if (!finished && keys.kKey.wasPressedThisFrame) { Skip(); return; }
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) { Next(); return; }
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) Answer(0);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Answer(1);
            else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) Answer(2);
            else if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) Answer(3);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
