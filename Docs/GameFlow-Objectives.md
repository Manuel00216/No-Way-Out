# Game flow and objective plan

Source: `GAME_DEV_FINAL_FLOW_NO_WAY_OUT.pdf` supplied by the project owner on 2026-12-07. This document maps that flow to development phases. It changes no building geometry or scene objects.

Approved implementation details are now in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). The owner approved the complete five-level plan, task counts, puzzle answers, and recommendations on 2026-12-08, then directed implementation level by level. Finish and verify Level 1 before proceeding to Level 2. The specification takes precedence over earlier prototype plans.

## Approved decisions

- The Nightmare exit keypad is in the underground parking. The gym switch powers that keypad.
- The 60-second buzzer times the final gym scroll puzzle. The trip back to the underground exit is an enemy pursuit sequence after the puzzle, without the 60-second puzzle clock.
- Coins and purchased speed/stamina upgrades persist between attempts. Upgrades have small caps so the five difficulty levels remain distinct. Exact prices and caps are still to be chosen.
- Player and cannibal characters are 3D. The project owner will provide character images as visual references.
- Approved core gameplay inventory: 14 types—key, clue scroll/note, keypad, vault, coin, flashlight, battery, bandage, emergency kit, medicine, rope, grappling hook, crowbar, and bolt cutters. Health supply variants are bandage, emergency kit, and medicine. Use existing cabinets and tables as hiding spots rather than creating new collectible props.
- On 2026-12-08 the owner approved first-floor Room 101 as the shared locked starting room for Easy, Medium, Hard, Extreme, and Nightmare, replacing the earlier Room 203 start. Each fresh run has one opening, followed by continuous movement through its route.
- The owner subsequently approved cumulative level access. Easy uses the ground floor only. Medium adds the second floor. Hard adds the third floor. Extreme adds underground parking. Nightmare adds the gym and whole-building objectives. This replaces the PDF's original Easy area limit.
- Completing a level unlocks the next level. Within a run, tasks earn access keys or tools for permitted areas. All alternate entrances and stairs obey the same access state. Required items remain reachable before their gates open.
- In all five levels, restricted approaches use transparent glass-like panels with solid collision and readable text naming the level or task required. Include barrier placement and bypass checks in every level milestone. Profile unlocks never override the currently selected level's area limits. Clear the panel, lock text and blocking collider together when the current run earns access.
- Items are distributed across the accessible rooms and floors for each level. Every accessible room has a gameplay purpose. Approved room coverage is recorded in `Docs/Level-Room-Item-Plan.md`, with exact required placements in the implementation specification.
- Required objective chains revisit different unlocked floors within the current level's area limits. Each return has a clue, tool use, or objective purpose. Level 1 stays on the ground floor. Level 2 uses ground and second floors. Level 3 adds the third floor. Level 4 adds underground parking. Level 5 adds the gym. Access keys are always obtainable before their gates.
- Every mandatory room has an authored entry requirement, a lead to its key or code, a reward, and a later use for that reward. Distinct tasks combine clue interpretation, named room keys, tools, hiding, switches, and timed escape. Hard puts Dean's Office key in third-floor Room 301 and second-floor access in Admission, ensuring the office's key is reachable before that office is needed.
- Phase 2 uses 6, 8, 10, 12, and 14 main tasks for Easy through Nightmare. Codes and evidence are approved initial content. Check pacing and difficulty in playtesting before proposing revisions.
- Nightmare restores a checkpoint from immediately before gym power on timer failure. Quest discoveries are retained consistently, while power, timer, puzzle success, and pursuit restore to the checkpoint state. Persistent rewards cannot be duplicated.
- Preserve the existing building structure. Area access, objectives, interactables, and temporary hazards should use the existing scene. Any proposed structural change needs separate approval.

## Development phases

