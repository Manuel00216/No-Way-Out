using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HollowHalls
{
    // Replaces the closet's two uneven door boards with full louvred doors, and darkens the edges of
    // the view while the player peeks out between the slats.
    public sealed class ClosetVisual : MonoBehaviour
    {
        public const float EyeHeight = 1.3f;
        const float LeafWidth = .615f, LeafHeight = 2.1f, Stile = .055f;

        static Texture2D shadow;
        Renderer[] sign;
        GameObject darkness;

        // Returns null for hiding places that are not closets, such as desks.
        public static ClosetVisual Dress(Transform spot)
        {
            var parts = spot.GetComponentsInChildren<Transform>(true);
            var left = parts.FirstOrDefault(part => part.name == "Closet left door");
            var right = parts.FirstOrDefault(part => part.name == "Closet right door");
            var back = parts.FirstOrDefault(part => part.name == "Closet back");
            if (left == null || right == null || back == null) return null;

            var closet = spot.gameObject.AddComponent<ClosetVisual>();
            var source = back.GetComponent<Renderer>().sharedMaterial;
            var frame = Wood(source, new Color(.17f, .11f, .07f));
            var slat = Wood(source, new Color(.25f, .17f, .10f));
            var brass = Wood(source, new Color(.55f, .42f, .18f));
            closet.Leaf(left, -1, frame, slat, brass);
            closet.Leaf(right, 1, frame, slat, brass);
            var handle = parts.FirstOrDefault(part => part.name == "Closet handle");
            if (handle != null) handle.GetComponent<Renderer>().enabled = false;
            closet.sign = spot.GetComponentsInChildren<TMP_Text>(true).Select(text => text.GetComponent<Renderer>()).ToArray();
            return closet;
        }

        // The old board keeps its collider; the new leaf shares its parent, so an animated hinge swings both.
        void Leaf(Transform board, int side, Material frame, Material slat, Material brass)
        {
            board.GetComponent<Renderer>().enabled = false;
            var leaf = new GameObject("Louvred closet door").transform;
            leaf.SetParent(board.parent, false);
            leaf.SetPositionAndRotation(transform.TransformPoint(new Vector3(side * (LeafWidth * .5f + .003f), 1.1f, -.47f)), transform.rotation);

            var mesh = new GateVisual.Parts();
            float inner = LeafWidth - Stile * 2;
            foreach (var x in new[] { -1f, 1f })
                mesh.Box(frame, new Vector3(x * (LeafWidth - Stile) * .5f, 0, 0), new Vector3(Stile, LeafHeight, .045f));
            // Top, middle and bottom rails, with slats filling the two spaces between them.
            const float top = LeafHeight * .5f - .09f, middle = -.22f, bottom = -LeafHeight * .5f + .14f;
            mesh.Box(frame, new Vector3(0, LeafHeight * .5f - .045f, 0), new Vector3(inner, .09f, .045f));
            mesh.Box(frame, new Vector3(0, middle, 0), new Vector3(inner, .08f, .045f));
            mesh.Box(frame, new Vector3(0, -LeafHeight * .5f + .07f, 0), new Vector3(inner, .14f, .045f));
            var cube = GateVisual.Shape(PrimitiveType.Cube);
            // The outer edge sits lower, so someone inside can see out and down.
            var tilt = Quaternion.Euler(-35, 0, 0);
            foreach (var (from, to) in new[] { (bottom, middle - .04f), (middle + .04f, top) })
                for (float y = from + .035f; y < to - .01f; y += .068f)
                    mesh.Add(slat, cube, new Vector3(0, y, 0), new Vector3(inner, .01f, .052f), tilt);
            mesh.Ball(brass, new Vector3(-side * (LeafWidth * .5f - Stile * .5f), middle, -.04f), .022f);
            mesh.Into(leaf);
        }

        public void SetInside(bool inside)
        {
            foreach (var part in sign) if (part != null) part.enabled = !inside;
            if (inside && darkness == null) darkness = BuildDarkness();
            if (darkness != null) darkness.SetActive(inside);
        }

        GameObject BuildDarkness()
        {
            var screen = new GameObject("Closet darkness");
            screen.transform.SetParent(transform, false);
            var canvas = screen.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Behind the HUD.
            canvas.sortingOrder = -10;
            var image = new GameObject("Shade").AddComponent<RawImage>();
            image.transform.SetParent(screen.transform, false);
            image.texture = shadow != null ? shadow : shadow = Shadow();
            image.raycastTarget = false;
            HudKit.Stretch(image.rectTransform);
            return screen;
        }

        // Clear in the middle, nearly black at the edges.
        static Texture2D Shadow()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float away = new Vector2(x / (size - 1f) * 2 - 1, y / (size - 1f) * 2 - 1).magnitude;
                    float edge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1.15f, away));
                    pixels[y * size + x] = new Color(0, 0, 0, Mathf.Lerp(.15f, .97f, edge));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Material Wood(Material source, Color color)
        {
            var material = new Material(source) { name = "Closet door wood" };
            material.SetColor("_BaseColor", color);
            return material;
        }
    }
}
