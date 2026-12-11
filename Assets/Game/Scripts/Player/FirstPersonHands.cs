using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HollowHalls
{
    // The player's own hands in front of the camera. They reach for items and look them over, push doors,
    // hold the flashlight and documents, pump when running and come up to guard against a blow.
    public sealed class FirstPersonHands : MonoBehaviour
    {
        const float ReachTime = .6f, LookTime = .75f, GuardTime = .7f, ClickTime = .28f;
        // The whole rig is drawn closer and smaller. It looks the same and stays out of walls.
        const float Near = .55f;
        static readonly int HandLight = Shader.PropertyToID("_HandLight");
        static Texture2D pageTexture;
        // Where the barrel of the flashlight lies in a closed hand.
        static readonly Vector3 Cradle = new Vector3(0f, -.031f, .066f);

        sealed class Hand
        {
            public int Side;   // -1 left, 1 right
            public Transform Root, Grip, Forearm;
            public readonly List<(Transform Joint, Quaternion Start, Vector3 Bend)> Joints = new List<(Transform, Quaternion, Vector3)>();
            public float Curl, Hold;
            // The barrel runs slantwise across the palm; the thumb rests along its top.
            public Vector3 Barrel;
            public Quaternion ThumbHold, TipHold;
        }

        // One bone of a hand while its skin is being shaped.
        struct Bone
        {
            public Vector3 A, B;
            public float Ra, Rb;
            public int Joint, Digit;   // digit 0 is the palm
        }

        enum Pose { Away, Guard, Reach, Look, Carry, Paper, Reading, Torch }

        readonly List<Object> made = new List<Object>();
        FirstPersonMotor motor;
        PlayerInventory inventory;
        PlayerHealth health;
        CharacterController body;
        NightmareToolMotion tools;
        Shader shader;
        Transform view, rig;
        Hand left, right;
        GameObject torch, paper;
        TextMeshPro paperTitle, paperText, paperFoot;
        Transform paperPicture;
        Material pictureInk;
        Light torchLight;
        Vector3 reachPoint, sway;
        Vector2 lastLook;
        Transform carried;
        float reachSince = -10f, paperSince = -100f, paperHold = 4f, guardSince = -10f, clickSince = -10f;
        float carryUntil, nextLook, pump, stride, walk, step, breathing, tired, lit = .55f;
        int lastHealth;
        bool videoPlaying, takes, beamWasOn;

        // Where a collected item travels to.
        public Transform Palm => right?.Grip;
        public bool RightShown => right != null && right.Root.gameObject.activeSelf;
        public bool LeftShown => left != null && left.Root.gameObject.activeSelf;
        public bool HoldingTorch => torch != null && torch.activeInHierarchy;
        public bool HoldingPaper => paper != null && paper.activeInHierarchy;

        void Start()
        {
            motor = GetComponent<FirstPersonMotor>();
            inventory = GetComponent<PlayerInventory>();
            health = GetComponent<PlayerHealth>();
            body = GetComponent<CharacterController>();
            view = motor.View;
            shader = Resources.Load<Shader>("Player/Hands");
            if (view == null || shader == null) return;
            torchLight = view.GetComponentInChildren<Light>(true);
            rig = new GameObject("Your hands").transform;
            rig.SetParent(view, false);
            rig.localScale = Vector3.one * Near;

            var student = CharacterChoice.Current;
            var skin = Paint(student.Skin, .12f, 1f);
            var nail = Paint(Color.Lerp(student.Skin, new Color(.93f, .62f, .62f), .35f), .75f, .5f);
            var shirt = Paint(new Color32(196, 200, 208, 255), .03f, 0f);
            var navy = Paint(new Color32(34, 41, 70, 255), .05f, 0f);
            float size = student.Female ? .93f : 1.02f;
            left = Build(-1, size, skin, nail, shirt, navy);
            right = Build(1, size, skin, nail, shirt, navy);
            torch = Torch();
            paper = Paper();
            Show(left, false);
            Show(right, false);
        }

        // Reach out to a spot in the world. When something is taken, the hand brings it up to be looked at.
        public void Reach(Vector3 world, bool take = true)
        {
            if (view == null) return;
            var at = view.InverseTransformPoint(world);
            if (at.magnitude > .62f) at = at.normalized * .62f;
            at.z = Mathf.Max(at.z, .34f);
            at.x = Mathf.Clamp(at.x, -.2f, .3f);
            at.y = Mathf.Clamp(at.y, -.3f, .08f);
            reachPoint = at;
            reachSince = Time.time;
            takes = take;
        }

        // Hold up a document that was just picked up.
        public void ShowPaper(string title = null, string text = null, string foot = null)
        {
            if (paperTitle == null) return;
            var words = string.IsNullOrWhiteSpace(text) ? string.Empty : Loc.Tr(text);
            paperTitle.text = string.IsNullOrWhiteSpace(title) ? HudKit.T("NOTE", "TALA") : Loc.Tr(title).ToUpperInvariant();
            paperText.text = words;
            // Some clues come with a picture, above the words.
            var picture = FriendTrail.Picture(title, out float tall);
            paperPicture.gameObject.SetActive(picture != null);
            float top = .083f;
            if (picture != null)
            {
                pictureInk.SetTexture("_BaseMap", picture);
                float wide = Mathf.Min(.18f, tall * picture.width / picture.height);
                paperPicture.localScale = new Vector3(wide, tall, 1f);
                paperPicture.localPosition = new Vector3(0f, .087f - tall * .5f, -.002f);
                top = .081f - tall;
            }
            // A leaflet fills the page, so its lines are kept clear of the thumbs.
            paperText.rectTransform.sizeDelta = new Vector2(picture != null ? .16f : foot != null ? .156f : .18f, top + .107f);
            paperText.transform.localPosition = new Vector3(0f, (top - .107f) * .5f, -.0015f);
            paperFoot.text = foot ?? HudKit.T("Press J to read again", "Pindutin ang J para basahin ulit");
            // It comes up once the hand has taken it, and stays long enough to be read.
            paperSince = Time.time + ReachTime * .75f;
            paperHold = Mathf.Clamp(2.5f + words.Length * .028f, 3.5f, 7f);
        }

        // Keep the right hand under an object that is being used, such as a battery.
        public void Carry(Transform item, float seconds)
        {
            carried = item;
            carryUntil = Time.time + seconds;
        }

        // ---- materials and shapes ----

        Material Paint(Color colour, float shine, float soft)
        {
            var material = new Material(shader);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Shine", shine);
            material.SetFloat("_Soft", soft);
            made.Add(material);
            return material;
        }

        static Transform Node(string title, Transform parent, Vector3 at, Quaternion turn)
        {
            var node = new GameObject(title).transform;
            node.SetParent(parent, false);
            node.localPosition = at;
            node.localRotation = turn;
            return node;
        }

        Mesh Keep(Mesh mesh)
        {
            made.Add(mesh);
            return mesh;
        }

        static Transform Piece(string title, Transform parent, Mesh mesh, Material material)
        {
            var piece = new GameObject(title);
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return piece.transform;
        }

        // A smooth shape turned along +Z. Each ring is (z, half width, half height); folds ripple the cloth.
        Transform Loft(string title, Transform parent, Material material, float folds, params Vector3[] rings)
        {
            const int Sides = 28;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int r = 0; r < rings.Length; r++)
                for (int side = 0; side < Sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / Sides;
                    float ripple = 1f + folds * Mathf.Sin(angle * 5f + rings[r].x * 95f) * Mathf.Sin(rings[r].x * 61f + angle);
                    points.Add(new Vector3(Mathf.Cos(angle) * rings[r].y * ripple, Mathf.Sin(angle) * rings[r].z * ripple, rings[r].x));
                }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int side = 0; side < Sides; side++)
                {
                    int a = r * Sides + side, b = r * Sides + (side + 1) % Sides, c = a + Sides, d = b + Sides;
                    faces.AddRange(new[] { a, b, c, b, d, c });
                }
            foreach (int end in new[] { 0, rings.Length - 1 })
            {
                // The ends get their own points, so their edges stay crisp.
                int first = points.Count;
                for (int side = 0; side < Sides; side++) points.Add(points[end * Sides + side]);
                int middle = points.Count;
                points.Add(new Vector3(0f, 0f, rings[end].x));
                for (int side = 0; side < Sides; side++)
                {
                    int a = first + side, b = first + (side + 1) % Sides;
                    faces.AddRange(end == 0 ? new[] { middle, b, a } : new[] { middle, a, b });
                }
            }
            var mesh = Keep(new Mesh { name = title });
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            var white = new Color[points.Count];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            mesh.colors = white;
            mesh.RecalculateNormals();
            return Piece(title, parent, mesh, material);
        }

        // ---- the hand ----

        // Fingers run along +Z, the back of the hand faces +Y. The skin is one smooth surface over the bones.
        Hand Build(int side, float size, Material skin, Material nail, Material shirt, Material navy)
        {
            var hand = new Hand { Side = side };
            hand.Root = Node(side < 0 ? "Left hand" : "Right hand", rig, Rest(side), Quaternion.identity);
            hand.Root.localScale = Vector3.one * size;

            var bones = new List<Bone>();
            var joints = new List<Transform> { hand.Root };
            void Add(Vector3 a, Vector3 b, float ra, float rb, int joint, int digit) =>
                bones.Add(new Bone { A = a, B = b, Ra = ra, Rb = rb, Joint = joint, Digit = digit });

            float[] lengths = { .93f, 1f, .96f, .79f };   // index to little finger
            float[] knuckles = { .087f, .090f, .086f, .079f };
            float[] bend = { 52f, 74f, 50f };
            Add(new Vector3(0f, 0f, .001f), new Vector3(0f, 0f, .022f), .0222f, .0262f, 0, 0);
            var nails = new List<(Transform tip, float length, float wide)>();
            for (int i = 0; i < 4; i++)
            {
                float x = -side * (.0312f - i * .0209f);
                var at = new Vector3(x, 0f, knuckles[i]);
                Add(new Vector3(x * .45f, 0f, .006f), at, .0165f, .0112f, 0, 0);
                float[] parts = { .036f, .025f, .022f };
                float[] radius = { .0101f, .0092f, .0084f, .0071f };
                float thin = i == 3 ? .88f : 1f;
                Transform parent = hand.Root;
                var local = at;
                for (int s = 0; s < 3; s++)
                {
                    var joint = Node("Joint", parent, local, Quaternion.identity);
                    float length = parts[s] * lengths[i];
                    Add(at, at + Vector3.forward * length, radius[s] * thin, radius[s + 1] * thin, joints.Count, i + 1);
                    joints.Add(joint);
                    hand.Joints.Add((joint, Quaternion.identity, new Vector3(bend[s], 0f, 0f)));
                    if (s == 2) nails.Add((joint, length, radius[3] * thin));
                    at += Vector3.forward * length;
                    local = new Vector3(0f, 0f, length);
                    parent = joint;
                }
            }
            // Thumb and the pad of muscle under it.
            var turn = Quaternion.Euler(10f, -side * 36f, side * 22f);
            var root = new Vector3(-side * .024f, -.007f, .022f);
            var middle = root + turn * Vector3.forward * .045f;
            var end = middle + turn * Vector3.forward * .03f;
            Add(new Vector3(-side * .012f, -.006f, .012f), Vector3.Lerp(root, middle, .6f), .018f, .0135f, 0, 0);
            var thumb = Node("Thumb", hand.Root, root, turn);
            Add(root, middle, .0172f, .0118f, joints.Count, 5);
            joints.Add(thumb);
            hand.Joints.Add((thumb, turn, new Vector3(14f, side * 20f, 0f)));
            var tip = Node("Thumb tip", thumb, new Vector3(0f, 0f, .045f), Quaternion.identity);
            Add(middle, end, .0118f, .0092f, joints.Count, 5);
            joints.Add(tip);
            hand.Joints.Add((tip, Quaternion.identity, new Vector3(12f, side * 36f, 0f)));
            nails.Add((tip, .03f, .0092f));

            // Where the thumb goes when it holds the flashlight: two bones reaching a point on top of the barrel.
            hand.Barrel = new Vector3(-side * .69f, 0f, .72f).normalized;
            var onTop = -side * Vector3.Cross(Vector3.up, hand.Barrel);
            var rest = Cradle + hand.Barrel * .042f + onTop * .021f;
            var toward = rest - root;
            float far = Mathf.Clamp(toward.magnitude, .018f, .0745f);
            toward.Normalize();
            float cos = Mathf.Clamp((.045f * .045f + far * far - .03f * .03f) / (2f * .045f * far), -1f, 1f);
            var outward = Vector3.ProjectOnPlane(onTop, toward).normalized;
            var first = toward * cos + outward * Mathf.Sqrt(1f - cos * cos);
            hand.ThumbHold = Quaternion.FromToRotation(turn * Vector3.forward, first) * turn;
            var second = (rest - (root + first * .045f)).normalized;
            hand.TipHold = Quaternion.Inverse(hand.ThumbHold) * (Quaternion.FromToRotation(hand.ThumbHold * Vector3.forward, second) * hand.ThumbHold);

            Skin(hand, bones, joints, skin);
            foreach (var (finger, length, wide) in nails)
            {
                var plate = Node("Nail", finger, new Vector3(0f, wide * .72f, length - wide * 1.05f), Quaternion.Euler(-4f, 0f, 0f));
                Loft("Nail", plate, nail, 0f,
                    new Vector3(-wide * .95f, wide * .25f, wide * .12f), new Vector3(-wide * .55f, wide * .6f, wide * .3f),
                    new Vector3(wide * .3f, wide * .66f, wide * .36f), new Vector3(wide * .85f, wide * .52f, wide * .28f),
                    new Vector3(wide * 1.08f, wide * .2f, wide * .1f));
            }

            hand.Grip = Node("Grip", hand.Root, new Vector3(0f, -.032f, .058f), Quaternion.identity);

            // Forearm back to the elbow, with the short uniform sleeve.
            hand.Forearm = Node("Forearm", hand.Root, Vector3.zero, Quaternion.identity);
            Loft("Arm", hand.Forearm, skin, 0f,
                new Vector3(-.004f, .012f, .009f), new Vector3(.004f, .0205f, .0148f), new Vector3(.018f, .0242f, .0176f), new Vector3(.04f, .0252f, .0198f),
                new Vector3(.09f, .0315f, .0262f), new Vector3(.15f, .0392f, .0342f), new Vector3(.2f, .0405f, .0368f),
                new Vector3(.245f, .0392f, .0368f));
            Loft("Cuff", hand.Forearm, navy, .008f,
                new Vector3(.214f, .0432f, .0402f), new Vector3(.219f, .0462f, .0432f), new Vector3(.262f, .0475f, .0445f),
                new Vector3(.268f, .0455f, .0425f));
            Loft("Sleeve", hand.Forearm, shirt, .035f,
                new Vector3(.266f, .045f, .042f), new Vector3(.29f, .0495f, .0462f), new Vector3(.32f, .0475f, .0448f),
                new Vector3(.36f, .0535f, .0505f), new Vector3(.40f, .0525f, .0495f), new Vector3(.45f, .058f, .054f),
                new Vector3(.50f, .060f, .056f));
            return hand;
        }

        static float Segment(Vector3 p, in Bone bone, bool flat)
        {
            var a = bone.A;
            var b = bone.B;
            // The palm is flatter than it is wide.
            if (flat) { p.y *= 1.45f; a.y *= 1.45f; b.y *= 1.45f; }
            var along = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude);
            return (p - a - along * t).magnitude - Mathf.Lerp(bone.Ra, bone.Rb, t);
        }

        static float Melt(float a, float b, float k)
        {
            float h = Mathf.Clamp01(.5f + .5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static float Field(Vector3 p, List<Bone> bones)
        {
            float palm = 1f, digits = 1f, digit = 1f;
            int current = 0;
            for (int i = 0; i < bones.Count; i++)
            {
                var bone = bones[i];
                if (bone.Digit == 0) { float d = Segment(p, bone, true); palm = palm > .9f ? d : Melt(palm, d, .012f); continue; }
                if (bone.Digit != current) { digits = Mathf.Min(digits, digit); digit = Segment(p, bone, false); current = bone.Digit; }
                else digit = Melt(digit, Segment(p, bone, false), .003f);
            }
            // Fingers stay separate from each other and flow into the palm.
            return Melt(palm, Mathf.Min(digits, digit), .008f);
        }

        // Turns the bones into a skinned surface (marching tetrahedra over the distance field).
        void Skin(Hand hand, List<Bone> bones, List<Transform> joints, Material material)
        {
            const float Cell = .0021f;
            var low = Vector3.one;
            var high = -Vector3.one;
            foreach (var bone in bones)
            {
                float r = Mathf.Max(bone.Ra, bone.Rb) + Cell * 3f;
                low = Vector3.Min(low, Vector3.Min(bone.A, bone.B) - Vector3.one * r);
                high = Vector3.Max(high, Vector3.Max(bone.A, bone.B) + Vector3.one * r);
            }
            int nx = Mathf.CeilToInt((high.x - low.x) / Cell) + 1, ny = Mathf.CeilToInt((high.y - low.y) / Cell) + 1,
                nz = Mathf.CeilToInt((high.z - low.z) / Cell) + 1;
            Vector3 At(int index) => low + new Vector3(index % nx, index / nx % ny, index / (nx * ny)) * Cell;
            var field = new float[nx * ny * nz];
            for (int i = 0; i < field.Length; i++) field[i] = Field(At(i), bones);

            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new List<int>();
            var seen = new Dictionary<long, int>();
            int Cut(int a, int b)
            {
                long key = a < b ? (long)a * field.Length + b : (long)b * field.Length + a;
                if (seen.TryGetValue(key, out int found)) return found;
                var p = Vector3.Lerp(At(a), At(b), field[a] / (field[a] - field[b]));
                const float e = .0008f;
                var n = new Vector3(Field(p + Vector3.right * e, bones) - Field(p - Vector3.right * e, bones),
                                    Field(p + Vector3.up * e, bones) - Field(p - Vector3.up * e, bones),
                                    Field(p + Vector3.forward * e, bones) - Field(p - Vector3.forward * e, bones)).normalized;
                seen[key] = points.Count;
                points.Add(p);
                normals.Add(n);
                return points.Count - 1;
            }
            void Face(int a, int b, int c)
            {
                if (Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), normals[a] + normals[b] + normals[c]) < 0f)
                    (b, c) = (c, b);
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            int[] corner = { 0, 1, nx + 1, nx, nx * ny, nx * ny + 1, nx * ny + nx + 1, nx * ny + nx };
            int[,] tetra = { { 0, 5, 1, 6 }, { 0, 1, 2, 6 }, { 0, 2, 3, 6 }, { 0, 3, 7, 6 }, { 0, 7, 4, 6 }, { 0, 4, 5, 6 } };
            var inside = new int[4];
            var outside = new int[4];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int origin = x + y * nx + z * nx * ny;
                        for (int t = 0; t < 6; t++)
                        {
                            int ins = 0, outs = 0;
                            for (int v = 0; v < 4; v++)
                            {
                                int index = origin + corner[tetra[t, v]];
                                if (field[index] < 0f) inside[ins++] = index;
                                else outside[outs++] = index;
                            }
                            if (ins == 0 || outs == 0) continue;
                            if (ins == 1) Face(Cut(inside[0], outside[0]), Cut(inside[0], outside[1]), Cut(inside[0], outside[2]));
                            else if (outs == 1) Face(Cut(inside[0], outside[0]), Cut(inside[1], outside[0]), Cut(inside[2], outside[0]));
                            else
                            {
                                int a = Cut(inside[0], outside[0]), b = Cut(inside[0], outside[1]),
                                    c = Cut(inside[1], outside[1]), d = Cut(inside[1], outside[0]);
                                Face(a, b, c);
                                Face(a, c, d);
                            }
                        }
                    }

            // Each point follows the nearest bone, blending only with the bones of the same finger.
            var weights = new BoneWeight[points.Count];
            var colours = new Color[points.Count];
            var near = new float[bones.Count];
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                int best = 0;
                for (int b = 0; b < bones.Count; b++)
                {
                    near[b] = Segment(p, bones[b], bones[b].Digit == 0);
                    if (near[b] < near[best]) best = b;
                }
                int digit = bones[best].Digit;
                int second = -1;
                for (int b = 0; b < bones.Count; b++)
                {
                    if (bones[b].Joint == bones[best].Joint) continue;
                    bool linked = bones[b].Digit == digit || bones[b].Digit == 0 || digit == 0;
                    if (linked && (second < 0 || near[b] < near[second])) second = b;
                }
                float share = second < 0 ? 0f : Mathf.Clamp01(1f - (near[second] - near[best]) / .008f) * .5f;
                weights[i].boneIndex0 = bones[best].Joint;
                weights[i].weight0 = 1f - share;
                if (second >= 0) { weights[i].boneIndex1 = bones[second].Joint; weights[i].weight1 = share; }

                // Pinker knuckles and fingertips, paler palm, a little mottling.
                float knuckle = 0f;
                foreach (var bone in bones)
                    if (bone.Digit > 0)
                    {
                        knuckle = Mathf.Max(knuckle, 1f - Vector3.Distance(p, bone.A + Vector3.up * bone.Ra) / .012f);
                        if (bone.Rb < .0095f) knuckle = Mathf.Max(knuckle, .7f * (1f - Vector3.Distance(p, bone.B) / .014f));
                    }
                var tone = Color.Lerp(Color.white, new Color(1f, .8f, .78f), Mathf.Clamp01(knuckle));
                if (normals[i].y < 0f) tone = Color.Lerp(tone, new Color(1.12f, 1.02f, .97f), -normals[i].y * .7f);
                float grain = .96f + .08f * Mathf.PerlinNoise(p.x * 420f + p.y * 260f + 7f, p.z * 380f);
                colours[i] = tone * grain;
                colours[i].a = 1f;
            }

            var mesh = Keep(new Mesh { name = "Hand skin" });
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.colors = colours;
            mesh.SetTriangles(faces, 0);
            mesh.boneWeights = weights;
            var surface = Node("Skin", hand.Root, Vector3.zero, Quaternion.identity);
            var bind = new Matrix4x4[joints.Count];
            for (int i = 0; i < joints.Count; i++) bind[i] = joints[i].worldToLocalMatrix * surface.localToWorldMatrix;
            mesh.bindposes = bind;
            var renderer = surface.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = joints.ToArray();
            renderer.rootBone = hand.Root;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.updateWhenOffscreen = true;
        }

        // ---- what they hold ----

        GameObject Torch()
        {
            var holder = Node("Flashlight", rig, Vector3.zero, Quaternion.identity);
            var black = Paint(new Color32(38, 40, 46, 255), .55f, 0f);
            var grip = Paint(new Color32(24, 25, 29, 255), .2f, 0f);
            var metal = Paint(new Color32(142, 148, 156, 255), .85f, 0f);
            var lens = Paint(new Color32(255, 246, 214, 255), .9f, 0f);
            lens.SetColor("_Glow", new Color(.75f, .68f, .48f));

            Loft("Tail", holder, grip, 0f, new Vector3(-.09f, .008f, .008f), new Vector3(-.087f, .0150f, .0150f),
                new Vector3(-.082f, .0176f, .0176f), new Vector3(-.068f, .0176f, .0176f), new Vector3(-.065f, .0160f, .0160f));
            Loft("Body", holder, black, 0f, new Vector3(-.065f, .0160f, .0160f), new Vector3(.052f, .0160f, .0160f));
            Loft("Band", holder, metal, 0f, new Vector3(-.065f, .0162f, .0162f), new Vector3(-.063f, .0172f, .0172f),
                new Vector3(-.059f, .0162f, .0162f));
            for (int i = 0; i < 6; i++)
            {
                float z = -.048f + i * .0125f;
                Loft("Ring", holder, grip, 0f, new Vector3(z, .0161f, .0161f), new Vector3(z + .002f, .0169f, .0169f),
                    new Vector3(z + .008f, .0169f, .0169f), new Vector3(z + .01f, .0161f, .0161f));
            }
            Loft("Neck", holder, black, 0f, new Vector3(.052f, .0168f, .0168f), new Vector3(.062f, .0188f, .0188f),
                new Vector3(.082f, .0278f, .0278f), new Vector3(.098f, .0292f, .0292f));
            Loft("Bezel", holder, metal, 0f, new Vector3(.098f, .0296f, .0296f), new Vector3(.1f, .0312f, .0312f),
                new Vector3(.108f, .0306f, .0306f), new Vector3(.11f, .0272f, .0272f));
            Loft("Lens", holder, lens, 0f, new Vector3(.108f, .0258f, .0258f), new Vector3(.1115f, .0232f, .0232f),
                new Vector3(.113f, .012f, .012f));
            var button = Node("Button", holder, new Vector3(0f, .0178f, .026f), Quaternion.identity);
            Loft("Button", button, Paint(new Color32(150, 36, 32, 255), .5f, 0f), 0f, new Vector3(-.008f, .003f, .002f),
                new Vector3(-.005f, .0062f, .0042f), new Vector3(.005f, .0062f, .0042f), new Vector3(.008f, .003f, .002f));
            holder.gameObject.SetActive(false);
            return holder.gameObject;
        }

        // Aged paper with stains, a fold and darkened edges. The reading screen uses it too.
        public static Texture2D PageTexture()
        {
            if (pageTexture != null) return pageTexture;
            const int W = 384, H = 512;
            pageTexture = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Aged page" };
            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y)) / 40f;
                    float stain = Mathf.PerlinNoise(x * .013f + 3f, y * .012f + 9f);
                    // A coffee ring near one corner.
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(318f, 92f)) - 46f) / 3.5f);
                    float shade = .97f + .05f * Mathf.PerlinNoise(x * .27f, y * .25f)
                                  - .2f * (1f - Mathf.Clamp01(edge + (stain - .5f) * 1.2f))
                                  - .09f * Mathf.Clamp01((stain - .58f) * 4f)
                                  - .1f * ring * stain
                                  - .07f * Mathf.Clamp01(1f - Mathf.Abs(y - H * .5f) / 4f)
                                  + .03f * Mathf.Clamp01(1f - Mathf.Abs(y - H * .5f - 6f) / 4f);
                    pixels[y * W + x] = new Color32((byte)Mathf.Clamp(231 * shade, 0, 255), (byte)Mathf.Clamp(219 * shade, 0, 255),
                        (byte)Mathf.Clamp(188 * shade, 0, 255), 255);
                }
            pageTexture.SetPixels32(pixels);
            pageTexture.Apply();
            return pageTexture;
        }

        // A bowed sheet, w and h being half its width and height.
        Transform Sheet(string title, Transform parent, Material material, float w, float h, float bow)
        {
            const int Across = 14;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i <= Across; i++)
            {
                float u = i / (float)Across;
                float deep = Mathf.Sin(u * Mathf.PI) * bow;
                points.Add(new Vector3(-w + 2 * w * u, -h, deep));
                points.Add(new Vector3(-w + 2 * w * u, h, deep));
                uv.Add(new Vector2(u, 0f));
                uv.Add(new Vector2(u, 1f));
                if (i == Across) break;
                int a = i * 2;
                faces.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }
            var mesh = Keep(new Mesh { name = title });
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);
            var white = new Color[points.Count];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            mesh.colors = white;
            mesh.RecalculateNormals();
            return Piece(title, parent, mesh, material);
        }

        // A creased, aged page with the note's own words on it.
        GameObject Paper()
        {
            var holder = Node("Document", rig, new Vector3(0f, -.01f, .46f), Quaternion.Euler(-6f, 0f, 0f));
            // Brighter than skin, so the words are easy to read in the dark.
            var material = Paint(new Color(1.3f, 1.3f, 1.26f), .02f, 0f);
            material.SetTexture("_BaseMap", PageTexture());
            Sheet("Page", holder, material, .112f, .148f, .004f);
            // The sheet bows away from the eye, so flat writing sits just in front of it.
            var red = Paint(new Color32(128, 40, 34, 255), 0f, 0f);
            var rule = Node("Rule", holder, new Vector3(0f, .093f, -.001f), Quaternion.identity);
            Sheet("Rule", rule, red, .088f, .0009f, 0f);

            paperTitle = Writing(holder, new Vector2(0f, .115f), new Vector2(.184f, .036f), .12f, TextAlignmentOptions.Center);
            paperTitle.color = HudKit.InkRed;
            if (HudKit.TitleFont != null) paperTitle.font = HudKit.TitleFont;
            paperText = Writing(holder, new Vector2(0f, -.012f), new Vector2(.18f, .19f), .105f, TextAlignmentOptions.TopLeft);
            paperFoot = Writing(holder, new Vector2(0f, -.126f), new Vector2(.18f, .018f), .068f, TextAlignmentOptions.Center);
            paperFoot.color = new Color32(72, 56, 40, 255);
            paperFoot.fontStyle = FontStyles.Italic;
            paperPicture = Node("Picture", holder, new Vector3(0f, .03f, -.002f), Quaternion.identity);
            pictureInk = Paint(new Color(1.15f, 1.15f, 1.15f), 0f, 0f);
            // The see-through parts of a picture, such as round the star, are left out.
            pictureInk.SetFloat("_Cutoff", .5f);
            Sheet("Picture", paperPicture, pictureInk, .5f, .5f, 0f);
            paperPicture.gameObject.SetActive(false);
            holder.gameObject.SetActive(false);
            return holder.gameObject;
        }

        static TextMeshPro Writing(Transform page, Vector2 at, Vector2 size, float largest, TextAlignmentOptions align)
        {
            var label = new GameObject("Writing").AddComponent<TextMeshPro>();
            label.transform.SetParent(page, false);
            label.transform.localPosition = new Vector3(at.x, at.y, -.0015f);
            label.rectTransform.sizeDelta = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = .04f;
            label.fontSizeMax = largest;
            label.color = HudKit.Ink;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.richText = false;
            return label;
        }

        // ---- moving ----

        static Vector3 Rest(int side) => new Vector3(side * .24f, -.62f, .3f);

        static void Show(Hand hand, bool on)
        {
            if (hand.Root.gameObject.activeSelf != on) hand.Root.gameObject.SetActive(on);
        }

        // closing staggers the fingers; fidget lets them move a little while holding still.
        void Move(Hand hand, bool wanted, Vector3 at, Quaternion turn, float curl, bool tight, float fidget, bool grip = false)
        {
            if (wanted) Show(hand, true);
            if (!hand.Root.gameObject.activeSelf) return;
            if (!wanted) { at = Rest(hand.Side); turn = hand.Root.localRotation; }
            float ease = tight ? 1f : 1f - Mathf.Exp(-13f * Time.deltaTime);
            hand.Root.localPosition = Vector3.Lerp(hand.Root.localPosition, at, ease);
            hand.Root.localRotation = Quaternion.Slerp(hand.Root.localRotation, turn, ease);
            hand.Curl = Mathf.Lerp(hand.Curl, curl, 1f - Mathf.Exp(-16f * Time.deltaTime));
            hand.Hold = Mathf.MoveTowards(hand.Hold, grip ? 1f : 0f, Time.deltaTime * 7f);
            for (int i = 0; i < hand.Joints.Count; i++)
            {
                var (joint, rest, bend) = hand.Joints[i];
                int finger = i < 12 ? i / 3 : 4;
                // The little fingers close a touch more than the first, as real hands do.
                float give = finger < 4 ? .86f + finger * .07f : 1f;
                // Round a barrel the first finger stays looser and the last ones close right under it.
                if (finger < 4) give = Mathf.Lerp(give, .84f + finger * .085f, hand.Hold);
                float alive = Mathf.Sin(Time.time * 1.6f + finger * 1.3f + hand.Side) * fidget;
                joint.localRotation = rest * Quaternion.Euler(bend * Mathf.Clamp(hand.Curl * give + alive, 0f, 1.08f));
                if (finger == 4 && hand.Hold > 0f)
                    joint.localRotation = Quaternion.Slerp(joint.localRotation,
                        i == hand.Joints.Count - 1 ? hand.TipHold : hand.ThumbHold, hand.Hold);
            }
            // The elbow stays low and to the side, wherever the wrist goes.
            var elbow = Vector3.Lerp(new Vector3(hand.Side * .34f, -.5f, .08f), new Vector3(hand.Side * .45f, -.28f, .14f), hand.Hold);
            var toElbow = rig.TransformPoint(elbow) - hand.Root.position;
            hand.Forearm.rotation = Quaternion.LookRotation(toElbow, hand.Root.up);
            if (!wanted && (hand.Root.localPosition - at).sqrMagnitude < .004f) Show(hand, false);
        }

        static Quaternion Aim(float x, float y, float z, Vector3 back) => Quaternion.LookRotation(new Vector3(x, y, z).normalized, back);

        // The hands trail a little when the view turns, bob with each step and heave after a run.
        void Weight()
        {
            var look = new Vector2(view.eulerAngles.y, view.eulerAngles.x);
            var turned = new Vector2(Mathf.DeltaAngle(lastLook.x, look.x), Mathf.DeltaAngle(lastLook.y, look.y));
            lastLook = look;
            if (turned.sqrMagnitude > 900f) turned = Vector2.zero;
            var drag = new Vector3(Mathf.Clamp(-turned.x * .0035f, -.03f, .03f), Mathf.Clamp(turned.y * .0035f, -.025f, .025f), 0f);
            sway = Vector3.Lerp(sway, drag, 1f - Mathf.Exp(-9f * Time.deltaTime));

            var velocity = body != null ? body.velocity : Vector3.zero;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            walk = Mathf.MoveTowards(walk, speed > .35f ? 1f : 0f, Time.deltaTime * 4f);
            step += Time.deltaTime * Mathf.Lerp(7.5f, 11.5f, pump);
            var bob = new Vector3(Mathf.Sin(step * .5f) * .007f, -Mathf.Abs(Mathf.Cos(step * .5f)) * .009f, 0f) * walk;
            tired = Mathf.MoveTowards(tired, motor.Running ? 1f : 0f, Time.deltaTime * (motor.Running ? .4f : .16f));
            breathing += Time.deltaTime * Mathf.Lerp(1.8f, 5.5f, tired);
            var breath = new Vector3(Mathf.Sin(breathing * .5f) * .002f, Mathf.Sin(breathing) * Mathf.Lerp(.0035f, .012f, tired), 0f);
            rig.localPosition = (sway + bob + breath) * Near;
            // A slight lean into each turn.
            rig.localRotation = Quaternion.Euler(0f, 0f, sway.x * 120f);
        }

        void LateUpdate()
        {
            if (rig == null) return;
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + .2f;
                videoPlaying = FindFirstObjectByType<OpeningVideo>() != null;
            }
            if (tools == null && LevelOneGame.Instance != null)
            {
                tools = LevelOneGame.Instance.GetComponent<NightmareToolMotion>();
                // The floating flashlight is replaced by the one in the hand.
                if (tools != null && tools.FlashlightModel != null)
                    foreach (var part in tools.FlashlightModel.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = true;
            }
            bool hidden = videoPlaying || motor.IsHiding || motor.Restrained || motor.RunEnded;
            if (rig.gameObject.activeSelf == hidden) rig.gameObject.SetActive(!hidden);
            if (health != null)
            {
                if (health.CurrentHealth < lastHealth && !hidden) guardSince = Time.time;
                lastHealth = health.CurrentHealth;
            }
            if (hidden || motor.Paused) return;

            bool beam = torchLight != null && torchLight.enabled;
            bool hasTorch = inventory != null && inventory.Contains("flashlight");
            if (beam != beamWasOn) { beamWasOn = beam; if (hasTorch) clickSince = Time.time; }
            lit = Mathf.MoveTowards(lit, beam ? .66f : .55f, Time.deltaTime * 2f);
            Shader.SetGlobalFloat(HandLight, lit);

            // Running puts the page away.
            if (motor.Running) paperSince = Mathf.Min(paperSince, Time.time - paperHold);

            float reach = (Time.time - reachSince) / ReachTime;
            float looking = (Time.time - reachSince - ReachTime) / LookTime;
            float guard = (Time.time - guardSince) / GuardTime;
            float held = Time.time - paperSince;
            var tool = tools != null ? tools.Held : null;
            var pose = Pose.Away;
            if (motor.ReadingClues) pose = Pose.Reading;
            else if (guard >= 0f && guard < 1f) pose = Pose.Guard;
            else if (reach >= 0f && reach < 1f) pose = Pose.Reach;
            else if (held >= 0f && held < paperHold) pose = Pose.Paper;
            else if (takes && looking >= 0f && looking < 1f) pose = Pose.Look;
            else if (tool != null || (carried != null && Time.time < carryUntil)) pose = Pose.Carry;
            else if (hasTorch && (beam || Time.time - clickSince < ClickTime)) pose = Pose.Torch;

            torch.SetActive(pose == Pose.Torch);
            paper.SetActive(pose == Pose.Paper);
            Weight();

            Vector3 at = Rest(1), other = Rest(-1);
            Quaternion turn = Quaternion.identity, otherTurn = Quaternion.identity;
            float curl = .3f, fidget = .035f;
            bool tight = false;
            bool rightWanted = pose != Pose.Away, leftWanted = pose == Pose.Paper || pose == Pose.Reading || pose == Pose.Guard;

            switch (pose)
            {
                case Pose.Guard:
                    // Both arms jerk up in front of the face, then drop.
                    float up = Mathf.Sin(Mathf.Clamp01(guard) * Mathf.PI);
                    var shake = new Vector3(Mathf.Sin(Time.time * 47f), Mathf.Sin(Time.time * 39f), 0f) * (.012f * (1f - guard));
                    at = Vector3.Lerp(new Vector3(.2f, -.32f, .36f), new Vector3(.1f, -.075f, .38f), up) + shake;
                    other = Vector3.Lerp(new Vector3(-.2f, -.32f, .36f), new Vector3(-.12f, -.1f, .4f), up) - shake;
                    turn = Aim(-.45f, .85f, .2f, new Vector3(.2f, 0f, -1f));
                    otherTurn = Aim(.45f, .85f, .2f, new Vector3(-.2f, 0f, -1f));
                    curl = .18f;
                    tight = true;
                    break;
                case Pose.Reach:
                    // Out quickly, a beat to take hold, then back.
                    float reached = reach < .42f ? Mathf.SmoothStep(0f, 1f, reach / .42f)
                        : reach < .58f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (reach - .58f) / .42f);
                    var wrist = reachPoint - (reachPoint - Rest(1)).normalized * .075f;
                    var arc = Vector3.up * (.035f * Mathf.Sin(reached * Mathf.PI));
                    at = Vector3.Lerp(new Vector3(.2f, -.34f, .32f), wrist, reached) + arc;
                    turn = Aim(reachPoint.x - .22f, reachPoint.y + .3f, .75f, new Vector3(.25f, 1f, 0f))
                           * Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 8f, reached));
                    // Fingers spread on the way out and close on the thing; a push keeps them open.
                    curl = reach < .42f ? .04f : takes ? .85f : .12f;
                    tight = true;
                    break;
                case Pose.Look:
                    // Palm up, turning what was picked up, then away into a pocket.
                    float show = Mathf.Sin(Mathf.Clamp01(looking / .75f) * Mathf.PI * .5f);
                    float stow = Mathf.SmoothStep(0f, 1f, (looking - .72f) / .28f);
                    at = Vector3.Lerp(new Vector3(.19f, -.29f, .34f), new Vector3(.1f, -.15f, .37f), show);
                    at = Vector3.Lerp(at, new Vector3(.27f, -.52f, .22f), stow);
                    turn = Aim(-.5f, .22f, .84f, new Vector3(.1f, -1f, -.2f)) * Quaternion.Euler(0f, 0f, Mathf.Sin(looking * 7f) * 12f);
                    curl = .5f;
                    break;
                case Pose.Carry:
                    var spot = rig.InverseTransformPoint(tool != null ? tool.position : carried.position);
                    at = spot + new Vector3(.02f, -.055f, -.075f);
                    turn = Aim(-.15f, .2f, .9f, new Vector3(.3f, -1f, 0f));
                    curl = .6f;
                    tight = true;
                    break;
                case Pose.Paper:
                    // The page comes up folded, opens, settles, and drops away at the end.
                    float raised = Mathf.SmoothStep(0f, 1f, held / .4f);
                    float opened = Mathf.SmoothStep(0f, 1f, (held - .12f) / .45f);
                    float away = Mathf.SmoothStep(0f, 1f, (held - paperHold + .35f) / .35f);
                    float drop = Mathf.Lerp(-.36f, 0f, raised) - .4f * away;
                    var float_ = new Vector3(Mathf.Sin(Time.time * 1.1f) * .002f, Mathf.Sin(Time.time * 1.7f) * .003f, 0f);
                    at = new Vector3(.168f, -.11f + drop, .43f) + float_;
                    other = new Vector3(-.168f, -.105f + drop, .43f) + float_;
                    turn = Aim(-.45f, .6f, .66f, new Vector3(1f, 0f, .25f));
                    otherTurn = Aim(.45f, .6f, .66f, new Vector3(-1f, 0f, .25f));
                    paper.transform.localPosition = new Vector3(0f, .004f + drop, .46f) + float_;
                    paper.transform.localRotation = Quaternion.Euler(-6f + (1f - raised) * 35f, 0f, Mathf.Sin(Time.time * .9f) * .8f);
                    paper.transform.localScale = new Vector3(1.24f, 1.24f * Mathf.Lerp(.18f, 1f, opened), 1f);
                    curl = .42f;
                    tight = true;
                    fidget = .012f;
                    break;
                case Pose.Reading:
                    // Either side of the page on screen.
                    var camera = Camera.main;
                    float half = .5f * Mathf.Tan((camera != null ? camera.fieldOfView : 75f) * .5f * Mathf.Deg2Rad);
                    float side = half * (camera != null ? camera.aspect : 1.78f) * .6f;
                    at = new Vector3(side, -half * .5f, .5f);
                    other = new Vector3(-side, -half * .5f, .5f);
                    turn = Aim(-.5f, .75f, .35f, new Vector3(.5f, 0f, -1f));
                    otherTurn = Aim(.5f, .75f, .35f, new Vector3(-.5f, 0f, -1f));
                    curl = .32f;
                    break;
                case Pose.Torch:
                    // A small flick of the wrist as the switch clicks. The lens points ahead, the back of the hand out.
                    float click = Mathf.Sin(Mathf.Clamp01((Time.time - clickSince) / ClickTime) * Mathf.PI);
                    var aim = new Vector3(-.23f, .12f - .13f * click, 1f).normalized;
                    turn = Quaternion.LookRotation(aim, new Vector3(1f, -.1f, 0f))
                           * Quaternion.Inverse(Quaternion.LookRotation(right.Barrel, Vector3.up));
                    at = new Vector3(.158f, -.134f - .015f * click, .465f) - turn * (Cradle * right.Root.localScale.x);
                    curl = .94f;
                    fidget = .008f;
                    break;
            }

            // Running: the arms pump fast, one forward as the other goes back. The flashlight stays in its hand.
            bool free = pose == Pose.Away || pose == Pose.Torch;
            pump = free ? Mathf.MoveTowards(pump, motor.Running ? 1f : 0f, Time.deltaTime * 5f) : 0f;
            if (pump > 0f)
            {
                stride += Time.deltaTime * Mathf.PI * 2f * 1.9f;
                float swing = Mathf.Sin(stride), lift = Mathf.Cos(stride);
                rightWanted = leftWanted = true;
                bool lamp = pose == Pose.Torch;
                if (lamp) at += new Vector3(0f, .03f * swing + .008f * lift, .04f * swing) * pump;
                else at = Vector3.Lerp(at, new Vector3(.2f - .025f * swing, -.215f + .085f * swing + .012f * lift, .4f + .1f * swing), pump);
                other = Vector3.Lerp(Rest(-1), new Vector3(-.2f - .025f * swing, -.215f - .085f * swing - .012f * lift, .4f - .1f * swing), pump);
                turn = lamp ? Quaternion.Euler(-7f * swing * pump, 0f, 0f) * turn
                    : Quaternion.Slerp(turn, Aim(-.25f, .35f + .25f * swing, .85f, new Vector3(1f, .3f + .2f * lift, 0f)), pump);
                otherTurn = Aim(.25f, .35f - .25f * swing, .85f, new Vector3(-1f, .3f - .2f * lift, 0f));
                if (!lamp) curl = Mathf.Lerp(curl, .88f, pump);
            }

            // While pumping, the hands keep up with the stride instead of easing towards it.
            Move(right, rightWanted, at, turn, curl, tight || pump >= 1f, fidget, pose == Pose.Torch);
            Move(left, leftWanted, other, otherTurn, curl, tight || pump >= 1f, fidget);

            if (torch.activeSelf)
            {
                // Held by the hand, so the two never drift apart. The switch is rolled round to the top.
                torch.transform.rotation = right.Root.rotation * Quaternion.LookRotation(right.Barrel, Vector3.up) * Quaternion.Euler(0f, 0f, 90f);
                torch.transform.position = right.Root.TransformPoint(Cradle) + torch.transform.forward * (.014f * Near);
            }
        }

        void OnDestroy()
        {
            if (rig != null) Destroy(rig.gameObject);
            foreach (var thing in made) Destroy(thing);
        }
    }
}
