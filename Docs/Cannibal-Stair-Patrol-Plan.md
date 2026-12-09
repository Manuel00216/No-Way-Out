# Cannibal counts and stair patrols

This approved plan replaces the earlier patrol totals. The shared Hospitality Management chef remains the visual for each cannibal.

| Level | Cannibals | Patrol coverage |
| --- | ---: | --- |
| 1 | 1 | Ground-floor loop past both stair approaches; the patrol waits at the locked barriers. |
| 2 | 2 | One patrol per ground-to-second-floor stair route: the curved stair and the Admission stair. |
| 3 | 3 | Curved stair from ground to third floor, Admission stair from ground to second, and janitorial stair from second to third. |
| 4 | 4 | Level 3 routes plus the interior underground-parking stair. |
| 5 | 6 | Level 4 routes plus the gym stair and one roaming second-floor patrol. |

Patrol waypoints follow the stairs between floors that the level allows. At a locked transparent barrier, an agent walks to the reachable edge, waits and retries the same destination. Unlocking the route lets it continue; it must not cross a locked floor boundary.

Cannibals can chase the player outside for up to 16 metres of navigation path from their nearest reachable patrol waypoint. Beyond that leash they drop pursuit, return to the nearest reachable patrol waypoint and resume their route. This keeps the exterior chase local and prevents enemies from being lured indefinitely away from the school.

The totals are per level scene, not simultaneous: 1 + 2 + 3 + 4 + 6 = 16 cannibals across the five versions. Patrol placements change enemy navigation only; they do not modify building geometry.

## Implementation status

All five level scenes are now saved with the approved 1/2/3/4/6 cannibal counts, and the shared Hospitality Management chef visual is installed on all 16 enemies. Foundation loads and starts Level 1 in Room 101 with the six-task Easy route, one stair-watching patrol, pickups, door locks, hiding closet, and transparent floor barriers. Unity Play Mode opened cleanly during this pass with zero Console warnings and zero errors.

The route installer and scene validation check the saved patrol counts and stair waypoints. A full manual walkthrough of every stair route, locked-floor barrier, and exterior leash remains to be performed in Play Mode.
