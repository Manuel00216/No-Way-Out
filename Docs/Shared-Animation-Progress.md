# Shared 3D interaction motion: Levels 1-4

Updated 2026-12-09 following the owner's instruction to apply Level 5's animation coverage to the earlier levels. **The upgrade is implemented and saved locally in all four existing scenes. Runtime motion/save checks and complete Levels 1-5 route regressions passed.** Building geometry, objective content, access conditions and existing collision shapes are preserved.

## Coverage

| Motion | Easy | Medium | Hard | Extreme |
| --- | --- | --- | --- | --- |
| Collection of actual 3D keys, clues, coins, tools and supplies | Yes, 31 pickups | Yes, 68 pickups | Yes, 89 pickups | Yes, 97 pickups |
| Falling/turning cloth on restraint release | Yes | Yes | Yes | Yes |
| Numeric keypad buttons physically depress and return | Yes | Yes | Yes | Yes |
| Held flashlight movement sway and supply/battery-use mesh motion | Yes | Yes | Yes | Yes |
| Smooth hiding crouch/stand and closet leaf movement | Yes | Yes | Yes | Yes |
| Enemy shoulder/hip pivots and arm/leg walking/chasing motion | 2 temporary enemies | 3 temporary enemies | 4 temporary enemies | 5 temporary enemies |
| Door and vault hinges | Existing doors | Existing doors/vault | Existing doors/vault | Existing doors/vault |
| Earned floor panels slide clear | No permitted upstairs unlock | Second floor | Second and third floors | Second, third and underground |
| Visible held rope/hook and mounted equipment deployment | Not used | Not used | Yes | Not used |
| Visible held crowbar and separately falling board sets | Not used | Not used | Not used | Yes, Room 303 and parking exit |
| Parking chest lid | Not used | Not used | Not used | Existing animated lid retained |

Level 5 retains its existing switches, chain cutting, powered display, checkpoint and other animations. No Nightmare-only quest item or gym objective was added to an earlier route. Static furniture, walls, stairs, slabs and other fixed architecture remain stationary. These are procedural prototype motions using the existing editable geometry; final character rigs/hand animation/art remain separate work.

## Implementation and compatibility

Shared collection/release/medical/battery motion now operates in every level. Camera models reuse the actual flashlight and applicable tool meshes; they have no colliders or interaction components. Numeric labels follow their moving buttons. Easy's original keypad gains a small four-digit display using existing materials. Keypad accepted state is restored on Continue.

Hard still requires BOTH rope and hook. Successful anchor use raises the held equipment while its already existing mounted model deploys into its settled pose. Repeated use does not replay installation or consume a tool. A restored installation is immediately settled rather than replaying its animation.

Extreme keeps BoardObstructionInteractable and its original two event IDs. On first removal, collision/navigation clears through the existing event and a short-lived visual copy of the actual planks/nails falls and turns. The original board group stays removed; the two openings remain independent and the crowbar stays owned. Temporary debris has no collider. Saving mid-animation restores the cleared opening without spawning another effect.

The existing NightmareMotion, NightmareToolMotion, NightmareKeypadMotion, NightmareViewMotion, NightmareHidingMotion and NightmareGait class names are retained to preserve Unity script GUIDs; their reusable presentation components are now shared by all level scenes. ToolPlacementMotion handles Hard's mounted equipment. No save-key or save-version change is required.

## Preservation audit

The dedicated authoring pass applies only presentation changes to the saved scenes; it never invokes a foundation, parking or level-route construction tool. Before and after each pass it compares every existing renderer's world pose, scale, mesh/material and enabled state, each existing collider's bounds and the serialized route/interaction configuration. It applies the pass twice to check that it does not create duplicate controllers.

| Scene | Existing rendered parts preserved | Existing route/interaction records preserved | Existing colliders preserved |
| --- | ---: | ---: | ---: |
| Foundation / Easy | 3,497 | 65 | 1,825 |
| Level2Medium | 3,764 | 131 | 1,963 |
| Level3Hard | 3,880 | 164 | 2,011 |
| Level4Extreme | 3,976 | 182 | 2,045 |

Scene asset GUIDs are retained. Existing navigation assets, MainMenu and the Level5Nightmare scene are unchanged. Levels 1-4 scene files change only to save the new presentation bindings/hierarchies and Easy keypad display; their original byte hashes are therefore historical baseline values, not current hashes. A complete pre-upgrade backup is retained outside the repository at C:/Users/Manuel/Documents/Codex/NoWayOut-SharedAnimations-Backup-2026-12-09.

## Verification

Unity 6000.3.23f1 compiled and verified an isolated copy using the NoWayOut-SharedMotionVerify product name, protecting the owner's game preferences. The runtime matrix checked each level's actual pickup/cloth motion, collision-free visual copies, physical numeric-button displacement, visible held flashlight, pause freezing, closet leaves/crouch/stand, supply-use mesh motion and continued CharacterController walking after hiding.

Hard additionally passed two-tool gating, visible held/mounted deployment, pause and mid-deployment save/Continue. Extreme passed held crowbar motion, actual falling plank positions, independent openings, idempotent removal, collision-free debris, pause and mid-removal save/Continue. Restored scenes retain owned items and settled world states without replaying collection/removal effects.

Full Easy, Medium, Hard, Extreme and Nightmare route checks passed objective dependencies, live patrol encounters, gates, codes, saves/Continue, physical exits, replay/capture and menu progression. Nightmare's timed checkpoint/timeout and final pursuit checks also passed. Easy's separate input/movement/targeting checks passed contextual E release, 1.07 metres of actual walking, continued walking after reload, modal guards, pickup reach/priority and wall/closed-door obstruction.

Evidence: [preservation/idempotence audit](Media/SharedAnimations/shared-animation-install-checks.txt), [four-level animation/save matrix](Media/SharedAnimations/shared-animation-check-checks.txt), route regressions for [Easy](Media/SharedAnimations/level1-shared-animation-regression-checks.txt), [Medium](Media/SharedAnimations/level2-shared-animation-regression-checks.txt), [Hard](Media/SharedAnimations/level3-shared-animation-regression-checks.txt), [Extreme](Media/SharedAnimations/level4-shared-animation-regression-checks.txt), [Nightmare](Media/SharedAnimations/level5-shared-animation-regression-checks.txt), [input/movement/pickup checks](Media/SharedAnimations/movement-shared-animation-regression-checks.txt) and [saved-file delivery](Media/SharedAnimations/shared-animation-delivery-checks.txt).

These are automated component/route checks, including real pose changes and collision movement. Full manual mouse/keyboard walkthroughs, animation/art polish, difficulty/audio tuning and target-machine performance checks remain pending.

## Running and safe editing

Restart Play Mode to load the upgraded saved scenes. Use Main Menu normally, or the existing No Way Out > Level 1/2/3/4 development play commands for direct review. New runs still start in Room 101. Continue retains the current run.

No Way Out > Animation > Apply Shared Motion to Levels 1-4 applies this presentation-only authoring pass. Back up manual edits before rerunning editor tools. The level installers now bind shared motion on newly generated routes; Nightmare's builder also avoids duplicate inherited presentation components when using the animated Extreme template. No earlier route installer or building builder was run for this delivery. No commit or push was requested.
