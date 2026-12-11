using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // The Admission stair's turns were too tight to walk: the invisible handrail collision poked into
    // each landing, and the floor above is barely as high as the player was tall. This is applied when a
    // level loads, so the saved scenes stay untouched.
    public static class StairClearance
    {
        const float PlayerHeight = 1.7f, PlayerRadius = .25f, RailTrim = .3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Watch() => SceneManager.sceneLoaded += (scene, mode) => Apply(scene);

        public static void Apply(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var motor in root.GetComponentsInChildren<FirstPersonMotor>(true))
                    Fit(motor.GetComponent<CharacterController>());
                foreach (var stair in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Admission_WinderStaircase"))
                    foreach (var rail in stair.GetComponentsInChildren<BoxCollider>(true))
                        if (rail.name == "Continuous guard collision" && rail.transform.parent.name == "Pitched glass guard")
                            Shorten(rail);
            }
        }

        // A little shorter and slimmer, keeping the feet where they are. The camera height is set
        // separately, so the view doesn't change.
        static void Fit(CharacterController body)
        {
            if (body == null) return;
            body.radius = Mathf.Min(body.radius, PlayerRadius);
            if (body.height <= PlayerHeight) return;
            body.center += Vector3.down * ((body.height - PlayerHeight) * .5f);
            body.height = PlayerHeight;
        }

        static void Shorten(BoxCollider rail)
        {
            var size = rail.size;
            var world = Vector3.Scale(size, rail.transform.lossyScale);
            int axis = Mathf.Abs(world.x) > Mathf.Abs(world.z) ? 0 : 2;
            if (Mathf.Abs(world.y) > Mathf.Abs(world[axis])) axis = 1;
            float scale = Mathf.Abs(rail.transform.lossyScale[axis]);
            if (Mathf.Abs(world[axis]) < 2f || scale < .001f) return; // already trimmed, or not a flight rail
            size[axis] -= RailTrim * 2 / scale;
            rail.size = size;
        }
    }
}
