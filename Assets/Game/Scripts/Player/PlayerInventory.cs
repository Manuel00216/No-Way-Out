using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowHalls
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        readonly HashSet<string> itemIds = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> clues = new Dictionary<string, string>(StringComparer.Ordinal);
        public event Action<string> ItemAdded;

        public bool Contains(string itemId) => !string.IsNullOrWhiteSpace(itemId) && itemIds.Contains(itemId);

        public bool Add(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || !itemIds.Add(itemId)) return false;
            ItemAdded?.Invoke(itemId);
            return true;
        }

        public bool Remove(string itemId) => !string.IsNullOrWhiteSpace(itemId) && itemIds.Remove(itemId);

        public IReadOnlyCollection<string> ItemIds => itemIds;
        public IReadOnlyDictionary<string, string> Clues => clues;

        public void RememberClue(string title, string text)
        {
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(text)) clues[title] = text;
        }
    }
}
