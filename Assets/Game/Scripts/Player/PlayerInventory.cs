using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        readonly HashSet<string> itemIds = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> clues = new Dictionary<string, string>(StringComparer.Ordinal);
        public event Action<string> ItemAdded;
        public event Action Changed;

        public bool Contains(string itemId) => !string.IsNullOrWhiteSpace(itemId) && itemIds.Contains(itemId);

        public bool Add(string itemId)
        {
            if (!IsItemAllowedInActiveLevel(itemId)) return false;
            if (string.IsNullOrWhiteSpace(itemId) || !itemIds.Add(itemId)) return false;
            ItemAdded?.Invoke(itemId);
            Changed?.Invoke();
            return true;
        }

        public bool Remove(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || !itemIds.Remove(itemId)) return false;
            Changed?.Invoke();
            return true;
        }

        public static bool IsSupply(string id, string kind) => id == kind ||
            id.EndsWith("_" + kind, StringComparison.Ordinal) || id.Contains(".supply." + kind + ".");

        public int CountSupply(string kind) => itemIds.Count(id => IsSupply(id, kind));

        public bool TryConsumeSupply(string kind)
        {
            if (Remove(kind)) return true;
            var id = itemIds.OrderBy(value => value, StringComparer.Ordinal).FirstOrDefault(value =>
                value.EndsWith("_" + kind, StringComparison.Ordinal) ||
                value.Contains(".supply." + kind + "."));
            return id != null && Remove(id);
        }

        public void Restore(string[] items, string[] titles, string[] texts)
        {
            itemIds.Clear();
            clues.Clear();
            foreach (var id in items) if (IsItemAllowedInActiveLevel(id)) itemIds.Add(id);
            for (int i = 0; i < titles.Length && i < texts.Length; i++) clues[titles[i]] = texts[i];
        }

        public IReadOnlyCollection<string> ItemIds => itemIds;
        public IReadOnlyDictionary<string, string> Clues => clues;

        static bool IsItemAllowedInActiveLevel(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return false;
            var game = LevelOneGame.Instance;
            if (game != null) return game.IsContentIdAllowed(itemId);
            return !LevelOneGame.TryGetContentLevel(itemId, out _);
        }

        public void RememberClue(string title, string text)
        {
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(text)) clues[title] = text;
        }
    }
}
