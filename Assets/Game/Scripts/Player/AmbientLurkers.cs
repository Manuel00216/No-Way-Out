using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // Cannibals the player can see and hear on floors that are still locked. They cannot see,
    // chase or hurt anyone, are not saved, and leave once their floor opens so the real
    // patrols take over. Added when a level loads; the saved scenes are not changed.
    public sealed class AmbientLurkers : MonoBehaviour
    {
        enum Area { SecondFloor, ThirdFloor, Underground, Gym }

        const float WalkSpeed = 1.1f;

        // Open edges that can be seen from below. "look" is the way a lurker faces when it stops.
        static readonly (Area area, int character, Vector3 from, Vector3 to, Vector3 look)[] Walkers =
        {
            (Area.SecondFloor, 1, new Vector3(7f, 3.78f, 26.5f), new Vector3(11f, 3.78f, 26.5f), Vector3.back),
            (Area.SecondFloor, 2, new Vector3(3f, 3.78f, 30.5f), new Vector3(3f, 3.78f, 26.5f), Vector3.back),
            (Area.ThirdFloor, 3, new Vector3(11f, 7.28f, 4.2f), new Vector3(11f, 7.28f, 12.8f), Vector3.left),
        };

        // Places the player cannot see into from the ground floor, so they are only heard.
        static readonly (Area area, bool male, Vector3 position)[] Growlers =
        {
            (Area.Underground, true, new Vector3(9.22f, -2.85f, 33.06f)),
            (Area.Gym, false, new Vector3(33f, 7.28f, 38f)),
        };

        sealed class Lurker
        {
            public Area area;
            public Transform body;
            public Animator animator;
            public Renderer skin;
            public AudioSource voice;
            public AudioClip[] growls;
            public Vector3 from, to, look;
            public bool returning;
            public float waitUntil, nextGrowl;
        }

        Lurker[] lurkers;
        bool held;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Add;
            SceneManager.sceneLoaded += Add;
        }

        static void Add(Scene scene, LoadSceneMode mode)
        {
            if (FindFirstObjectByType<LevelOneGame>() == null) return;
            var root = new GameObject("Ambient lurkers");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<AmbientLurkers>();
        }

        void Start()
        {
            var cast = Resources.Load<LurkerCast>("LurkerCast");
            var list = new System.Collections.Generic.List<Lurker>();
            if (cast != null)
                foreach (var walker in Walkers)
                {
                    if (walker.character >= cast.characters.Length || cast.characters[walker.character] == null) continue;
                    var body = Instantiate(cast.characters[walker.character], walker.from,
                        Quaternion.LookRotation(walker.to - walker.from), transform);
                    body.name = "Lurker " + walker.area;
                    // This script moves the lurker, so the patrol's animation driver is not needed.
                    foreach (var driver in body.GetComponentsInChildren<CannibalAnimationDriver>()) Destroy(driver);
                    var animator = body.GetComponentInChildren<Animator>();
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                    // Character 1 is the male one.
                    var lurker = Voice(body, walker.area, walker.character == 1, .8f);
                    lurker.animator = animator;
                    lurker.skin = body.GetComponentInChildren<Renderer>();
                    lurker.from = walker.from; lurker.to = walker.to; lurker.look = walker.look;
                    list.Add(lurker);
                }
            foreach (var growler in Growlers)
            {
                var source = new GameObject("Lurker sound " + growler.area);
                source.transform.SetParent(transform);
                source.transform.position = growler.position;
                list.Add(Voice(source, growler.area, growler.male, .45f));
            }
            lurkers = list.ToArray();
        }

        static Lurker Voice(GameObject body, Area area, bool male, float volume)
        {
            var voice = body.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.dopplerLevel = 0f;
            voice.volume = volume;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 3f;
            // Farther than a patrol's voice, so a floor above can still be heard.
            voice.maxDistance = 28f;
            voice.pitch = Random.Range(.85f, 1.05f);
            return new Lurker
            {
                area = area, body = body.transform, voice = voice,
                growls = Resources.LoadAll<AudioClip>("Cannibal/Growls" + (male ? "_m" : "_f")),
                nextGrowl = Time.time + Random.Range(3f, 12f)
            };
        }

        void Update()
        {
            var game = LevelOneGame.Instance;
            if (lurkers == null || game == null || !game.Ready) return;
            bool stopped = game.Player.Paused || game.Player.RunEnded;
            if (stopped != held)
            {
                held = stopped;
                foreach (var lurker in lurkers)
                {
                    if (lurker.animator != null) lurker.animator.speed = stopped ? 0 : 1;
                    if (stopped) lurker.voice.Pause(); else lurker.voice.UnPause();
                }
            }
            if (stopped) return;

            foreach (var lurker in lurkers)
            {
                if (!lurker.body.gameObject.activeSelf) continue;
                if (Open(game, lurker.area))
                {
                    // Leave out of sight, or at once if the player is already up there.
                    if (lurker.skin == null || !lurker.skin.isVisible ||
                        Mathf.Abs(game.Player.transform.position.y - lurker.body.position.y) < 1.5f)
                    { lurker.body.gameObject.SetActive(false); continue; }
                }
                if (lurker.animator != null) Walk(lurker);
                if (Time.time >= lurker.nextGrowl && lurker.growls.Length > 0)
                {
                    lurker.voice.PlayOneShot(lurker.growls[Random.Range(0, lurker.growls.Length)]);
                    lurker.nextGrowl = Time.time + Random.Range(10f, 20f);
                }
            }
        }

        static bool Open(LevelOneGame game, Area area) =>
            area == Area.SecondFloor ? game.SecondFloorUnlocked :
            area == Area.ThirdFloor ? game.ThirdFloorUnlocked :
            area == Area.Underground ? game.UndergroundUnlocked : game.GymUnlocked;

        // Walk to one end, stop and look out, then walk back.
        static void Walk(Lurker lurker)
        {
            bool waiting = Time.time < lurker.waitUntil;
            var target = lurker.returning ? lurker.from : lurker.to;
            var heading = waiting ? lurker.look : target - lurker.body.position;
            if (heading.sqrMagnitude > .001f)
                lurker.body.rotation = Quaternion.RotateTowards(lurker.body.rotation,
                    Quaternion.LookRotation(heading), 140f * Time.deltaTime);
            lurker.animator.SetFloat("Speed", waiting ? 0 : WalkSpeed, .15f, Time.deltaTime);
            if (waiting) return;
            lurker.body.position = Vector3.MoveTowards(lurker.body.position, target, WalkSpeed * Time.deltaTime);
            if (lurker.body.position == target)
            {
                lurker.returning = !lurker.returning;
                lurker.waitUntil = Time.time + Random.Range(4f, 8f);
            }
        }
    }
}
