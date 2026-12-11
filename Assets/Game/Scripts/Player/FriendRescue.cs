using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    // The end of Ferdie's trail: he is hiding in a closet at the back of the gym. Once the gym circuit
    // is solved the player opens it, he steps out, and from then on he walks behind you. His closet is
    // built when Level 5 starts, with the same slatted doors as the player's own hiding places.
    public sealed class FriendRescue : Interactable
    {
        public const string Joined = "l5.friend_joined";
        // Against the far wall, well clear of the gym cannibal's round.
        static readonly Vector3 Spot = new Vector3(37.4f, 7.34f, 48.02f);
        const float Swing = 108f, Tall = 1.72f;
        // Low and just behind the doors, so it shows through the slats; then in front of him as he steps out.
        static readonly Vector3 LampInside = new Vector3(0f, 1.4f, -.36f), LampOutside = new Vector3(.35f, 1.9f, -2.15f);

        LevelOneGame game;
        ExplorationHUD hud;
        Transform leftHinge, rightHinge, friend;
        Light inside;
        FriendFollower follower;
        bool open, gone, called, told;
        float openedAt = -10f, nextLine, speaking, nextLook, nextWarning;
        int line;
        string caption;
        AudioSource mouth;
        // Lines waiting to be said. The player can walk and run while they talk.
        readonly System.Collections.Generic.Queue<(bool yours, string recording, string english, string tagalog, float seconds)> talk =
            new System.Collections.Generic.Queue<(bool, string, string, string, float)>();

        public override string Prompt => game != null && game.FinalPuzzleSolved ? "Open Ferdie's closet" : "Whisper at the closet";
        protected override bool IsAvailableInLevel(LevelOneGame level) => level.IsNightmare && !open;

        // Builds the closet and puts the car key in Finance's vault with the tools.
        public static PickupInteractable[] Place(LevelOneGame game, PickupInteractable[] placed)
        {
            if (!game.IsNightmare) return placed;
            Build(game);
            var all = game.GetComponentsInChildren<PickupInteractable>(true);
            var tool = all.FirstOrDefault(p => p.ItemId == "l5.crowbar");
            var key = all.FirstOrDefault(p => p.ItemId == "l5.third_floor_key");
            if (tool == null || key == null) return placed;
            var copy = Instantiate(key.gameObject, tool.transform.parent);
            copy.name = "Car key";
            copy.SetActive(true);
            copy.transform.position = FriendTrail.Spot(tool.transform.position, all);
            var pickup = copy.GetComponent<PickupInteractable>();
            pickup.Configure("l5.car_key", "Your car key. The car is waiting in the basement parking.", "car key", false);
            return placed.Concat(new[] { pickup }).ToArray();
        }

        static void Build(LevelOneGame game)
        {
            var wood = game.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "Closet back");
            if (wood == null) return;
            var source = wood.sharedMaterial;
            var at = Spot;
            if (Physics.Raycast(Spot + new Vector3(0f, 1f, -.9f), Vector3.down, out var floor, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at.y = floor.point.y;

            var root = new GameObject("Ferdie's closet").transform;
            root.SetParent(game.transform, false);
            root.SetPositionAndRotation(at, Quaternion.identity);
            Board(root, "Closet back", new Vector3(0f, 1.1f, .42f), new Vector3(1.25f, 2.2f, .07f), source);
            Board(root, "Closet side", new Vector3(-.6f, 1.1f, 0f), new Vector3(.07f, 2.2f, .9f), source);
            Board(root, "Closet side", new Vector3(.6f, 1.1f, 0f), new Vector3(.07f, 2.2f, .9f), source);
            Board(root, "Closet base", new Vector3(0f, .07f, 0f), new Vector3(1.28f, .1f, .95f), source);
            Board(root, "Closet top", new Vector3(0f, 2.2f, 0f), new Vector3(1.28f, .08f, .95f), source);
            var left = Hinge(root, -.62f);
            var right = Hinge(root, .62f);
            Board(left, "Closet left door", new Vector3(.31f, 1.1f, 0f), new Vector3(.615f, 2.1f, .06f), source);
            Board(right, "Closet right door", new Vector3(-.31f, 1.1f, 0f), new Vector3(.615f, 2.1f, .06f), source);
            ClosetVisual.Dress(root);

            // His mark, chalked on the wall beside the closet.
            var gold = new Material(source);
            gold.SetTexture("_BaseMap", Texture2D.whiteTexture);
            gold.SetColor("_BaseColor", new Color(.96f, .72f, .14f));
            var star = FriendTrail.Star(root, new Vector3(-1.1f, 1.65f, .41f), .14f, gold);
            star.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var rescue = root.gameObject.AddComponent<FriendRescue>();
            rescue.game = game;
            rescue.leftHinge = left;
            rescue.rightHinge = right;
            rescue.friend = Figure(root, source);
            rescue.follower = rescue.friend.GetComponent<FriendFollower>();

            var lamp = new GameObject("Light in the closet").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = LampInside;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .86f, .66f);
            lamp.range = 1.5f;
            lamp.intensity = .35f;
            lamp.shadows = LightShadows.None;
            rescue.inside = lamp;

            // The cannibals walk round it.
            var obstacle = root.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.center = new Vector3(0f, 1.1f, 0f);
            obstacle.size = new Vector3(1.3f, 2.2f, .98f);
            obstacle.carving = true;
            Physics.SyncTransforms();
        }

        static Transform Hinge(Transform root, float x)
        {
            var hinge = new GameObject("Ferdie's closet hinge").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(x, 0f, -.47f);
            return hinge;
        }

        static void Board(Transform parent, string name, Vector3 at, Vector3 size, Material material)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = name;
            board.transform.SetParent(parent, false);
            board.transform.localPosition = at;
            board.transform.localScale = size;
            board.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // Ferdie's likeness is kept off the repository; without it a plain student stands in.
        static Transform Figure(Transform root, Material source)
        {
            var holder = new GameObject("Ferdie").transform;
            holder.SetParent(root, false);
            holder.localPosition = new Vector3(0f, .12f, .02f);
            // The model looks along +z; the doors are the other way.
            holder.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var walker = CharacterFigure.Friend(holder);
            holder.gameObject.AddComponent<FriendFollower>().Setup(walker);
            if (walker != null) return holder;

            var model = Resources.Load<GameObject>("Portraits/friend");
            var body = Resources.Load<Texture2D>("Portraits/friend_body");
            var face = Resources.Load<Texture2D>("Portraits/friend_face");
            Material Skin(Texture2D picture, Color color)
            {
                var material = new Material(source.shader);
                material.SetTexture("_BaseMap", picture);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", .08f);
                return material;
            }
            if (model != null && body != null && face != null)
            {
                var figure = Instantiate(model, holder);
                figure.transform.localScale = Vector3.one * Tall;
                foreach (var part in figure.GetComponentsInChildren<MeshRenderer>())
                    part.sharedMaterials = part.sharedMaterials
                        .Select(m => Skin(m != null && m.name.Contains("face") ? face : body, Color.white)).ToArray();
                return holder;
            }
            void Shape(PrimitiveType type, Vector3 at, Vector3 size, Color color)
            {
                var part = GameObject.CreatePrimitive(type);
                var solid = part.GetComponent<Collider>();
                solid.enabled = false;
                Destroy(solid);
                part.transform.SetParent(holder, false);
                part.transform.localPosition = at;
                part.transform.localScale = size;
                part.GetComponent<MeshRenderer>().sharedMaterial = Skin(Texture2D.whiteTexture, color);
            }
            Shape(PrimitiveType.Capsule, new Vector3(0f, .42f, 0f), new Vector3(.34f, .42f, .22f), new Color(.2f, .2f, .22f));
            Shape(PrimitiveType.Capsule, new Vector3(0f, 1.14f, 0f), new Vector3(.46f, .34f, .26f), new Color(.62f, .64f, .66f));
            Shape(PrimitiveType.Sphere, new Vector3(0f, 1.6f, 0f), new Vector3(.23f, .26f, .23f), new Color(.72f, .52f, .38f));
            return holder;
        }

        protected override void PerformInteraction(PlayerInventory inventory)
        {
            if (!game.FinalPuzzleSolved)
            {
                Talk((true, "isthatyou", "Ferdie? Is that you?", "Ferdie? Ikaw ba 'yan?", 2.2f),
                    (false, "whisper", "Shh! It's still out there. Finish the circuit, then get me out.",
                        "Shh! Nandiyan pa sa labas. Tapusin mo ang circuit, saka mo ako ilabas.", 5f));
                return;
            }
            game.RecordEvent(Joined);
            if (!game.HasEvent(Joined)) return;
            bool key = inventory != null && inventory.Contains("l5.car_key");
            Talk((true, "alive", "Ferdie! You're alive!", "Ferdie! Buhay ka!", 2.2f),
                (false, "star", "I knew you'd follow my star. Are you hurt?", "Alam kong susundan mo ang bituin ko. Nasaktan ka ba?", 3.2f),
                (true, "fine", "I'm fine. Do you know the way out?", "Ayos lang ako. Alam mo ba ang daan palabas?", 2.8f),
                (false, "ramp", "The basement. The car ramp leads outside.", "Sa basement. Palabas ang rampa ng sasakyan.", 3f),
                key ? (true, "havekey", "I have the car key. Stay close.", "Nasa akin ang susi ng kotse. Dikit ka lang sa akin.", 2.6f)
                    : (true, "nokey", "The car key is still in Finance's vault. Stay close.", "Nasa vault pa ng Finance ang susi ng kotse. Dikit ka lang sa akin.", 3.2f),
                (false, "go", "Right behind you. Go!", "Nasa likod mo lang ako. Takbo!", 2.2f));
        }

        // Called whenever the level's progress changes, and when a saved run is loaded.
        public void ApplyState(bool instant)
        {
            if (open || !game.HasEvent(Joined)) return;
            open = true;
            if (instant)
            {
                Doors(1f);
                Leave(true);
                nextLine = Time.time + 8f;
            }
            else openedAt = Time.time;
        }

        void Doors(float amount)
        {
            leftHinge.localRotation = Quaternion.Euler(0f, Swing * amount, 0f);
            rightHinge.localRotation = Quaternion.Euler(0f, -Swing * amount, 0f);
        }

        // From here on he is on his feet behind you.
        void Leave(bool fromAfar)
        {
            gone = true;
            inside.enabled = false;
            friend.SetParent(game.transform, true);
            follower.Begin(game.Player, fromAfar);
        }

        void Update()
        {
            if (game == null || !game.Ready || game.Player == null) return;
            var player = game.Player;
            // A line waits while the game is paused, and stops for good if you are caught.
            if (mouth != null)
            {
                if (player.RunEnded) mouth.Stop();
                else if (player.Paused) mouth.Pause();
                else mouth.UnPause();
            }
            if (player.Paused || player.RunEnded) return;
            Speak();
            follower.Talking = mouth != null && mouth.isPlaying && mouth.clip.name.StartsWith("ferdie_");
            float away = Vector3.Distance(player.transform.position, transform.position);

            if (!open)
            {
                // Breathing, and peering out.
                follower.Stride(0f, Time.deltaTime);
                if (!called && !game.FinalPuzzleSolved && away < 6f)
                {
                    called = true;
                    Talk((false, "psst", "Psst! Over here, in the closet!", "Psst! Dito, sa aparador!", 4f));
                }
                if (!told && game.FinalPuzzleSolved)
                {
                    told = true;
                    Talk((false, "circuit", "The circuit worked! Come and get me, I'm in the closet!",
                        "Gumana ang circuit! Puntahan mo ako, nasa aparador ako!", 5f));
                }
                return;
            }

            float since = Time.time - openedAt;
            if (!gone)
            {
                Doors(Mathf.SmoothStep(0f, 1f, since / .7f));
                // He walks out and turns to the player.
                var was = friend.position;
                float step = Mathf.SmoothStep(0f, 1f, (since - .55f) / 1.1f);
                friend.localPosition = new Vector3(0f, .12f * (1f - step), Mathf.Lerp(.02f, -1.15f, step));
                if (Time.deltaTime > 0f) follower.Stride(Vector3.Distance(was, friend.position) / Time.deltaTime, Time.deltaTime);
                inside.transform.localPosition = Vector3.Lerp(LampInside, LampOutside, step);
                inside.range = Mathf.Lerp(1.5f, 3f, step);
                inside.intensity = Mathf.Lerp(.35f, .8f, step);
                var to = player.transform.position - friend.position;
                to.y = 0f;
                if (step > .5f && to.sqrMagnitude > .01f)
                    friend.rotation = Quaternion.RotateTowards(friend.rotation, Quaternion.LookRotation(to), 220f * Time.deltaTime);
                if (since > 1.9f) Leave(false);
                return;
            }

            if (player.IsHiding) return;
            // He watches your back.
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .25f;
                // A warning cuts in over a shout, but not into a conversation.
                var hunter = Time.time >= nextWarning && talk.Count == 0 ? CannibalBehind(player) : null;
                if (hunter != null)
                {
                    follower.Point(hunter.transform.position + Vector3.up * 1.2f);
                    nextWarning = Time.time + 15f;
                    Talk((false, "lookout", "Behind you! Run!", "Sa likod mo! Takbo!", 2.4f));
                    return;
                }
            }

            // His short shouts wait until the two of you have finished talking.
            if (speaking > 0f || talk.Count > 0) { nextLine = Time.time + 14f; return; }
            if (Time.time < nextLine) return;
            nextLine = Time.time + Random.Range(17f, 26f);
            switch (line++ % 4)
            {
                case 0: Talk((false, "behind", "I'm right behind you!", "Nasa likod mo lang ako!", 3f)); break;
                case 1: Talk((false, "keepgoing", "Don't stop, keep going!", "Huwag kang titigil, tuloy lang!", 3f)); break;
                case 2: Talk((false, "basement", "The car is down in the basement!", "Nasa basement ang kotse!", 3f)); break;
                default: Talk((false, "hear", "I can hear them. Hurry!", "Naririnig ko sila. Bilisan mo!", 3f)); break;
            }
        }

        // One that is after you, or close enough to be and in plain sight.
        static LevelOnePatrol CannibalBehind(FirstPersonMotor player)
        {
            foreach (var patrol in FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None))
            {
                var offset = patrol.transform.position - player.transform.position;
                if (Mathf.Abs(offset.y) > 2f) continue;
                offset.y = 0f;
                float far = offset.magnitude;
                if (far < .1f || far > 11f || Vector3.Dot(player.transform.forward, offset / far) > -.35f) continue;
                if (patrol.Chasing) return patrol;
                var eyes = player.transform.position + Vector3.up * .6f;
                if (far < 6f && !Physics.Raycast(eyes, offset / far, far - .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return patrol;
            }
            return null;
        }

        void Talk(params (bool yours, string recording, string english, string tagalog, float seconds)[] lines)
        {
            talk.Clear();
            if (mouth != null) mouth.Stop();
            foreach (var said in lines) talk.Enqueue(said);
            speaking = 0f;
        }

        // Shows each line as a caption, and plays the team's recording of it if there is one:
        // Resources/Friend/ferdie_<name>_en or _tl, and for the player you_<name>_m_en, _f_tl and so on.
        void Speak()
        {
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            if (speaking > 0f)
            {
                speaking -= Time.deltaTime;
                // Kept up, so a cannibal's shout does not wipe the line half read.
                if (speaking > 0f) hud?.SetSubtitle(caption, speaking);
                return;
            }
            if (talk.Count == 0) return;
            var said = talk.Dequeue();
            caption = (said.yours ? HudKit.T("You: ", "Ikaw: ") : "Ferdie: ") + HudKit.T(said.english, said.tagalog);
            string who = said.yours ? "you_" + said.recording + (CharacterChoice.Current.Female ? "_f" : "_m") : "ferdie_" + said.recording;
            var clip = Resources.Load<AudioClip>("Friend/" + who + (Loc.Tagalog ? "_tl" : "_en"));
            speaking = said.seconds;
            if (clip != null)
            {
                if (mouth == null)
                {
                    // In your ears, not at a spot in the room, so it does not fade as you run.
                    mouth = gameObject.AddComponent<AudioSource>();
                    mouth.playOnAwake = false;
                    mouth.spatialBlend = 0f;
                }
                mouth.clip = clip;
                mouth.Play();
                speaking = Mathf.Max(speaking, clip.length + .3f);
            }
            hud?.SetSubtitle(caption, speaking);
        }
    }
}
