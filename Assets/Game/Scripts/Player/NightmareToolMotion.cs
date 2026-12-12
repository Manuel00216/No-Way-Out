using UnityEngine;

namespace HollowHalls
{
    public sealed class NightmareToolMotion : MonoBehaviour
    {
        [SerializeField] Transform crowbar, cutters, flashlightModel;
        [SerializeField] Transform[] cutterArms;
        [SerializeField] Light flashlight;
        [SerializeField] Transform climbingTools;
        Transform current;
        float elapsed;
        public bool IsAnimating => current != null;
        // The tool being swung, and the flashlight the player carries.
        public Transform Held => current;
        public Transform FlashlightModel => flashlightModel;
        public void Configure(Transform pry, Transform cut, Transform[] arms, Transform torch, Light light, Transform climbing = null)
        { crowbar = pry; cutters = cut; cutterArms = arms; flashlightModel = torch; flashlight = light; climbingTools = climbing; }
        public void UseClimbing()
        {
            if (current != null) current.gameObject.SetActive(false);
            current = climbingTools; elapsed = 0;
            if (current != null) current.gameObject.SetActive(true);
        }
        public void Use(bool chain)
        {
            if (current != null) current.gameObject.SetActive(false);
            current = chain ? cutters : crowbar; elapsed = 0;
            if (current != null) current.gameObject.SetActive(true);
        }
        void LateUpdate()
        {
            var game = LevelOneGame.Instance; if (game == null || !game.Ready || game.Player.Paused) return;
            if (flashlightModel != null)
            {
                flashlightModel.gameObject.SetActive(flashlight != null && flashlight.enabled && !game.Player.RunEnded && !game.Player.IsHiding && current == null);
                float speed = game.Player.GetComponent<CharacterController>().velocity.magnitude;
                flashlightModel.localPosition = new Vector3(.18f, -.22f + Mathf.Sin(Time.time * 8) * Mathf.Min(.012f, speed * .004f), .48f);
                flashlightModel.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 4) * Mathf.Min(1.5f, speed));
            }
            if (current == null) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / .65f); float action = Mathf.Sin(t * Mathf.PI);
            current.localPosition = new Vector3(.15f, -.32f + action * .16f, .55f + action * .09f);
            current.localRotation = Quaternion.Euler(15 + action * 25, -15, -18 + action * 28);
            if (current == cutters && cutterArms != null) for (int i = 0; i < cutterArms.Length; i++) cutterArms[i].localRotation = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (1 - action) * 9, 0);
            if (t >= 1) { current.gameObject.SetActive(false); current = null; }
        }
    }
}
