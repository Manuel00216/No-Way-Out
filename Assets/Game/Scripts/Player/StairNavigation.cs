using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    // Stair fixes for cannibal pathfinding, added when a level loads. The player is not affected.
    internal sealed class StairNavigation : MonoBehaviour
    {
        static StairNavigation current;
        NavMeshDataInstance landing;
        NavMeshLinkInstance lower, upper, janitorialFoot;
        GameObject janitorialGate;
        int agent;

        public static void Ensure(int agentTypeID)
        {
            if (current != null) return;
            current = new GameObject("StairNavigation").AddComponent<StairNavigation>();
            current.BlockExposedStair();
            current.JoinAdmissionStair(agentTypeID);
            current.agent = agentTypeID;
            current.janitorialGate = FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(b => b.name == "Gate third floor - janitorial stair")?.gameObject;
        }

        // The janitorial stair has no walkable ground at its foot. Bridge it only once its barrier is gone,
        // because a link would otherwise carry a patrol straight past the barrier.
        void Update()
        {
            bool open = janitorialGate != null && !janitorialGate.activeSelf;
            if (open == NavMesh.IsLinkValid(janitorialFoot)) return;
            if (open) janitorialFoot = Link(agent, new Vector3(38.65f, 3.81f, 19.9f), new Vector3(38.65f, 4.58f, 22f));
            else { NavMesh.RemoveLink(janitorialFoot); janitorialFoot = default; }
        }

        // Patrols are put back inside if they step on the registrar's curved stair, so they must route around it.
        void BlockExposedStair()
        {
            var block = new GameObject("ExposedStairNavBlock").AddComponent<NavMeshObstacle>();
            block.transform.SetParent(transform);
            block.transform.position = new Vector3(12.35f, 4.5f, 20.35f);
            block.shape = NavMeshObstacleShape.Box;
            block.size = new Vector3(2.3f, 10f, 2.1f);
            block.carving = true;
        }

        // The flat turn halfway up the Admission stair gets no walkable area from the baked NavMesh,
        // so add it here and link it to the end of each flight.
        void JoinAdmissionStair(int agentTypeID)
        {
            var slab = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(1.1f, .1f, 3.9f),
                transform = Matrix4x4.Translate(new Vector3(6.45f, 1.84f, 31.6f))
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(agentTypeID),
                new List<NavMeshBuildSource> { slab },
                new Bounds(new Vector3(6.45f, 2f, 31.6f), new Vector3(3f, 2f, 6f)), Vector3.zero, Quaternion.identity);
            if (data == null) return;
            landing = NavMesh.AddNavMeshData(data);
            lower = Link(agentTypeID, new Vector3(7.3f, 1.61f, 30.15f), new Vector3(6.65f, 1.89f, 30.15f));
            upper = Link(agentTypeID, new Vector3(6.65f, 1.89f, 33.12f), new Vector3(7.3f, 2.28f, 33.12f));
        }

        static NavMeshLinkInstance Link(int agentTypeID, Vector3 from, Vector3 to) => NavMesh.AddLink(new NavMeshLinkData
        {
            agentTypeID = agentTypeID, startPosition = from, endPosition = to,
            bidirectional = true, width = 0, costModifier = -1
        });

        void OnDestroy()
        {
            NavMesh.RemoveLink(lower);
            NavMesh.RemoveLink(upper);
            NavMesh.RemoveLink(janitorialFoot);
            landing.Remove();
        }
    }
}