| Phase | Gameplay work | Finish condition |
| --- | --- | --- |
| 1. Foundation | Existing building, movement, collision, atmosphere, menu, and repository. | Accepted foundation remains playable. |
| 2. Level routes and interactions | Room 101 restraint escape; level definitions; named 3D pickups; keys, clues, vaults, doors, hiding, tools, obstacles, access gates, journal, objectives, exits, recovery, and Nightmare timer. Implement Easy through Nightmare sequentially from the approved specification. | Each route passes its applicable checks in order. Enemy-free development checks and enemy-dependent completion are reported separately. |
| 3. Enemies | 3D cannibals; patrol, hearing, sight, chase, search, capture, hiding response, and retry. Difficulty data supports the PDF's enemy counts and speed changes. | Enemy behavior works across a complete escape loop. |
| 4. CCTV | Existing planned CCTV stations and selected camera feeds. | The player can use configured feeds without disrupting the escape loop. The PDF does not specify CCTV objectives. |
| 5. Integrated route balancing | Refine the five routes implemented in Phase 2 with the Phase 3 enemies and Phase 4 CCTV. Check travel, hiding, puzzles, tools, difficulty and endings across complete runs. | All five integrated levels pass live walkthroughs within their permitted areas and have reviewed pacing. |
| 6. Progression and polish | Coins, persistent capped upgrades, first aid and health, audio, settings, balancing, save data, and Windows build. | All five routes are playable and progression survives a restart. |

## Difficulty routes from the supplied flow

The routes describe gameplay gates. They do not authorize edits to floor slabs, walls, stairs, or other building structure. All codes are four digits.

### Easy

Accessible: ground floor only. Escape Room 101, complete tasks across ground-floor rooms while avoiding two cannibals, learn closet hiding, find room keys and the exit puzzle scroll, then reach the ground-floor coded exit. All second-floor, third-floor, gym, and underground approaches remain gated. Easy does not require a vault.

### Medium

Accessible: ground and second floors. Complete ground-floor tasks to earn the second-floor access key, avoid three cannibals, use hiding places, find room keys and the vault-code scroll, open the vault, obtain its next scroll, solve the exit clue, and use the correct coded exit. Clues and supplies are distributed across both floors.

### Hard

Accessible: first through third floors; underground remains blocked. In this difficulty variant, face four faster cannibals. Search for supplies, use hiding places, collect clues and keys, open a first-floor vault, take rope and grappling hook, return to the second floor, use them at the route to the third floor, obtain the next scroll, and reach the coded exit. The PDF describes shaky/broken stairs; representing that challenge must preserve the existing stair structure unless a separate structural change is approved.

### Extreme

Accessible: first through third floors and underground parking; gym remains blocked. In this difficulty variant, face five cannibals. Search for supplies, hide as needed, find the initial scroll, open a second-floor vault for the crowbar, use it on a planked third-floor room to obtain the next scroll, return underground, remove exit planks with the crowbar, and enter the exit code.

### Nightmare

Accessible: all areas, including the gym and underground parking. In this difficulty variant, face five to six faster cannibals; a broken bell intermittently masks their footsteps. Search for supplies, hide as needed, find the first scroll, open the second-floor vault for the crowbar and bolt cutters, open the planked third-floor room, turn off its bell switch, and collect the next scroll. Remove the gym's planks and chains, turn on gym power, solve the final scroll during the 60-second buzzer, then return under pursuit to the powered underground exit keypad and enter the code.

## Shared items and rules

- Keys open non-keypad doors. Vaults open only with codes and may contain keys, clues, coins, or required tools.
- Scrolls provide code puzzles or survival clues. The approved implementation specification defines the route-specific questions, evidence and four-digit answers. Examples in the original PDF remain background references.
- Flashlights illuminate dark areas. First aid kits restore health when the health system exists. Cabinets and spaces under tables are designated hiding interactions.
- Rope and grappling hook serve the Hard route. Crowbar removes nailed planks in Extreme and Nightmare. Bolt cutters remove heavy chains in Nightmare.
- The main menu needs difficulty selection and a store alongside its existing settings. The PDF also mentions vibration settings; platform support and control behavior need a design decision before implementation.
- The objective list shows one current main objective and relevant smaller steps. Preserve collected notes in the journal, credit early discoveries, and advance from durable objective events.

## Decisions still needed before implementation

- Room assignments, keys, exits, vaults, evidence and puzzle answers are approved in the specification. Inspect exact prop positions and gate anchors against the existing scene during each level's implementation.
- Exact coin rewards, prices, and upgrade caps. Sequential level unlocks are approved.
- How the Hard stair challenge is shown using the existing stair structure.
- Exact enemy patrol timing and speeds. Hiding completion follows patrol departure and concealment state rather than an unimplemented fixed twelve-step counter.
- Final health, damage and supply balancing, enemy retry details, and additional checkpoint locations. Nightmare's pre-power checkpoint is approved.
- CCTV station rooms and whether CCTV participates in any objective chain; the PDF does not specify this.
- The gym powers the Nightmare exit. The final escape destination is approved as underground.

Do not infer the pending values from the PDF's examples. Ask the project owner before fixing them in gameplay content.
