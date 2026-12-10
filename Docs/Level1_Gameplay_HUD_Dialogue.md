# Level 1 gameplay HUD and dialogue handover

Unity is pinned to 6000.6.8f1. The presentations use uGUI and TextMesh Pro.

## Assets and integration

- Gameplay art is in Assets/Media/UI. Sprite GUIDs are unchanged. Android and iOS use ASTC 4�4 platform overrides. Unity confirmed the format and rendered the compressed Android-target preview. Dialogue_Background has an explicit 9-slice border. The source artwork remains in its original location.
- Assets/Resources/GameplayHudTheme.asset holds Sprite references, speaker colors, the optional TMP font, UI colors, disabled opacity, pressed scale, transition timings, and dialogue travel. An empty font field uses the project's TMP default.
- Assets/Resources/GameplayActionButton.prefab contains the shared hit area and visual layers. Both Level 1 HUDs instantiate it. LocalGameplayHud binds the two controllers to separate PrototypeLocalInput components. Level1OnlinePlay binds one HUD to the assigned actor through existing Input System actions. Future level presenters can reuse the prefab and theme and bind their own player routing.
- Level1Story displays one dialogue canvas, using existing trigger assets, line data, queue, cinematic and completion flow. Touch Interact gives dialogue priority. Online carries this intent with the existing input packet and dialogue revision.
- AdventurePause changes the HUD entry button. The existing pause flow and window are reused. Showcase checkpoint and gravity text moved above the control row.

## Icon mapping

| Control | Presentation |
| --- | --- |
| Interact | Paw for standard interactions and dialogue, faded Paw when unavailable, Vine Jump while attached to a rope or climbable. Strike and pickup use existing target queries. |
| Jump / Up | Jump on land including Rabbit. Up for rope, supported climbing states and swimming. |
| Ability / Down | Fox Signal with a selection/active tint, Beaver Build, or Down for supported climbing states and swimming. An unavailable button remains visible and faded. |
| Pause | One centered icon for the existing shared pause action. |
| Night vision | Existing passive Fox vision. Its separate Sprite is available in the theme. |

## Play Mode acceptance

| Check | Result and evidence |
| --- | --- |
| Editor compilation | Passed with Unity 6000.6.8f1. |
| Split-screen at 1920 × 1080 and 1280 × 720 | Tested in Level1_Final Game View. Both HUD sets and the shared story presentation were rendered. |
| 2340 � 1080 Android-target Game View | Layout and ASTC artwork visually checked in the Editor. Physical cutouts and OS safe areas were outside this preview. |
| Contextual lever and player isolation | Passed a position-assisted Play Mode check. Fox's Paw changed from disabled to enabled near the authored lever and disabled after leaving range. Monkey's state stayed the same. |
| Joystick | Passed a synthetic UI pointer check for deflection, visible movement, release to center, and separation between players. |
| Pause | Passed a Play Mode check through the Button callback. The existing window opened and time scale returned to its prior value. |
| Dialogue open, advance, and close | Passed with the naturally triggered opening sequence. Fox and Monkey name colors and wrapped lines were seen in Game View. Synthetic pointer events exercised the actual Interact button. |
| Beaver name tag | Brown rendered correctly at 1280 � 720 with the existing Beaver line injected into the live Level 1 queue for this preview. |
| Dialogue queue | Passed a Play Mode check calling the existing enqueue path for two authored sequences. The first stayed visible and the second entered the queue. |
| Online scene before joining | Play Mode smoke test passed. The HUD was built and stayed hidden without a local player assignment. |
| Console | An intermediate run logged exceptions in SeesawWeightController.UpdateCrate and Level1CrateLoop.IsAudioDragging. Those scripts were outside the redesign. The clean Play Mode restart reported zero Console errors after the final split-screen checks. |

### Remaining acceptance

- **Not Tested** — rendered Online Host and Client with two connected devices, duplicate advance protection in that configuration, and online special-action behavior.
- **Not Tested** — Android and iOS hardware, real multitouch and simultaneous movement/action, physical landscape cutouts and OS safe areas. ADB reported no attached device.
- **Not Tested** — full Fox Signal activation/expiry, Monkey vine and rope traversal, Beaver pickup/build, Rabbit double jump, Elephant strike, Otter swim/dive/surface, animal swapping, pull/push mechanics, death/respawn, and scene-to-scene input.
- **Not Tested** — the full Beaver ending, camera handoff, dual confirmation, and return to Sanctuary. The separate speaker-color preview only exercises presentation.

## Changed files

- New runtime scripts and metadata in Assets/Scripts/Level1 for GameplayHudTheme, GameplayActionVisual, and LocalGameplayHud.
- Updated Level1Story.cs, Level1OnlinePlay.cs, FoxSignal.cs, Level1ShowcaseCheckpoints.cs, Level1ShowcaseGravity.cs, AdventurePause.cs, PrototypeLocalInput.cs, PrototypeScreenButton.cs, and PrototypeSplitScreen.cs.
- Added GameplayActionButton.prefab and GameplayHudTheme.asset with metadata. Updated Sprite import metadata under Assets/Media/UI. No scene asset was saved by the redesign or verification.
- Updated this handover and PROJECT_STATUS.md with the observed acceptance scope.

## User acceptance checklist

- [x] Review spacing and readability for the split-screen HUD and shared dialogue in Game View.
- [x] Verify a contextual Paw state and player isolation, joystick recentering, and shared pause in Level 1.
- [x] Verify opening dialogue advancement and close, an additional queued sequence, and Fox, Monkey, and Beaver name-tag colors.
- [ ] Verify connected Host and Client, including local HUD ownership and simultaneous dialogue advance requests.
- [ ] Verify mobile safe areas, two-finger movement plus actions, and special-action switching on a physical device.
- [ ] Play the full Level 1 route through the Beaver ending and both-player Sanctuary confirmation.
