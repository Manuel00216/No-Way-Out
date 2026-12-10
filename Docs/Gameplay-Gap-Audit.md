# Gameplay gap audit and improvement order

Reviewed 2026-12-09 after the owner approved improving the existing implementation through a gap audit, corrections and confirmed missing features. **Keep the five implemented routes and start Phase 3 with Level 1's enemy encounter.** The immediate priorities are fair hiding recognition, attacks that respect cover, bounded searching and a complete live escape walkthrough.

## Governing design

The [approved implementation specification](Phase2-Implementation-Spec.md) governs later decisions over the original papers. Retain Room 101 as the shared fresh-run start; ground-only Easy; cumulative access through second floor, third floor, parking and gym; transparent solid scope/task barriers; the approved puzzle evidence and answers; and the powered underground Nightmare exit. Nightmare's 60-second clock covers the gym puzzle, followed by a return under pursuit.

Preserve the existing building, room dimensions, furniture, stairs, slabs, collision and navigation assets. Reuse the current 3D objects, motion, doors, HUD, inventory and clue journal. Do not run a building builder or regenerate a level to perform enemy work. Existing local work is uncommitted and includes unrelated font and graphics edits; preserve it.

Sources reviewed: the owner's `Storyline.docx` and `GAME_DEV_FINAL_FLOW_NO_WAY_OUT.pdf`, the approved specification, runtime/authoring code, saved scenes and the latest shared-animation check records. The storyline's upstairs awakening, educational illustrations and final main-entrance escape are earlier proposals; they do not replace subsequent approved route decisions.

## Saved level content

| Level | Approved scope | Main tasks | 3D pickups | Temporary cannibals | Saved hiding interactions |
| --- | --- | --- | --- | --- | --- |
| 1 Easy | Ground | 6 | 31 | 2 | 1 |
| 2 Medium | Ground and second | 8 | 68 | 3 | 8 |
| 3 Hard | Ground, second and third | 10 | 89 | 4 | 10 |
| 4 Extreme | Ground, second, third and parking | 12 | 97 | 5 | 11 |
| 5 Nightmare | All areas including gym | 14 | 103 | 6 | 12 |

The current scenes contain 388 pickups with nonempty IDs, unique within each scene, and mesh geometry under every pickup. Each route controller references all its saved pickups and expected patrols. Hard currently uses a 1.15 enemy speed multiplier and Nightmare 1.18; the other levels use 1. These are existing prototype settings pending balancing.

## Requirement status

Implemented means present in code/saved content with applicable existing automated evidence. Partial means a usable prototype exists with identified remaining work. Missing distinguishes absent functionality from later optional proposals. Needs improvement identifies a correctness or playtesting priority.

