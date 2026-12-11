# Level room and item plan

Date: 2026-12-08

Approved on 2026-12-08. This file records room coverage for the five-level plan. Read [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md) for the authoritative objective tables, exact required items, puzzle answers, recovery rules, and implementation order. Build and verify Level 1 first, then Levels 2-5 in sequence. Room assignments describe intended implementation, while actual completion is tracked in Phase2-Progress.md.

## Approved access rules

| Level | Playable areas | Exit |
| --- | --- | --- |
| 1 Easy | Ground floor | Admission stair gate, up to the second floor |
| 2 Medium | Ground and second floors | Janitorial stair gate, up to the third floor |
| 3 Hard | Ground, second, third floors | Basement stair gate, down to parking |
| 4 Extreme | Ground, second, third floors and underground parking | Underground exit |
| 5 Nightmare | Whole building, including the gym | Powered underground exit |

Every fresh run starts in Room 101. The player completes the previous level to unlock the next level. Within a run, tasks and tools open the areas permitted by that level. Every alternate stair, entrance, and shortcut must obey the same access state. An unlocking item must be obtainable from an already accessible area.

All five levels use transparent glass-like collision barriers at locked approaches, with readable text explaining the level or task requirement. The current run's area limits remain active even when the profile has unlocked later levels. Barrier appearance and access rules are specified in Phase2-Implementation-Spec.md, and each level's implementation must verify its own barriers and alternate routes.

Each accessible room receives a clue, supply, coin reward, hiding place, or objective. The main objective chain uses selected rooms, while other rooms support exploration and survival. Required objects have deliberate placements. Optional supplies and coins can vary among accessible, reachable locations in the appropriate rooms.

The owner specified that required objectives should alternate between rooms and floors within each level's scope. The next floor is entered only after its access objective is completed. Earlier clues remain in the journal, and players may collect reachable hints early. Returning to a room should provide a new clue, use a newly acquired tool, or advance an objective.

## Purpose and distinct room objectives

The owner requested meaningful, distinctive reasons for searching rooms and returning between floors. Each locked objective room must have a readable clue to its key or code, a reachable source for that requirement, and contents with a defined use in a later objective. Keys carry the destination room name. Puzzle clues identify the location or subject to investigate. The journal records both the discovery and the next lead.

The room tables below allocate coverage. Before a room is installed as a mandatory objective, its entry requirement, clue source, reward, and next use must be authored. Generic entries such as "room key" or "puzzle hint" are placement slots that still need those details. Supply rooms have a recovery role, hiding rooms support an escape or patrol encounter, and optional coin rewards support the upgrade economy. Each room must provide the role assigned to it.

The following task variations are approved. Exact puzzle content and answers are defined in Phase2-Implementation-Spec.md.

| Level | Distinct objective | Dependency and purpose |
| --- | --- | --- |
| 1 | Follow room-labelled keys and interpret a damaged exit note | Guidance's note points to Room 102's Administration key. Admission provides the clue that explains what Administration contains. Administration provides Registrar's key. Registrar holds the exit scroll, and Computer Lab 1 supplies the information needed to solve it. All sources are on the ground floor. |
| 2 | Combine clues from two floors | Room 205's vault scroll names evidence in ground-floor Computer Lab 1. The Library explains how to interpret that evidence. The answer opens Finance's vault and reveals the exit scroll. Each floor contributes different information. |
| 3 | Reopen a previously inaccessible office after acquiring tools | Admission supplies second-floor access. Administration's vault supplies rope and hook for third-floor access. Room 301 holds the labelled Dean's Office key. Dean's Office contains the exit record needed to interpret Room 304's scroll and Registrar's exit directions. |
| 4 | Revisit a visible obstruction after obtaining the correct tool | The first underground visit reveals the boarded exit and the vault scroll. Finance's vault provides the crowbar. Room 303's boarded room contains the exit scroll. Supporting clues on the ground and second floors solve it before the final underground return. |
| 5 | Change the environment through switches before the final escape | College Faculty's clue leads to the third-floor bell switch. Crowbar and cutters open the gym. The gym switch powers the underground keypad and starts the timed puzzle. The final return uses the powered exit under pursuit. |

For Hard, Dean's Office remains locked until its key is collected in Room 301. Its second-floor access key moves to Admission in this route so the player can reach the third-floor key. The Dean's Office key has a different stable item ID from the second-floor access key. Level 1 and Level 2 use different accessible sources for their Dean's Office requirements.

## Collectible items

