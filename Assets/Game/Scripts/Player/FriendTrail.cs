using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    // Ferdie's trail: one thing of his in each of the first four levels, left beside something the
    // player has to read anyway. Each is a clue, so it is held up, read and kept in the journal.
    public static class FriendTrail
    {
        sealed class Sign
        {
            public string Name, Anchor, Title, Text, Picture;
            // The prop's width and depth in the world, and the picture's height on the held page.
            public Vector2 Size;
            public float OnPage;
        }

        static readonly Sign[] Signs =
        {
            new Sign { Name = "id", Anchor = "l1.guidance_note", Title = "Ferdie's school ID", Picture = "Portraits/friend_id",
                Size = new Vector2(.17f, .106f), OnPage = .095f,
                Text = "Dropped in a hurry, with a small star beside the name: your friend's mark. Ferdie was here today. He must still be in the building." },
            new Sign { Name = "camera", Anchor = "l2.lab_factor", Title = "Security camera printout", Picture = "Portraits/friend_cam",
                Size = new Vector2(.22f, .165f), OnPage = .11f,
                Text = "Camera 3, second floor, tonight. That is Ferdie, and the star on the wall is his mark. He is alive!" },
            new Sign { Name = "note", Anchor = "l3.avr_note", Title = "Ferdie's note", Picture = "Friend/star",
                Size = new Vector2(.09f, .09f), OnPage = .032f,
                Text = "I am hiding. No food since this morning. They walk past every few minutes, so I cannot get out. Please do not stop looking for me. - Ferdie" },
            new Sign { Name = "map", Anchor = "l4.exit_scroll", Title = "Ferdie's escape map", Picture = "Friend/map",
                Size = new Vector2(.24f, .18f), OnPage = .12f,
                Text = "The way out is the basement: the car ramp leads outside. I am barricaded in the gym and cannot get out alone. Come for me. - Ferdie" },
        };

        // The picture that goes with a clue, if it has one and it is on this computer.
        public static Texture2D Picture(string title, out float onPage)
        {
            var sign = Signs.FirstOrDefault(s => s.Title == title);
            onPage = sign == null ? 0f : sign.OnPage;
            return sign == null ? null : Resources.Load<Texture2D>(sign.Picture);
        }

        public static PickupInteractable[] Place(LevelOneGame game, PickupInteractable[] placed)
        {
            int level = game.LevelNumber;
            if (level < 1 || level > Signs.Length) return placed;
            var sign = Signs[level - 1];
            var own = game.GetComponentsInChildren<PickupInteractable>(true)
                .Where(p => p != null && game.IsContentIdAllowed(p.ItemId)).ToArray();
            var anchor = own.FirstOrDefault(p => p.ItemId == sign.Anchor);
            var sheet = anchor == null ? null : anchor.GetComponentInChildren<MeshRenderer>(true);
            if (sheet == null) return placed;

            var root = new GameObject(sign.Title);
            root.transform.SetParent(anchor.transform.parent, false);
            root.transform.SetPositionAndRotation(Spot(anchor.transform.position, own), Quaternion.Euler(0, 12f, 0));
            var pickup = root.AddComponent<PickupInteractable>();
            pickup.Configure("l" + level + ".friend." + sign.Name, sign.Text, sign.Title, true);
            var reach = root.GetComponent<SphereCollider>();
            reach.radius = .22f;
            reach.isTrigger = true;

            var paper = sheet.sharedMaterial;
            var picture = Resources.Load<Texture2D>(sign.Picture);
            var size = sign.Name == "note" ? new Vector2(.2f, .15f) : sign.Size;
            Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x + .012f, .006f, size.y + .012f), paper);
            // His note is plain paper with the star in a corner; the others are pictures.
            if (sign.Name == "note")
            {
                var gold = new Material(paper);
                gold.SetTexture("_BaseMap", Texture2D.whiteTexture);
                gold.SetColor("_BaseColor", new Color(.96f, .72f, .14f));
                Star(root.transform, new Vector3(.055f, .0042f, -.035f), .03f, gold);
            }
            else if (picture != null)
            {
                var print = new Material(paper);
                print.SetTexture("_BaseMap", picture);
                print.SetColor("_BaseColor", Color.white);
                Part(root.transform, PrimitiveType.Quad, new Vector3(0f, .0042f, 0f), new Vector3(size.x, size.y, 1f), print)
                    .localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (sign.Name == "id")
            {
                var cord = new Material(paper);
                cord.SetColor("_BaseColor", new Color(.08f, .16f, .42f));
                foreach (float side in new[] { -1f, 1f })
                    Part(root.transform, PrimitiveType.Cube, new Vector3(side * .028f, .001f, size.y * .5f + .075f),
                        new Vector3(.014f, .003f, .16f), cord).localRotation = Quaternion.Euler(0f, side * 19f, 0f);
            }
            Physics.SyncTransforms();
            return placed.Concat(new[] { pickup }).ToArray();
        }

        // A flat five-pointed star lying face up.
        internal static Transform Star(Transform parent, Vector3 at, float radius, Material material)
        {
            var points = new Vector3[11];
            var faces = new int[30];
            for (int i = 0; i < 10; i++)
            {
                float turn = i * Mathf.PI / 5f, length = i % 2 == 0 ? radius : radius * .44f;
                points[i + 1] = new Vector3(Mathf.Sin(turn) * length, 0f, Mathf.Cos(turn) * length);
                faces[i * 3 + 1] = i + 1;
                faces[i * 3 + 2] = (i + 1) % 10 + 1;
            }
            var mesh = new Mesh { name = "Ferdie's star", vertices = points, triangles = faces };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var star = new GameObject("Star", typeof(MeshFilter), typeof(MeshRenderer));
            star.transform.SetParent(parent, false);
            star.transform.localPosition = at;
            star.GetComponent<MeshFilter>().sharedMesh = mesh;
            star.GetComponent<MeshRenderer>().sharedMaterial = material;
            return star.transform;
        }

        static Transform Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            var solid = part.GetComponent<Collider>();
            solid.enabled = false;
            Object.Destroy(solid);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        // A free patch of the same table or floor, a hand's width from what it lies beside.
        internal static Vector3 Spot(Vector3 anchor, IReadOnlyCollection<PickupInteractable> others)
        {
            if (!Physics.Raycast(anchor + Vector3.up * .05f, Vector3.down, out var under, 1.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return anchor + new Vector3(.3f, 0f, 0f);
            foreach (float distance in new[] { .36f, .46f, .3f, .56f })
                for (int turn = 0; turn < 12; turn++)
                {
                    var at = anchor + Quaternion.Euler(0, 90f + turn * 30f, 0) * Vector3.forward * distance;
                    if (!Physics.Raycast(new Vector3(at.x, under.point.y + .3f, at.z), Vector3.down, out var rest, .45f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        Mathf.Abs(rest.point.y - under.point.y) > .02f) continue;
                    if (Physics.CheckSphere(rest.point + Vector3.up * .13f, .11f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    var found = rest.point + Vector3.up * .008f;
                    if (others.Any(o => Vector3.Distance(o.transform.position, found) < .26f)) continue;
                    return found;
                }
            return anchor + new Vector3(.12f, .02f, .12f);
        }
    }
}