| Requirement | Status | Existing coverage and next action |
| --- | --- | --- |
| Room 101 opening and movement | Implemented | Contextual E release, walking, stale upstairs-save recovery and modal movement guards are covered by existing checks. Preserve them. |
| Five objective chains and physical escapes | Implemented | Six/eight/ten/twelve/fourteen tasks, durable early discoveries, exit prerequisites and profile unlocks are present. Walk every route with normal input. |
| Locked floors and alternate approaches | Implemented | Scope/task panels, floor-access state and bypass recovery are present. Recheck enemy paths against the same restrictions. |
| Named 3D keys, clues, tools and supplies | Implemented | Saved pickups have geometry; current scripts include improved targeting, visibility checks and selection feedback. No replacement asset generation is required for these types. |
| Door, vault, keypad and obstruction interactions | Implemented | Hinged doors/vaults, physical keypad-button motion, Hard's deployed tools, Extreme's boards and Nightmare's paired tool obstructions are present. Preserve saves and reusable tools. |
| Pickup and interaction motion | Implemented | Existing all-level motion/save checks cover collection, release, held tools, supplies, hiding presentation and relevant tool actions. Final visual polish remains. |
| Readable collected clues | Implemented | Paginated J journal retains clues and puzzle evidence. It already provides the foundation for later safety content. |
| Every-room exploration purpose | Implemented | Authored required finds plus optional coins/supplies/hiding cover accessible rooms. Review optional-room reward variety during playtests. |
| Enemy sight, footsteps, sprint hearing and chasing | Partial | `LevelOnePatrol` supplies these basics. Hearing currently reacts to nearby running rather than a general world-noise system. Add explicit investigation/search/return behavior incrementally. |
| Fair hiding recognition and attacks | Needs improvement | Recent sight can count as witnessing hiding; remembered hiding can bypass a fresh sight test for damage. Address the findings below before extending the enemy system. |
| Search and return without camping | Partial | Chasing follows the last known point and has a basic five-second expiry. Witnessed hiding suppresses that expiry while the player stays hidden. Verify recoverable encounter behavior. |
| Enemy capture and retry | Partial | Health damage, capture UI and fresh replay exist. Final attack/hit/capture presentation and retry tuning remain. |
| Final character assets and animation | Partial | Existing 3D humanoids have procedural gait. Owner character references/assets, final rigs and production animation remain future art work. |
| Nightmare power and alarm response | Partial | Power, 60-second puzzle, pre-power checkpoint, timeout recovery and post-puzzle pursuit are present. The power-on buzzer is not yet connected to an all-enemy investigation event. |
| Health, battery and resource balance | Partial | Healing and battery consumption work. Current numerical values and supply placement need playtesting with the finished enemies. |
| Coin rewards | Partial | Persistent coin balance and duplicate-claim protection exist. A purchasing flow and upgrade effects are missing. |
| Store and stamina upgrades | Missing later-phase functionality | No gameplay shop or stamina resource was found in current game scripts. Sprint uses fixed speed. Keep this under the progression/polish phase; prices and caps still need a concrete design. |
| Campus safety and first aid teaching | Partial | Existing notes mainly direct routes and puzzles; medical supplies currently teach their game controls. Review educational content within existing notes before adding new systems. |
| Separate educational quizzes and scoring | Missing optional proposal | Storyline illustrations propose these; a quiz/scoring system is absent. Present a concrete proposal before adding missions or completion requirements. |
| Full manual runs, audio and performance | Needs improvement | Scripted route/component checks exist. Complete mouse/keyboard runs, listening, readability in dark gameplay, pacing and target-machine performance remain. |

## Priority enemy findings

### Hiding recognition and attacks

[LevelOnePatrol.cs](../Assets/Game/Scripts/Player/LevelOnePatrol.cs), around lines 97-118, sets `sawPlayerHide` when a hiding player was seen within the last 0.7 seconds. This does not independently confirm visibility at the hiding transition. The same flag directs pursuit to the hidden player's current position and permits a nearby attack even when the current visibility result is false. A wall or closed closet can therefore fail to protect a nearby player under that remembered state. These are code-level findings; reproduce the scenarios in Play Mode before recording a runtime fix.

Require an observed hiding transition and an unobstructed attack path. Remember the witnessed location rather than continuously obtaining an unseen player's position. Preserve the intended danger when an enemy actually sees the player hide. Add encounter checks for entry behind a wall, witnessed entry, cover blocking damage and safe exit.

### Search recovery

The same script expires an ordinary chase after five seconds without sight, but excludes witnessed hiding from that expiry. An enemy can retain pursuit while the player remains hidden. Implement a bounded search and return behavior, with a fair opportunity to leave cover and no permanent occupation of a mandatory objective. Keep Level 1's real two-patrol departure and safe-exit completion conditions.

### Hearing and Nightmare alarm

[LevelOnePatrol.cs](../Assets/Game/Scripts/Player/LevelOnePatrol.cs) currently hears nearby fast movement in its patrol branch. Build a clear investigation response before expanding environmental noise reactions.

[LevelFiveRoute.cs](../Assets/Game/Scripts/Player/LevelFiveRoute.cs), around lines 100-130, starts power/countdown and later alerts every patrol after the puzzle is solved. [NightmarePresentation.cs](../Assets/Game/Scripts/Player/NightmarePresentation.cs) plays the countdown buzzer, but no power-on all-enemy noise event is connected. During the Level 5 integration milestone, connect that alarm to investigation as the paper describes and retain the approved post-puzzle pursuit. Preserve checkpoint restoration, paused time and the stopped return-trip clock.

