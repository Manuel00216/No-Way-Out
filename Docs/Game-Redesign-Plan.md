# Game redesign plan

Approved by the project owner on 2026-12-11. It replaces the matching parts of `Phase2-Implementation-Spec.md` as each batch is built.

## Rule for stairs and keys

A stair you open stays open, and keys open the way to what is next. From Level 2 the Admission stair to the second floor is open from the start. The curved stair near Registrar needs the second-floor key, and the same key unlocks the room with the first upstairs clue (Level 2: Room 205, Level 3: High Sage Lab, Levels 4 and 5: Library).

## Level themes

| Level | Theme | Players learn | New twist | Puzzle |
| --- | --- | --- | --- | --- |
| 1 Easy | Orientation | Emergency safety | Hiding and walking quietly | Find four safety signs and put the emergency steps in order |
| 2 Medium | Computer Lab | Binary numbers | Security cameras show the cannibals | Turn the numbers on the lab screens into the code |
| 3 Hard | Kitchen Shift (HRM) | Measurements and fractions | A kitchen timer lures cannibals away | Resize a recipe to get the digits |
| 4 Extreme | Lost Tour (Tourism) | Map and compass reading | Blackout: the flashlight battery matters | Follow map directions to the right rooms in order |
| 5 Nightmare | Final Exam (Business Ad) | All of the above and simple accounts | A broken bell hides footsteps | One question from each level in the gym, in 60 seconds |

## Level flows (new objects in bold)

1. Free hands, Room 101 key, Guidance note, hide in the HRM closet, Administration and Registrar keys, **four safety signs**, put them in order, code at the Admission stair, climb up.
2. Leave Room 101, Dean's key, second-floor key, go up, hide in Room 201, unlock Room 205, **camera monitor**, **binary screens** in the Computer Labs, Finance vault, code at the janitorial stair.
3. Second-floor key from Admission, **recipe** in High Sage Lab, **measuring cups** in the kitchen, **kitchen timer** lure, Administration vault, rope and hook, Room 304 key, last recipe, code at the basement gate.
4. Floor keys, blackout, **map pieces**, **compass** directions to the parking container, vault and crowbar, Room 303, exit boards, code, up the ramp.
5. Keys, parking chest, **account book** vault code, crowbar and bolt cutters, bell switch, gym, power, **exam board** with four questions in 60 seconds, parking exit.

## Guidance for the player

- The checklist shows one task at a time with two to four steps that tick off. Later tasks are not revealed.
- Steps say what to do and where, never the answer.
- A hint button helps a stuck player in small steps: where to look, then how to solve it.
- Harder levels give less detail.

## Fun, learning and fairness

- Different answers each run. Hints cost coins. Each finish screen has a "What you learned" line.
- Every return trip has a surprise. A checkpoint is saved at each floor.
- From the second wrong code, the noise brings a cannibal.
- One hidden story page per level. Stars for time, captures and hints. A "Lessons" page in the journal.
- A solved example before each new kind of puzzle. No puzzle depends on colour alone. Captions for important sounds.
- Have two or three new players try it without help.

## Build order

| Batch | Work |
| --- | --- |
| 1 | Stair rule, remove the stray "EXIT CODE" sign, step-by-step checklist, a distinct "You unlocked level N" pop-up |
| 2 | Checkpoints, and one new puzzle per level with a practice example and hints |
| 3 | Changing answers, wrong-code noise, stars, "Lessons" page, Continue and finish screen |
| 4 | Cameras, kitchen timer lure, story pages |

Each batch is tested on all five levels and played by hand before the next one starts.

Status 2026-12-11: batch 1 is built and passes the five automated play checks. It still needs a hand play-through. The level themes appear by name only until their puzzles arrive in batch 2.
