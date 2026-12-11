using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowHalls
{
    // The car and the two of you in it. The road is under y = 0 and the car looks along its own +z.
    // Left-hand drive.
    public sealed partial class CarEnding
    {
        const float CabinFloor = .3f, SeatDepth = -.14f, SeatDrop = -.35f, Axle = 1.32f, Arch = .41f;

        CharacterFigure driver, hands;   // you, seen from outside and from your own eyes
        Transform driverSeat, wheelHold, ignition, needle;
        readonly List<GameObject> glints = new List<GameObject>();
        Light cabin;
        float steer, extraSpin, hisLook;

        // ----- the shape of the body, from nose (z = 2.16) to tail

        static float HalfWidth(float z) => .93f - .1f * Mathf.SmoothStep(0f, 1f, (Mathf.Abs(z) - 1.7f) / .46f);

        static float Belt(float z)
        {
            if (z > .76f) return Mathf.Lerp(.95f, .78f, Mathf.Pow(Mathf.InverseLerp(.76f, 2.16f, z), 2f));
            if (z < -1.45f) return Mathf.Lerp(1f, .93f, Mathf.InverseLerp(-1.45f, -2.16f, z));
            return Mathf.Lerp(1f, .95f, Mathf.InverseLerp(-1.45f, -.45f, z));
        }

        static float Under(float z)
        {
            float off = Mathf.Abs(Mathf.Abs(z) - Axle);
            if (off < Arch) return .34f + Mathf.Sqrt(Arch * Arch - off * off);
            return Mathf.Abs(z) > 1.95f ? .33f : .24f;
        }

        // Half of a cross-section, from the lower lip up to the top edge and the crown.
        static Vector3[] Section(float z)
        {
            float w = HalfWidth(z), low = Under(z), top = Belt(z);
            return new[]
            {
                new Vector3(w - .05f, low, z), new Vector3(w, low + .07f, z),
                new Vector3(w + .012f, Mathf.Max(.7f, low + .085f), z), new Vector3(w - .018f, Mathf.Max(top - .035f, low + .1f), z),
                new Vector3(w - .095f, Mathf.Max(top, low + .12f), z), new Vector3(0f, top + .045f, z),
            };
        }

        static Vector3 Other(Vector3 p) => new Vector3(-p.x, p.y, p.z);

        // A smooth skin between the same two points of every section; each strip keeps its own hard edges.
        void Skin(IList<Vector3> a, IList<Vector3> b, Material material, float middle = .65f)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int i = 0; i < a.Count; i++) { points.Add(a[i]); points.Add(b[i]); }
            void Triangle(int x, int y, int z)
            {
                var centre = (points[x] + points[y] + points[z]) / 3f;
                var out_ = new Vector3(centre.x, centre.y - middle, 0f);
                bool wrong = Vector3.Dot(Vector3.Cross(points[y] - points[x], points[z] - points[x]), out_) < 0f;
                faces.Add(x);
                faces.Add(wrong ? z : y);
                faces.Add(wrong ? y : z);
            }
            for (int i = 0; i < a.Count - 1; i++)
            {
                Triangle(i * 2, i * 2 + 2, i * 2 + 1);
                Triangle(i * 2 + 1, i * 2 + 2, i * 2 + 3);
            }
            Solid(points, faces, material);
        }

        void Solid(List<Vector3> points, List<int> faces, Material material)
        {
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            made.Add(mesh);
            Piece(car, mesh, Vector3.zero, Quaternion.identity, Vector3.one, material);
        }

        // The nose or the tail.
        void Cap(float z, float facing, Material material)
        {
            var half = Section(z);
            var round = new List<Vector3>(half);
            for (int i = half.Length - 2; i >= 0; i--) round.Add(Other(half[i]));
            var points = new List<Vector3> { new Vector3(0f, .6f, z) };
            points.AddRange(round);
            var faces = new List<int>();
            for (int i = 0; i < round.Count; i++)
            {
                int x = 1 + i, y = 1 + (i + 1) % round.Count;
                bool wrong = Vector3.Cross(points[x] - points[0], points[y] - points[0]).z * facing < 0f;
                faces.Add(0);
                faces.Add(wrong ? y : x);
                faces.Add(wrong ? x : y);
            }
            Solid(points, faces, material);
        }

        void BuildBody(Material paint, Material trim)
        {
            var at = new List<float> { 2.16f, 2.05f, 1.951f, 1.949f, .76f, .45f, 0f, -.45f, -.8f, -1.45f, -1.949f, -1.951f, -2.05f, -2.16f };
            foreach (var axle in new[] { Axle, -Axle })
                foreach (var off in new[] { -.4101f, -.4095f, -.38f, -.29f, -.15f, 0f, .15f, .29f, .38f, .4095f, .4101f })
                    at.Add(axle + off);
            at.Sort((a, b) => b.CompareTo(a));
            var sections = at.ConvertAll(Section);
            foreach (var mirrored in new[] { false, true })
            {
                for (int k = 0; k < 4; k++)
                    Skin(sections.ConvertAll(s => mirrored ? Other(s[k]) : s[k]),
                        sections.ConvertAll(s => mirrored ? Other(s[k + 1]) : s[k + 1]), k == 0 ? trim : paint);
                // The bonnet and the boot lid close the top.
                foreach (var lid in new[] { at.FindAll(z => z >= .76f), at.FindAll(z => z <= -1.45f) })
                {
                    var rows = lid.ConvertAll(Section);
                    Skin(rows.ConvertAll(s => mirrored ? Other(s[4]) : s[4]), rows.ConvertAll(s => s[5]), paint);
                }
            }
            Cap(2.16f, 1f, paint);
            Cap(-2.16f, -1f, paint);

            // The roof.
            var edge = new List<float> { .23f, -.2f, -.75f, -1.12f };
            foreach (var side in new[] { -1f, 1f })
            {
                Skin(edge.ConvertAll(z => new Vector3(side * .8f, 1.46f, z)), edge.ConvertAll(z => new Vector3(side * .755f, 1.51f, z)), paint, 1.3f);
                Skin(edge.ConvertAll(z => new Vector3(side * .755f, 1.51f, z)), edge.ConvertAll(z => new Vector3(0f, 1.54f, z)), paint, 1.3f);
            }
        }

        void BuildCar()
        {
            car = Group("Your car", set, Vector3.zero);
            Material paint = Paint("#97241d", .64f), trim = Paint("#15161a", .35f), dark = Paint("#101114", .2f),
                chrome = Paint("#c3c8ce", .88f), cloth = Paint("#2b2c33", .08f), liner = Paint("#232220", .02f),
                rubber = Paint("#0b0c0e", .12f), amber = Paint("#b7701c", .7f);
            paint.SetFloat("_Metallic", .35f);
            chrome.SetFloat("_Metallic", .85f);
            var silver = Paint("#27384a", .95f);
            beamFace = Shine(Color.black);
            tailFace = Shine(new Color(.55f, .015f, .015f));
            var glass = Resources.Load<Material>("Story/CarGlass");

            BuildBody(paint, trim);

            // Floor, wheel wells and the insides of the doors, so nothing shows through.
            Box(car, 0f, .26f, 0f, 1.36f, .08f, 3.86f, dark);
            Box(car, 0f, .26f, 0f, 1.76f, .08f, 1.78f, dark);
            foreach (var axle in new[] { Axle, -Axle }) Box(car, 0f, .52f, axle, 1.3f, .5f, .84f, dark);
            foreach (var side in new[] { -1f, 1f })
                Pane(car, new Vector3(side * .85f, .3f, .76f), new Vector3(side * .85f, .955f, .76f), new Vector3(side * .85f, 1f, -1.45f),
                    new Vector3(side * .85f, .3f, -1.45f), Vector3.left * side, cloth);
            foreach (var (z, facing) in new[] { (.76f, -1f), (.761f, 1f), (-1.45f, 1f) })
                Pane(car, new Vector3(-.85f, .3f, z), new Vector3(-.85f, .955f, z), new Vector3(.85f, .955f, z), new Vector3(.85f, .3f, z),
                    new Vector3(0f, 0f, facing), dark);
            Box(car, 0f, .97f, -1.32f, 1.66f, .03f, .28f, cloth);
            Pane(car, new Vector3(-.79f, 1.452f, .23f), new Vector3(.79f, 1.452f, .23f), new Vector3(.79f, 1.452f, -1.12f),
                new Vector3(-.79f, 1.452f, -1.12f), Vector3.down, liner);

            // Pillars, window seals and glass.
            foreach (var side in new[] { -1f, 1f })
            {
                Bar(car, new Vector3(side * .845f, .95f, .76f), new Vector3(side * .785f, 1.48f, .23f), .066f, paint);
                Bar(car, new Vector3(side * .85f, .95f, -.45f), new Vector3(side * .797f, 1.47f, -.45f), .074f, trim);
                Bar(car, new Vector3(side * .845f, .99f, -1.43f), new Vector3(side * .785f, 1.48f, -1.1f), .12f, paint);
                Bar(car, new Vector3(side * .787f, 1.495f, .23f), new Vector3(side * .787f, 1.495f, -1.12f), .082f, paint);
                Bar(car, new Vector3(side * .787f, 1.449f, .21f), new Vector3(side * .787f, 1.449f, -1.1f), .016f, trim);
                Box(car, side * .85f, .96f, -.34f, .022f, .018f, 2.18f, chrome);
                var pane = new[] { new Vector3(side * .842f, .955f, .72f), new Vector3(side * .786f, 1.455f, .22f),
                    new Vector3(side * .786f, 1.455f, -1.1f), new Vector3(side * .842f, .99f, -1.4f) };
                if (glass != null) Pane(car, pane[0], pane[1], pane[2], pane[3], Vector3.right * side, glass);

                // Door lines, handles and mirrors.
                foreach (var z in new[] { .7f, -.46f, -.94f }) Box(car, side * .94f, .66f, z, .008f, .5f, .012f, trim);
                foreach (var z in new[] { -.3f, -.8f }) Box(car, side * .944f, .85f, z, .018f, .03f, .15f, chrome);
                Bar(car, new Vector3(side * .86f, .99f, .66f), new Vector3(side * 1.02f, 1.02f, .64f), .045f, trim);
                Box(car, side * 1.07f, 1.05f, .64f, .224f, .144f, .09f, paint);
                Box(car, side * 1.07f, 1.05f, .594f, .214f, .134f, .006f, trim);
                Box(car, side * 1.07f, 1.05f, .591f, .19f, .11f, .006f, silver);

                // Seats.
                Box(car, side * .42f, .46f, -.12f, .52f, .12f, .5f, cloth);
                Piece(car, cube, new Vector3(side * .42f, .84f, -.39f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(.5f, .68f, .11f), cloth);
                Box(car, side * .42f, 1.25f, -.46f, .22f, .13f, .08f, cloth);
                foreach (var x in new[] { -.06f, .06f }) Box(car, side * .42f + x, 1.17f, -.45f, .015f, .1f, .015f, chrome);
            }
            foreach (var z in new[] { .225f, -1.115f }) Bar(car, new Vector3(-.8f, 1.495f, z), new Vector3(.8f, 1.495f, z), .078f, paint);
            if (glass != null)
            {
                Pane(car, new Vector3(-.82f, .96f, .755f), new Vector3(-.775f, 1.47f, .232f), new Vector3(.775f, 1.47f, .232f),
                    new Vector3(.82f, .96f, .755f), new Vector3(0f, 1f, 1f), glass);
                Pane(car, new Vector3(-.82f, 1f, -1.45f), new Vector3(-.775f, 1.47f, -1.12f), new Vector3(.775f, 1.47f, -1.12f),
                    new Vector3(.82f, 1f, -1.45f), new Vector3(0f, 1f, -1f), glass);
            }
            // Two soft streaks of reflection on the windscreen, only when seen from outside.
            var shine = Resources.Load<Material>("Story/CarBeam");
            if (shine != null)
            {
                var faint = new Material(shine) { color = new Color(.6f, .75f, .9f, .07f) };
                made.Add(faint);
                foreach (var (x, w) in new[] { (-.55f, .2f), (-.22f, .07f) })
                {
                    Pane(car, new Vector3(x, .97f, .757f), new Vector3(x + .3f, 1.465f, .252f), new Vector3(x + .3f + w, 1.465f, .252f),
                        new Vector3(x + w, .97f, .757f), new Vector3(0f, 1f, 1f), faint);
                    glints.Add(car.GetChild(car.childCount - 1).gameObject);
                }
            }

            // Dashboard.
            Box(car, 0f, .89f, .63f, 1.68f, .14f, .27f, dark);
            Box(car, 0f, .966f, .65f, 1.68f, .016f, .22f, trim);
            Box(car, -.42f, 1.005f, .56f, .34f, .03f, .1f, trim);
            var dial = Shine(new Color(.03f, .35f, .4f));
            foreach (var x in new[] { -.49f, -.35f })
            {
                var flat = Quaternion.Euler(90f, 0f, 0f);
                Piece(car, cylinder, new Vector3(x, .945f, .497f), flat, new Vector3(.1f, .004f, .1f), dial);
                Piece(car, cylinder, new Vector3(x, .945f, .494f), flat, new Vector3(.082f, .004f, .082f), dark);
            }
            needle = Group("needle", car, new Vector3(-.35f, .945f, .488f));
            Box(needle, 0f, .017f, 0f, .004f, .036f, .002f, Shine(new Color(1.4f, .1f, .05f)));
            Box(car, .05f, .91f, .493f, .22f, .085f, .006f, Shine(new Color(.02f, .09f, .16f)));
            foreach (var x in new[] { -.72f, .3f, .72f })
                for (int i = 0; i < 3; i++) Box(car, x, .875f + i * .025f, .494f, .12f, .006f, .006f, chrome);

            // The key.
            ignition = Group("ignition", car, new Vector3(-.22f, .893f, .49f));
            Piece(car, cylinder, new Vector3(-.22f, .893f, .494f), Quaternion.Euler(90f, 0f, 0f), new Vector3(.046f, .006f, .046f), chrome);
            Box(ignition, 0f, 0f, -.02f, .009f, .014f, .04f, chrome);
            Box(ignition, 0f, 0f, -.047f, .022f, .044f, .014f, rubber);
            Bar(ignition, new Vector3(0f, -.018f, -.048f), new Vector3(.012f, -.07f, -.046f), .004f, chrome);
            Box(ignition, .014f, -.087f, -.046f, .028f, .036f, .008f, amber);

            // Steering wheel.
            wheelHold = Group("steering wheel", car, new Vector3(-.42f, .93f, .31f));
            wheelHold.localRotation = Quaternion.Euler(24f, 0f, 0f);
            for (int i = 0; i < 28; i++)
            {
                float angle = i / 28f * Mathf.PI * 2f;
                Piece(wheelHold, cube, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .17f,
                    Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg), new Vector3(.032f, .041f, .03f), rubber);
            }
            Box(wheelHold, 0f, 0f, .01f, .32f, .034f, .02f, trim);
            Box(wheelHold, 0f, -.085f, .01f, .036f, .17f, .02f, trim);
            Piece(wheelHold, cylinder, new Vector3(0f, 0f, .004f), Quaternion.Euler(90f, 0f, 0f), new Vector3(.09f, .016f, .09f), trim);
            Bar(car, new Vector3(-.42f, .93f, .32f), new Vector3(-.42f, .87f, .52f), .05f, trim);

            // Console, gear stick and the mirror over the windscreen.
            Box(car, 0f, .42f, -.05f, .22f, .24f, 1.05f, trim);
            Bar(car, new Vector3(0f, .54f, .13f), new Vector3(0f, .69f, .17f), .022f, chrome);
            Piece(car, sphere, new Vector3(0f, .71f, .175f), Quaternion.identity, Vector3.one * .058f, rubber);
            Box(car, 0f, 1.39f, .24f, .22f, .065f, .025f, trim);

            // Nose.
            Box(car, 0f, .44f, 2.17f, 1.72f, .17f, .09f, trim);
            Box(car, 0f, .34f, 2.17f, 1.54f, .05f, .12f, rubber);
            Box(car, 0f, .5f, 2.218f, 1.5f, .016f, .008f, chrome);
            Box(car, 0f, .66f, 2.163f, .66f, .17f, .012f, dark);
            for (int i = 0; i < 4; i++) Box(car, 0f, .605f + i * .037f, 2.174f, .62f, .01f, .01f, chrome);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(car, side * .565f, .68f, 2.158f, .42f, .15f, .03f, chrome);
                Box(car, side * .56f, .68f, 2.17f, .34f, .1f, .022f, beamFace);
                Box(car, side * .755f, .68f, 2.17f, .045f, .1f, .018f, amber);
                var beam = Group("headlight", car, new Vector3(side * .56f, .69f, 2.22f)).gameObject.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.spotAngle = 66f;
                beam.innerSpotAngle = 26f;
                beam.range = 26f;
                beam.color = new Color(1f, .93f, .75f);
                beam.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
                beams.Add(beam);
            }

            // Tail.
            Box(car, 0f, .47f, -2.17f, 1.72f, .17f, .09f, trim);
            Box(car, 0f, .53f, -2.218f, 1.5f, .016f, .008f, chrome);
            foreach (var side in new[] { -1f, 1f }) Box(car, side * .58f, .8f, -2.17f, .38f, .11f, .022f, tailFace);
            Box(car, 0f, .8f, -2.166f, .8f, .022f, .012f, tailFace);
            Piece(car, cylinder, new Vector3(.55f, .31f, -2.13f), Quaternion.Euler(90f, 0f, 0f), new Vector3(.09f, .11f, .09f), chrome);
            Plate(new Vector3(0f, .65f, -2.175f), 0f);
            Plate(new Vector3(0f, .43f, 2.222f), 180f);
            Bar(car, new Vector3(.5f, 1.5f, -.95f), new Vector3(.56f, 1.78f, -1.12f), .008f, trim);

            // Wheels.
            int n = 0;
            foreach (var x in new[] { -1f, 1f })
                foreach (var z in new[] { -Axle, Axle })
                {
                    var wheel = Group("wheel", car, new Vector3(x * .815f, .34f, z));
                    var across = Quaternion.Euler(0f, 0f, 90f);
                    Piece(wheel, cylinder, Vector3.zero, across, new Vector3(.68f, .115f, .68f), rubber);
                    Piece(wheel, cylinder, Vector3.zero, across, new Vector3(.47f, .119f, .47f), chrome);
                    Piece(wheel, cylinder, Vector3.zero, across, new Vector3(.39f, .121f, .39f), dark);
                    for (int i = 0; i < 5; i++)
                    {
                        var turn = Quaternion.Euler(i * 72f, 0f, 0f);
                        Piece(wheel, cube, new Vector3(x * .12f, 0f, 0f) + turn * new Vector3(0f, .11f, 0f), turn,
                            new Vector3(.012f, .2f, .05f), chrome);
                    }
                    Piece(wheel, cylinder, Vector3.zero, across, new Vector3(.1f, .132f, .1f), chrome);
                    wheels[n++] = wheel;
                }

            cabin = Group("cabin light", car, new Vector3(0f, 1.2f, .22f)).gameObject.AddComponent<Light>();
            cabin.type = LightType.Point;
            cabin.color = new Color(1f, .8f, .58f);
            cabin.range = 1.7f;
        }

        void Plate(Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Piece(car, cube, at, turn, new Vector3(.46f, .13f, .008f), Paint("#d9d6c4", .35f));
            var words = new GameObject("plate words").AddComponent<TextMeshPro>();
            words.transform.SetParent(car, false);
            words.transform.localPosition = at + turn * new Vector3(0f, 0f, -.007f);
            words.transform.localRotation = turn;
            words.rectTransform.sizeDelta = new Vector2(.46f, .13f);
            words.text = "NWO 005";
            words.fontSize = .85f;
            words.fontStyle = FontStyles.Bold;
            words.color = new Color(.08f, .1f, .2f);
            words.alignment = TextAlignmentOptions.Center;
        }

        // ----- the two of you

        void BuildPeople()
        {
            friend = Group("Ferdie outside", set, Vector3.zero);
            walker = Figure(friend);
            seat = Group("Ferdie in his seat", car, new Vector3(.42f, SeatDrop, SeatDepth));
            rider = Figure(seat);
            // Shorter students sit a little higher, so everyone's hips are on the seat.
            float height = CharacterChoice.Current.Height;
            driverSeat = Group("You at the wheel", car, new Vector3(-.42f, SeatDrop + (1f - height) * .95f, SeatDepth));
            driver = CharacterFigure.Create(CharacterChoice.Index, true, driverSeat);
            hands = CharacterFigure.Create(CharacterChoice.Index, false, driverSeat);
        }

        void SitDown(CharacterFigure who, float look, float lean, Vector3 left, Vector3 right)
        {
            if (who == null || !who.gameObject.activeInHierarchy) return;
            who.Pose(who.StillTime, 0f, 0f, 0f);
            who.Sit(car.TransformPoint(new Vector3(0f, CabinFloor, 0f)));
            who.Gesture(look, 0f, lean, 0f, 0f, 0f, Vector3.zero);
            who.Reach("Left", left, car.TransformDirection(new Vector3(-.7f, -1f, 0f)));
            who.Reach("Right", right, car.TransformDirection(new Vector3(.7f, -1f, 0f)));
        }

        void PosePeople()
        {
            Vector3 At(float x, float y, float z) => car.TransformPoint(new Vector3(x, y, z));
            float breath = Mathf.Sin(now * 4f);
            // Ferdie holds his knees, and braces against the dashboard for the gate.
            bool braced = now >= 22f && now < 25f;
            SitDown(rider, hisLook + Mathf.Sin(now * 1.7f) * 3f, (braced ? -4f : 3f) + breath,
                braced ? At(.28f, .98f, .46f) : At(.31f, .66f, .17f), braced ? At(.66f, 1f, .42f) : At(.55f, .66f, .17f));

            var left = wheelHold.TransformPoint(new Vector3(-.15f, .08f, -.015f));
            var right = wheelHold.TransformPoint(new Vector3(.15f, .08f, -.015f));
            bool onKey = now < 9.3f && now >= 5.2f || now >= 15.6f && now < 18.05f;
            if (onKey) right = ignition.position + car.TransformDirection(new Vector3(.005f, -.005f, -.085f));
            else if (now >= 18.05f && now < 18.5f) right = At(.0f, .74f, .17f);
            else if (now >= 21.58f && now < 22.3f) right = wheelHold.TransformPoint(new Vector3(0f, 0f, -.045f));
            float lean = (now >= 18f && now < 31f ? 7f : onKey ? 11f : 3f) + breath * .8f;
            float turn = part == Part.Scare ? -55f : part == Part.Dies ? 30f : now >= 33.9f && now < 35.4f ? 25f : 0f;
            SitDown(driver, turn, lean, left, right);
            SitDown(hands, 0f, lean, left, right);
        }
    }
}
