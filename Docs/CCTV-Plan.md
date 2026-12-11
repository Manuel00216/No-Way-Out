# CCTV plan (original Phase 4)

Date: 2026-12-12. Status: **proposed, not built.** Nothing here is in the game yet. Items marked *(owner to confirm)* are recommendations that wait for the owner's yes.

## Goal

The player presses E at a computer in Computer Lab 2 (Room 103, ground floor) and sees a monitor with several security-camera feeds, live. The feeds show where the cannibals are, so the player can plan a route. Everything is free: Unity cameras, render textures and UI, with no paid assets.

## Why Computer Lab 2

- Computer Lab 1 already holds puzzle clues in all five levels (`Level-Room-Item-Plan.md`). Lab 2 holds only batteries and coins, so the CCTV desk changes no existing route.
- It is on the ground floor, reachable in every level from the start.
- `Game-Redesign-Plan.md` already gives Level 2 a "camera monitor" step.

## Cameras: 12 in the whole building

| Area | Count | Positions |
| --- | --- | --- |
| Ground floor | 5 | Front entrance hall near Room 101; north-south corridor; east-west cross corridor; Admission stair gate; Computer Lab 2 doorway |
| Second floor | 2 | Main hallway; janitorial stair landing |
| Third floor | 2 | Main hallway; Dean's Office end of the hall |
| Underground parking | 2 | Main aisle; exit ramp |
| Gym | 1 | Looking across the floor (Level 5 only) |

Cameras never go inside classrooms or offices: hallways, stairs and open areas only. This keeps the count low and the performance cost small.

### What each level can see

The feeds follow the level's access rules, so the monitor never shows an area the run has not opened.

| Level | Cameras available |
| --- | --- |
| 1 Easy | 5 (ground floor) |
| 2 Medium | 7 (ground and second floors) |
| 3 Hard | 9 (adds third floor) |
| 4 Extreme | 11 (adds underground parking) |
| 5 Nightmare | 12 (adds the gym) |

The monitor shows four feeds at a time as a 2x2 grid. When a level has more than four, the player pages through them with Q and E, or clicks a tile to enlarge it.

## Using the monitor

- E at the Lab 2 computer opens the monitor. Esc or E closes it at once.
- While it is open the player cannot move or look around. The cannibals keep moving, so the player is vulnerable. *(owner to confirm)*
- A small "cannibal nearby" warning shows on the screen if one comes within a set distance of the player's room, so the player is not caught blind.
- Each feed has a label such as `CAM 03 - 2F HALL`, a time stamp, grain and a slight flicker.

## Real-time feeds and performance

- Each feed is a Unity camera drawing to a small render texture (256 x 144).
- Only the cameras currently on screen render, at about 10 frames per second. All cameras are off when the monitor is closed.
- Profile one feed, then four, before adding anything else. Do not add a full wall of all twelve.
- A cannibal seen in a feed gets a red outline so it is easy to read at low resolution.
- Level 4's blackout darkens the feeds, so the flashlight and battery decisions still matter.

## Gameplay role

- **Level 2: required.** The checklist step "use the camera monitor" ticks off once the player has seen a cannibal on a feed. This fits the level's theme. *(owner to confirm)*
- **Levels 1 and 3-5: optional help.** Nothing is blocked if the player never uses it.
- The monitor must never reveal a puzzle answer.

## Sounds

A static hum at the desk, a soft beep when a cannibal enters a feed, and a click when switching feeds.

## Not included

A second CCTV station, recording or rewind, and a wall showing all twelve feeds. These cost performance and time for little gain.

## Open decisions

1. Is the monitor required in Level 2 only, or optional everywhere?
2. Is the player vulnerable while at the screen, or does the game pause?
3. Should a feed ever show Ferdie? If so, the game must not use his real face without the owner's yes.

## Build order

1. Computer Lab 2 desk and a single live feed.
2. The 2x2 grid, enlarge and paging, and the per-level camera list.
3. Cannibal outline, proximity warning and the Level 2 checklist step.
4. Sounds.
5. Run the five level checks once, at the end.

## Status 2026-12-12 (built and checked)

Built and compiling: the desk in Computer Lab 2 (made from simple shapes at level load), the monitor screen (2x2 grid, paging with Q/E, enlarge with a click or 1-4, camera list, motion log, boot sequence, static, scan lines, REC dot, time stamp), the red tracking box with a heading label and "last motion" note, the "cannibal nearby" warning, the Level 2 step and generated sounds.

Decisions taken (defaults, owner may change):
- **Esc closes the monitor** (the brief had E both closing and paging). E and Q page, 1-4 or a click enlarges, Backspace returns to the grid.
- The cannibal marker is a **red tracking box** drawn on the screen, not a true outline. It is cheaper and clearer at 256x144.
- Level 2 step: "Use the camera monitor in Computer Lab 2" sits in the task that sends the player to Computer Lab 1. It ticks when a cannibal is seen on a feed, or after 20 seconds at the screen. Saves already past that task are not sent back.
- The monitor is required in Level 2 only. The player is vulnerable at the screen: a hit, a capture or a pause closes it.
- No feed shows Ferdie or any real face.

Camera positions were tuned by rendering each view. Floors 2 and 3 were found by searching the real geometry for clear views. The parking floor has no collider, so its two cameras were placed by eye from rendered candidates (aisle and boarded exit gate), mounted at y -1.0 to stay out of the ceiling slab.

Checked in the game: open and close, pause hides and restores the screen, damage closes it, the camera view and cursor are restored, the 20-second Level 2 fallback, a real cannibal on camera 2 with its red box and heading, the warning banner, Level 4 dark feeds, the "NO SIGNAL" slot, 5/7/9/11/12 feeds per level, no console errors. The five level play checks all pass (Level 2's check now records the camera step before expecting task 4).

**Not verified:** the sounds were not heard (only that the four clips exist and play through the monitor's audio source); the Esc key itself was not pressed (the pause path was called directly and Esc handling was read in code); the click-to-enlarge and chip clicks were tested by calling the same methods, not with a real mouse; the monitor has not been played by hand end to end.
