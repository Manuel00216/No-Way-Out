# Storyline implementation plan

Status: **draft, 2026-12-11. Waiting for approval.** Sources: the team's `Storyline (1).docx` and our discussion.

## The story

An ordinary day at STI College, until a mysterious outbreak turns some people into cannibals. You wake in Room 101 on the ground floor and remember nothing. Your friend, Ferdinand Fuentebella (Ferdie, a boy), is not affected and is hiding somewhere in the building. You find supplies and keys, avoid the cannibals, reach your friend in the gym, and drive out together through the basement.

| Level | Title | Your friend |
| --- | --- | --- |
| 1 | The Awakening | You find their ID: they are here |
| 2 | The Hunt | A security camera shows them alive |
| 3 | The Search | Their note: hiding, with no food |
| 4 | The Descent | Their map shows the basement way out |
| 5 | The Last Escape | You free them in the gym and escape by car |

Assumed: the five current routes stay and the story is added to them. The document's "second floor down to the entrance" flow is not used.

## Already built (on this computer, not committed)

- Each cannibal patrols the halls of its own floor.
- Harmless cannibals seen or heard on locked floors.
- Four black story pages before a new Level 1.

## Rules for every phase

- Finish, test and play one phase before the next.
- Free assets only. All new text in English and Tagalog (`Resources/Tagalog.txt`).
- No tied-up or attack animation.
- Do not re-run the level installers without checking: they can overwrite later scene edits.
- Test with the five play checks, then screenshots, then a hand play. Saves are backed up and restored.

## Phase 0: Save the current work

1. Run the five play checks.
2. Commit, leaving out `ProjectSettings/QualitySettings.asset`.
3. Push to GitHub, and Ferdie pulls.

**Done when** both computers have the same version.

## Phase 1: Perimeter fence and big gate

**Status 2026-12-11: built** (`Scripts/Player/StreetScenery.cs`). Escape tests and all five level checks passed.

Audit, 2026-12-11: the player can walk out of the building to the street and all sides, up to the edge of the map, even with every lock closed. Tested in Level 1 and Level 5.

| Part | Position (x = east, z = north) | Length |
| --- | --- | --- |
| Front fence, on the sidewalk | z = -12.6, from x = -4 to 40.5, except the gate | 37.5 m |
| Big double gate, in line with the basement ramp | z = -12.6, from x = 1.2 to 8.2 | 7 m |
| East fence | x = 40.5, from z = -12.6 to 49.6 | 62 m |
| Back fence | z = 49.6, from x = -4 to 40.5 | 44.5 m |
| West fence, behind the shop row | x = -4, from z = -12.6 to 49.6 | 62 m |

Tested with temporary blocks on this line: no way out, and the courtyard, ramp and basement stay reachable.

1. Build a 3 m barred fence and a 3.6 m gate, with solid collision and no gaps, in all five levels.
2. Chain the gate and show "The gate is chained" when the player is near.
3. Keep the gate closed until the Level 5 ending.
4. Run the five play checks and walk the whole fence by hand.

**Done when** the player cannot leave the fence in any level.

## Phase 1B: Highway and streets outside the gate

**Status 2026-12-11: built** (`Scripts/Player/StreetScenery.cs`). Escape tests and all five level checks passed. Still open: smoke and better flames, wind and siren sounds, film-style colour for the videos, and a morning version for the ending.

Scenery only: the player stays inside the fence. Seen through the gate, from the upper floors, and in the opening and ending videos. Mood reference: a hazy small-town main street, redone as a Philippine town. No names, logos or assets from other games.

| Area, going south from the gate | Contents |
| --- | --- |
| Near sidewalk (z = -13 to -15.5) | Street lamps, yellow and black curb |
| Highway (z = -15.5 to -31) | Two lanes each way, planted island, crosswalk at the gate, wet asphalt, abandoned cars and a jeepney, barriers, litter |
| Far sidewalk (z = -31 to -35) | Utility poles with transformers and drooping wires, trees, waiting shed |
| Town (z = -36 to -64) | Shops (sari-sari store, panaderia, carinderia, pharmacy), houses with pitched roofs, coconut palms |
| Side streets (x = -22 and x = 46) | Lead away into the haze |
| Distance | Tree-covered hills, haze and cloudy sky |
| Decoration | Foundation Week banner and banderitas across the road |

**Horror atmosphere (approved direction):** night under a full moon, thick blue-green fog, only a few lamps working, a burning car, an ambulance with a red beacon, blood trails, bare trees, a torn banner, a chained gate with a `QUARANTINE / HUWAG LUMABAS` notice, red writing on walls (`TULONG!`), cannibals standing in the road and two at the gate bars. Film-style colour, glow, dark edges and grain. Used in gameplay and in both videos; the ending may turn to dawn in its last seconds.

1. Build it from simple shapes in all five levels, with no collision outside the fence.
2. Combine the pieces so the frame rate does not drop, and compare before and after.
3. Build the horror night lighting, with flickering lamps and fire, and check the player can still see inside the fence.
4. Optionally replace cars, trees and houses with free CC0 models, recorded in `AssetCredits.md`.

**Done when** no empty ground or map edge is visible from anywhere the player or the video camera can stand.

## Phase 2: Free start (no tied hands)