| Level | Required finds | Optional finds |
| --- | --- | --- |
| 1 | Room 101 escape key, room keys, exit puzzle scroll | Flashlight, batteries, bandages, emergency kit, medicine, coins |
| 2 | Escape key, room keys, second-floor access key, vault puzzle scroll, vault contents with exit puzzle scroll | Same survival supplies and rewards |
| 3 | Escape key, room keys, second-floor access key, vault puzzle scroll, rope, grappling hook, third-floor exit puzzle scroll | Same survival supplies and rewards |
| 4 | Escape key, room keys, second-floor access key, underground access key, third-floor access key, vault puzzle scroll, crowbar, exit puzzle scroll | Same survival supplies and rewards |
| 5 | Escape key, room keys, second-floor access key, underground access key, third-floor access key, vault puzzle scroll, crowbar, bolt cutters, gym clue, final puzzle scroll | Same survival supplies and rewards |

Keys are variants of the approved key object. Scrolls use different text and stable IDs for each route. Use the approved four-digit answers and evidence from Phase2-Implementation-Spec.md. Give every key a defined destination. Optional room coverage uses supplies, rewards, or supporting leads whenever no additional lock is specified.

## Approved route reference

The complete 6/8/10/12/14 task tables are in [Phase2-Implementation-Spec.md](Phase2-Implementation-Spec.md). Required item placements in those tables take priority over general room-coverage entries below. All levels start in Room 101. Easy stays on the ground floor. Later routes revisit unlocked floors for specific keys, evidence, tools, and switches.

## Ground-floor room coverage

All rows are available in every level. "Access clue" means information leading to the area's unlock task. Optional rooms still contain a find or a usable hiding place.

| Existing room | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
| --- | --- | --- | --- | --- | --- |
| Room 101 | Escape key, flashlight, starting bandage | Same starting supplies | Same starting supplies | Same starting supplies | Same starting supplies |
| Room 102, front | Administration key | Access clue | Supplies, coins | Access clue | Access clue |
| Room 102, rear | Coins, hiding | Dean's Office key | Puzzle hint | Dean's Office key | Dean's Office key |
| Computer Lab 1 | Exit puzzle hint | Vault puzzle hint | Administration vault hint | Exit puzzle supporting hint | Vault puzzle hint |
| Computer Lab 2 | Batteries, coins | Batteries, coins | Batteries, coins | Batteries, coins | Bandage, batteries |
| Guidance Office | Directional note, hiding | Access clue, hiding | Access clue, hiding | Access clue, hiding | Access clue, hiding |
| Registrar | Exit puzzle scroll | Exit location clue | Exit location clue | Underground exit clue | Underground exit clue |
| Administration Office | Registrar room key | Supply cache | Vault with rope and hook | Stock Room key | Stock Room key |
| Admission Office | Administration clue | Ground-floor task clue | Second-floor access key | Ground-floor task clue | Ground-floor task clue |
| SHS Faculty | Batteries, coins | Access task clue | Batteries, coins | Bandage, story note | Bandage, story note |
| College Faculty | Story note, coins | Access task clue | Vault location clue | Batteries, coins | Bell clue |
| Dean's Office | Exit route hint, coins | Second-floor access key | Exit record, unlocked with Room 301's key | Second-floor access key | Second-floor access key |
| Clinic | Emergency kit, medicine | Emergency kit, medicine | Emergency kit, medicine | Emergency kit, medicine | Emergency kit, medicine |
| Stock Room | Bandage, batteries | Batteries, hiding | Rope-use clue, supplies | Underground access key | Underground access key |
| Kitchen | Bandage, coins | Bandage, coins | Bandage, coins | Bandage, coins | Bandage, coins |
| HRM mock hotel room | Introductory hiding closet, coins | Hiding, bandage | Hiding, bandage | Hiding, bandage | Hiding, bandage |
| Washing area and service alcove | Optional supplies, search clue | Optional supplies, hiding | Optional supplies, hiding | Optional supplies, hiding | Optional supplies, hiding |

## Second-floor room coverage

All these rooms are closed in Level 1. They become available after earning second-floor access in Levels 2-5.

