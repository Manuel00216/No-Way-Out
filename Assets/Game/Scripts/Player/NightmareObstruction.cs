using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class NightmareObstruction : Interactable
    {
        [SerializeField] string removalEvent;
        [SerializeField] bool chain;
        [SerializeField] GameObject cutEnds;
        Transform[] pieces;
        Vector3[] positions;
        Quaternion[] rotations;
        bool cleared, moving;
        float elapsed;
        public string RemovalEvent => removalEvent;
        public bool IsAnimating => moving;
        public bool IsChain => chain;
        public void Configure(string id, bool isChain = false, GameObject ends = null) { removalEvent = id; chain = isChain; cutEnds = ends; }
        public override string Prompt => chain ? "Cut gym chains with bolt cutters" : "Pry boards with crowbar";
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryClearNightmareObstruction(removalEvent);
        void Capture()
        {
            if (pieces != null) return;
            pieces = transform.Cast<Transform>().Where(t => (cutEnds == null || t != cutEnds.transform) && t.GetComponent<TMPro.TMP_Text>() == null && (!chain || t.name.StartsWith("Chain link "))).ToArray();
            positions = pieces.Select(t => t.localPosition).ToArray(); rotations = pieces.Select(t => t.localRotation).ToArray();
        }
        public void ApplyState(bool instant)
        {
            Capture();
            var game = LevelOneGame.Instance; if (game == null || !game.IsNightmare) return;
            bool removed = game.HasEvent(removalEvent);
            GetComponent<BoxCollider>().enabled = !removed;
            var obstacle = GetComponent<NavMeshObstacle>(); if (obstacle != null) obstacle.enabled = !removed;
            foreach (var text in GetComponentsInChildren<TMPro.TMP_Text>(true)) text.gameObject.SetActive(!removed);
            if (cutEnds != null) cutEnds.SetActive(removed);
            if (!removed)
            {
                moving = cleared = false;
                for (int i = 0; i < pieces.Length; i++) { pieces[i].gameObject.SetActive(true); pieces[i].localPosition = positions[i]; pieces[i].localRotation = rotations[i]; }
            }
            else if (instant)
            { moving = false; cleared = true; foreach (var piece in pieces) piece.gameObject.SetActive(false); }
            else if (!cleared)
            { cleared = moving = true; elapsed = 0; NightmareMotion.GateUnlocked(transform.position + Vector3.up); }
        }
        void Update()
        {
            if (!moving || LevelOneGame.Instance == null || LevelOneGame.Instance.Player.Paused) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / (chain ? .65f : .55f));
            if (chain && cutEnds != null) cutEnds.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 12) * 12 * (1 - t));
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].localPosition = positions[i] + Vector3.down * Mathf.Max(.05f, positions[i].y - .04f) * t * t + Vector3.back * (.14f * t);
                pieces[i].localRotation = rotations[i] * Quaternion.Euler(35 * t, (i % 2 == 0 ? 1 : -1) * 42 * t, 20 * t);
            }
            if (t >= 1) { moving = false; foreach (var piece in pieces) piece.gameObject.SetActive(false); }
        }
    }
}
