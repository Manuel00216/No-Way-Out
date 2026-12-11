using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    // Tops up each level's medical supplies and batteries. The extra ones are copies of the level's
    // own, left beside its coins: every coin already lies somewhere the player can walk to.
    public static class ExtraSupplies
    {
        // How many of each a level holds altogether. Change these to make a level kinder or harder.
        static readonly (string kind, int total)[] Wanted =
        {
            ("bandage", 6), ("medicine", 5), ("emergency-kit", 2), ("battery", 5)
        };

        public static PickupInteractable[] Place(LevelOneGame game, PickupInteractable[] placed)
        {
            var own = game.GetComponentsInChildren<PickupInteractable>(true)
                .Where(p => p != null && game.IsContentIdAllowed(p.ItemId)).ToArray();
            // None in the gym: it stays shut until the very end, and in some levels for good.
            var coins = own.Where(p => p.ItemId.Contains(".coin.") && !game.IsGymArea(p.transform.position)).OrderBy(p => p.ItemId, StringComparer.Ordinal).ToList();
            var taken = own.Select(p => p.transform.position).ToList();
            var added = new List<PickupInteractable>();
            // One kind after another in turn, so each kind is spread through the whole building.
            var queue = new List<(string kind, int number, PickupInteractable model)>();
            for (int round = 0; round < 8; round++)
                foreach (var (kind, total) in Wanted)
                {
                    var same = own.Where(p => PlayerInventory.IsSupply(p.ItemId, kind))
                        .OrderBy(p => p.ItemId, StringComparer.Ordinal).ToArray();
                    if (same.Length > 0 && round < total - same.Length) queue.Add((kind, round + 1, same[0]));
                }
            var used = new List<Vector3>();
            foreach (var (kind, number, model) in queue)
            {
                // The coin farthest from the ones already used, so the supplies do not bunch up.
                foreach (var coin in coins.OrderByDescending(c => used.Count == 0 ? 0f :
                    used.Min(u => Vector3.Distance(u, c.transform.position))).ToArray())
                {
                    if (!TryFindRoom(coin.transform.position, model, taken, out var spot)) continue;
                    var copy = UnityEngine.Object.Instantiate(model.gameObject, spot, model.transform.rotation, model.transform.parent);
                    copy.name = model.name;
                    var pickup = copy.GetComponent<PickupInteractable>();
                    pickup.Rename("l" + game.LevelNumber + ".supply." + kind + ".extra" + number);
                    copy.SetActive(true);
                    added.Add(pickup);
                    taken.Add(spot);
                    used.Add(coin.transform.position);
                    coins.Remove(coin);
                    break;
                }
            }
            Physics.SyncTransforms();
            return placed.Concat(added).ToArray();
        }

        // A clear patch of the same floor or table top, a short step from the coin.
        static bool TryFindRoom(Vector3 coin, PickupInteractable model, List<Vector3> taken, out Vector3 spot)
        {
            spot = default;
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || !Physics.Raycast(coin + Vector3.up * .05f, Vector3.down, out var under, .6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            // How far the model's origin sits above whatever it rests on.
            float bottom = float.PositiveInfinity;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var bounds = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    bottom = Mathf.Min(bottom, filter.transform.TransformPoint(corner).y - model.transform.position.y);
                }
            }
            if (float.IsInfinity(bottom)) return false;
            foreach (float distance in new[] { .65f, .5f, .85f })
                for (int turn = 0; turn < 8; turn++)
                {
                    var at = coin + Quaternion.Euler(0, 20f + turn * 45f, 0) * Vector3.forward * distance;
                    if (Physics.Linecast(coin + Vector3.up * .2f, at + Vector3.up * .2f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(new Vector3(at.x, under.point.y + .4f, at.z), Vector3.down, out var floor, .6f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        Mathf.Abs(floor.point.y - under.point.y) > .04f) continue;
                    if (Physics.CheckSphere(floor.point + Vector3.up * .26f, .2f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    var found = new Vector3(at.x, floor.point.y - bottom + .004f, at.z);
                    if (taken.Any(t => Vector3.Distance(t, found) < .45f)) continue;
                    spot = found;
                    return true;
                }
            return false;
        }
    }
}
