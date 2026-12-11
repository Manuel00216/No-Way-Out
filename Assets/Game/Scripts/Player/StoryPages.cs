using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    // The five level titles, and the school nurse's log: one torn page hidden in each level, in the clinic.
    // A page found once stays found. With all five, the ending shows the cure.
    public static class StoryPages
    {
        public const int Count = 5;

        static readonly string[] English = { "The Awakening", "The Hunt", "The Search", "The Descent", "The Last Escape" };
        static readonly string[] Tagalog = { "Ang Paggising", "Ang Pagtugis", "Ang Paghahanap", "Ang Pagbaba", "Ang Huling Pagtakas" };

        public static string LevelTitle(int level, bool tagalog) => (tagalog ? Tagalog : English)[Mathf.Clamp(level, 1, Count) - 1];
        public static string LevelTitle(int level) => HudKit.T(LevelTitle(level, false), LevelTitle(level, true));

        public static string Title(int level) => HudKit.T("Nurse's page " + level, "Pahina ng nars " + level);

        public static string Text(int level)
        {
            switch (level)
            {
                case 1:
                    return HudKit.T(
                        "Clinic log, Foundation Week. Three students came in burning with fever, begging for food. They ate everything I had and asked for more. I let them rest. By noon, one of them had bitten the other two.",
                        "Tala sa klinika, Foundation Week. Tatlong estudyante ang dumating na nag-aapoy sa lagnat at nagmamakaawa ng pagkain. Inubos nila ang lahat ng mayroon ako at humingi pa. Pinagpahinga ko sila. Pagsapit ng tanghali, kinagat na ng isa ang dalawa pa.");
                case 2:
                    return HudKit.T(
                        "It spreads through the bite. One student, bitten on the hand, washed it for a long time with soap and water. Hours later, they are still themselves. I am keeping a list of everyone like that.",
                        "Naipapasa ito sa pamamagitan ng kagat. Isang estudyanteng nakagat sa kamay ang matagal na naghugas nito ng sabon at tubig. Ilang oras na ang lumipas, siya pa rin ang dati niyang sarili. Inililista ko ang lahat ng katulad niya.");
                case 3:
                    return HudKit.T(
                        "Some who were bitten never turn at all. Their blood fights it. I have drawn a little from each of them and written their names on the tubes.",
                        "May mga nakagat na hindi talaga nagbabago. Nilalabanan ito ng dugo nila. Kumuha ako ng kaunti mula sa bawat isa at isinulat ko ang pangalan nila sa mga tubo.");
                case 4:
                    return HudKit.T(
                        "The tubes are in the cold box in the clinic. The generator can keep them cold for a few days, no more. Whoever gets out must send help back quickly.",
                        "Nasa cold box ng klinika ang mga tubo. Kaya lang silang panatilihing malamig ng generator nang ilang araw. Sinumang makalabas ay dapat magpadala agad ng tulong.");
                default:
                    return HudKit.T(
                        "A hospital can make a cure from those tubes. Everyone who changed can still be saved. I will not make it out. If you found all my pages, you know where they are. Tell the doctors. Come back for them.",
                        "Makakagawa ng lunas ang ospital mula sa mga tubong iyon. Maililigtas pa ang lahat ng nagbago. Hindi na ako makakalabas. Kung nakita mo ang lahat ng pahina ko, alam mo kung nasaan ang mga ito. Sabihin mo sa mga doktor. Balikan mo sila.");
            }
        }

        public static bool IsPageId(string id) => id != null && id.EndsWith(".page", StringComparison.Ordinal);

        static string FoundKey(int level) => "NoWayOut.StoryPage." + level;

        public static bool Found(int level) => PlayerPrefs.GetInt(FoundKey(level), 0) == 1;

        public static void Remember(int level)
        {
            PlayerPrefs.SetInt(FoundKey(level), 1);
            PlayerPrefs.Save();
        }

        // The levels whose page is in the journal, in level order.
        public static List<int> InJournal() => Enumerable.Range(1, Count).Where(Found).ToList();

        public static bool All => InJournal().Count == Count;

        // ---------------- the page in the world ----------------

        // The page lies in the clinic, a hand's width from the coin there; failing that, beside Guidance's note.
        public static PickupInteractable[] Place(LevelOneGame game, PickupInteractable[] placed)
        {
            int level = game.LevelNumber;
            if (level < 1 || level > Count || Found(level)) return placed;
            var own = game.GetComponentsInChildren<PickupInteractable>(true)
                .Where(p => p != null && game.IsContentIdAllowed(p.ItemId)).ToArray();
            string coin = "l" + level + ".coin.clinic", note = "l" + level + ".guidance_note";
            var anchor = own.FirstOrDefault(p => p.ItemId == coin) ?? own.FirstOrDefault(p => p.ItemId == note);
            var sheet = own.Where(p => p.ItemId == note).Select(p => p.GetComponentInChildren<MeshRenderer>(true))
                .FirstOrDefault(r => r != null) ?? own.Select(p => p.GetComponentInChildren<MeshRenderer>(true)).FirstOrDefault(r => r != null);
            if (anchor == null || sheet == null) { Debug.LogWarning("[Story page] Nowhere to hide the page in level " + level); return placed; }

            var root = new GameObject("Story page");
            root.transform.SetParent(anchor.transform.parent, false);
            root.transform.SetPositionAndRotation(FriendTrail.Spot(anchor.transform.position, own), Quaternion.Euler(0, 23f, 0));
            var pickup = root.AddComponent<PickupInteractable>();
            pickup.Configure("l" + level + ".page", null, "story page");
            var reach = root.GetComponent<SphereCollider>();
            reach.radius = .22f;
            reach.isTrigger = true;

            Material Paint(Color colour)
            {
                var material = new Material(sheet.sharedMaterial);
                material.SetTexture("_BaseMap", Texture2D.whiteTexture);
                material.SetColor("_BaseColor", colour);
                return material;
            }
            var old = Paint(new Color(.72f, .62f, .4f));
            var ink = Paint(new Color(.2f, .14f, .1f));
            var red = Paint(new Color(.5f, .07f, .06f));
            // A yellowed page torn from a log book, with a nurse's red cross. No glow: it is hidden.
            Part(root.transform, new Vector3(0f, 0f, -.012f), new Vector3(.13f, .004f, .156f), old, 0f);
            Part(root.transform, new Vector3(-.022f, 0f, .076f), new Vector3(.086f, .004f, .026f), old, 3f);
            Part(root.transform, new Vector3(.038f, .0026f, .056f), new Vector3(.03f, .001f, .009f), red, 0f);
            Part(root.transform, new Vector3(.038f, .0026f, .056f), new Vector3(.009f, .001f, .03f), red, 0f);
            for (int line = 0; line < 5; line++)
                Part(root.transform, new Vector3(-.004f - (line % 2) * .006f, .0026f, .026f - line * .022f),
                    new Vector3(.098f - (line % 3) * .012f, .001f, .0045f), ink, 0f);
            Physics.SyncTransforms();
            return placed.Concat(new[] { pickup }).ToArray();
        }

        static void Part(Transform parent, Vector3 at, Vector3 scale, Material material, float turn)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var solid = part.GetComponent<Collider>();
            solid.enabled = false;
            UnityEngine.Object.Destroy(solid);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
