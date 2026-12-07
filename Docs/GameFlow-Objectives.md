# Game flow and objective plan

Source: `GAME_DEV_FINAL_FLOW_NO_WAY_OUT.pdf` supplied by the project owner on 2026-12-07. This document maps that flow to development phases. It changes no building geometry or scene objects.

## Approved decisions

- The Nightmare exit keypad is in the underground parking. The gym switch powers that keypad.
- The 60-second buzzer times the final gym scroll puzzle. The trip back to the underground exit is an enemy pursuit sequence after the puzzle, without the 60-second puzzle clock.
- Coins and purchased speed/stamina upgrades persist between attempts. Upgrades have small caps so the five difficulty levels remain distinct. Exact prices and caps are still to be chosen.
- Player and cannibal characters are 3D. The project owner will provide character images as visual references.
- Approved core gameplay inventory: 14 types—key, clue scroll/note, keypad, vault, coin, flashlight, battery, bandage, emergency kit, medicine, rope, grappling hook, crowbar, and bolt cutters. Health supply variants are bandage, emergency kit, and medicine. Use existing cabinets and tables as hiding spots rather than creating new collectible props.
- Campaign flow follows the owner's Left 4 Dead comparison: the player wakes confused in a second-floor classroom once at the start of a campaign run, with no tied-up opening or wake-up animation, then continues through connected stages without restarting the opening. Easy-to-Nightmare remain sequentially unlocked difficulty variants/replays, not separate wake-up scenes.
- Preserve the existing building structure. Area access, objectives, interactables, and temporary hazards should use the existing scene. Any proposed structural change needs separate approval.

## Development phases

| Phase | Gameplay work | Finish condition |
| --- | --- | --- |
| 1. Foundation | Existing building, movement, collision, atmosphere, menu, and repository. | Accepted foundation remains playable. |
| 2. Interactions | Classroom wake-up; interaction prompt; supplies, keys, scrolls, four-digit keypads, code-only vaults, doors, hiding places, health items, and objective display. | One short escape loop can be completed without an enemy. |
| 3. Enemies | 3D cannibals; patrol, hearing, sight, chase, search, capture, hiding response, and retry. Difficulty data supports the PDF's enemy counts and speed changes. | Enemy behavior works across a complete escape loop. |
| 4. CCTV | Existing planned CCTV stations and selected camera feeds. | The player can use configured feeds without disrupting the escape loop. The PDF does not specify CCTV objectives. |
| 5. Campaign routes and difficulty | Implement continuous stage progression with the five difficulty variants below, area access, required tools, puzzles, and escape endings. | A campaign run continues through its stages from the single classroom wake-up to its ending. |
| 6. Progression and polish | Coins, persistent capped upgrades, first aid and health, audio, settings, balancing, save data, and Windows build. | All five routes are playable and progression survives a restart. |

## Difficulty routes from the supplied flow

The routes describe gameplay gates. They do not authorize edits to floor slabs, walls, stairs, or other building structure. All codes are four digits.

### Easy

Accessible: first and second floors. Third floor and underground parking remain blocked. Starting from the campaign wake-up, search for supplies, notice and avoid two cannibals, learn to use a nearby cabinet or table as a hiding place, then find keys and the required exit-code scroll before using the coded exit.

### Medium

Accessible: first and second floors. In this difficulty variant, search for supplies, avoid three cannibals, use hiding places, find keys and the vault-code scroll, open the vault, obtain its next scroll, solve the exit clue, and use the correct coded exit.

### Hard

Accessible: first through third floors; underground remains blocked. In this difficulty variant, face four faster cannibals. Search for supplies, use hiding places, collect clues and keys, open a first-floor vault, take rope and grappling hook, return to the second floor, use them at the route to the third floor, obtain the next scroll, and reach the coded exit. The PDF describes shaky/broken stairs; representing that challenge must preserve the existing stair structure unless a separate structural change is approved.

### Extreme

Accessible: first through third floors and underground parking; gym remains blocked. In this difficulty variant, face five cannibals. Search for supplies, hide as needed, find the initial scroll, open a second-floor vault for the crowbar, use it on a planked third-floor room to obtain the next scroll, return underground, remove exit planks with the crowbar, and enter the exit code.

### Nightmare

Accessible: all areas, including the gym and underground parking. In this difficulty variant, face five to six faster cannibals; a broken bell intermittently masks their footsteps. Search for supplies, hide as needed, find the first scroll, open the second-floor vault for the crowbar and bolt cutters, open the planked third-floor room, turn off its bell switch, and collect the next scroll. Remove the gym's planks and chains, turn on gym power, solve the final scroll during the 60-second buzzer, then return under pursuit to the powered underground exit keypad and enter the code.

## Shared items and rules

- Keys open non-keypad doors. Vaults open only with codes and may contain keys, clues, coins, or required tools.
- Scrolls provide code puzzles or survival clues. Their wording, answers, and placement need to be authored for each route; examples in the PDF are not final puzzle content.
- Flashlights illuminate dark areas. First aid kits restore health when the health system exists. Cabinets and spaces under tables are designated hiding interactions.
- Rope and grappling hook serve the Hard route. Crowbar removes nailed planks in Extreme and Nightmare. Bolt cutters remove heavy chains in Nightmare.
- The main menu needs difficulty selection and a store alongside its existing settings. The PDF also mentions vibration settings; platform support and control behavior need a design decision before implementation.
- The objective list should reflect the active route and advance as actions are completed. Exact display style and whether previous goals remain visible need a design decision.

## Decisions still needed before implementation

- Exact classroom, exit doors, vaults, scrolls, item placement, and four-digit puzzle solutions for each route. The starting floor and classroom wake-up are approved; the specific classroom is not yet selected.
- Whether difficulty routes are selectable immediately or unlock in sequence; whether upgrades are shared across difficulties; exact coin rewards, prices, and upgrade caps.
- How the Hard stair challenge is shown using the existing stair structure.
- Whether the PDF's twelve-footstep hiding clue is flavor text or a required rule, and the exact enemy patrol timing.
- Health/damage values, first aid behavior, enemy respawn and retry rules, and checkpoint policy.
- CCTV station rooms and whether CCTV participates in any objective chain; the PDF does not specify this.
- A final answer for any Gym wording that describes it as the last exit: the approved playable exit is underground.

Do not infer the pending values from the PDF's examples. Ask the project owner before fixing them in gameplay content.