| Existing room | Level 2 | Level 3 | Level 4 | Level 5 |
| --- | --- | --- | --- | --- |
| Room 201 | Introductory hiding closet | Hiding closet | Hiding closet | Hiding closet |
| Room 203 | Batteries, coins | Batteries, coins | Batteries, coins | Batteries, coins |
| Room 205 | Vault puzzle scroll | Supporting route note | Vault hint | Vault adjustment note |
| Room 206 | Bandage, coins | Bandage, coins | Bandage, coins | Bandage, coins |
| Room 208 | Exit-location hint, coins | Rope-and-hook route hint | Third-floor access key | Third-floor access key |
| Room 209 Physical Laboratory | Puzzle hint | Third-floor puzzle hint | Scroll-location clue | Bell-room clue |
| Computer Lab 2, second floor | Batteries, coins | Batteries, coins | Batteries, coins | Batteries, coins |
| High Sage Lab | Supporting route clue | Vault puzzle scroll | Supporting route clue | Supporting route clue |
| Children Theater Agency Lab | Hiding, coins | Hiding, bandage | Hiding, coins | Hiding, bandage |
| Library | Vault puzzle supporting hint | Room 304 key | Station order and exit-priority records | Route clue and final circuit-order note |
| Conference Room | Hiding, room clue | Hiding, room clue | Hiding, room clue | Hiding, room clue |
| Finance Office | Vault containing exit puzzle scroll | Vault-location clue, coins | Vault containing crowbar | Vault containing crowbar and bolt cutters |
| Student Affairs Office | Room key clue | Room 301 clue | Room 303 clue | Gym clue |
| Storage Room | Bandage, batteries | Hook-use hint, supplies | Crowbar-use hint, supplies | Tool-use hint, supplies |
| Janitorial | Hiding, batteries | Stair-access hint, batteries | Stair-access hint, batteries | Stair-access hint, batteries |
| ME, scene sign label | Optional supplies, coins | Optional supplies, coins | Optional supplies, coins | Optional supplies, coins |
| Fire CR | Bandage, hiding opportunity | Bandage, hiding opportunity | Bandage, hiding opportunity | Bandage, hiding opportunity |

## Third-floor room coverage

These rooms are closed in Levels 1-2. Every third-floor approach obeys the rope-and-hook requirement in Hard or the third-floor access key in Extreme and Nightmare.

| Existing room | Level 3 | Level 4 | Level 5 |
| --- | --- | --- | --- |
| Room 301 | Dean's Office key | Underground search directions | Supplies, coins |
| Room 302 | Hiding, batteries | Hiding, batteries | Hiding, batteries |
| Room 303 | Puzzle supporting hint | Boarded room containing exit puzzle scroll | Boarded bell-switch room containing gym clue |
| Room 304 | Exit puzzle scroll | Puzzle supporting hint | Final puzzle supporting hint |
| Room 305 | Coins, optional supplies | Coins, optional supplies | Final puzzle scroll |
| AVR 1 | Exit puzzle supporting hint | Underground return clue | Gym power clue |
| AVR 2 | Hiding, bandage | Hiding, bandage | Hiding, bandage |
| Male CR | Bandage, coins | Bandage, coins | Bandage, coins |
| Female CR | Bandage, coins | Bandage, coins | Bandage, coins |

## Underground and gym coverage

The underground scene is a parking area with existing ramp, stairs, covered spaces, walls, and supports. The entries below assign gameplay zones within those existing spaces.

| Existing area or proposed gameplay zone | Level 4 | Level 5 |
| --- | --- | --- |
| Parking entry, ramp and stair landing | First underground clue and exit landmark | First underground clue and exit landmark |
| Covered parking search spaces | Vault puzzle scroll | Vault puzzle scroll |
| Parking perimeter and pillar recesses | Optional batteries, coins, supply caches | Optional batteries, coins, supply caches |
| Underground exit area | Boarded exit, keypad | Powered exit keypad, pursuit destination |
| Gym approach and gate | Closed | Chains and boards require bolt cutters and crowbar |
| Gym interior | Closed | Power switch, final puzzle presentation, scoreboard buzzer, usable cover and supplies |

The gym stays closed in Levels 1-4. Underground stays closed in Levels 1-3. Every accessible parking search zone receives deliberate cover or an item placement. Mandatory clues never spawn behind their own access gates.

## 3D object work

- Pickups include keys with readable room tags, scrolls and notes, coins, flashlight, batteries, bandages, emergency kits, medicine, rope, grappling hook, crowbar, and bolt cutters.
- World interactions include keyed doors, four-digit keypads, code-only vaults, usable hiding closets and desks, removable wooden planks, cuttable chains, rope anchor points, the bell switch, gym power switch, scoreboard buzzer, and area barriers.
- The opening requires restraint props and a release interaction. The enemies require 3D character models, animation, navigation, perception, chase, and hiding responses.
- Cloth, props, switches, and barriers should be individual editable objects. The collectible's readable name, clue journal entry, objective, and world prop must agree.
- Puzzle answers and required key dependencies are approved in Phase2-Implementation-Spec.md. Optional supply quantities and enemy timing remain playtesting and balancing work. CCTV placement remains a separate phase.

## Current implementation gaps

This table records the approved room allocations, rather than a live implementation inventory. Read Phase2-Progress.md, Level2-Progress.md, Level3-Progress.md, Level4-Progress.md and Level5-Progress.md for installed features, verification and outstanding work. All five routes are implemented locally with automated checks passed; manual review and balancing remain pending. Implementation approval is recorded in Phase2-Implementation-Spec.md. Preserve the existing building and earlier routes while addressing walkthrough findings and later-phase work.
