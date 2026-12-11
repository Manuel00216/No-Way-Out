using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HollowHalls
{
    // A 3D student in school uniform, shaped over the skeleton of the team's walk animations.
    public sealed class CharacterFigure : MonoBehaviour
    {
        const int Sides = 20;
        enum Cloth { Shirt, Navy, Skin, Bottom, Shoe, Hair, Strap, Card, Metal }

        sealed class Shape
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<BoneWeight> Weights = new List<BoneWeight>();
            public readonly List<int>[] Faces = new List<int>[9];
            public Shape() { for (int i = 0; i < Faces.Length; i++) Faces[i] = new List<int>(); }
        }

        // One slice through a limb: its middle, its two half-widths, and which bones carry it.
        struct Ring
        {
            public Vector3 Middle, A, B;
            public int Bone, Other;
            public float Share;   // how much of the other bone
            public Cloth Cloth;
        }

        readonly List<Object> made = new List<Object>();
        readonly Dictionary<string, Transform> named = new Dictionary<string, Transform>();
        readonly List<Transform> bones = new List<Transform>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable walk, run;
        float stillAt;
        // The way from ankle to toe of a foot standing flat, and how each foot was held when its shoe was made.
        Vector3 flatFoot;
        float ankleHeight;
        readonly Dictionary<string, (Quaternion turn, Vector3 held)> soles = new Dictionary<string, (Quaternion, Vector3)>();
        // Bones also moved by hand on top of the animation: put back first, so nothing piles up.
        static readonly string[] Posed = { "Hips", "Spine", "Neck", "LeftUpLeg", "LeftLeg", "LeftFoot",
            "RightUpLeg", "RightLeg", "RightFoot", "RightArm", "RightForeArm", "LeftArm", "LeftForeArm" };
        readonly List<(Transform bone, Vector3 position, Quaternion rotation)> rest = new List<(Transform, Vector3, Quaternion)>();

        public static CharacterFigure Create(int index, bool withHead, Transform parent) =>
            Make(CharacterChoice.All[index], CharacterChoice.Face(index), withHead, withHead, parent);

        const float FriendTall = 1.72f;
        static readonly CharacterChoice.Student Ferdie = new CharacterChoice.Student
        {
            Name = "FERDIE", Female = false, Height = 1f, Style = CharacterChoice.Hair.Short,
            Skin = new Color32(166, 118, 103, 255), HairColour = new Color32(22, 18, 18, 255), Lanyard = new Color32(232, 186, 20, 255)
        };

        // Ferdie, in the same uniform as everyone, with his own head if this computer has it
        // (his likeness is kept off the repository).
        public static CharacterFigure Friend(Transform parent)
        {
            var model = Resources.Load<GameObject>("Portraits/friend_head");
            var body = Resources.Load<Texture2D>("Portraits/friend_body");
            var face = Resources.Load<Texture2D>("Portraits/friend_face");
            bool own = model != null && body != null && face != null;
            var figure = Make(Ferdie, null, !own, true, parent);
            if (figure != null && own) figure.Wear(model, body, face);
            return figure;
        }

        static CharacterFigure Make(CharacterChoice.Student student, Texture2D picture, bool withHead, bool neck, Transform parent)
        {
            var path = student.Female ? "Body/FemaleWalk" : "Body/MaleWalk";
            var model = Resources.Load<GameObject>(path);
            var walkClip = Clip(path);
            var runClip = Clip("Body/Run");
            if (model == null || walkClip == null || runClip == null) return null;

            var body = Instantiate(model);
            body.name = "Figure";
            // Shaped at the origin, facing forward, then moved into place.
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var figure = body.AddComponent<CharacterFigure>();
            figure.Build(student, picture, withHead, neck);
            body.transform.SetParent(parent, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one * student.Height;
            figure.Animate(walkClip, runClip);
            return figure;
        }

        static AnimationClip Clip(string path)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(path))
                if (!clip.name.StartsWith("__preview")) return clip;
            return null;
        }

        // moving: 0 standing, 1 walking. running: 0 walk, 1 run.
        public void Pose(float walkTime, float runTime, float moving, float running)
        {
            double walkLength = walk.GetAnimationClip().length, runLength = run.GetAnimationClip().length;
            walk.SetTime(Mathf.Lerp(stillAt, (float)(walkTime % walkLength), moving));
            run.SetTime(runTime % runLength);
            foreach (var (bone, position, rotation) in rest)
            {
                bone.localPosition = position;
                bone.localRotation = rotation;
            }
            mixer.SetInputWeight(0, 1f - running * moving);
            mixer.SetInputWeight(1, running * moving);
            graph.Evaluate();
        }

        public float StillTime => stillAt;

        // Small movements on top of the walk and run; call after Pose. Angles are in degrees:
        // look turns the head, nod dips it, lean bends the chest forward. stand, crouch and point go from 0 to 1.
        public void Gesture(float look, float nod, float lean, float stand, float crouch, float point, Vector3 target)
        {
            if (stand > 0f) Straighten(stand);
            if (crouch > 0f) Crouch(crouch);
            var spine = named["Spine"];
            spine.rotation = Quaternion.AngleAxis(lean + 30f * crouch, transform.right) * spine.rotation;
            var neck = named["Neck"];
            neck.rotation = Quaternion.AngleAxis(look, transform.up) * Quaternion.AngleAxis(nod - 24f * crouch, transform.right) * neck.rotation;
            if (point <= 0f) return;
            Toward("RightArm", "RightForeArm", target, point);
            Toward("RightForeArm", "RightHand", target, point);
        }

        // For a car seat: thighs forward, and the shins angled so both feet rest on the floor; call after Pose.
        public void Sit(Vector3 floor)
        {
            foreach (var side in new[] { "Left", "Right" })
            {
                Transform thigh = named[side + "UpLeg"], shin = named[side + "Leg"], foot = named[side + "Foot"];
                Turn(thigh, shin, transform.forward, 1f);
                float drop = Vector3.Dot(shin.position - floor, transform.up) - ankleHeight * transform.lossyScale.y;
                float down = Mathf.Clamp(drop / Vector3.Distance(shin.position, foot.position), .15f, 1f);
                Turn(shin, foot, -transform.up * down + transform.forward * Mathf.Sqrt(1f - down * down), 1f);
                var (turn, held) = soles[side];
                foot.rotation = transform.rotation * Quaternion.FromToRotation(held, flatFoot) * turn;
            }
        }

        // Bends an arm so the hand lands on a point; pole says which way the elbow goes. Call after Pose.
        public void Reach(string side, Vector3 target, Vector3 pole)
        {
            if (!named.TryGetValue(side + "Hand", out var hand)) return;
            Transform upper = named[side + "Arm"], lower = named[side + "ForeArm"];
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
            var way = target - upper.position;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + .01f, a + b - .005f);
            way.Normalize();
            float along = (a * a + far * far - b * b) / (2f * a * far);
            var bend = Vector3.ProjectOnPlane(pole, way).normalized;
            var elbow = upper.position + (way * along + bend * Mathf.Sqrt(Mathf.Max(0f, 1f - along * along))) * a;
            var wrist = upper.position + way * far;
            Turn(upper, lower, elbow - upper.position, 1f);
            Turn(lower, hand, wrist - lower.position, 1f);
        }

        // The walk never quite stands still, so when he does his legs are straightened.
        void Straighten(float amount)
        {
            Transform left = named["LeftFoot"], right = named["RightFoot"];
            float Low() => Mathf.Min(Vector3.Dot(left.position - transform.position, transform.up),
                Vector3.Dot(right.position - transform.position, transform.up));
            float before = Low();
            foreach (var side in new[] { "Left", "Right" })
            {
                Transform thigh = named[side + "UpLeg"], shin = named[side + "Leg"], foot = named[side + "Foot"];
                Turn(thigh, shin, -transform.up, amount);
                Turn(shin, foot, -transform.up, amount);
                var (turn, held) = soles[side];
                foot.rotation = Quaternion.Slerp(foot.rotation, transform.rotation * Quaternion.FromToRotation(held, flatFoot) * turn, amount);
            }
            named["Hips"].position -= transform.up * (Low() - before);
        }

        // Knees bent, with the feet left flat where they were.
        void Crouch(float amount)
        {
            float bend = 64f * Mathf.Deg2Rad, drop = 0f;
            foreach (var side in new[] { "Left", "Right" })
            {
                Transform thigh = named[side + "UpLeg"], shin = named[side + "Leg"], foot = named[side + "Foot"];
                var flat = foot.rotation;
                float height = Vector3.Dot(thigh.position - foot.position, transform.up);
                Turn(thigh, shin, -transform.up * Mathf.Cos(bend) + transform.forward * Mathf.Sin(bend), amount);
                Turn(shin, foot, -transform.up * Mathf.Cos(bend) - transform.forward * Mathf.Sin(bend), amount);
                foot.rotation = flat;
                drop += (height - Vector3.Dot(thigh.position - foot.position, transform.up)) * .5f;
            }
            named["Hips"].position -= transform.up * drop;
        }

        static void Turn(Transform bone, Transform end, Vector3 direction, float amount) =>
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(end.position - bone.position, direction), amount) * bone.rotation;

        void Toward(string from, string to, Vector3 target, float amount)
        {
            var bone = named[from];
            Turn(bone, named[to], target - bone.position, amount);
        }

        public void ShowArm(string side, bool shown)
        {
            if (named.TryGetValue(side + "Arm", out var arm)) arm.localScale = shown ? Vector3.one : Vector3.zero;
        }

        void Animate(AnimationClip walkClip, AnimationClip runClip)
        {
            var animator = GetComponent<Animator>();
            if (animator == null) animator = gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var name in Posed)
                if (named.TryGetValue(name, out var posed)) rest.Add((posed, posed.localPosition, posed.localRotation));
            graph = PlayableGraph.Create("Figure");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            walk = AnimationClipPlayable.Create(graph, walkClip);
            run = AnimationClipPlayable.Create(graph, runClip);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            graph.Connect(walk, 0, mixer, 0);
            graph.Connect(run, 0, mixer, 1);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            mixer.SetInputWeight(0, 1f);

            // The moment in the walk where the feet pass each other: the nearest thing to standing still.
            Transform left = named["LeftFoot"], right = named["RightFoot"];
            float best = float.MaxValue;
            for (int i = 0; i < 24; i++)
            {
                walk.SetTime(walkClip.length * i / 24f);
                graph.Evaluate();
                var gap = left.position - right.position;
                float apart = new Vector2(gap.x, gap.z).magnitude + Mathf.Abs(gap.y);
                if (apart < best) { best = apart; stillAt = walkClip.length * i / 24f; }
            }
            Pose(stillAt, 0f, 0f, 0f);
        }

        // ---- shaping ----

        void Build(CharacterChoice.Student student, Texture2D face, bool withHead, bool neck)
        {
            foreach (var part in GetComponentsInChildren<Transform>(true))
                named[part.name.Substring(part.name.IndexOf(':') + 1)] = part;
            // The mannequin only lends its skeleton.
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.gameObject.SetActive(false);

            var materials = new[]
            {
                Paint(new Color32(176, 180, 188, 255), .1f), Paint(new Color32(30, 36, 62, 255), .1f),
                Paint(student.Skin, .18f), Paint(new Color32(66, 62, 68, 255), .08f), Paint(new Color32(16, 15, 18, 255), .55f),
                Paint(student.HairColour, .3f), Paint(student.Lanyard, .15f), Paint(new Color32(228, 230, 234, 255), .6f),
                Paint(new Color32(190, 158, 112, 255), .65f)
            };
            // The files start in mid-step: one foot is on the floor and the other is in the air.
            var down = At("LeftFoot").y < At("RightFoot").y ? "Left" : "Right";
            var along = At(down + "ToeBase") - At(down + "Foot");
            flatFoot = new Vector3(0f, along.y, new Vector2(along.x, along.z).magnitude).normalized;
            ankleHeight = At(down + "Foot").y;

            var shape = new Shape();
            Torso(shape, student);
            foreach (var side in new[] { "Left", "Right" })
            {
                Arm(shape, side, student);
                Leg(shape, side, student);
            }
            if (student.Female) Skirt(shape);
            Lanyard(shape, student);
            if (neck) Neck(shape);
            Finish(shape, materials, "Uniform", transform);

            if (!withHead) return;
            var head = new Shape();
            Head(head, student);
            var skinFace = Paint(face != null ? new Color32(255, 255, 255, 255) : student.Skin, .15f);
            if (face != null) skinFace.SetTexture("_BaseMap", face);
            var headMaterials = (Material[])materials.Clone();
            headMaterials[(int)Cloth.Skin] = skinFace;
            Finish(head, headMaterials, "Face", transform);
            var hair = new Shape();
            HairDo(hair, student);
            if (student.Glasses) Glasses(hair);
            if (student.Style == CharacterChoice.Hair.Short) Ears(hair);
            Finish(hair, materials, "Hair", transform);
        }

        // A head of its own, set on the neck and carried by the head bone.
        void Wear(GameObject model, Texture2D body, Texture2D face)
        {
            var head = Instantiate(model).transform;
            head.name = "Own head";
            float size = transform.lossyScale.y;
            // The model's own origin is the middle of the cut across its neck; that goes inside the collar.
            var collar = named["Neck"];
            head.SetPositionAndRotation(collar.position + transform.up * (.006f * size) + transform.forward * (.004f * size), transform.rotation);
            head.localScale = Vector3.one * (FriendTall * .96f * size);
            foreach (var part in head.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var paint = Paint(new Color32(255, 255, 255, 255), .08f);
                    paint.SetTexture("_BaseMap", materials[i] != null && materials[i].name.Contains("face") ? face : body);
                    materials[i] = paint;
                }
                part.sharedMaterials = materials;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            head.SetParent(collar, true);
        }

        Material Paint(Color32 colour, float shine)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", shine);
            made.Add(material);
            return material;
        }

        Vector3 At(string bone) => named[bone].position;

        int Id(string bone)
        {
            var part = named[bone];
            int index = bones.IndexOf(part);
            if (index >= 0) return index;
            bones.Add(part);
            return bones.Count - 1;
        }

        void Finish(Shape shape, Material[] materials, string title, Transform root)
        {
            var mesh = new Mesh { name = title };
            made.Add(mesh);
            mesh.SetVertices(shape.Points);
            mesh.SetUVs(0, shape.Uv);
            mesh.boneWeights = shape.Weights.ToArray();
            mesh.subMeshCount = shape.Faces.Length;
            for (int i = 0; i < shape.Faces.Length; i++) mesh.SetTriangles(shape.Faces[i], i);
            var binds = new Matrix4x4[bones.Count];
            for (int i = 0; i < bones.Count; i++) binds[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
            mesh.bindposes = binds;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var renderer = new GameObject(title).AddComponent<SkinnedMeshRenderer>();
            renderer.transform.SetParent(root, false);
            renderer.bones = bones.ToArray();
            renderer.rootBone = named["Hips"];
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.updateWhenOffscreen = true;
        }

        static BoneWeight Carry(int bone, int other, float share) => new BoneWeight
        {
            boneIndex0 = bone, weight0 = 1f - share, boneIndex1 = other, weight1 = share
        };

        static void Face(Shape shape, Cloth cloth, int a, int b, int c, Vector3 outward)
        {
            var normal = Vector3.Cross(shape.Points[b] - shape.Points[a], shape.Points[c] - shape.Points[a]);
            var list = shape.Faces[(int)cloth];
            list.Add(a);
            if (Vector3.Dot(normal, outward) >= 0f) { list.Add(b); list.Add(c); }
            else { list.Add(c); list.Add(b); }
        }

        // Joins slices into a closed, smooth tube.
        static void Tube(Shape shape, List<Ring> rings)
        {
            int start = shape.Points.Count;
            foreach (var ring in rings)
                for (int side = 0; side < Sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / Sides;
                    shape.Points.Add(ring.Middle + ring.A * Mathf.Cos(angle) + ring.B * Mathf.Sin(angle));
                    shape.Uv.Add(Vector2.zero);
                    shape.Weights.Add(Carry(ring.Bone, ring.Other, ring.Share));
                }
            for (int r = 0; r < rings.Count - 1; r++)
                for (int side = 0; side < Sides; side++)
                {
                    int a = start + r * Sides + side, b = start + r * Sides + (side + 1) % Sides, c = a + Sides, d = b + Sides;
                    var middle = (rings[r].Middle + rings[r + 1].Middle) * .5f;
                    var outward = (shape.Points[a] + shape.Points[d]) * .5f - middle;
                    if (outward.sqrMagnitude < 1e-8f) outward = shape.Points[c] - middle;
                    Face(shape, rings[r + 1].Cloth, a, b, c, outward);
                    Face(shape, rings[r + 1].Cloth, b, d, c, outward);
                }
            foreach (int end in new[] { 0, rings.Count - 1 })
            {
                var ring = rings[end];
                var along = ring.Middle - rings[end == 0 ? 1 : end - 1].Middle;
                int middle = shape.Points.Count;
                shape.Points.Add(ring.Middle);
                shape.Uv.Add(Vector2.zero);
                shape.Weights.Add(Carry(ring.Bone, ring.Other, ring.Share));
                for (int side = 0; side < Sides; side++)
                    Face(shape, ring.Cloth, middle, start + end * Sides + side, start + end * Sides + (side + 1) % Sides, along);
            }
        }

        static Ring Slice(Vector3 middle, Vector3 a, Vector3 b, int bone, Cloth cloth, int other = 0, float share = 0f) =>
            new Ring { Middle = middle, A = a, B = b, Bone = bone, Other = other, Share = share, Cloth = cloth };

        // A level slice of the trunk.
        static Ring Level(Vector3 middle, float wide, float deep, int bone, Cloth cloth, int other = 0, float share = 0f) =>
            Slice(middle, Vector3.right * wide, Vector3.forward * deep, bone, cloth, other, share);

        void Torso(Shape shape, CharacterChoice.Student student)
        {
            bool female = student.Female;
            Vector3 hips = At("Hips"), spine = At("Spine"), chest = At("Spine1"), upper = At("Spine2"), neck = At("Neck");
            int h = Id("Hips"), s = Id("Spine"), c = Id("Spine1"), u = Id("Spine2");
            var rings = new List<Ring>();
            rings.Add(Level(hips + Vector3.down * .08f, female ? .12f : .138f, female ? .08f : .095f, h, Cloth.Bottom));
            rings.Add(Level(hips + Vector3.down * .025f, female ? .138f : .152f, female ? .098f : .108f, h, Cloth.Bottom));
            if (female) rings.Add(Level(hips + Vector3.up * .015f, .176f, .134f, h, Cloth.Shirt));
            if (!female)
            {
                rings.Add(Level(hips + Vector3.up * .055f, .142f, .105f, h, Cloth.Bottom));
                rings.Add(Level(hips + Vector3.up * .058f, .146f, .109f, h, Cloth.Bottom));
                rings.Add(Level(hips + Vector3.up * .092f, .146f, .109f, h, Cloth.Shoe, s, .5f));   // belt
            }
            rings.Add(Level(spine + Vector3.up * .02f, female ? .128f : .142f, female ? .094f : .104f, s, Cloth.Shirt));
            rings.Add(Level(chest, female ? .138f : .157f, female ? .108f : .112f, c, Cloth.Shirt));
            rings.Add(Level(upper + Vector3.up * .01f, female ? .155f : .176f, female ? .118f : .115f, u, Cloth.Shirt));
            float shoulder = At("LeftArm").y;
            rings.Add(Level(new Vector3(upper.x, shoulder - .02f, upper.z - .008f), female ? .182f : .205f, .092f, u, Cloth.Shirt));
            rings.Add(Level(new Vector3(upper.x, shoulder + .035f, upper.z - .012f), female ? .14f : .165f, .072f, u, Cloth.Shirt));
            rings.Add(Level(neck + Vector3.up * .005f, .056f, .056f, u, Cloth.Shirt));
            Tube(shape, rings);
            // Collar.
            Tube(shape, new List<Ring>
            {
                Level(neck + new Vector3(0, -.012f, .004f), .068f, .068f, u, Cloth.Navy),
                Level(neck + new Vector3(0, .022f, .002f), .05f, .052f, u, Cloth.Navy)
            });
        }

        // Slices along a limb from one joint to the next.
        void Limb(List<Ring> rings, Vector3 from, Vector3 to, int bone, float[] at, float[] radius, Cloth[] cloth, int next, bool depth = false)
        {
            var along = (to - from).normalized;
            var a = Vector3.Cross(along, Vector3.forward).normalized;
            if (a.sqrMagnitude < .1f) a = Vector3.right;
            var b = Vector3.Cross(along, a).normalized;
            for (int i = 0; i < at.Length; i++)
            {
                float share = at[i] > .86f ? Mathf.Clamp01((at[i] - .86f) / .14f) * .5f : 0f;
                rings.Add(Slice(Vector3.LerpUnclamped(from, to, at[i]), a * radius[i], b * radius[i], bone, cloth[i], next, share));
            }
        }

        void Arm(Shape shape, string side, CharacterChoice.Student student)
        {
            float w = student.Female ? .9f : 1f;
            Vector3 top = At(side + "Arm"), elbow = At(side + "ForeArm"), wrist = At(side + "Hand");
            int arm = Id(side + "Arm"), fore = Id(side + "ForeArm"), hand = Id(side + "Hand"), chest = Id("Spine2");
            var inward = (top - elbow).normalized;
            var rings = new List<Ring>();
            var a = Vector3.Cross((elbow - top).normalized, Vector3.forward).normalized;
            var b = Vector3.Cross((elbow - top).normalized, a).normalized;
            rings.Add(Slice(top + inward * .045f + Vector3.down * .012f, a * .028f, b * .028f, arm, Cloth.Shirt, chest, .5f));
            Limb(rings, top, elbow, arm, new[] { 0f, .3f, .66f, .67f, .86f, .87f, 1f },
                new[] { .047f * w, .046f * w, .043f * w, .048f * w, .047f * w, .037f * w, .034f * w },
                new[] { Cloth.Shirt, Cloth.Shirt, Cloth.Shirt, Cloth.Navy, Cloth.Navy, Cloth.Skin, Cloth.Skin }, fore);
            Limb(rings, elbow, wrist, fore, new[] { .15f, .45f, .86f, 1f },
                new[] { .038f * w, .034f * w, .025f * w, .023f * w },
                new[] { Cloth.Skin, Cloth.Skin, Cloth.Skin, Cloth.Skin }, hand);
            Tube(shape, rings);

            // A simple hand: palm and fingers together, with a thumb.
            Vector3 tip = named.ContainsKey(side + "HandMiddle4") ? At(side + "HandMiddle4") : wrist + (wrist - elbow).normalized * .17f;
            var along = (tip - wrist).normalized;
            var across = Vector3.Cross(along, Vector3.up).normalized;
            if (across.sqrMagnitude < .1f) across = Vector3.forward;
            var through = Vector3.Cross(along, across).normalized;
            var palm = new List<Ring>
            {
                Slice(wrist, across * .026f, through * .018f, hand, Cloth.Skin),
                Slice(Vector3.Lerp(wrist, tip, .35f), across * .042f * w, through * .016f, hand, Cloth.Skin),
                Slice(Vector3.Lerp(wrist, tip, .6f), across * .039f * w, through * .013f, hand, Cloth.Skin),
                Slice(Vector3.Lerp(wrist, tip, .92f), across * .026f * w, through * .009f, hand, Cloth.Skin),
                Slice(tip, across * .008f, through * .005f, hand, Cloth.Skin)
            };
            Tube(shape, palm);
            if (named.ContainsKey(side + "HandThumb1") && named.ContainsKey(side + "HandThumb3"))
            {
                var thumb = new List<Ring>();
                Limb(thumb, At(side + "HandThumb1"), At(side + "HandThumb3"), hand, new[] { 0f, .6f, 1.15f },
                    new[] { .018f, .012f, .007f }, new[] { Cloth.Skin, Cloth.Skin, Cloth.Skin }, hand);
                Tube(shape, thumb);
            }
        }

        void Leg(Shape shape, string side, CharacterChoice.Student student)
        {
            bool female = student.Female;
            Vector3 top = At(side + "UpLeg"), knee = At(side + "Leg"), ankle = At(side + "Foot"), toe = At(side + "ToeBase");
            int thigh = Id(side + "UpLeg"), shin = Id(side + "Leg"), foot = Id(side + "Foot"), hips = Id("Hips");
            var cloth = female ? Cloth.Skin : Cloth.Bottom;
            var rings = new List<Ring> { Level(top + Vector3.up * .03f, .062f, .062f, thigh, cloth, hips, .5f) };
            Limb(rings, top, knee, thigh, new[] { .12f, .5f, .86f, 1f },
                female ? new[] { .064f, .056f, .047f, .046f } : new[] { .082f, .071f, .062f, .061f },
                new[] { cloth, cloth, cloth, cloth }, shin);
            Limb(rings, knee, ankle, shin, new[] { .14f, .3f, .62f, .9f, 1f },
                female ? new[] { .05f, .052f, .038f, .028f, .03f } : new[] { .061f, .06f, .056f, .056f, .058f },
                new[] { cloth, cloth, cloth, cloth, cloth }, foot);
            Tube(shape, rings);

            // Shaped as it looks standing flat, then tipped to match the foot as the file holds it.
            var held = toe - ankle;
            var tip = Quaternion.FromToRotation(flatFoot, held);
            soles[side] = (named[side + "Foot"].rotation, held);
            var stood = new Vector3(ankle.x, ankleHeight, ankle.z);
            var ball = stood + flatFoot * held.magnitude;
            var ahead = Vector3.forward;
            float ground = .004f;
            Vector3 Sole(Vector3 p, float height) => new Vector3(p.x, ground + height, p.z);
            Ring Cross(Vector3 middle, float wide, float high) =>
                Slice(ankle + tip * (middle - stood), tip * (Vector3.right * wide), tip * (Vector3.up * high), foot, Cloth.Shoe);
            var shoe = new List<Ring>
            {
                Cross(Sole(stood - ahead * .065f, .035f), .018f, .025f),
                Cross(Sole(stood - ahead * .045f, .045f), .04f, .042f),
                Cross(Sole(stood + ahead * .02f, .045f), .045f, .044f),
                Cross(Sole(ball, .028f), .048f, .028f),
                Cross(Sole(ball + ahead * .05f, .022f), .038f, .02f),
                Cross(Sole(ball + ahead * .075f, .018f), .012f, .01f)
            };
            Tube(shape, shoe);
        }

        // A pencil skirt that follows the thighs.
        void Skirt(Shape shape)
        {
            Vector3 hips = At("Hips"), knee = At("LeftLeg");
            int h = Id("Hips"), left = Id("LeftUpLeg"), right = Id("RightUpLeg");
            float high = hips.y + .075f, low = knee.y + .05f;
            const int Rings = 9;
            int start = shape.Points.Count;
            // Two layers, so the inside of the hem is not see-through.
            for (int layer = 0; layer < 2; layer++)
                for (int r = 0; r < Rings; r++)
                {
                    float down = r / (Rings - 1f);
                    float spread = Mathf.Clamp01(down * 2.6f);
                    float wide = Mathf.Lerp(.156f, .192f, Mathf.Sin(spread * Mathf.PI * .5f)) - .022f * down - layer * .004f;
                    float deep = Mathf.Lerp(.118f, .15f, spread) - .012f * down - layer * .004f;
                    float legs = Mathf.Clamp01(down * 2f);
                    for (int side = 0; side < Sides; side++)
                    {
                        float angle = side * Mathf.PI * 2f / Sides;
                        float x = Mathf.Cos(angle) * wide;
                        shape.Points.Add(new Vector3(hips.x + x, Mathf.Lerp(high, low, down), hips.z + Mathf.Sin(angle) * deep));
                        shape.Uv.Add(Vector2.zero);
                        float toLeft = Mathf.Clamp01(.5f - x / .08f);
                        shape.Weights.Add(new BoneWeight
                        {
                            boneIndex0 = h, weight0 = 1f - legs,
                            boneIndex1 = left, weight1 = legs * toLeft,
                            boneIndex2 = right, weight2 = legs * (1f - toLeft)
                        });
                    }
                }
            for (int layer = 0; layer < 2; layer++)
                for (int r = 0; r < Rings - 1; r++)
                    for (int side = 0; side < Sides; side++)
                    {
                        int first = start + layer * Rings * Sides;
                        int a = first + r * Sides + side, b = first + r * Sides + (side + 1) % Sides, c = a + Sides, d = b + Sides;
                        var outward = new Vector3(shape.Points[a].x - hips.x, 0, shape.Points[a].z - hips.z) * (layer == 0 ? 1f : -1f);
                        Face(shape, Cloth.Bottom, a, b, c, outward);
                        Face(shape, Cloth.Bottom, b, d, c, outward);
                    }
        }

        // The ID lanyard: two straps down from the collar to a card.
        void Lanyard(Shape shape, CharacterChoice.Student student)
        {
            Vector3 neck = At("Neck"), upper = At("Spine2"), chest = At("Spine1");
            int u = Id("Spine2"), c = Id("Spine1");
            float front = student.Female ? .121f : .118f;
            var clip = new Vector3(chest.x, chest.y + .015f, chest.z + (student.Female ? .114f : .119f));
            foreach (float side in new[] { -1f, 1f })
            {
                var from = new Vector3(neck.x + side * .052f, neck.y - .012f, neck.z + .062f);
                var middle = new Vector3(upper.x + side * .036f, upper.y + .02f, upper.z + front + .008f);
                Strap(shape, from, middle, u);
                Strap(shape, middle, clip + Vector3.forward * .008f, c);
            }
            Block(shape, clip + new Vector3(0, -.062f, .01f), new Vector3(.032f, .048f, .004f), c, Cloth.Card);
        }

        static void Strap(Shape shape, Vector3 from, Vector3 to, int bone)
        {
            Tube(shape, new List<Ring>
            {
                Slice(from, Vector3.right * .01f, Vector3.forward * .003f, bone, Cloth.Strap),
                Slice(to, Vector3.right * .01f, Vector3.forward * .003f, bone, Cloth.Strap)
            });
        }

        static void Block(Shape shape, Vector3 middle, Vector3 half, int bone, Cloth cloth)
        {
            int start = shape.Points.Count;
            for (int i = 0; i < 8; i++)
            {
                shape.Points.Add(middle + Vector3.Scale(half, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                shape.Uv.Add(Vector2.zero);
                shape.Weights.Add(Carry(bone, 0, 0f));
            }
            int[][] sides = { new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 } };
            foreach (var s in sides)
            {
                var outward = (shape.Points[start + s[0]] + shape.Points[start + s[2]]) * .5f - middle;
                Face(shape, cloth, start + s[0], start + s[1], start + s[2], outward);
                Face(shape, cloth, start + s[0], start + s[2], start + s[3], outward);
            }
        }

        void Neck(Shape shape)
        {
            Vector3 neck = At("Neck"), head = HeadMiddle();
            int n = Id("Neck"), h = Id("Head"), chest = Id("Spine2");
            Tube(shape, new List<Ring>
            {
                Level(neck + Vector3.down * .02f, .054f, .054f, chest, Cloth.Skin),
                Level(neck + Vector3.up * .03f, .048f, .05f, n, Cloth.Skin),
                Level(new Vector3(head.x, head.y - .075f, head.z - .014f), .05f, .052f, h, Cloth.Skin)
            });
        }

        // ---- head ----

        const float HalfWide = .094f, Above = .134f, Below = .126f, HalfDeep = .106f;

        // Level with the eyes.
        Vector3 HeadMiddle() => At("Head") + new Vector3(0f, .062f, .018f);

        // A point on the head: up from -90 (chin) to 90 (crown), round from 0 (face) to 180 (back).
        static Vector3 OnHead(float up, float round, float swell = 1f)
        {
            float u = up * Mathf.Deg2Rad, r = round * Mathf.Deg2Rad;
            float level = Mathf.Cos(u), height = Mathf.Sin(u);
            // The jaw narrows toward the chin.
            float jaw = height < 0 ? 1f - .28f * height * height : 1f;
            return new Vector3(Mathf.Sin(r) * level * HalfWide * jaw,
                height * (height > 0 ? Above : Below),
                Mathf.Cos(r) * level * HalfDeep) * swell;
        }

        void Head(Shape shape, CharacterChoice.Student student)
        {
            var middle = HeadMiddle();
            int h = Id("Head");
            const int Rows = 28, Around = 40;
            int start = shape.Points.Count;
            for (int row = 0; row <= Rows; row++)
                for (int col = 0; col <= Around; col++)
                {
                    float round = -180f + 360f * col / Around;
                    var p = OnHead(-90f + 180f * row / Rows, round);
                    // A small nose, so the face is not flat from the side.
                    float nose = Mathf.Exp(-(p.x * p.x) / .00012f - Mathf.Pow(p.y + .04f, 2) / .0003f);
                    if (p.z > 0f) p.z += nose * .016f;
                    shape.Points.Add(middle + p);
                    // The photo is laid flat on the front; the back takes the plain skin at its corner.
                    float u = Mathf.Abs(round) < 80f ? .5f + p.x / .192f : round > 0f ? .985f : .015f;
                    shape.Uv.Add(new Vector2(u, 1f - (.09f - p.y) / .222f));
                    shape.Weights.Add(Carry(h, 0, 0f));
                }
            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Around; col++)
                {
                    int a = start + row * (Around + 1) + col, b = a + 1, c = a + Around + 1, d = c + 1;
                    var outward = (shape.Points[a] + shape.Points[d]) * .5f - middle;
                    Face(shape, Cloth.Skin, a, b, c, outward);
                    Face(shape, Cloth.Skin, b, d, c, outward);
                }
        }

        // A sheet of hair given by a function of (across, down), drawn on both sides.
        static void Sheet(Shape shape, int across, int down, System.Func<float, float, Vector3> point,
            System.Func<float, float, BoneWeight> weight, Vector3 centre)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                int start = shape.Points.Count;
                for (int y = 0; y <= down; y++)
                    for (int x = 0; x <= across; x++)
                    {
                        var p = point(x / (float)across, y / (float)down);
                        if (layer == 1) p = Vector3.Lerp(p, new Vector3(centre.x, p.y, centre.z), .03f);
                        shape.Points.Add(p);
                        shape.Uv.Add(Vector2.zero);
                        shape.Weights.Add(weight(x / (float)across, y / (float)down));
                    }
                for (int y = 0; y < down; y++)
                    for (int x = 0; x < across; x++)
                    {
                        int a = start + y * (across + 1) + x, b = a + 1, c = a + across + 1, d = c + 1;
                        var outward = (shape.Points[a] + shape.Points[d]) * .5f - centre;
                        outward.y *= .3f;
                        if (layer == 1) outward = -outward;
                        Face(shape, Cloth.Hair, a, b, c, outward);
                        Face(shape, Cloth.Hair, b, d, c, outward);
                    }
            }
        }

        void HairDo(Shape shape, CharacterChoice.Student student)
        {
            var middle = HeadMiddle();
            int h = Id("Head"), chest = Id("Spine2");
            bool cropped = student.Style == CharacterChoice.Hair.Short;

            // The cap: low at the back, parting round the face at the front.
            Sheet(shape, 48, 12, (x, y) =>
            {
                float round = -180f + 360f * x;
                float front = Mathf.Abs(round);
                // Where the hair ends at this angle: the hairline in front, the nape behind.
                float edge;
                if (cropped)
                    edge = front < 55f ? 26f + 6f * Mathf.Sin(round * .09f) - (round > 0 ? 5f : 0f)
                        : front < 100f ? Mathf.Lerp(25f, 4f, (front - 55f) / 45f) : Mathf.Lerp(4f, -34f, (front - 100f) / 60f);
                else
                    edge = front < 62f ? Mathf.Lerp(37f, 12f, Mathf.Pow(front / 62f, 2f)) : Mathf.Lerp(12f, -25f, (front - 62f) / 40f);
                float up = Mathf.Lerp(90f, edge, y);
                float swell = cropped ? 1.12f + .07f * Mathf.Sin(Mathf.Clamp01(y * 1.4f) * Mathf.PI) + .015f * Mathf.Sin(round * .2f + y * 9f) : 1.09f;
                var p = OnHead(up, round, swell);
                if (cropped && up > 40f) p.y += .012f;
                return middle + p;
            }, (x, y) => Carry(h, 0, 0f), middle);
            if (cropped) return;

            // Long hair: down the back and sides, with locks falling in front of the shoulders.
            bool wavy = student.Style == CharacterChoice.Hair.LongWavy;
            float length = student.Style == CharacterChoice.Hair.LongStraight ? .43f : .36f;
            Sheet(shape, 40, 22, (x, y) =>
            {
                float round = 56f + 248f * x;           // from one cheek, round the back, to the other
                float sideways = Mathf.Clamp01(Mathf.Abs(Mathf.Cos(round * Mathf.Deg2Rad * .5f)) * 1.45f);
                var top = OnHead(24f, round, 1.08f);
                float flare = 1f + .22f * Mathf.Sin(Mathf.Clamp01(y * 2f) * Mathf.PI * .5f);
                var p = new Vector3(top.x * flare, top.y - y * length, top.z * (1f + .12f * y));
                // Sides come forward over the shoulders; the back stays clear of the shirt.
                float forward = sideways * sideways;
                p.z += forward * Mathf.SmoothStep(0f, 1f, y * 1.6f) * .09f;
                p.x *= 1.06f + forward * .2f + .12f * y - forward * y * .22f;
                p.z -= (1f - forward) * Mathf.SmoothStep(0f, 1f, y * 2f) * .035f;
                // Ragged ends, and a wave if the hair is wavy.
                p.y += Mathf.Sin(x * 61f) * .012f * y * y;
                if (wavy) p += new Vector3(Mathf.Sin(y * 17f + x * 9f), 0f, Mathf.Cos(y * 17f + x * 7f)) * (.014f * y);
                return middle + p;
            }, (x, y) => Carry(h, chest, Mathf.Clamp01(y * 1.5f - .25f)), middle);
        }

        void Glasses(Shape shape)
        {
            var middle = HeadMiddle();
            int h = Id("Head");
            float front = HalfDeep + .007f;
            void Wire(Vector3 from, Vector3 to)
            {
                var along = (to - from).normalized;
                var a = Vector3.Cross(along, Vector3.up).normalized;
                if (a.sqrMagnitude < .1f) a = Vector3.right;
                var b = Vector3.Cross(along, a).normalized;
                Tube(shape, new List<Ring>
                {
                    Slice(middle + from, a * .0014f, b * .0014f, h, Cloth.Metal),
                    Slice(middle + to, a * .0014f, b * .0014f, h, Cloth.Metal)
                });
            }
            foreach (float side in new[] { -1f, 1f })
            {
                const int Steps = 18;
                for (int i = 0; i < Steps; i++)
                {
                    Vector3 Rim(int k)
                    {
                        float angle = k * Mathf.PI * 2f / Steps;
                        float x = side * .033f + Mathf.Cos(angle) * .027f;
                        return new Vector3(x, Mathf.Sin(angle) * .023f - .002f, front - Mathf.Max(0f, Mathf.Abs(x) - .035f) * .45f);
                    }
                    Wire(Rim(i), Rim(i + 1));
                }
                Wire(new Vector3(side * .059f, .004f, front - .012f), new Vector3(side * .084f, .006f, .005f));
            }
            Wire(new Vector3(-.007f, .008f, front), new Vector3(.007f, .008f, front));
        }

        void Ears(Shape shape)
        {
            var middle = HeadMiddle();
            int h = Id("Head");
            foreach (float side in new[] { -1f, 1f })
            {
                var at = middle + new Vector3(side * .082f, -.012f, -.006f);
                Tube(shape, new List<Ring>
                {
                    Slice(at + Vector3.left * side * .008f, Vector3.up * .022f, Vector3.forward * .013f, h, Cloth.Skin),
                    Slice(at + Vector3.right * side * .006f, Vector3.up * .026f, Vector3.forward * .016f, h, Cloth.Skin),
                    Slice(at + Vector3.right * side * .011f, Vector3.up * .012f, Vector3.forward * .007f, h, Cloth.Skin)
                });
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            foreach (var thing in made) Destroy(thing);
        }
    }
}