## Level 1 implementation order

1. Preserve the six tasks, Room 101 start, ground-floor restrictions, seven quest pickups, code `4816`, existing doors and save keys. Back up the current changed files before implementation.
2. Reproduce and correct the hiding/attack cases, then implement bounded investigate, chase, search and return behavior using the existing two enemies. Keep current tuning as the baseline until playtest findings support changes.
3. Verify that walls and closed doors block sight/attacks; hiding behind cover can succeed; witnessed entry remains dangerous; enemies cannot permanently camp required items; and both actual patrols must clear the tutorial encounter before completion.
4. Check navigation, footsteps, damage, healing, pickup targeting, journal/keypad use, pause, save/Continue, capture/replay and the actual physical exit through the normal menu flow.
5. Complete a live mouse/keyboard walkthrough of all six tasks and review difficulty before declaring Level 1's enemy milestone complete.
6. Apply the reviewed behavior to Levels 2, 3, 4 and 5 in order, respecting each route's scope, enemy count, tools and encounters. Regress all five routes whenever shared enemy code changes. Preserve existing component GUIDs and handle any added enemy save state compatibly, including Nightmare's checkpoint.

Safety-note wording, resource tuning, final art and shop/quiz proposals follow the relevant milestone. Do not add a mandatory quiz, combat system, new checkpoint or new objective dependency without the owner's approval of its concrete design.

## Verification and handoff

This audit statically inspected the five saved scenes and compared 163 runtime/source-meta, route-editor, scene/meta and navigation files with `Phase2UnityVerify`; every compared file matched. Existing shared-animation evidence records passing all five route regressions, motion/save checks and Easy's movement/targeting checks. Those records remain prior automated evidence, not a newly run Unity session or a manual playthrough.

Raw current-scene counts and hashes are saved in [the static audit](Media/GameplayAudit/2026-12-09-static-checks.json). Existing runtime evidence is linked in [Shared-Animation-Progress.md](Shared-Animation-Progress.md). This pass changes documentation only; its enemy findings are queued work, not implemented fixes.

Next work: the Level 1 hiding/attack reproduction and bounded enemy-search milestone above. Keep this distinction when reporting Phase 2 route completion and Phase 3 enemy completion.

## Update 2026-12-10

Fixed in `LevelOnePatrol`: cannibals standing on a waypoint instead of patrolling (all levels); barrier-blocked patrols now pace nearby; hiding counts as witnessed only when the patrol could see it; hidden players are no longer tracked live; searches and noise investigations end on their own. Added `CannibalVoice` with placeholder English/Tagalog lines (Resources/Cannibal) and subtitles. Checked in the Editor with scripted tests; a manual Level 1 walkthrough and a listening pass are still pending.

Added `GameOverScreen`: when caught, the cannibal that landed the last hit looms over a floor-level view with a scream, then Try Again and Main Menu.

Gym power now raises an alarm that sends every cannibal toward the noise (`HearAlarm`), and alarms override the 16 m patrol leash indoors. Cannibal pathfinding is blocked on the exposed registrar curved stair to stop them being snapped back indoors. `StairNavigation` adds the missing walkable turn on the Admission stair, so cannibals use it between the ground and second floors. Open issue: in Level 5 the lower cannibals still stop on the second floor under the gym, because they have no walkable route from there to the third floor; only the two upper ones reach the gym.

## Update 2026-12-11

Fixed the Level 5 open issue above: the janitorial stair had no walkable ground at its foot, so cannibals could not climb from the second to the third floor. `StairNavigation` now links it once the third-floor barrier is gone (also affects Levels 3 and 4). In an Editor test with everything unlocked, all six Level 5 cannibals reached the gym after the alarm, the slowest in 27 game seconds. A manual walkthrough is still pending.
