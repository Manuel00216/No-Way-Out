using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HollowHalls.Editor
{
    [InitializeOnLoad]
    public static class ChefCharacterPlayCheck
    {
        const string Key = "NoWayOut.ChefCharacter.PlayCheck";
        static double deadline;
        static double stageStarted;
        static int stage = -1;
        static bool selected;
        static Vector3[] idleVertices;
        static Quaternion idleHead;
        static ChefCharacterPlayCheck() { EditorApplication.update += Tick; }
        public static void Begin()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/ChefCharacterPreview.unity");
            SessionState.SetBool(Key, true);
            UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 150;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Chef Play Mode check timed out.");
                if (!EditorApplication.isPlaying) return;
                var preview = Object.FindFirstObjectByType<ChefCharacterPreview>();
                if (preview == null) return;
                var animator = preview.GetComponentInChildren<Animator>();
                if (!animator.isInitialized) return;
                if (stage < 0) { stage = 0; stageStarted = EditorApplication.timeSinceStartup; return; }
                if (!selected)
                {
                    preview.Select(stage); selected = true; stageStarted = EditorApplication.timeSinceStartup; return;
                }
                double wait = stage == 4 ? .43 : .75;
                if (EditorApplication.timeSinceStartup - stageStarted < wait) return;
                string name = new[] { "Idle", "Walk", "Run", "Search", "Attack" }[stage];
                var dominant = animator.GetCurrentAnimatorClipInfo(0).OrderByDescending(c => c.weight).First().clip;
                if (dominant.name != name) throw new Exception("Controller selected " + dominant.name + " instead of " + name);
                var renderer = preview.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh = new Mesh(); renderer.BakeMesh(mesh); var vertices = mesh.vertices; Object.DestroyImmediate(mesh);
                var head = animator.GetComponentsInChildren<Transform>().Single(t => t.name == "head");
                if (stage == 0) { idleVertices = vertices; idleHead = head.rotation; }
                else
                {
                    float delta = 0; for (int i = 0; i < vertices.Length; i++) delta = Mathf.Max(delta, Vector3.Distance(vertices[i], idleVertices[i]));
                    if (delta < .01f) throw new Exception("Controller state produced no meaningful skin change: " + name);
                    if (stage == 3 && Quaternion.Angle(head.rotation, idleHead) < 2) throw new Exception("Search head rotation missing.");
                    Debug.Log("[Chef runtime] PASS: " + name + " active clip, skinned displacement from idle=" + delta.ToString("F3") + "m; head=" + Quaternion.Angle(head.rotation, idleHead).ToString("F2") + "deg.");
                }
                var camera = Camera.main;
                var target = new RenderTexture(800, 1000, 24); target.Create();
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                var image = new Texture2D(800, 1000, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 800, 1000), 0, 0); image.Apply();
                string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ChefCharacterReview"); Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, "chef-unity-runtime-" + name.ToLowerInvariant() + ".png"), image.EncodeToPNG());
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(image); Object.DestroyImmediate(target);
                stage++; selected = false;
                if (stage == 5)
                {
                    Debug.Log("[Chef runtime] PASSED: real Play Mode Animator transitions for idle/walk/run/search/attack, actual skinned geometry and head motion, with runtime renders. Keyboard/mouse review remains available in the preview scene.");
                    SessionState.SetBool(Key, false); EditorApplication.Exit(0);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetBool(Key, false); EditorApplication.Exit(1);
            }
        }
    }
}
