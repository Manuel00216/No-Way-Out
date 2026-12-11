using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowHalls
{
    // What the player is carrying: supplies with their counts, used with the number keys,
    // and a list of the keys, tools and coins picked up.
    public sealed class InventoryBar : MonoBehaviour
    {
        sealed class Slot
        {
            public string Kind, English, Tagalog;
            public RectTransform Rect;
            public Image Back;
            public CanvasGroup Fade;
            public TextMeshProUGUI Name, Count;
            public int Last = -1;
            public float Pulse = -10f;
        }

        static readonly Color Cream = new Color32(232, 224, 205, 255);
        readonly List<Slot> slots = new List<Slot>();
        readonly Dictionary<string, PickupInteractable> pickups = new Dictionary<string, PickupInteractable>();
        RectTransform bar, list;
        TextMeshProUGUI listText;
        float nextList;

        public static InventoryBar Create(Transform parent)
        {
            var root = HudKit.Node("Inventory", parent);
            HudKit.Stretch(root);
            var inventory = root.gameObject.AddComponent<InventoryBar>();
            inventory.Build(root);
            return inventory;
        }

        void Build(RectTransform root)
        {
            bar = HudKit.Node("Supplies", root);
            HudKit.Place(bar, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(440, 74));
            Add("bandage", "BANDAGE", "BENDA");
            Add("medicine", "MEDICINE", "GAMOT");
            Add("emergency-kit", "FIRST AID", "FIRST AID");
            Add("battery", "BATTERY", "BATERYA");

            var panel = HudKit.Box("Carried", root, HudKit.Panel);
            list = panel.rectTransform;
            HudKit.Place(list, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -28), new Vector2(250, 60));
            HudKit.Outline(list, HudKit.Border, 1);
            listText = HudKit.Label(list, string.Empty, 14, HudKit.Text);
            listText.alignment = TextAlignmentOptions.TopLeft;
            HudKit.Stretch(listText.rectTransform);
            listText.rectTransform.offsetMin = new Vector2(14, 10);
            listText.rectTransform.offsetMax = new Vector2(-14, -10);
        }

        void Add(string kind, string english, string tagalog)
        {
            int index = slots.Count;
            var slot = new Slot { Kind = kind, English = english, Tagalog = tagalog };
            slot.Back = HudKit.Box("Slot " + kind, bar, HudKit.Panel);
            slot.Rect = slot.Back.rectTransform;
            HudKit.Place(slot.Rect, new Vector2(0, 0), new Vector2(.5f, 0), new Vector2(53 + index * 111, 0), new Vector2(104, 74));
            HudKit.Outline(slot.Rect, HudKit.Border, 1);
            slot.Fade = slot.Back.gameObject.AddComponent<CanvasGroup>();

            var key = HudKit.Label(slot.Rect, (index + 1).ToString(), 13, HudKit.Muted, true);
            Spot(key.rectTransform, new Vector2(-38, 22), new Vector2(20, 20));
            key.alignment = TextAlignmentOptions.Center;
            Icon(slot.Rect, kind);
            slot.Count = HudKit.Label(slot.Rect, "0", 21, HudKit.Text, true);
            Spot(slot.Count.rectTransform, new Vector2(24, 9), new Vector2(54, 28));
            slot.Count.alignment = TextAlignmentOptions.Center;
            slot.Name = HudKit.Label(slot.Rect, string.Empty, 11, HudKit.Muted, true);
            Spot(slot.Name.rectTransform, new Vector2(0, -23), new Vector2(100, 18));
            slot.Name.alignment = TextAlignmentOptions.Center;
            slot.Name.characterSpacing = 4;
            slots.Add(slot);
        }

        static void Spot(RectTransform rect, Vector2 at, Vector2 size) =>
            HudKit.Place(rect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, size);

        static void Block(Transform parent, Color colour, Vector2 at, Vector2 size, float turn = 0f)
        {
            var box = HudKit.Box("Icon", parent, colour);
            Spot(box.rectTransform, at, size);
            box.rectTransform.localRotation = Quaternion.Euler(0, 0, turn);
        }

        // Small drawings made of rectangles, so no picture files are needed.
        static void Icon(Transform slot, string kind)
        {
            var at = HudKit.Node("Picture", slot);
            Spot(at, new Vector2(-17, 8), new Vector2(34, 34));
            if (kind == "bandage")
            {
                Block(at, new Color32(214, 170, 128, 255), Vector2.zero, new Vector2(34, 13), 40);
                Block(at, new Color32(240, 214, 180, 255), Vector2.zero, new Vector2(11, 11), 40);
            }
            else if (kind == "medicine")
            {
                Block(at, new Color32(176, 116, 52, 255), new Vector2(0, -4), new Vector2(18, 23));
                Block(at, Cream, new Vector2(0, 11), new Vector2(14, 7));
                Block(at, Cream, new Vector2(0, -5), new Vector2(18, 9));
            }
            else if (kind == "emergency-kit")
            {
                Block(at, Cream, new Vector2(0, 13), new Vector2(14, 5));
                Block(at, new Color32(168, 48, 44, 255), new Vector2(0, -3), new Vector2(32, 25));
                Block(at, Cream, new Vector2(0, -3), new Vector2(16, 5));
                Block(at, Cream, new Vector2(0, -3), new Vector2(5, 16));
            }
            else
            {
                Block(at, Cream, new Vector2(0, 14), new Vector2(7, 4));
                Block(at, new Color32(58, 74, 96, 255), new Vector2(0, -2), new Vector2(17, 29));
                Block(at, new Color32(214, 172, 60, 255), new Vector2(0, 6), new Vector2(17, 11));
            }
        }

        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game == null || game.Player == null) return;
            var player = game.Player;
            var inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null) return;

            bool playing = !player.RunEnded && !player.ReadingClues && !player.Restrained;
            bar.gameObject.SetActive(playing);
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                int count = inventory.CountSupply(slot.Kind);
                if (slot.Last >= 0 && count != slot.Last) slot.Pulse = Time.unscaledTime;
                slot.Last = count;
                slot.Count.text = "×" + count;
                slot.Name.text = HudKit.T(slot.English, slot.Tagalog);
                slot.Fade.alpha = count > 0 ? 1f : .42f;
                // A slot jumps when its count changes.
                float jump = 1f - Mathf.Clamp01((Time.unscaledTime - slot.Pulse) / .35f);
                slot.Rect.localScale = Vector3.one * (1f + .16f * jump * jump);
                slot.Back.color = Color.Lerp(HudKit.Panel, HudKit.Selected, jump);
            }

            if (Time.unscaledTime >= nextList)
            {
                nextList = Time.unscaledTime + .25f;
                Carried(inventory);
            }
            list.gameObject.SetActive(playing && listText.text.Length > 0);

            var keys = Keyboard.current;
            if (keys == null || !playing || player.Paused || CodeLockInteractable.InputActive) return;
            if (keys.digit1Key.wasPressedThisFrame) Use(player, "bandage");
            else if (keys.digit2Key.wasPressedThisFrame) Use(player, "medicine");
            else if (keys.digit3Key.wasPressedThisFrame) Use(player, "emergency-kit");
            else if (keys.digit4Key.wasPressedThisFrame) Use(player, "battery");
        }

        // Uses one supply of this kind, saying why when it cannot.
        public bool Use(FirstPersonMotor player, string kind)
        {
            var slot = slots.First(s => s.Kind == kind);
            var name = HudKit.T(slot.English, slot.Tagalog).ToLowerInvariant();
            var hud = FindFirstObjectByType<ExplorationHUD>();
            var inventory = player.GetComponent<PlayerInventory>();
            string why = null;
            if (inventory.CountSupply(kind) == 0) why = HudKit.T("You have no " + name + " left.", "Wala ka nang " + name + ".");
            else if (kind == "battery")
            {
                if (!inventory.Contains("flashlight")) why = HudKit.T("Find the flashlight first.", "Hanapin muna ang flashlight.");
                else if (!player.ChangeBattery()) why = HudKit.T("The battery is still full.", "Puno pa ang baterya.");
            }
            else if (!player.GetComponent<PlayerHealth>().Use(kind))
                why = HudKit.T("Your health is already full.", "Puno pa ang kalusugan mo.");
            if (why != null && hud != null) hud.SetMessage(why);
            return why == null;
        }

        // Keys, tools and coins. Supplies are in the slots and notes are read with J.
        void Carried(PlayerInventory inventory)
        {
            if (inventory.ItemIds.Any(id => !pickups.ContainsKey(id)))
                foreach (var pickup in FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    pickups[pickup.ItemId] = pickup;

            var names = new List<string>();
            int coins = 0;
            foreach (var id in inventory.ItemIds.OrderBy(i => i, System.StringComparer.Ordinal))
            {
                if (slots.Any(s => PlayerInventory.IsSupply(id, s.Kind))) continue;
                if (id.Contains(".coin.")) { coins++; continue; }
                if (!pickups.TryGetValue(id, out var item) || item.IsClue || SafetyLessons.IsLessonId(id) || StoryPages.IsPageId(id)) continue;
                var name = Loc.Tr(item.DisplayName);
                if (name.Length > 0) names.Add(char.ToUpperInvariant(name[0]) + name.Substring(1));
            }
            if (names.Count == 0 && coins == 0) { listText.text = string.Empty; return; }

            var text = new StringBuilder("<size=12><color=#A9B2BA><b>" + HudKit.T("CARRYING", "DALA MO") + "</b></color></size>");
            foreach (var name in names) text.Append("\n• ").Append(name);
            if (coins > 0) text.Append("\n• ").Append(HudKit.T("Coins", "Barya")).Append("  ×").Append(coins);
            listText.text = text.ToString();
            list.sizeDelta = new Vector2(250, listText.GetPreferredValues(listText.text, 222, 0).y + 22);
        }
    }
}