**Status 2026-12-11: built.** All levels start untied. A new Level 1 run from the menu has a 5.5-second wake-up (`Scripts/UI/WakeUpOpening.cs`: eyes opening, blur, sitting up, a thought, footsteps and a growl outside, skippable). Levels 2-5 show one opening line. All five level checks passed.

1. Remove the "Press E to free your hands" step in all levels.
2. Update the checklist, messages and journal.
3. Make old saves load without errors.
4. Update the five play checks.

**Done when** every level starts able to walk and all checks pass.

## Phase 3: Wake up on the ground floor (Level 1)

Decided 2026-12-11: you wake in Room 101, where Level 1 already starts. No route change. This replaces the team document's second-floor classroom.

## Phase 4: Opening video

**Status 2026-12-11: built** (`Scripts/UI/OpeningVideo.cs`). Eleven narrated shots, about 51 seconds in English and 54 in Tagalog, skippable: street, courtyard, hallway, computer lab, second floor, third floor, gym, underground parking, corridor cannibal, chained gate with the title, black into the wake-up. It replaced the story pages. The plan below was the first draft. Upgraded the same day (`Scripts/UI/OpeningVideo.Look.cs`): a sunny Foundation Week morning with students and Ferdie, students fleeing as the lights fail, cannibal scares, time stamps and more sound. Checked that no one walks through walls, props or each other.

Made live in Unity from the real building, about 30 seconds, skippable. It replaces the black story pages and keeps their words as captions.

| Shot | We see | Caption |
| --- | --- | --- |
| 1 | The front and street, moving closer | STI College. An ordinary school day. |
| 2 | The courtyard | |
| 3 | A hallway as the lights flicker | A mysterious outbreak spread |
| 4 | An empty, messy classroom | |
| 5 | A cannibal crossing the end of a hall | Some people turned into cannibals |
| 6 | Black, then your eyes open in the classroom | You remember nothing |

1. Take still pictures of each shot and agree them.
2. Add camera movement, fades and captions.
3. Add sound (existing growls and music).
4. Add scattered bags and papers only where the camera looks.

**Done when** New Game plays it, skip works, and Level 1 starts normally afterwards.

## Phase 5: Your friend's trail (Levels 1-4)

1. Name your friend and give them a small star as their signature.
2. Level 1: the ID. Level 2: the camera sighting. Level 3: the note. Level 4: the map.
3. Keep each note to two to four lines, and add it to the journal.

**Done when** a player can say why they are going to the next level.

## Phase 6: Rescue in the gym (Level 5)

1. Solving the gym exam opens the room where your friend is barricaded.
2. Your friend follows by voice only ("I'm right behind you!").
3. Record the voice lines ourselves, with captions.
4. Put the car key in the Finance vault with the tools.

**Done when** the rescue and the run to the basement work with the pursuit.

## Phase 7: Car ending video

**Status 2026-12-11: built** (`Scripts/UI/CarEnding.cs`, `CarEnding.Car.cs`, `CarEnding.Look.cs`). 48 seconds timed to the music, with Ferdie's and the player's voice lines (the recordings stay off GitHub, captions always show). Skippable, and replayable from the menu with Watch Ending. Still open: check for clipping where the car passes the ramp pillar and a cannibal meets the hood.

1. You reach the car and your friend says "Get in!"
2. The engine fails once, then starts.
3. The car drives up the ramp, across the courtyard and breaks through the big gate.
4. Looking back: cannibals chase, the gym sparks and the school goes dark.
5. The car drives toward the sunrise, then the final text.

**Done when** it plays after Level 5, can be skipped and unlocks the finish screen.

## Phase 8: Safety lessons and quiz

**Status 2026-12-12: built** (`Scripts/Player/SafetyLessons.cs`, `Scripts/UI/SafetyQuizScreen.cs`, `SafetyQuizScreen.Look.cs`). A green leaflet beside Guidance's note in each level, a Lessons tab in the journal (J, then Tab), and three questions with four choices after each escape. 5 coins for each question the first time it is answered right; the total shows on the main menu. The quiz can be skipped. Still open: ask the teacher to check the safety wording.

1. Add safety documents: emergency preparedness, campus safety, first aid, decisions.
2. Add a "Lessons" page to the journal.
3. After each level, ask two or three questions. Correct answers give coins.

**Done when** every level has documents and a quiz in both languages.

## Phase 9: Extras

**Status 2026-12-12: built** (`Scripts/Player/StoryPages.cs`, `Scripts/UI/CureCard.cs`; edits in the journal, finish screen, level select and pickups). Titles: The Awakening, The Hunt, The Search, The Descent, The Last Escape. One torn nurse's page lies in each clinic beside the coin; the journal has a third part, Story Pages (J, then Tab). With all five, a "We're coming back for them." card follows the car film (Space, Enter or click skips it; Esc only pauses). All text is in `Docs/Story-Pages.md`, in English and Tagalog, for the teacher to read. Still open: a new player has not yet tried to find every page unaided.

1. Level titles in the menu and finish screens.
2. One hidden story page per level.
3. With all five pages, the ending shows the cure: "We're coming back for them."

## Phase 10: Final check

1. Two or three new players play all five levels without help.
2. Fix what confuses them.
3. Build the game and test it outside Unity.

## Still to confirm

1. Whether Ferdinand is happy to appear as a character (their name is already in the menu credits).
2. Whether the school allows its name in a game shared outside the class.
