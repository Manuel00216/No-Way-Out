using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowHalls
{
    // The camera monitor at the Computer Lab 2 desk: live feeds from the building's security cameras.
    // The player cannot move or look while it is open, but the building keeps going, so a cannibal can
    // still walk up. Taking a hit, being caught or pressing Esc closes it at once.
    public sealed partial class CctvMonitor : MonoBehaviour
    {
        public static CctvMonitor Instance { get; private set; }
        public static bool Open { get; private set; }
        static int closedFrame = -1;

        // Esc belongs to the monitor while it is open, and for the frame it closes, so it never also pauses the game.
        public static bool SwallowsEscape => closedFrame == Time.frameCount ||
            (Open && Instance != null && Instance.player != null && !Instance.player.Paused);

        // The Level 2 step: a cannibal seen on a feed, or the cameras watched for a while.
        public const string SeenEvent = "l2.cctv_seen";

        const int FeedW = 256, FeedH = 144, BigW = 512, BigH = 288;
        const float RenderEvery = .1f;       // about ten pictures a second for each feed on screen
        const float WatchSeconds = 20f;      // a quiet building still counts after this long at the screen
        const float NearMetres = 14f;

        LevelOneGame game;
        FirstPersonMotor player;
        PlayerHealth health;
        Camera mainCamera;
        int mainMask, lastHealth, openedFrame;
        float clock, watched;
        AudioSource ui;

        readonly List<CctvCameras.Feed> feeds = new List<CctvCameras.Feed>();
        Camera[] cams;
        GameObject rig;
        readonly RenderTexture[] slotTextures = new RenderTexture[4];
        RenderTexture bigTexture;
        int page;
        int zoomed = -1;                                   // index into feeds; -1 shows the grid
        readonly int[] feedAt = { -1, -1, -1, -1 };        // the feed each of the four tiles shows
        readonly float[] nextRender = new float[4];
        readonly float[] burst = new float[4];

        LevelOnePatrol[] patrols = System.Array.Empty<LevelOnePatrol>();
        float nextPatrolList, nextScan, nextAlert;
        readonly Dictionary<LevelOnePatrol, Vector3> lastPosition = new Dictionary<LevelOnePatrol, Vector3>();
        readonly Dictionary<LevelOnePatrol, Vector3> velocity = new Dictionary<LevelOnePatrol, Vector3>();
        bool[] motionNow = System.Array.Empty<bool>();
        float[] lastMotion = System.Array.Empty<float>();  // monitor clock at the last sighting, or -1
        readonly RaycastHit[] hits = new RaycastHit[24];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Open = false;
            closedFrame = -1;
        }

        public static void Show(LevelOneGame level)
        {
            if (Open || level == null || level.Player == null) return;
            if (Instance == null) Instance = new GameObject("CCTV monitor").AddComponent<CctvMonitor>();
            Instance.Begin(level);
        }

        int PageCount => Mathf.Max(1, Mathf.CeilToInt(feeds.Count / 4f));
        bool Dark => game != null && game.LevelNumber == 4;   // Level 4's blackout

        // ---------------- opening and closing ----------------

        void Begin(LevelOneGame level)
        {
            game = level;
            player = level.Player;
            health = player.GetComponent<PlayerHealth>();
            feeds.Clear();
            feeds.AddRange(CctvCameras.For(level.LevelNumber));
            if (ui == null)
            {
                ui = gameObject.AddComponent<AudioSource>();
                ui.spatialBlend = 0f;
                ui.playOnAwake = false;
            }
            BuildCameras();
            BuildInterface();
            MakeTextures();
            if (motionNow.Length != feeds.Count)
            {
                motionNow = new bool[feeds.Count];
                lastMotion = new float[feeds.Count];
            }
            for (int i = 0; i < lastMotion.Length; i++) { motionNow[i] = false; lastMotion[i] = -1f; }
            page = 0;
            zoomed = -1;
            clock = 0f;
            watched = 0f;
            nextScan = 0f;
            nextAlert = 0f;
            patrols = System.Array.Empty<LevelOnePatrol>();
            nextPatrolList = 0f;
            lastPosition.Clear();
            velocity.Clear();
            mainCamera = Camera.main;
            if (mainCamera != null) { mainMask = mainCamera.cullingMask; mainCamera.cullingMask = 0; }   // nothing to draw behind a full-screen picture
            player.ReadingClues = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            lastHealth = health != null ? health.CurrentHealth : 0;
            openedFrame = Time.frameCount;
            Open = true;
            canvas.gameObject.SetActive(true);
            OpenInterface();
            Refresh(true);
            Play(CctvAudio.Burst, .25f);
        }

        void Close()
        {
            if (!Open) return;
            Open = false;
            closedFrame = Time.frameCount;
            if (canvas != null) canvas.gameObject.SetActive(false);
            if (mainCamera != null) mainCamera.cullingMask = mainMask;
            if (player != null)
            {
                player.ReadingClues = false;
                if (!player.Paused)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
            ReleaseTextures();
        }

        void OnDestroy()
        {
            if (Open && mainCamera != null) mainCamera.cullingMask = mainMask;
            if (Open && player != null) player.ReadingClues = false;
            Open = false;
            if (Instance == this) Instance = null;
            ReleaseTextures();
        }

        void OnDisable()
        {
            // Never leave the world blind if this object is switched off while the monitor is up.
            if (Open && Instance == this) Close();
        }

        // ---------------- cameras and pictures ----------------

        void BuildCameras()
        {
            if (rig != null) return;
            rig = new GameObject("CCTV cameras");
            rig.transform.SetParent(transform, false);
            cams = new Camera[feeds.Count];
            for (int i = 0; i < feeds.Count; i++)
            {
                var feed = feeds[i];
                var go = new GameObject(feed.Short);
                go.transform.SetParent(rig.transform, false);
                var look = (feed.Target - feed.Position).normalized;
                // A hand's width in front of the housing, so the camera never sees its own body.
                go.transform.SetPositionAndRotation(feed.Position + look * .24f, Quaternion.LookRotation(look, Vector3.up));
                var cam = go.AddComponent<Camera>();
                cam.enabled = false;                    // drawn by hand, only while on screen
                cam.fieldOfView = feed.Fov;
                cam.aspect = 16f / 9f;
                cam.nearClipPlane = .08f;
                cam.farClipPlane = 70f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderShadows = false;
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
                cams[i] = cam;
            }
        }

        void MakeTextures()
        {
            for (int s = 0; s < 4; s++)
                if (slotTextures[s] == null || !slotTextures[s].IsCreated()) slotTextures[s] = NewTexture(FeedW, FeedH, "CCTV tile " + s);
            if (bigTexture == null || !bigTexture.IsCreated()) bigTexture = NewTexture(BigW, BigH, "CCTV enlarged");
        }

        static RenderTexture NewTexture(int width, int height, string name)
        {
            var texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = name,
                antiAliasing = 1,
                useMipMap = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.Create();
            return texture;
        }

        void ReleaseTextures()
        {
            for (int s = 0; s < 4; s++)
                if (slotTextures[s] != null) { slotTextures[s].Release(); Destroy(slotTextures[s]); slotTextures[s] = null; }
            if (bigTexture != null) { bigTexture.Release(); Destroy(bigTexture); bigTexture = null; }
        }

        void Draw(Camera cam, RenderTexture target)
        {
            if (cam == null || target == null) return;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else
            {
                cam.targetTexture = target;
                cam.Render();
                cam.targetTexture = null;
            }
        }

        // ---------------- which feed is where ----------------

        bool TileShown(int slot) => feedAt[slot] >= 0 && (zoomed < 0 || feedAt[slot] == zoomed);

        void Refresh(bool first = false)
        {
            if (zoomed >= 0) page = zoomed / 4;
            page = Mathf.Clamp(page, 0, PageCount - 1);
            for (int s = 0; s < 4; s++)
            {
                int wanted = page * 4 + s < feeds.Count ? page * 4 + s : -1;
                if (feedAt[s] != wanted || first) burst[s] = 1f;
                feedAt[s] = wanted;
                nextRender[s] = clock + s * .025f;
            }
            RefreshChips();
        }

        void Step(int direction)
        {
            if (feeds.Count == 0) return;
            if (zoomed >= 0) zoomed = (zoomed + direction + feeds.Count) % feeds.Count;
            else page = (page + direction + PageCount) % PageCount;
            Refresh();
            Play(CctvAudio.Click, .5f);
            Play(CctvAudio.Burst, .18f);
        }

        void Zoom(int feedIndex)
        {
            if (feedIndex < 0 || feedIndex >= feeds.Count) return;
            zoomed = feedIndex;
            Refresh();
            for (int s = 0; s < 4; s++) if (feedAt[s] == feedIndex) burst[s] = .7f;
            Play(CctvAudio.Click, .5f);
        }

        void Unzoom()
        {
            if (zoomed < 0) return;
            zoomed = -1;
            Refresh();
            Play(CctvAudio.Click, .5f);
        }

        void Play(AudioClip clip, float volume)
        {
            if (ui != null && clip != null) ui.PlayOneShot(clip, volume);
        }

        // ---------------- every frame ----------------

        void Update()
        {
            if (!Open) return;
            if (player == null || game == null) { Close(); return; }
            canvas.enabled = !player.Paused;
            if (player.Paused) return;      // the pause menu has the screen, and the monitor's own clock stands still

            float dt = Time.unscaledDeltaTime;
            clock += dt;
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            // Taking a hit, dying or being caught ends the call at once.
            int hp = health != null ? health.CurrentHealth : lastHealth;
            if (player.RunEnded || !game.CanAcceptPlayerInteractions || hp < lastHealth) { Close(); return; }
            lastHealth = hp;

            // The E press that opened the monitor must not also turn the page.
            if (Time.frameCount > openedFrame) HandleInput(Keyboard.current, Mouse.current);
            if (!Open) return;

            Track(Time.deltaTime);
            Scan();
            Watch(dt);
            Draw();
            Present(dt);
        }

        void HandleInput(Keyboard keys, Mouse mouse)
        {
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame) { Close(); return; }
                if (keys.eKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame) Step(1);
                else if (keys.qKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.pageUpKey.wasPressedThisFrame) Step(-1);
                if (keys.digit1Key.wasPressedThisFrame) ZoomSlot(0);
                else if (keys.digit2Key.wasPressedThisFrame) ZoomSlot(1);
                else if (keys.digit3Key.wasPressedThisFrame) ZoomSlot(2);
                else if (keys.digit4Key.wasPressedThisFrame) ZoomSlot(3);
                if (keys.backspaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Unzoom();
            }
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) Click(mouse.position.ReadValue());
                if (mouse.rightButton.wasPressedThisFrame) Unzoom();
            }
        }

        void ZoomSlot(int slot)
        {
            if (zoomed >= 0) { Unzoom(); return; }
            if (slot >= 0 && slot < 4 && feedAt[slot] >= 0) Zoom(feedAt[slot]);
        }

        // ---------------- who is on camera ----------------

        void RefreshPatrols()
        {
            nextPatrolList = clock + 1.5f;
            patrols = FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None);
        }

        // How each cannibal is moving, so the feed can say which way it is going.
        void Track(float dt)
        {
            if (clock >= nextPatrolList) RefreshPatrols();
            if (dt <= 0f) return;
            foreach (var patrol in patrols)
            {
                if (patrol == null) continue;
                var at = patrol.transform.position;
                if (lastPosition.TryGetValue(patrol, out var before))
                {
                    var moved = (at - before) / dt;
                    moved.y = 0f;
                    velocity.TryGetValue(patrol, out var old);
                    velocity[patrol] = Vector3.Lerp(old, moved, .12f);
                }
                lastPosition[patrol] = at;
            }
        }

        float MaxSight => Dark ? 9f : 45f;

        bool Blocked(Vector3 from, Vector3 to, LevelOnePatrol patrol)
        {
            var way = to - from;
            float distance = way.magnitude;
            if (distance < .01f) return false;
            int count = Physics.RaycastNonAlloc(from, way / distance, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = hits[i].collider.transform;
                if (other.IsChildOf(patrol.transform) || other.IsChildOf(player.transform) || other.GetComponentInParent<LevelOnePatrol>() != null) continue;
                return true;
            }
            return false;
        }

        // Where a cannibal stands in a feed's picture, and whether the camera can really see it.
        bool Project(int feed, LevelOnePatrol patrol, out Rect box)
        {
            box = default;
            var cam = cams[feed];
            if (cam == null || patrol == null || !patrol.isActiveAndEnabled) return false;
            var feet = patrol.transform.position;
            var head = feet + Vector3.up * 1.85f;
            var middle = feet + Vector3.up * .95f;
            var eye = cam.transform.position;
            if (Vector3.Distance(eye, middle) > MaxSight) return false;
            var inMiddle = cam.WorldToViewportPoint(middle);
            if (inMiddle.z < .3f || inMiddle.x < -.02f || inMiddle.x > 1.02f || inMiddle.y < -.02f || inMiddle.y > 1.02f) return false;
            if (Blocked(eye, middle, patrol) && Blocked(eye, head, patrol)) return false;
            var inFeet = cam.WorldToViewportPoint(feet);
            var inHead = cam.WorldToViewportPoint(head);
            float low = Mathf.Min(inFeet.y, inHead.y), high = Mathf.Max(inFeet.y, inHead.y);
            float height = Mathf.Max(.06f, high - low) * 1.12f;
            float width = Mathf.Max(.04f, height * .2f);
            box = new Rect(inMiddle.x - width * .5f, (low + high) * .5f - height * .5f, width, height);
            return true;
        }

        void Scan()
        {
            if (clock < nextScan) return;
            nextScan = clock + .25f;
            for (int i = 0; i < feeds.Count; i++)
            {
                bool seen = false;
                foreach (var patrol in patrols) if (Project(i, patrol, out _)) { seen = true; break; }
                if (seen && !motionNow[i]) Entered(i);
                motionNow[i] = seen;
                if (seen) lastMotion[i] = clock;
            }
        }

        bool OnScreen(int feed)
        {
            for (int s = 0; s < 4; s++) if (feedAt[s] == feed && TileShown(s)) return true;
            return false;
        }

        void Entered(int feed)
        {
            AddLog(feeds[feed].Short);
            if (!OnScreen(feed)) return;
            Play(CctvAudio.Beep, .5f);
            MarkSeen(true);
        }

        // Level 2 asks the player to use the monitor: a cannibal on a feed, or a while at the screen.
        void Watch(float dt)
        {
            watched += dt;
            if (watched >= WatchSeconds) MarkSeen(false);
        }

        void MarkSeen(bool spotted)
        {
            if (game.LevelNumber != 2 || game.HasEvent(SeenEvent)) return;
            game.RecordEvent(SeenEvent);
            if (!game.HasEvent(SeenEvent)) return;
            Toast(spotted ? HudKit.T("OBJECTIVE UPDATED  -  CANNIBAL SPOTTED ON CAMERA", "NA-UPDATE ANG LAYUNIN  -  NAKITA ANG CANNIBAL SA CAMERA")
                          : HudKit.T("OBJECTIVE UPDATED  -  CAMERAS CHECKED", "NA-UPDATE ANG LAYUNIN  -  NATINGNAN ANG MGA CAMERA"));
        }

        // ---------------- drawing the feeds ----------------

        void Draw()
        {
            for (int s = 0; s < 4; s++)
            {
                if (!TileShown(s) || clock < nextRender[s]) continue;
                nextRender[s] = clock + RenderEvery;
                Draw(cams[feedAt[s]], feedAt[s] == zoomed ? bigTexture : slotTextures[s]);
            }
        }

        // The cannibals in this feed's picture, as red tracking boxes.
        void Mark(int slot, int feed, Tile tile)
        {
            int used = 0;
            foreach (var patrol in patrols)
            {
                if (!Project(feed, patrol, out var box)) continue;
                var shown = tile.BoxAt(used++, this);
                shown.root.gameObject.SetActive(true);
                shown.root.anchorMin = new Vector2(Mathf.Clamp01(box.xMin), Mathf.Clamp01(box.yMin));
                shown.root.anchorMax = new Vector2(Mathf.Clamp01(box.xMax), Mathf.Clamp01(box.yMax));
                shown.label.text = "CANNIBAL  " + Heading(patrol, cams[feed]);
            }
            for (int i = used; i < tile.boxes.Count; i++) tile.boxes[i].root.gameObject.SetActive(false);
        }

        string Heading(LevelOnePatrol patrol, Camera cam)
        {
            velocity.TryGetValue(patrol, out var moving);
            if (moving.magnitude < .2f) return HudKit.T("STILL", "NAKATIGIL");
            var toCamera = cam.transform.position - patrol.transform.position;
            toCamera.y = 0f;
            float closing = Vector3.Dot(moving.normalized, toCamera.normalized);
            if (closing > .55f) return HudKit.T("APPROACHING", "PALAPIT");
            if (closing < -.55f) return HudKit.T("MOVING AWAY", "PAALIS");
            return Vector3.Dot(moving, cam.transform.right) > 0f ? HudKit.T("MOVING RIGHT", "PAKANAN") : HudKit.T("MOVING LEFT", "PAKALIWA");
        }

        // ---------------- the cannibal nearby warning ----------------

        void Warn(out float metres, out LevelOnePatrol nearest)
        {
            metres = float.MaxValue;
            nearest = null;
            foreach (var patrol in patrols)
            {
                if (patrol == null || !patrol.isActiveAndEnabled) continue;
                var way = patrol.transform.position - player.transform.position;
                if (Mathf.Abs(way.y) > 2.6f) continue;      // another floor
                float flat = new Vector2(way.x, way.z).magnitude;
                if (flat < metres) { metres = flat; nearest = patrol; }
            }
        }

        string Bearing(LevelOnePatrol patrol)
        {
            var way = patrol.transform.position - player.transform.position;
            way.y = 0f;
            var ahead = player.transform.forward;
            ahead.y = 0f;
            float angle = Vector3.SignedAngle(ahead, way, Vector3.up);
            if (Mathf.Abs(angle) < 50f) return HudKit.T("AHEAD", "SA HARAP");
            if (Mathf.Abs(angle) > 130f) return HudKit.T("BEHIND YOU", "SA LIKOD MO");
            return angle > 0f ? HudKit.T("TO YOUR RIGHT", "SA KANAN MO") : HudKit.T("TO YOUR LEFT", "SA KALIWA MO");
        }
    }
}
