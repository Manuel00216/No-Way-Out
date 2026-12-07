# Phase 0 decisions and roadmap

## Agreed game

NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED is a 3D first-person, single-player desktop survival horror game set in a fictional horror version of STI College Baliuag. The player cuts free, searches for tools and keys, avoids a cannibal, uses hiding places and CCTV, and escapes. The companion rescue is a later optional branch. Timed interactions belong to escape sequences; a whole-game timer is not agreed.

The original prototype assumed one main pursuer. The supplied final flow calls for two in Easy, three in Medium, four faster pursuers in Hard, five in Extreme, and five to six faster pursuers in Nightmare. Hiding is through designated furniture interactions. Two CCTV stations cover different areas: 4-6 cameras across ground floor/underground, and 10-12 across floors 2/3. Cameras are simulated game cameras. Only the selected feed needs full rendering; the eventual network does not require 18 simultaneous full-resolution renders.

Three computer labs were described: two on the ground floor and one upstairs. The user confirmed that the space labeled Room 103 on the printed plan is Computer Laboratory 2. The choice of labs for the two CCTV stations remains unconfirmed.

## Architecture

Use Unity URP, Input System, CharacterController, Cinemachine 3, and uGUI. Keep scene objects editable. One gameplay scene is enough for the first playable version. Avoid large frameworks or a backend for this offline game.

Future feature boundaries:

- Player motor and camera input.
- A raycast interactor and an interaction contract for pickups, doors, hiding and terminals.
- Inventory and objective state, with stable item IDs rather than scene-name comparisons.
- Enemy state machine: patrol, investigate, chase, search, return.
- Noise events and sight checks; walls must block detection.
- CCTV registry and station access groups; selected feed only, with tunable resolution/update rate.
- Difficulty configuration assets controlling enemy parameters, available areas and objective requirements.
- Session flow, pause, retry, endings and later checkpoint persistence.

Implement each feature when its phase begins. Phase 1 establishes the player, atmosphere, map blockout and repository.

## Phases and finish conditions

1. Foundation: Unity project, public repository, first-floor blockout, exterior massing, movement and horror visual baseline. Finish when the scene opens without compile errors, movement and collisions work, and source is pushed.
2. Interactions: restrained start, pickups, inventory keys, scrolls, four-digit codes, code-only vaults, locked doors, rope-release objective, designated hiding spots, and objective display. Finish with a complete small escape loop.
3. Enemy: patrol, sound investigation, chase, lost-target search, capture and retry. Finish with fair line-of-sight and hiding behavior.
4. CCTV: first station and two working feeds, then two stations with configured access and the planned camera inventory. Profile active-feed rendering before adding a grid view.
5. Difficulty routes and objectives: Easy through Nightmare item sequences, access gates, coded exits, tools, and the timed Nightmare gym puzzle. Preserve the existing building structure. Companion rescue remains a later optional branch.
6. Progression, sound, polish and release: coins, persistent capped speed/stamina upgrades, first aid and health, settings, saves/checkpoints if agreed, performance on the team's PCs, complete playthroughs and Windows build distribution.

The detailed route mapping and owner-approved decisions are in [Game flow and objective plan](GameFlow-Objectives.md). The final Nightmare exit is underground; the gym powers its keypad and hosts the 60-second scroll puzzle.

## Map interpretation

The supplied plan has a front/lower wing connected through a north-south corridor to an east-west cross corridor and a larger rear block. The blockout uses that orientation, with the street entrance at the south/front. It retains the registrar, clinic, faculty, administration, guidance, classrooms, admission, Computer Lab 1 and rear service rooms in their relative positions.

The ground-floor geometry now uses a trace of the supplied diagram. The green regions determine the hallway footprint, including the upper passage, left leg beside Admission, cross passage, stair access and the widening beside Lab 2. Door gaps follow the drawn opening positions rather than a common center position. The two separate rooms labeled 102 use distinct internal IDs. Absolute dimensions, door sizes, floor heights and unseen elevations still need measurements.

## Pending inputs

Detailed underground layout; final pickup objective chain; CCTV room choices; final team roles and deadline. The second- and third-floor plans have been supplied and are being translated into editable blockouts; their dimensions remain estimates until measured. These open items do not block implementation of the ground-floor foundation.

