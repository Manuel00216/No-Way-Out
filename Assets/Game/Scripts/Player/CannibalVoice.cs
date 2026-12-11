using System.Collections.Generic;
using UnityEngine;

namespace HollowHalls
{
    // Growls and spoken lines for one cannibal, heard from where it stands.
    // Clips live in Resources/Cannibal, with _f (female) and _m (male) sets chosen by the character.
    // Replace a file with a recording of the same name to change a voice.
    [RequireComponent(typeof(LevelOnePatrol))]
    public sealed class CannibalVoice : MonoBehaviour
    {
        const float HearingRange = 18f;
        const float SubtitleRange = 11f;

        static readonly Dictionary<string, (string english, string tagalog)> Lines = new Dictionary<string, (string, string)>
        {
            { "idle1", ("So hungry...", "Gutom na gutom ako...") },
            { "idle2", ("I can smell you.", "Naaamoy kita.") },
            { "spot1", ("There you are!", "Nandiyan ka pala!") },
            { "spot2", ("Fresh meat!", "Sariwang karne!") },
            { "search1", ("Where are you hiding?", "Saan ka nagtatago?") },
            { "search2", ("Come out...", "Lumabas ka...") },
            { "heard1", ("I heard you.", "Narinig kita.") },
            { "caught1", ("Got you!", "Huli ka!") },
            { "lost1", ("I will find you.", "Mahahanap din kita.") },
        };

        // Keeps several cannibals from talking over each other.
        static float quietUntil;

        LevelOnePatrol patrol;
        AudioSource voice;
        AudioClip[] growls, screams;
        string kind;
        float nextGrowl;
        float nextSearchLine;
        float screamingUntil;
        bool wasChasing;
        bool wasInvestigating;
        bool held;

        void Awake()
        {
            patrol = GetComponent<LevelOnePatrol>();
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.dopplerLevel = 0f;
            voice.volume = .7f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2f;
            voice.maxDistance = HearingRange;
            // Each cannibal sounds a little different.
            voice.pitch = Random.Range(.9f, 1.08f);
            kind = patrol.MaleVoice ? "_m" : "_f";
            growls = Resources.LoadAll<AudioClip>("Cannibal/Growls" + kind);
            screams = Resources.LoadAll<AudioClip>("Cannibal/Screams" + kind);
            nextGrowl = Time.time + Random.Range(1f, 6f);
        }

        void OnEnable() { if (patrol != null) patrol.AttackPerformed += Caught; }
        void OnDisable() { if (patrol != null) patrol.AttackPerformed -= Caught; }
        void Caught() => Say("caught1", true);

        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready) return;
            if (game.Player.Paused || game.Player.RunEnded)
            {
                if (voice.isPlaying) { voice.Pause(); held = true; }
                return;
            }
            if (held) { voice.UnPause(); held = false; }

            bool chasing = patrol.Chasing;
            bool investigating = patrol.Investigating;
            if (chasing && !wasChasing)
            {
                // Seen: scream at once.
                if (!Scream(1f)) Say(Random.value < .5f ? "spot1" : "spot2", true);
                nextSearchLine = Mathf.Max(Time.time + 3.5f, screamingUntil + .5f);
            }
            else if (!chasing && wasChasing) Say("lost1", false);
            else if (chasing && !patrol.HasVisualTarget && Time.time >= nextSearchLine)
            {
                Say(Random.value < .5f ? "search1" : "search2", false);
                nextSearchLine = Time.time + Random.Range(3.5f, 5f);
            }
            // Heard: scream toward the noise.
            else if (investigating && !wasInvestigating) { if (!Scream(.85f)) Say("heard1", false); }
            else if (Time.time >= nextGrowl && !voice.isPlaying)
            {
                if (!chasing && Random.value < .25f) Say(Random.value < .5f ? "idle1" : "idle2", false);
                else
                {
                    // Growls while wandering, screams while hunting you.
                    var set = chasing && screams.Length > 0 ? screams : growls;
                    if (set.Length > 0) voice.PlayOneShot(set[Random.Range(0, set.Length)], chasing ? .8f : .55f);
                }
                nextGrowl = Time.time + (chasing ? Random.Range(3f, 4.5f) : Random.Range(8f, 15f));
            }
            wasChasing = chasing;
            wasInvestigating = investigating;
        }

        // False when this cannibal has no scream recorded.
        bool Scream(float volume)
        {
            if (screams.Length == 0) return false;
            // Losing and finding you again must not restart a scream halfway through.
            if (Time.time < screamingUntil) return true;
            var clip = screams[Random.Range(0, screams.Length)];
            voice.Stop();
            voice.PlayOneShot(clip, volume);
            screamingUntil = Time.time + clip.length / voice.pitch;
            nextGrowl = screamingUntil + Random.Range(.5f, 1.5f);
            return true;
        }

        void Say(string id, bool urgent)
        {
            var game = LevelOneGame.Instance;
            if (game == null || voice == null) return;
            float distance = Vector3.Distance(transform.position, game.Player.transform.position);
            if (distance > HearingRange || !urgent && Time.time < quietUntil) return;
            var clip = Resources.Load<AudioClip>("Cannibal/line_" + id + (Loc.Tagalog ? "_tl" : "_en") + kind);
            if (clip == null) return;
            voice.Stop();
            voice.PlayOneShot(clip);
            quietUntil = Time.time + clip.length + 1f;
            nextGrowl = Mathf.Max(nextGrowl, Time.time + clip.length + 1f);
            // Subtitles only when close enough to make out the words.
            if (distance <= SubtitleRange)
                FindFirstObjectByType<ExplorationHUD>()?.SetSubtitle(HudKit.T("CANNIBAL: ", "KANIBAL: ") +
                    HudKit.T(Lines[id].english, Lines[id].tagalog), clip.length + 1f);
        }
    }
}
