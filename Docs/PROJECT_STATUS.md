# Two Tails project status

## Sanctuary Otter and Beaver

Implemented the local split-screen species setup and a scene adapter for prototype swimming, wood pickup, two-log build progress, Beaver-only dam outline, rising water, full-submersion recovery and raft movement. Saved Sanctuary contains the dam, raft, stream and Alternative pose. The two log instances and Respawn/Puzzle Zone markers shown in the editor were not present in the saved scene inspected. Puzzle installation requires both named log instances, and marker recovery can fall back to the player spawn positions. Unity compilation, Play Mode behavior and device performance remain unverified. Next step: save the authored scene objects and run the full puzzle in local split screen.

## Sanctuary local split-screen access

Enabled and saved Sanctuary's existing `Local Split Screen` rig, which contains the project's Fox and Monkey `PrototypePlayer` controllers, separate follow cameras, and split viewports. `SanctuaryEntry` already selects this local rig when the scene is played directly; it continues to disable the rig for Online flow. `PrototypeSplitScreen.allowRelease` is enabled for this authored Sanctuary setup. This also makes the animal meshes available in the editor hierarchy/Scene View so their transforms can be selected and adjusted. The Unity bridge entered Play Mode and reported a ticking player loop once, but subsequently reported Play Mode stopped; direct movement and input-camera binding could not be confirmed. The editor scene was saved to retain the rig enablement and the user's loaded Sanctuary edits; new terrain assets seen in Git status were preserved. Next: enter Sanctuary directly and move Fox with WASD / E / Space and Monkey with Arrow keys / 0 / Enter; confirm independent camera control and validate the edited animal spawn positions.

## Buffered client movement presentation

The user reported worse stop-start motion after arrival-interval smoothing. Replaced packet-triggered interpolation restarts with a six-sample fixed buffer per actor and a continuous presentation clock targeting roughly one 15 Hz snapshot of headroom. Host authority and RPC format are unchanged. Large corrections compare consecutive authoritative positions so presentation lag alone cannot trigger a snap. C# compilation passed. In a synthetic 120 Hz constant-motion model with alternating 0, 15 or 30 ms arrival jitter, the prior algorithm produced 60, 87 and 117 stationary frames out of 479 respectively. The new model produced zero in those three cases. This is a timing-model check only. A same-revision Editor and Windows Client Relay test remains required.

## Online stop-start interpolation and Windows release settings

The previous local guest blend covered 75% of a typical 66.7 ms snapshot interval, leaving about 16.7 ms stationary before the next on-time sample even under steady movement. The blend duration now tracks a bounded rolling packet-arrival interval and applies to both displayed actors. The previous Player log also traced Input System assertions to rebinding enabled on-screen controls. Online buttons now unregister the old binding before switching paths and defer while held. No RPC signature, network rate or authority change was made. Bundled C# compilation passed. No build was run as requested, and connected smoothness and touch transition regression remain unverified. The Windows Build Profile already has Development Build disabled, so using it produces an EXE without the Development Build watermark.

## Matching Windows and Editor Relay build

Built the current project as a Windows x64 Development player at Builds/Windows-Online-RPC-2026-12-12/TwoTails.exe. Unity reported success with zero build errors and 19 warnings. Created a fresh Relay room in the Editor, joined with the new EXE, selected Fox and Monkey, and loaded Level1_Final_Online with two connected peers. Observed the guest-controlled Monkey reach a climbing area and the host report its Climb state at (-20.993, 4.619, -54.540). No missing RPC receiver or dropped RPC message was found in the player log or the checked Editor log window. The player did report separate Input System initialization errors during the run. This verifies connected movement and the tested RPC path, while continuous client movement smoothness and correction metrics still need a dedicated capture.

## Online client movement pacing

Level 1 host owns both scene motors and publishes poses at 15 Hz. Replaced packet-driven exponential guest smoothing with timestamped, bounded interpolation from the displayed pose and rejected older actor samples. Preserved host authority, network tick and shared-object behavior. Added F8 diagnostics for frame time, RTT, arrival gaps and actor snaps in development. Unity bundled C# compilation passed. This changes the world snapshot RPC signature, so both peers need matching builds. Connected Relay/LAN, simulated loss and latency, and gameplay regression results remain unverified.

## Same-PC Online testing load

Added opt-in Low Load Same-PC Test for desktop Online sessions. The Editor menu and Windows argument `-twoTailsSamePcTest` cap the temporary URP render scale at 0.65 while connected, then restore it. The client also skips redundant writes for fully settled character poses. Gameplay, network timing and night vision are unchanged. Existing Windows builds need a rebuild to pick up the flag. The user reported around 15 FPS on both same-PC peers. Prior single-host timing indicates rendering contention is plausible, but no two-process capture, fresh build, or frame-rate gain has been verified for this change.

## Mobile-first performance workflow

Consolidated comparable Editor captures, asset and pipeline findings, priorities, quality profile proposals, mobile test procedure and the persistent development checklist in [Mobile Optimization](Performance/MobileOptimization.md). AGENTS.md links to the checklist. Fox Signal Render Graph now reuses scratch material lists and property blocks within pooled pass data. Unity's bundled C# compiler passed with existing warnings. Runtime outline regression, post-change timing, texture residency, loading, thermal performance and physical-device tests remain pending.

## Online client response and wide-camera performance

The reported client screenshot shows 16.6 FPS, 60.2 ms overall frame time, 33.4 ms GPU time and 2,460 draws. This measures rendering/frame delivery and cannot establish LAN RTT or input-to-motion delay. Source inspection found guest input and host snapshots scheduled relative to the actual frame that sent the previous packet, causing send-rate drift at uneven or low frame rates. The scheduler now retains the intended 30 Hz input and 15 Hz world cadence where frames allow, without sending catch-up bursts. Guest jump and interact can bypass the periodic send wait, and the guest-controlled actor eases toward the authoritative pose faster. Gameplay simulation and night vision are unchanged. Unity's bundled C# compiler passed. Matched Host/Client profiling, Wi-Fi RTT, perceived movement and wide-camera FPS remain unverified. Next measure both peer frame times, RTT, snapshot intervals and input-to-visible response with a matching development build at identical camera settings.

## Matched vegetation and shadow profiling

Confirmed Unity loaded the current assembly by checking the AnimatorReady member before Play Mode. At the same Fox spawn pose and 1920×1080 Game View, split-screen averaged 38.73–40.52 FPS and 3,241 draws. The loopback Online host averaged 40.40–42.35 FPS, about 2,379 draws and 23.60–24.69 ms GPU frame time. Split-screen reached 80.17 FPS with terrain foliage temporarily disabled and 41.63 FPS with only camera shadows disabled. Online reached 60.48 FPS with terrain trees disabled and 52.10 FPS with grass disabled. Tree material instancing and reducing grass distance from 80 m to 65 m or 55 m did not improve this test. All profiling toggles were restored.

GPU Profiler flags reported NotSupportedWithNativeGfxJobs, and the Frame Debugger request returned no events. The timings therefore identify vegetation cost through controlled comparisons, and individual GPU pass timings remain unavailable. Both vegetation shader graphs now bypass silhouette work when it is inactive and imported without reported shader errors. Performance after this final shader change, two-peer Relay, and physical-device behavior still need measurement.

## Level 1 Editor profiling

Unity ProfilerRecorder sampled the same Fox spawn camera pose in each scene at a 1920×1080 Game View. Split-screen measured 41.73 FPS, 24.86 ms Main Thread and 3,241 draws. A loopback-only Online host measured 38.78–39.54 FPS, 25.51–26.65 ms Main Thread and 2,379 draws. Split-screen used two half-width cameras and Online used one full-width camera. In the steady Online sample, Physics.Simulate averaged 0.32 ms and ScriptRunBehaviourUpdate 0.37 ms. GPU timings and a matched pre-change baseline were unavailable. Online emitted repeated invalid Animator calls, so guarded Animator access and removed more transient camera occlusion query allocations. C# compiled with existing warnings. The Editor captures still used the prior assembly, so the effect of these last two changes remains unmeasured, along with two-peer Relay and physical phone performance.

## Desktop and mobile frame-time pass

User captures show roughly 34 ms GPU and 3,544 draws in split-screen, and 61 ms GPU and 2,673 draws in Online. Reduced URP render scale from 1.0 to 0.90 on PC and from 0.80 to 0.75 on Mobile. Night-vision mesh and terrain shaders skip the secondary local-light query where it cannot affect visibility. Camera occlusion reuses temporary material lists, and online guests skip writes for unchanged replicated transforms and collider states. Network send rates, level content, puzzle rules and night-vision thresholds are unchanged. Unity's bundled C# compiler and diff checks passed. Shader import, matched before/after profiles and physical phone validation are pending. Compare frame times and draw calls at the same camera position in a standalone build, then isolate foliage, shadow and camera passes in the Profiler if rendering remains over budget.

## Ground contact, dialogue wrapping and disconnect notice

Anchored animal visuals to the CharacterController foot plane and added lateral slide-off when a descending player lands on another player. Dialogue now wraps with fixed text sizes and a separate hint area. When the host loses a connected gameplay peer or a guest loses the host, the return flow presents a disconnect notice on the main-menu scene. Unity compilation passed with zero errors. Visual ground contact, stacking, longest dialogue at mobile aspect ratios, and two-peer disconnect are Not Tested. No build was requested.

Performance review: the prior capture shows 19.3 FPS, 51.8 ms per frame, 15.0 ms GPU, about 1.4 million triangles and 3,117 draw calls. Profile CPU and render submission on a physical target phone before changing graphics quality. The online path currently submits guest input about every 33 ms and publishes authoritative snapshots about every 66 ms, then smooths actor positions client-side. Next step is to measure RTT, snapshot gaps and corrections separately from frame time, then evaluate buffered interpolation and local prediction.

## Windows gameplay regression pass

The old Player log repeatedly threw in PrototypeLocalInput.IsInteractHeld during traversal and cargo physics. The formal split-screen rig also had its release flag disabled, disabling actors and attempting a prototype menu load. The formal scene now allows release split-screen, and input reads tolerate inactive, uninitialized actors. Online changes hide the in-game room panel for the adventure flow, locate nested story/audio components, refresh authoritative story state, smooth the two client actor poses, preserve cargo deck world rotation, and shut down the local connection before bounded service cleanup. Death zones retry player recovery on trigger stay. Both formal scenes now store 53 Fox Signal targets derived from editor markers. The build validates the saved references because Editor-only markers are already stripped at that stage. The intro supports a 1.25-second hold on the skip control or Escape, with a progress fill.

Verified in split-screen Editor Play Mode: a simulated pointer hold advanced the intro and loaded Level1_Final, both animals spawned, the two cameras occupied half-width viewports, 53 Signal targets were loaded, and placing an animal inside each of the 10 authored death volumes triggered recovery. Bridge speed settings already match between the authored scenes. The Windows x64 build succeeded with zero errors and six warnings at Builds/Windows-Fixes/TwoTails.exe. Observed the standalone main menu, skip progress filling, Chapter One, and both animals and the dialogue rendering in split-screen. Connected Editor/Player testing, route-level death volume coverage, drawbridge timings, disconnect recovery, latency and FPS comparisons remain Not Tested.

## Windows release with application icon

Set dialogue Hover to a 0.5 one-shot volume scale and configured Assets/Media/TwoTailsIcon.png in Unity's default and standalone application icon slots. Unity 6000.6.8f1 compiled the code successfully. Exported Windows x64 to Builds/Windows-Release with the Windows profile's four saved scenes. The CLI timed out waiting for the build report, but Unity generated the executable and runtime files. Extracted the executable icon and visually confirmed the standalone rendered Chapter One and the level. The Player log reported an unsupported or stripped Panini Projection shader. Audible Hover level and connected online play are Not Tested.

## Dialogue sound effects

Fixed a regression after scene serialization left both dialogue audio references empty. Dialogue now obtains the existing Sound Settings through Level1GameplayAudio in the same scene. Unity compilation passed with zero errors. A split-screen Play Mode test queued a dialogue, observed the Pop source being created, then accepted a manual interaction and observed the source playing. Audible output and connected Host/Client remain Not Tested.

Both formal Level 1 scenes use the shared Sound Settings asset for dialogue. Pop plays when the dialogue panel becomes visible from hidden. Hover plays when a manual Interact is accepted, including completing the text reveal, and the online server forwards it to the remote peer. Automatic progression is silent. Audio clip GUIDs were checked against the supplied menu assets. Audible Play Mode and connected Host/Client checks are Not Tested.

## Level 1 lighting bake

Rebaked and saved both formal Level 1 scenes with the existing lighting configuration. Both loaded two lightmaps. At the E10 Beaver Summit checkpoint in split-screen Play Mode, the enabled lights remained realtime. The lantern cast amber light on the ground, the campfire retained its orange flame and warm light settings, and the mushrooms cast their authored cyan light. Captures are in Logs/Beaver-Summit-Lighting.png and Logs/Beaver-Summit-Lighting-Closeup.png. Performance improvement and connected online visuals are Not Tested.

Saved the pending scene edits and rebaked both formal Level 1 scenes in Unity 6000.6.8f1. After reopening, each scene loaded two lightmaps and all 37 Lantern lights had cleared their stale baked flags. Split-screen Play Mode rendered a warm light pool beneath the entrance lantern while the mushroom remained blue. Evidence is in Logs/Lantern-Warm-Light.png. Connected online visuals and a new standalone build remain Not Tested.

Follow-up diagnosis in Unity confirmed all 37 active Lantern lights in Level1_Final were enabled and configured as Realtime while their loaded baking output still reported Baked and isBaked=true. Refresh both scenes' lighting data with the current prefab settings. The rebake was stopped before changes because Level1_Final has unsaved Editor changes. Visual verification remains pending.

Restored the shared Lantern prefab's light to Realtime after the user reported missing lantern illumination. Unity 6000.6.8f1 imported the light as enabled, intensity 3 and range 50. Both formal scenes reference 37 instances with no serialized light-mode overrides found. Existing baked assets remain in place. Visual confirmation of the warm light and any residual baked contribution is Not Tested.

Unity 6000.6.8f1 baked Level1_Final and Level1_Final_Online separately using their existing lighting configuration. Both saved scenes were reopened in the Editor and each loaded two lightmaps from its own LightingData.asset. The split-screen baseline loaded zero lightmaps and had 31 active realtime lights and 37 active baked lights. This pass preserved the existing light modes and GI contributor flags.

Not Tested: Play Mode night-vision regression, connected Host/Client, performance, and standalone builds. The reusable baker, probe generation, UV audit and quality preset tuning from the broader specification remain open.

## Level 1 HUD, low gravity and chapter audio follow-up

Removed the marked player-name, checkpoint, gravity and keyboard labels from the formal gameplay HUD. G and checkpoint shortcuts retain their input bindings. Low gravity skips landing-impact death and Level 1 player death-zone triggers. Below-map falls return the player to a checkpoint without a death state in low gravity. Crate recovery remains enabled.

The Chapter One splash fades the intro music over 0.45 seconds and leaves the music silent until scene entry. Level 1 dialogue now advances on the authority five seconds after a line is fully shown and pauses the countdown when gameplay is paused. Manual advancement, queue order and ending confirmation use their existing paths. The online full-screen HUD now shows for the assigned local seat on desktop as well as mobile.

Play Mode on Unity 6000.6.8f1 confirmed the marked labels are absent, G switches to 0.35 gravity, a seven-metre drop survives in low gravity and triggers fall recovery in normal gravity, and a low-gravity below-map return applies no death state. The Chapter One transition fades and stays quiet until the Level 1 track starts. Verified the opening line advanced after 6.98 seconds including typewriter reveal and the five-second reading window. Exercised online HUD visibility with a simulated seat assignment. Next step is to verify the follow-up in a connected Host/Client session and on a physical device.

## Level 1 gameplay HUD and dialogue redesign

Implemented the two-player local HUD, local-seat online presentation, centered pause icon, shared TMP dialogue, action button prefab and adjustable HUD theme in Unity 6000.6.8f1. Existing Level 1 scenes were used without saving scene changes. Verified in local Play Mode at 1920 x 1080, 1280 x 720 and an Android-target 2340 x 1080 preview. Verified lever-range Paw changes and seat isolation, joystick return, pause and resume, opening dialogue advance and close, queue insertion, and Fox, Monkey and Beaver tag colors within the test scope documented in [the HUD and dialogue handover](Level1_Gameplay_HUD_Dialogue.md).

Acceptance remains open for connected Host/Client, real-device multitouch and safe areas, the complete animal-ability and respawn matrix, and the Beaver ending from trigger to Sanctuary. A clean split-screen restart had zero Console errors after an intermediate run logged exceptions in crate and seesaw code. Next step is to exercise the outstanding scenarios with a connected client and physical device.

## Creamy UI sprite assets

Implemented 23 standalone RGBA PNGs in Assets/Media/UI (16 icons, six button shapes, and one panel). Each includes Unity metadata configured for a single Sprite at its original pixel dimensions. Verified that every PNG is cropped to its visible alpha bounds and that retained RGB pixels match the source at original scale. Checked the composite preview on light and dark backgrounds and confirmed the gear and outline circle have transparent centers. Next step when placing the assets in UI is to confirm their appearance in the Unity Game View.

## Final Online scene synchronization

Regenerated Level1_Final_Online in Unity from the saved Level1_Final with the existing Relay session, network authority and synchronization setup, online camera, and rope configuration. Online spawn descriptors use the source actors' position and facing. Unity confirmed the resulting scene was saved with its existing GUID. A two-client Relay playtest remains pending.

## Sanctuary local controllers

Sanctuary's `Local Split Screen` rig already contains the `P1 Fox` and `P2 Monkey` controller prefabs and their two follow cameras. `SanctuaryEntry` now explicitly enables that rig for split-screen and disables it before online network players are activated. This prevents duplicate local animals online while ensuring both local controllers spawn on Sanctuary entry. Source diff checks are pending Play Mode confirmation.

## Fox Signal, respawn and crate handling

Fox Signal picking now ignores intervening geometry while choosing the nearest eligible registered target at the click or tap. Level 1 story checkpoints advance per animal for markers 14, 16, 17, 19, 20, 21, 23–26. Marker 19 advances Fox when crate 2 overlaps its trigger, outranks marker 20, and cancels the 30-second crate hint timer started by Fox reaching marker 20. New checkpoints without authored anchors sample the arriving animal's grounded pose. Both formal scenes use 5.75 m/s push and 6.25 m/s pull, crates scale by 1.1 at runtime, and a held rope brakes a drop at a 1.25 m vertical offset. Seesaw drive damps tipping without restoring a particular face orientation. Unity's bundled C# compiler and scoped diff checks passed. Play Mode verification is pending for checkpoint landings, mouse and touch picking, crate fits and suspension, and online authority.

## Split-screen night-vision light boundary

Live Level1_Final Play Mode inspection showed Mobile_RPAsset was active, with Forward and a four-additional-light per-object limit. Riverbank blue point lights were enabled above the terrain on matching rendering layer 1. Switched Mobile_Renderer to Forward+ to remove that per-object selection limit on the terrain. Both formal scenes retain the Monkey terrain visibility shader. Post-change visual comparison and physical mobile performance remain to be verified.

Restored Night Terrain Shader in both formal Level 1 scenes after the user reported that Monkey could see distant terrain. The blue and glowing mushroom prefabs contain realtime point lights. The latest screenshot shows blue light on rock but little on the nearby terrain even with the standard Terrain Lit material, so the terrain visibility mask does not explain the whole lighting issue. Next step is to inspect the riverbank terrain draw and its assigned additional lights during Play Mode.

After importing Forward+ and re-entering Level1_Final, a split-screen Game View capture at E08 Logging Overlook showed blue light on the ground beside the stairs in Monkey's view while unlit surroundings stayed dark. The exact riverbank angle from the report and physical mobile performance still require comparison.

The new comparison screenshots show Scene View before and during Play Mode. The runtime night environment enabled the animal mask for Scene View even without a tracked animal, using world origin as the reveal center. The camera callback now skips unbound, non-cinematic cameras. This removes the unintended animal mask from the Play Mode Scene View comparison.

The user reported that terrain lighting disappeared in Play Mode after the Draw Instanced trial. Restored Draw Instanced to its previous disabled state for both terrains in both formal scenes. The original straight boundary appeared in Fox and Scene View as well as Monkey. Its cause remains unconfirmed. Next step is a Play Mode comparison at the Sanctuary with the restored settings and a frame capture of the terrain lighting pass.

The terrain night-light reveal was normalizing an already normalized screen coordinate, applying URP's screen Y transform twice on affected platforms. This can select a different Forward+ light tile from the terrain PBR pass and cut off the reveal along a straight edge. The reveal now uses the same coordinates as PBR across the terrain, additive terrain layers, and terrain basemap. The opaque and transparent material callers were audited for the same double conversion. Shader call sites and git diff checks passed. Play Mode visual verification of both Sanctuary mushrooms and other local lights remains pending.

## Seesaw launch and impact audio

Seesaw drive projects crate acceleration onto the actual deck contact plane. The loaded board has a lower angular speed limit and crate depenetration speed is capped. Crate rotation stays physics-driven. Both formal scenes assign Woodcreak at −90°, an independently configurable wood-drop cue at −62.8° and −117° using CrateDrop.mp3, and WaterWoosh at the released otter log position. The log cues once on arrival and uses the existing online gameplay audio event. C# source compilation and diff checks passed. Play Mode launch and audible timing checks remain pending.

## Crate handling

Both formal Level 1 scenes use 4.75 m/s push and 5.25 m/s pull targets. Active ropes survive temporary loss of ground contact, separation, and entry onto the seesaw. The seesaw uses its tangential drive for a pulled crate and no longer applies a face-up torque or restores frozen rotation during play. Actual crate resets still restore their spawn pose. Source compilation and diff checks passed. Play Mode checks are pending for rope continuity and flipped crates on the deck in local and online play.

## Vine launch and Start Square

Monkey rejects discontinuous vine grip poses before moving and clamps the inherited swing velocity on a jump. The Start Square trigger in both formal Level 1 scenes moved down 0.221 m so its volume reaches standing feet. The Square sensor index and symbol 2 log mapping remain connected. C# source compilation passed. Next step is to verify repeated climbs and jumps at vine tops and to step onto Start Square in each gameplay mode.

## Pause settings input fix

The Editor log traced the repeated MissingReferenceException to camera and gameplay input reading a destroyed UI selection after leaving pause settings. The pause menu now clears selection before destroying a page, and both input paths share a Unity-aware focus check. C# source compilation passed. Next check is to drag Music Volume, return, and resume in Level1_Final Play Mode.

## Main Menu scene routing

The storybook routes Split Screen to Level1_Final and Online Play to Level1_Final_Online after Chapter One. Both destinations and MainMenu are now enabled in the global scene list. The Windows build profile starts with MainMenu and includes both destinations. Editor Play uses its open scene because no play-mode startup override was added. Scene names and list entries were checked on disk. Editor Play Mode verification is pending.

## Menu audio and pause

Implemented menu hover, confirmation, return, room peer join/leave, storybook image turns, final page turn, and the Chapter One loading cue using the supplied SFX. The existing Sound Settings asset routes these sounds through SFX and routes menu, intro, Level 1, and Sanctuary music through Music. The Level 2 track is assigned for future Level2_Final scenes. Splash audio is pending by request.

Both formal Level 1 scenes now provide Esc/P and a mobile safe-area Pause button, with Resume, Sound Settings, and Exit confirmation. Pausing freezes scaled gameplay and gameplay audio. The Adventure host publishes the pause state to both peers, while the network clock continues on unscaled time. Confirming Exit returns to Main Menu and leaves the online room when applicable.

Verified C# source compilation and all assigned audio GUIDs against their import metadata. Next step is a Unity Play Mode audio and pause pass, including both online roles and the mobile layout on a physical device.

## Level 1 gameplay audio

Local split screen now mixes each positional gameplay cue using the nearer of the primary AudioListener and Monkey's position. Rivers, stream, and bridge can choose an emitter point near Monkey as well. A cue is mixed once to the shared speakers. The forest loop and online 3D listening keep their existing behavior. C# source compilation passed. Gameplay listening is pending a Play Mode audio pass.

Wood Walk Loop is an empty, separate clip slot for the named wooden ramps, platforms, bridge, rafts, plank, pressure plates, fitted planks, Pattern Match logs, and stairs including the X-Ray 47 guides. The walking cue uses the nearest solid support and the existing thin plate sensors. Additional wooden collider roots can be assigned in Extra Wood Walking Surfaces. The regular walk loop is the fallback while the wood clip is empty. C# source compilation passed. Surface-by-surface Play Mode verification is pending.

Stone Group Swap plays one sound for the river stone group when its lever triggers a swap. Its Clip is left empty. The Host publishes one event for the swap. Spatial cues expose Source Anchor and Source Offset. A Transform override supplies the sound's position, and the offset remains adjustable with or without an anchor. Forest ambience is still 2D. C# source compilation passed. Play Mode audio is pending.

Every cue exposes Playback Speed and Tone Cutoff Hz. Playback Speed uses AudioSource pitch, which changes speed and pitch together. Tone Cutoff is a separate low-pass setting. The Woodplank creak plays once when its local X angle reaches or crosses the configurable −90° threshold, and rearms after the plank moves 2° away. Source compilation and threshold cases passed. Audible playback in Play Mode remains unverified.

Cable Car Loop and Elevator Loop now have separate empty Clip fields under **Moving Platforms**. Each 3D source follows its platform and keeps looping while the platform is away from its initial position, including stops at the far end. It fades out within the mover's existing 1 cm rest tolerance. C# source compilation passed, and both scene mover references and the online replicated-transform list were checked. Play Mode playback remains unverified.

Both formal Level 1 scenes have a **Level 1 Gameplay → Level 1 Gameplay Audio** component. All clip fields are empty for manual MP3 assignment. Each cue exposes volume and spatial range. The forest loop is shared 2D ambience routed to the existing SFX group. World emitters use the main and side rivers, Otter Stream, the waterwheel, and the suspension bridge. The animal cues use walking, Monkey climbing, and jump motion. Puzzle cues listen for seesaw and pattern log movement, crate dragging and landing, lever activation, and new plate presses.

Online level state supplies crate drag and plate activity. The Host relays lever and crate impact one-shots, and clients derive movement sounds from replicated motion and transforms. Source compilation and both scenes' serialized references were checked. Audible balance and a multiplayer audio pass are pending clip assignment.

## Fox Signal

Implemented in `Level1_Final` and `Level1_Final_Online`. Fox uses Q or the mobile auxiliary action to preview and select X-Ray targets. Split screen reads the authored markers. The online scene carries 53 mapped scene references keyed by the existing marker IDs. The Host validates the request and publishes the target ID and server-clock expiry through the existing Level 1 network object.

Select **Level 1 Gameplay → Fox Signal** to edit Signal Radius (12 m), Preview Color, Signal Color, Outline Width, Signal Duration (5 s), Preview Fade, White To Signal, Teammate Fade, and End Fade. Stand near the cable-car landing in L1-E09 and select the wooden deck named **X-Ray 54** in split screen. Standalone markers use their authored position. Object-attached markers use the closest point on the enabled target renderer bounds, so a large platform can be selected from its edge. Online target references reflect the currently saved authoring pass and need updating when the authored target set changes.

Unity Play Mode rendered the white preview only in Fox's viewport and cyan in both views for the marked X-Ray 54 deck. A temporary wall and Monkey's out-of-range vision preserved the original pixels inside the cyan contour. After expiry the captured frame matched the baseline. The first render pass exposed narrow lines in plank seams; the outline shader now suppresses narrow interior gaps and uses full coverage to constrain the depth-tested preview. The online loopback Host resolved all 53 references and verified success on an actual Fitted WoodDeck, rejection of an unknown ID and an out-of-range target, and no duration extension from a duplicate request.

Two Unity Play Mode processes connected over loopback in the saved online scene. A Host Fox request and a Client Fox request each published matching server-clock expiry values on both processes. Both cleared the expired mark. The Client Fox run injected the reversed selections into the existing seat mapping after connection. The full lobby-to-Relay flow and physical-device touch gestures remain pending. The local Play Mode probe swapped the camera targets, rejected the unregistered nearby `crane` and a click in the Monkey viewport, and confirmed that a synthetic Q press restored the right-hand Fox preview after expiry. With the final input code loaded, a desktop drag across the deck retained the white preview and a subsequent click marked it in both views. The final shader rendered cleanly in the Editor with the mobile renderer profile.

## X-Ray blockout marker registration

The Blockout Toolkit's **Register Selected Geometry** action now uses the selected Marker type instead of always creating a Geometry marker. The Blockout Marker Inspector also permits changing an existing marker between Geometry and non-solid annotation types such as X-Ray. This editor-only fix is implemented in `Assets/Blockout/Editor/BlockoutWindow.cs` and `Assets/Blockout/Editor/BlockoutVisuals.cs`. Unity Editor compilation could not be rechecked in this session because the discovered Editor was unreachable; a fresh reload should be used to confirm the Inspector behavior.

## Otter Pond and X-Ray blockout marker

Water meshes using the Stylized Spline River shader preserve their authored materials during night-vision setup, including the standalone OtterPond surface. Before the fix, Play Mode showed the pond using a generic night-vision material. A fresh local Play Mode run confirmed that the pond retained its original blue material with both cameras active. The online scene shares this runtime path and was not separately replayed.

The Blockout Toolkit now offers X-Ray as an editor-only, collider-free marker with an optional scene-object reference. Unity verified marker creation and target assignment in a temporary preview scene. The marker adds no gameplay rendering.

## Materials after scaled prefab imports

Remapped 18 affected FBX models from their untextured embedded defaults to the original textured materials stored with each model. Read/Write remains enabled for camera occlusion. Unity verified the material remaps, the affected Giant Pine, Weeping Willow and wooden barrier instances in the local scene, and zero untextured fallback assignments from those models in the online scene.

## Scaled prefab camera occlusion

Audited all 29 saved prefabs and rendered model instances in both Level 1 scenes with an extent of at least 8 m or a scale of at least 10×. The resulting 40 distinct model imports and all 15 generated mesh assets in `!SavedPrefab` are readable. Existing and future instances of those assets share that setting. New imported models need **Read/Write Enabled** for visual mesh checks.

Readable meshes now confirm a visual triangle hit even when a rough solid collider is present, and the ray test uses a scale-relative tolerance. Unity verified all audited model imports and synthetic geometry at 1×, 10×, 100×, 2500×, and mirrored 2500× with non-uniform scaling. Rays through a gap or ending before the triangle stayed clear. No scene transforms or authored collider shapes were changed in this pass.

## False Giant Tree camera fades

Colliderless meshes now require a triangle intersection on the visible camera-to-animal segment before they fade. Enabled Read/Write on the shared BigTree model so the camera can test its geometry. The existing collider path and per-view fade remain in place.

Unity compiled successfully. A Play Mode probe reconstructed both reported-area sightlines and rejected four overlapping BigTree bounds that missed the geometry while retaining one actual obstruction. No build was made.

## Giant Pine collision

Replaced the two full-tree MeshColliders in each Level 1 scene with fitted lower and upper trunk capsules. The branch canopy can be crossed without the full-tree collision hull. The Giant Pine dialogue volume remains an enabled trigger. Saved both scene changes and backed up the pre-edit scene files and the open scene's unsaved state.

Unity Edit Mode raycasts verified that both local trees block rays through the trunk and leave the former branch-side path clear. The online scene was saved with the same collider refit. A gameplay replay at the reported position remains untested.

## Player camera occlusion transparency

Blockers now ease between full and half opacity over 0.22 seconds per view. Occluding solid colliders can fade instead of forcing the orbit camera inward. The sightline must intersect the actual collider on a pine with a trunk collider. Colliderless cutout foliage is excluded from the bounds-only fallback. `Occluder Fade Time` and `Occluder Opacity` live on Prototype Follow Camera.

Unity compiled successfully. Isolated Level1_Final Play Mode checks observed intermediate opacity values, 50% opacity for a collider wall, restoration to full opacity, independent views, an opaque pine-style near miss, and ordinary camera collision at full opacity. The screenshot location was not replayed.

The shared Prototype Follow Camera draws blocking mesh renderers at half opacity for the camera whose view of its animal is obstructed, then restores their materials. The effect preserves the night-vision shader and camera collision behavior. `Occluder Opacity` is adjustable on each camera. The effect covers scene mesh renderers using the night or compatible URP material, including meshes without colliders. Terrain-painted foliage uses Unity's terrain rendering path.

Unity compiled successfully. Level1_Final Play Mode used temporary blockers to verify half opacity in each affected split-screen render, full opacity in the other viewport, material restoration after each render, and recovery when blockers moved away. No player build was made for this change.

## Opening storybook and chapter title

The opening uses the original 11 illustrations in numerical order, the supplied English narration, and four dialogue entries on the last illustration. It uses a shared fullscreen view in split screen and a host-authoritative page, dialogue, revision, and clock in online play. The chapter title leads directly to Level 1. The original assets and Level 1 scene and gameplay logic were preserved.

Unity Play Mode verified the full split-screen sequence, both Interact bindings, a synthetic mouse click, held and simultaneous input guards, unstretched illustrations, no text overflow in the tested landscape view, the chapter title, two Level 1 viewports, one listener and EventSystem, and the original E02 dialogue at marker 9. Physical touch, wider device layouts, and two-peer Relay acceptance remain for device testing. See [Phase A implementation and verification](Adventure_Phase_A.md).

Android ARM64 APK and Windows x64 ZIP were built from the same three scenes under `Builds/Relay-Storybook-2026-12-09`. Both builds reported zero errors. The APK signature and Internet permission, and the Windows archive contents and CRCs, were verified. Device installation and cross-platform Relay play remain for acceptance testing.

## Online animal selection and mobile controls

The online lobby highlights the selected animal and reserves it for that player. Ready requires an animal. Players can tap their own card again before Ready to release it. The chosen animal drives the Level 1 actor, camera, and input assignment regardless of who hosts. Online mobile controls use an independent movement stick, Interact and Jump buttons, contextual Up and Down controls, and drag and pinch for the camera. Split screen retains its existing flow.

Unity compiled the changes. Isolated Play Mode checks exercised conflicting selections, release, Ready locking, reversed host and guest actor assignment, and the generated touch HUD and its Input System bindings. A two-peer Relay run of this revision and an iOS or Android device check remain pending. No standalone test build was delivered.

## Phase A menu, multiplayer, and storybook entry

The opening storybook now leads to `Level1_Final` in split screen and `Level1_Final_Online` in online play. Unity Play Mode verified the local Ready-to-intro-to-Level-1 flow, completed intro state, and two split viewports. A loopback host verified the online scene spawned through the existing NetworkManager, with one enabled manager. A two-peer Relay check of the new Level 1 handoff remains pending.

Implemented MainMenu as the first enabled build scene, split-screen and private Relay lobbies, saved mixer settings, synchronized storybook playback, and a minimal Sanctuary entry. Session-scoped progress exposes the Phase B entry points. The Level 1 ending still uses its previously authored in-scene return.

Verified local split-screen movement, Ready and cancel, story panel deduplication, saved mixer settings, and an Editor host with a separate Windows client over real Relay on one PC. Both peers reached Sanctuary with their assigned species and the guest returned to MainMenu on host departure. Malformed and expired invitation feedback was verified. The temporary Windows Development build reported zero errors and six warnings. Final menu polish, mobile aspect ratios, physical hardware, room-full behavior, guest-only departure, and a full Level 1 regression need separate checks. See [Phase A implementation and verification](Adventure_Phase_A.md).

## Level 1 dialogue, Beaver ending, and checkpoints

Saved EventTrigger 9–27 runtime areas, 21 dialogue sequences, and 14 independently assigned spawn anchors in Level1_Final and the Level1_Final_Online variant. The original blockout markers remain in place. Both players must reach the existing Beaver summit volume, which is beyond marker 27. The ending fades back to the authored Sanctuary starting area within the current scene because the repository has no dedicated playable Sanctuary scene or completion save system.

Controlled Unity Play Mode checks covered queue ordering and deduplication, marker 17's two arrival orders and simultaneous arrival, the stone and bridge outcome bindings, checkpoint activation and respawn, the ferry gate, both cinematic cameras, individual ready toggles through the local input callback, and the return fade. A loopback host booted the online variant. A two-client run, full-route and softlock acceptance, build runtime, and physical-device input remain unverified. The runtime bindings, Inspector controls, and detailed evidence are in [Level 1 story and checkpoints](Level1_Story_Checkpoints.md).

## Level1_Final fall deaths and painted foliage silhouettes

Painted trees and grass now use Monkey's shared world-space reveal calculation, including its fade and blockers. The shader restores their original material response inside the reveal and retains dark silhouettes outside it. Unity synchronously imported both vegetation graphs and reported no shader errors. The screenshot location has not been visually rechecked.

Level1FallRule now applies to uncontrolled landings anywhere in the level, including drops of exactly five metres. Both scene actors have the rule enabled. Temporary Play Mode platforms outside puzzle zones verified that a four-metre fall survived and a six-metre fall reset the player. Terrain-painted trees and grass retain their original draw ranges and use dark silhouettes with color and highlights suppressed in ordinary vision. Unity reported no errors for either vegetation Shader Graph. The split-screen silhouette appearance still needs a visual check.

## DeathZone 29–34 scene triggers

Created six runtime triggers under Authored Death Zone Triggers using the existing Level1DeathZone setup, with the same checkpoint/spawn fallback and crate reset behavior. Unity verified all eight corners matched each marker and all six trigger setups were active. The scene was already dirty and remains open for saving. Player and crate entry have not been tested in Play Mode.

## Monkey sky visibility

Monkey's camera now draws the scene skybox while keeping ordinary world visibility and foliage rules. Unity compiled with zero errors, and Level1_Final Play Mode confirmed both player cameras used the moonless skybox.

## Level1_Final foliage, imported materials, and lantern markers

Replaced the ordinary-camera terrain foliage shutdown with a draw-distance cap based on the reveal radius, fade width, and camera offset. Play Mode confirmed both terrains kept foliage enabled with an approximately 10.6 m range for Monkey at spawn and their original tree and detail distances for Fox. The exact screenshot location has not been visually checked.

Corrected the runtime bridge and bush colors by matching the JapaneseStylized shader graphs: each RGB texture channel weights its corresponding authored palette color. Unity compiled with zero errors or warnings. Play Mode confirmed that both material instances use the palette and that all three colors match the source materials, with no shader errors. The screenshot locations have not been visually rechecked.

Ordinary player cameras suppress terrain-painted foliage for their render and restore the authored setting afterward. The night-material conversion now retains the JapaneseStylized albedo maps and bush cutout. Prototype guide bulbs default to hidden while light components continue to operate. Unity compiled successfully. A Level1_Final Play Mode probe observed foliage enabled for Fox and disabled for Monkey at camera render start, verified Bridge01_ALB and Bush01_ALB on the runtime materials with no shader errors, and found zero spawned guide bulbs. The reported camera angles have not been visually rechecked.

## Player steep slope movement

The shared PrototypeMotor removes uphill input and applies downhill slide on ground steeper than Character Controller Slope Limit. Both player prefabs use 45 degrees. Steep Slope Slide Speed defaults to 3 m/s on Prototype Motor. Unity compiled with zero errors. Temporary Play Mode ramps verified uphill movement at 30 degrees and downhill movement at 60 degrees while holding uphill input. The authored Level1_Final slopes and traversal routes still need a gameplay pass.

## Logging Overlook and climb landing railings

Saved Timber Rope Railing as a reusable two-metre section in the saved prefab folder and placed 22 instances on the two decks. A Unity Editor bounds check confirmed railing colliders clear the stairs and symbol log approach, the symbol plates, the climb exit, and Bridge Plate P1. The scene was already dirty and remains open for saving. Player traversal has not been tested in Play Mode.

## E03 river landing railings

Added timber posts and rope rails to the exposed sides of the two PlankPlatform landings, using the existing spiral ramp materials. A Unity Editor bounds check confirmed that railing colliders clear both bridge mouths, the spiral ramp exit, and the elevator approach. The scene was already dirty and remains open for saving. Player traversal has not been tested in Play Mode.

## Level1_Final lantern guide bulb

Play Mode identified an 18 m guide bulb on the lantern due to inherited import scale. PrototypeGuideLight now compensates for that scale when sizing the visual. Unity compiled with zero errors and a fresh Play Mode run measured all four guide bulbs at 0.18 m on each axis. The split-screen appearance still needs a visual check at the lantern.

## Otter rescue staging

Saved the trapped Otter and log setup in Level1_Final. Otter starts tilted with its run loop playing as a struggle cue. The existing two-player hold displays percentage feedback, then the log rolls toward the authored release pose and bobs. Otter returns upright at its starting location before ferry boarding. The full sequence remains unverified in Play Mode.

## Canopy cable car raft and rig

Reparented the visible CableCar under Geometry (19) after it had been separated from the lever-driven mover. The original deck collider carries riders and the overlapping raft collider is disabled. A Unity Editor probe moved the driver 1 m and confirmed that the raft followed. The open scene still needs saving and a Play Mode lever check.

Restored the same raft and six rope bindings after an accidental undo and saved Level1_Final. The restored boarding marker is at (43.944, 40.540, -155.026).

Fitted the raft to the existing cable car mover and set its boarding stop from the supplied reference. The rig joins both canopy crane tips, connects the traveling mast to the main cable, and links all four raft corners to the mast. Scene changes are open for saving. Full travel and boarding remain unverified in Play Mode.

## Canopy Approach ramp endpoints

Closed the underside of the Canopy Approach Spiral Ramp deck mesh with 144 downward-facing triangles, aligned 18 cm beneath the walking surface to meet the existing fascia. Unity raycasts hit all 144 new faces from below. Saved the mesh asset. The in-scene appearance from ground level still needs a visual pass.

Adjusted the saved Canopy Approach deck and collision meshes to meet the main terrain at the entrance and the upper deck at the exit. Unity measured a 2 cm entrance lip and zero height difference at both landing corners. Removed 14 rail pieces around the entrance and landing. Character traversal remains unverified.

## E07 symbol plate movement

The six Start and Finish plate visuals ease down 3.5 cm using their existing occupancy sensors, then rise on release. The authority sends the occupancy mask through Level 1's existing HUD snapshot. The Unity Editor probe resolved all six plates in symbol order. Full gameplay and online animation remain unverified.

## E07 Monkey mantle onto WoodDeck

Unity raycasts found the Geometry (13) walking deck at Y 23.321, about 0.30 m above the nearby climb wall cap. The toolkit mantle now probes the actual walkable surface above the cap while keeping its lane and clearance checks. Full character mantle remains unverified.

## Level1_Final WoodDeck platforms

Fitted the saved WoodDeck prefab to surfaces 43, 44, 45, 48 and 49. Unity measured matching top heights at all five locations. Existing platform colliders and references are still used. Scene changes remain open for saving alongside existing edits.

## Otter ferry docking and push placement

The pushing Otter now follows the actual WoodenRaft stern with a tunable gap and vertical offset. Set the existing unload marker to the Figure 3 raft pose in the open scene. Also guarded the cargo rope seat array against out-of-range access reported in the Editor log. Scene edits are open for saving. Full ferry crossing remains unverified.

## Water drift startup fix

Level1WaterDrift now skips missing streak transforms and safely handles an unassigned array. Unity compiled with zero errors. An Editor probe exercised initialization and update with an unassigned array and a mixed array, and confirmed that the assigned streak still moved. Full scene Play Mode was not rerun.

## E07 stepping log symbols

Rounded the seven visuals to 2.70 m tall and wide, retaining their original deck height and centering each symbol on the exposed end. Scene edits remain open for saving.

Hid the six text labels on the symbol plates and fitted the saved Log prefab to all seven existing moving step roots. Each exposed end carries a high-contrast badge matching its serialized puzzle symbol. Motion and collision remain on the original steps. Scene changes are open for saving and Play Mode visuals remain unverified.

## Level1_Final symbol pressure plate art

Applied beveled meshes to all six E07 Start and Finish symbol plate visuals. The meshes reuse Light Pressure Plate Wood and add a brass rim and cream triangle, circle, or square inlay over a dark outline. Unity confirmed all six corresponding mesh and material assignments. Scene edits are open for saving, and in-game visibility remains unverified.

## Otter Rescue WoodenRaft

Replaced the four flotation log visuals with a WoodenRaft prefab instance under Rescue Float. Unity measured matching 3.70 × 0.50 × 2.80 m art and deck bounds. Existing ferry movement and boarding references remain on the original float. Scene changes are open for saving. Play Mode ferry travel remains unverified.

## Level1_Final crate trail shelter

Built a timber shelter from primitive geometry over the existing crate clearing, matching the reference arch footprint of about 10.77 by 8.88 m and its 5.29 m height. The reusable prefab has an open passage, plank roof, and solid posts. The scene placement is open for saving alongside existing edits. Character and crate traversal remain unverified.

## Bridge pressure plate movement

The three Level 1 bridge plate visuals ease down 4.5 cm while their occupancy triggers are active and return on release. The existing bridge rule consumes the same occupancy sample. Level 1 online snapshots carry the individual plate states for client presentation. Play Mode acceptance remains pending.

## Vine wall approach collision diagnosis

Identified the oversized SphereCollider on Rock_01 (4)/Collider near the E07 climb approach. The sphere has a world radius of 7.40 m while the corresponding rock art is about 1.42 m thick vertically. A sampled approach point at (9.00, 20.90, -183.43) lies inside the sphere. Scene collision was inspected without editing it.

## Level1_Final drawbridge hoist ropes

Connected both bridge tips to the log tip on the same side using thin cube ropes and the elevator span calculation. Unity compiled cleanly and the measured span drops from 16.44 m to 5.24 m at the raised hinge pose. Scene bindings are open alongside unsaved authoring edits. Play Mode animation remains unverified.

## Level1_Final bridge wood finish

Applied a lighter textured wood material to bridge plates P1 and P3 and fitted PlankPlatform instances to the drawbridge and both bank transition ramps. The existing bridge hinge, slope transforms and gameplay colliders remain in use. Unity verified all three fitted render bounds. Scene changes remain open for saving alongside existing edits.

## Level 1 crate death zones

Death-zone triggers now reset recognized Level 1 crates to their individual startup poses using the existing authoritative crate reset. The reset clears grip, cargo attachment and Rigidbody velocity. Live fall and respawn remain unverified.

## Waterwheel crate pull feedback

Added a temporary visibility-aware rope between the animal and its gripped cargo crate. The contextual HUD suggests holding Interact only when the same reach, facing, and line-of-sight rules permit a grab. Level 1 online HUD snapshots carry the host's active cargo grip for both seats. Live render and Host/Client acceptance remain pending.

## Waterwheel crate pull grip

Cargo pulling now captures a horizontal grab offset on hold. Rigidbody velocity tracks that offset through turns and pauses, and the existing CharacterController rider move limits separation when the crate is blocked. Releasing Interact, leaving reach, or resetting drops the grip. In-game pull feel remains unverified.

## Level1_Final hillside tunnel

Shaped the upper silhouette of the active E07-area tunnel block and added cliff-rock and moss materials with projected UVs. Preserved the authored tunnel vertices and applied the shaped mesh to its collider. The mesh is saved and scene changes are open for saving. Character traversal remains unverified.

## Waterwheel cargo carousel

Reused the four cargo rafts at quarter-turn mounts in the open Level1_Final scene. The wheel moves each mount and the crate loop keeps each deck level. Nearby cargo can latch to an empty raft. A grounded player holding Interact and moving away can release and pull the crate, with a short reacquisition delay. The legacy linear carrier remains the fallback for scenes without carousel mounts. Scene bindings are pending save. Full loading, unloading and online presentation remain unverified.

## Waterwheel cargo raft

Mounted the raft prefab to the existing cargo carrier in the open Level1_Final scene and assigned its deck collider as the load surface. The crate loop now checks the crate bottom against the docked raft before lifting. The raft rises with the crate, holds at unload height, and returns after delivery. Scene bindings are pending save alongside existing authoring edits. Full crate delivery remains unverified in Play Mode.

## Level1_Final waterwheel replacement

Fitted the Waterwheel prefab under the existing Waterwheel Visual rotor in the open scene. Unity measured a 7.052 m fitted diameter, coincident hub centers, and matching axle directions. Hidden legacy renderers are retained alongside the existing crate-loop references. The scene had unsaved edits and remains open for saving. Play Mode rotation was not observed.

## Terrain Tools Console flood

Traced the RenderTexture lifetime error to Terrain Tools 5.3.4 RTUtils.AgeCheck. The live Editor had one stale update callback while its registration flag was false and both handle counters and the tracking dictionary were empty. Removed the stale callback from the current session. No terrain asset or package changes were needed. The original trigger has not been reproduced.

## Local disk usage audit — 2026-12-08

Verified with a recursive file-size scan on Windows. The full FYP folder measured 21.66 GiB, including 21.46 GiB in `Project/Two Tails`. The project's largest directories were `Library` (15.03 GiB, including 8.44 GiB in `Bee` and 4.14 GiB in `DataStore`), `Assets` (3.07 GiB), `.git` (2.74 GiB, including 2.71 GiB in Git LFS objects), and `Logs` (0.61 GiB, including 0.56 GiB in `Editor-prev.log`). The separate `C:/Program Files/Unity` directory measured 19.52 GiB for Editor `6000.6.8f1`, including 8.52 GiB in Android support, 2.65 GiB in iOS support and 0.94 GiB in Windows support. Measurements sum file lengths and do not measure allocated disk blocks. No files were removed. If space recovery is requested, review the previous-session log and rebuildable project cache first.

## Level1_Final spiral ramps

Finished the original Fox ramp prefab with downward-facing timber undersides and removed nine rail pieces whose bounds intersected the upper landing. The change updates the saved deck and rail meshes. Visual inspection from below and from the landing remains pending.

Verified the original Fox tree route Spiral Ramp prefab is active again in the open scene. Its widened deck measures 2.34–2.35 m and all 23 internal joins accepted a floor raycast. Both exit edges overlap the existing platform. Blended the last 1.8 m into the platform height and saved the mesh assets, reducing the measured center step from 3.8 cm to zero. Character traversal remains unverified.

Widened the Fox pine ramp to 2.80 m and rotated the ground entry toward the hillside opening. The inner deck may meet the trunk, with railing on the exposed edge. Updated the existing prefab meshes in place. Unity observed a 3.5 cm entry rise, a flush upper landing, and 369 successful deck raycasts after refreshing the collider. Character traversal remains unverified.

Refitted the pictured Fox tree route around measured GiantPine mesh cross sections. The new prefab rises from sampled terrain height to the existing PlankPlatform, with a 1.90 m deck and a level connector. Unity measured 1.899–1.901 m across the deck, hit all 122 internal seams, and found zero height difference at the platform overlap. The open scene still needs saving and a character traversal check.

Created two reusable ramp prefabs for Fox tree route and Canopy Approach. Each uses a continuous plank deck, wooden supports and posts, and sagging rope rails. Both prefab instances replace 24 disabled placeholders each in the open Level1_Final scene. Unity raycasts hit all 23 internal floor joins on each replacement. The scene already had unsaved changes, so the scene replacement is left open for saving. Character traversal remains unverified.

## River elevator raft

Saved the raft as the visual deck of the existing Level1_Final river elevator. Four visual cube slings meet at a raft-mounted junction. The hoist line spans from that junction to the crane's pulley marker and updates with elevator travel. The original mover and platform collider continue to carry riders. Play Mode rider and visual checks remain pending.

## Level1_Final articulated levers

Adjusted the shared handle pivot to travel along the long axis of the base, with matching prefab and runtime rest poses and symmetric 20-degree throws. Visual acceptance in Play Mode remains pending.

Created a reusable Articulated Lever prefab with independent base and handle meshes split from the imported Lever. Applied instances to Switch River Stones, Call River Elevator and Call Cable Trolley in the open Level1_Final scene. Level1Traversal drives the handle pivot from the stones toggle and the active hold lever. The scene changes are Undoable and remain unsaved in the open Editor alongside existing authoring edits. Play Mode animation acceptance remains pending.

## Level1_Final rope visuals

Replaced nine cube rope visuals in the open Level1_Final Editor scene with 72 fitted low poly links using the mesh and materials from the rope replacement prefab. The eight links per rope use the existing swing chain positions at runtime. The scene already had unsaved authoring edits, so the Undoable replacement was left in the open scene for the user to save. Swing appearance in Play Mode remains unverified.

## Level 1 traversal startup

The reported Play Mode stack failed in `Level1Traversal.Initialize` when reading a missing motion mover Transform. Motion setup now identifies unconfigured entries in a warning, and runtime traversal skips those entries while other configured motions continue. The saved Level1_Final mover and destination file IDs resolve on disk. The exact missing reference in the reported Editor session remains unidentified.

## Climbable Geometry Toolkit — 2026-12-08

Mantle landing probes the cap from the current climb edge. If the preferred inset misses a thin cap or lacks clearance, it tries progressively shorter insets along the same lane. Each candidate requires valid support, slope and clearance. Live Monkey mantle acceptance remains pending.

Added **Tools > Two Tails > Climbable Geometry** with **Create Climbable Wall** and **Create Climbable Cylinder**. The selected object appears at the Scene View pivot. Its primitive mesh, solid collider and top landing share the same dimensions. The wall defaults to Front only (local −Z). The cylinder uses a continuous angle and an inverse-transpose normal under nonuniform scale. Horizontal input keeps the orbit direction established on attach so holding it can complete a full circle. The existing Monkey motor handles movement, jump release and mantle clearance. Blockout markers remain design annotations.

Unity compilation completed with zero errors. A temporary Editor calculation for a cylinder rotated 37 degrees and scaled (2, 1, 0.65) advanced 1.72 revolutions without a seam jump. Maximum world-space sample movement was 0.039 m for the sampled 0.02 m input increments. This checked the geometry calculation. Menu Undo/Redo, actual Monkey contact and mantle, and Host/Client presentation still require Play Mode verification. Use upright or yaw-rotated geometry for standard routes. The existing upright CharacterController and slope limit still govern landing on a heavily tilted cap.

## Stylized Rock prefab colliders — 2026-12-08

Added one static `MeshCollider` to each of the 11 prefabs in `Assets/Imported/Rock/Rocks Stylized/Prefabs/`, using the corresponding `MeshFilter.sharedMesh` on the same object (`Convex=false`, `Is Trigger=false`). Unity Prefab API verification passed for all 11 assets: exactly one mesh filter/collider per prefab, no duplicate colliders, no LOD groups, no missing mesh references, and matching source GUIDs. Mesh complexity ranges from 36 to 1,438 triangles, so the visual meshes were used directly without a separate simplified collision mesh. Pre-existing user-edited root scales of `(5,5,5)` were preserved.

In the live `Level1_Final` Play Mode scene, 34 existing `SM_Rocks_*` instances were observed with enabled colliders referencing the same meshes and no triggers. Raycasts hit their actual irregular top surfaces. Manual Fox/Monkey walking, jumping, and invisible-barrier gameplay acceptance was not performed; visual contact and standability still need user Play Mode confirmation. No gameplay systems changed.

## Level1_Final moonlight check — 2026-12-08

The moonlight effect is still present and applicable; no duplicate light was added. In the active Level1_Final Play Mode, runtime inspection confirmed `Subtle Moonlight` enabled at intensity `0.075`, blue `(0.34, 0.46, 0.70)`, Soft shadows, while the daylight source was null and the scene's separate `Directional Light` inactive. The night controller assigns the moon as the only active directional light, retains its shadow mode, and turns it off only while Developer Lights is enabled. Terrain Lit/PBR and the river shader consume URP main-light lighting; the per-camera visibility finish still masks moonlit surfaces outside ordinary animals' reveal range, while Fox night vision remains camera-local.

Captured the current split-screen Game View at `Builds/MoonlightCheck/current.png`. A temporary runtime comparison at the previously documented `0.12` intensity produced a small average sampled RGB change of `0.70/255`; the test value was restored to `0.075` without saving Play Mode state. The saved Level1_Final override (`0.075`) is dimmer than the controller/code and earlier handoff default (`0.12`), but the light is functioning rather than missing. No scene, light, script or shader was modified. Other pre-existing user change to the moonless skybox material was preserved. See [current moonlight capture](../Builds/MoonlightCheck/current.png) and [0.12 comparison](../Builds/MoonlightCheck/previous-documented-012.png).

## Level 1 night material readability — 2026-12-08

Live Level1_Final used stock URP Terrain/Lit with five layers, outside the mesh-only night conversion. Added a scene-assigned Terrain Lit variant using the existing per-camera reveal, native URP splat/add/basemap paths and an albedo-based fill. The night controller exposes Ordinary Material Fill (0.34), Fox Material Fill (0.31), and Night River Brightness (0.52). The Spline River multiplier affects RGB after visibility grading and preserves opacity, waves and foam placement. TerrainData, imported textures and global URP settings remain intact.

Actual split-screen Game View captures showed readable terrain with Fox on, a near-field mask with Fox off, and readable ground near Monkey with all four point/spot lights temporarily disabled. The first mesh shader revision triggered an FXC compiler disconnect and rendered pink. Restoring the original mesh shader source and routing fill through the existing per-camera brightness parameter removed the pink rendering. All five checked shaders reported no errors after the correction and the current Console count was zero. Captures are in the ignored Builds/Level1NightReadability directory. Mobile and separate online-instance rendering remain unverified.

## E04 crate transition investigation

Controlled Level1_Final Play Mode probes sent continuous input through Monkey's existing scene input adapter. The first probe stalled at frame 2. With temporary background ticking, the right approach probe slid laterally before reaching the deck, with zero angular velocity and no deck support. After the change, the right probe again failed to reach the deck, and the left approach advanced only about 0.21 m over the sampling window, remaining Terrain-supported and flat. These are failed entry probes, not passes. Compilation succeeded and current Console reported zero errors.

Expanded the E04 grip acquisition zone to include the full ramp approach, blended flat and slope acceleration over about 0.125 s, and added bounded tangential resting assistance only with full deck support and no drive request. No pose writes or changes to the accepted puzzle rules. The exact contact responsible for the reported jerk, ten successful repeated entries, and full gameplay acceptance are still unresolved.

## E04 crate alignment support gate — 2026-12-08

Crate pitch previously began as soon as the center support ray switched to the ramp, while part of the box could still be on Terrain. Deck tilt now requires front and rear footprint support for 0.12 s, tolerates brief contact loss, and blends back on exit. Push steering, ramp geometry and puzzle rules are unchanged. The reported jerk has not been reproduced or verified fixed in a continuous Play Mode push.

## E04 flush crate guide — 2026-12-08

Made the 1.35 m invisible ramp top coplanar with the plank and separated the crate's contact-driven tilt from the forward probe used for push steering. The prior extra toe drop made the ramp steeper than the deck, adding a normal change at the join. Player-driven entry remains to be verified.

## E04 smooth ramp handoff — 2026-12-08

Removed the abrupt movement-normal and support-velocity change when the crate's center first reaches the deck. Crate alignment now uses bounded Rigidbody torque instead of overwriting angular velocity. The invisible ramp geometry, push permissions and seesaw rules remain intact. Player-driven ramp entry is pending Play Mode verification.

## E04 invisible crate ramps — 2026-12-08

The user reported the short 0.55 m bevel still blocked entry. Extended the invisible convex approach to 1.35 m at both plank tips and lowered the toe by 0.16 m in deck-local normal space. Each ramp follows Woodplank and retains the existing drive and friction. Continuous player-driven entry and raised-tip reach remain unverified.

## E04 crate entrance bevel — 2026-12-08

The square imported deck collider has a roughly 0.41 m thick end face even though its underside intersects Terrain at the lowered endpoint. Added 0.55 m collision-only convex tip bevels under Woodplank, using its existing Rigidbody, layer and deck friction. No force, gameplay rule, scene asset or model changes. Continuous player-driven crate entry and subsequent puzzle regression require Play Mode acceptance.

## E04 gameplay polish — 2026-12-08

The user confirmed current E04 puzzle logic as the accepted regression baseline. Applied scene-only response tuning and extended the existing supported slope drive across the Terrain-to-deck transition. Left tilt remains +27.2° because live collider raycasts showed +3° would deepen Terrain penetration to roughly 0.6 m. Right tilt remains -27°. See the [handoff](Level1_Seesaw_Balance.md) for tuning and clearance evidence. Normal-input playthrough, crate seam, platform-follow and bypass regression still require acceptance.

## E04 equal-load envelope — 2026-12-08

Reproduced the old solved tilt in live Level1_Final with both actors counted at Weight 2 and residual normalized torque +0.262. Equal opposing loads now target a continuous small tilt capped at 4°, or horizontal inside tolerance. Single-sided and unequal-load torque, empty memory, crate and rider motion remain on the established paths. See [E04 handoff](Level1_Seesaw_Balance.md) for the observed load samples and platform clearance estimate.

Unity 6000.6.8f1 loaded the revised controller. A controlled Play Mode probe with real CharacterControllers began at -27°, placed Monkey on the deck and observed +27.2°, then placed Fox on the other side. Both actors were counted and the board settled to 0° at frame 1792, remaining at 0° at frame 3193 after a ten-second observation interval. This positioning probe does not satisfy the mandatory normal-input puzzle playthrough. Crate movement, physical endpoint contact, actual upper landing, alternate bypasses, reset/respawn and independent client play remain open.

## E04 dual-load balance regression — 2026-12-08

Separated two-sided balance tolerance from the tiny torque dead zone and gave leveling priority over retained endpoints. Added runtime state, side counts and retention diagnostics. Crate motion and scene geometry were preserved. Actual crate-free traversal still needs acceptance on the current Woodplank.

## E04 torque integration and crate spin — 2026-12-08

Signed moments from world contacts now drive angular acceleration rather than scaling an intermediate target angle. The end stops, prior endpoint latch and empty memory remain. A leveling spring is used for balanced opposing loads, or to complete the retained endpoint when unloaded. Supported E04 crates retain their entry heading projected onto the smoothed support plane and correct full angular velocity with a 5 rad/s cap. Existing center-of-mass tangent forces and slope assistance remain.

A numerical reproduction of the fixed-step integrator with one Medium load at 20% and 80% of the arm reached +27.2° in 7.14 s and 1.84 s respectively. This is a model test rather than a gameplay run.

## E04 grounded endpoint and slope drive — 2026-12-08

The distance-weighted target previously followed the falling torque immediately as a rider approached the pivot. The reached endpoint now stays latched for loads on the grounded side or inside the pivot band. A lone crossing load releases the latch at 0.46 m past the pivot (0.38 m dead zone plus 0.08 m hysteresis); simultaneous loads outside the dead zone on both sides release it immediately. Empty-state memory and spring motion remain in use.

The existing crate controller already projected direction and did not freeze Y position. On the deck, the 0.24 m/s per-step correction competed with gravity, maximum-combine deck friction and Rigidbody damping. The scoped deck drive now uses a bounded 28 m/s² tangent acceleration, compensates tangential gravity and damping during a drive command, and restores normal contact-only behaviour on release. The approach and flat-ground paths retain the prior control budget. See [E04 balance handoff](Level1_Seesaw_Balance.md).

Unity 6000.6.8f1 compiled with zero current Console errors. An isolated preview-scene probe invoked the actual retention method and observed hold for -7, -0.10 and +0.40 m, release at +0.65 m, and release for simultaneous -7/+7 m loads. The open Level1_Final had unsaved edits, so the full gameplay checklist was not run.

## E04 lever-arm and crate refinement — 2026-12-08

E04 defaults to continuous distance-weighted torque, with Side Weight available. The 9.492 m arm comes from the authored centered 0.020000005-unit box scaled by 949.2. Full Tilt Torque starts at 1.5 with existing Medium Weight 2. The spring uses 40 strength, 12 damping, 30 degrees/s and 160 degrees/s² caps. The existing -27 / +27.2 end stops, empty-state memory and explicit Reset are retained. E04 crate drive uses a fixed-step velocity change relative to the support plane, with bounded alignment torque and the existing high-friction deck. Holding Interact close to a facing crate allows movement in either direction near E04. The existing online authoring tool includes the board and crate transforms and server-controlled behaviour.

Numerical probes confirmed symmetric loads balance, crossing the pivot is continuous, two equivalent loads at +8 m versus one at -8 m reach +27.2°, and the default spring settles at that limit with zero angular velocity. These are modeled checks. Physical contact, crate traversal and release, endpoint fit, target-platform access, local split-screen and independent Host/Client gameplay remain Not Tested.

Unity compilation reported no errors after correcting the custom Inspector base type. In a controlled Level1_Final Play Mode probe, the starting tilt was -27°, and placing Monkey by the left endpoint produced one registered load, net torque 1.633, and a settled +27.2° with zero angular velocity. This confirms the board reaches the endpoint with a lone far-left Medium load when the opposite side is empty. Whether an actual traversal can bypass the intended cooperation remains untested.

## E04 controlled seesaw — 2026-12-08

Wired the saved Woodplank to the controlled side-weight component and both E04 crates. The authored horizontal rotation is the runtime reference, with initial/right tilt -27 degrees and left tilt +27.2 degrees. Empty retains the last loaded side and the existing explicit puzzle reset clears the memory. Runtime motion is kinematic and server-authoritative. The deck has a dedicated high-friction contact material and the E04 crate push projects onto the approaching deck surface. Terrain and platform geometry were kept as authored. Physical endpoint alignment, continuous traversal, crate retention and online play require gameplay verification.

## E04 authored seesaw weight — 2026-12-08

Implemented `SeesawWeightController` using the existing animal weight values and CharacterController moving-support path. The live Level1_Final session contained an active dynamic Woodplank with a ConfigurableJoint (X limited, Y/Z locked), while the serialized legacy Level1Seesaw was under inactive SeesawCoded. The live Editor was in Play Mode and the authored Woodplank was absent from the on-disk scene when checked. Scene wiring and physical/online acceptance remain pending until the authored board is available in Edit Mode. In the existing Level1OnlinePlay snapshot, register the board Transform, Rigidbody and weight controller in Shared Transforms, Server Bodies and Server Simulation respectively.

## Holotna/JapaneseStylized URP shader recovery — 2026-12-07

The working tree currently contains user-reported deletions for `Assets/Imported/Holotna` (176 paths); the retained moved asset set is `Assets/Imported/JapaneseStylized`. Its 14 environment materials resolved to `Hidden/InternalErrorShader` because their serialized shader GUIDs no longer existed in the project. The existing vendor `Mountain/_URP/URP.unitypackage` contains the factory URP Shader Graphs, so those four graphs were restored under the retained JapaneseStylized asset root and the 14 existing material assets were rebound without replacing their material files or GUIDs. Bridge uses PropMultiColor, rocks use DetailWorldSpace, grass/trunks use VegetationSingleColor, and leaf/bush/flower materials use VegetationMultiColor. Base/Albedo references and alpha clipping remain present. Unity ShaderUtil returned no messages for the four shaders; all 15 current prefabs (including their LODGroups) had zero null/error-shader materials, and the open Level1_Final scene had 493 renderers with zero error-shader materials. The original Holotna deletions, GraphicsSettings change and URPDefaultResources additions were preserved. Rendered screenshots, wind-motion playtest and mobile performance remain user acceptance items.

## Production Editor tools menu — 2026-12-07

Organized daily Editor actions under Tools > Two Tails. Hidden early prototype setup/build menu registrations while keeping their scripts and public implementation available. Added Environment river creation/preset entries and Build & Export entries for Android APK, iOS Xcode project export and Windows. Production builds use enabled non-prototype scenes, fall back to `Assets/Scenes/Final Scenes/Level1_Final.unity` when legacy Build Settings contain only archived entries, and restore temporary target settings. Unity compilation and live menu registration checks passed; full platform builds were not run.

## River mesh generation workflow — 2026-12-07

Fixed the Editor rebuild path to assign fresh geometry to MeshFilter after Clear and knot edits. Added an empty-river creation menu, multi-spline generation, per-spline width arrays, safe unique bake assets and preview/bake separation. Unity 6000.6.8f1 compilation and controlled live Editor checks covered single and multiple spline geometry, Auto Rebuild, Clear/Rebuild, Undo, duplicate independence, bake integrity, disposable scene reopen and Demo Play Mode using its 152-vertex baked mesh. Interactive Spline Draw, Redo, visual flow/foam regression, split screen and mobile remain unverified. Details: [Spline River](Spline_River.md). Next: user checks creation in Scene View and rebakes edited rivers before building.

## River V3 lighting and material workflow — 2026-12-07

Added shared-material and per-river control modes, material copy/reset commands, Bitgem-normal-based main-light specular, Fresnel and optional environment reflection, plus wave controls and three material presets. The existing default material gained its missing waves_n texture reference. Unity shader diagnostics reported zero messages, and a controlled demo-scene probe confirmed property block clearing and restoring without material instantiation. Rendered and mobile acceptance remain pending. See Docs/Spline_River.md.

## Level 1 river runtime rendering — 2026-12-07

Implemented a focused runtime fix. `SplineRiver` now restores a serialized baked mesh on enable, or generates a non-persistent mesh from all current open splines when no bake exists; the generated mesh is cleaned up with the component. `PrototypeNightEnvironment` no longer replaces river renderers with the generic `Level 1 runtime` night material, preserving the custom river shader and its flow/wave/foam/reflection MaterialPropertyBlock. `StylizedSplineRiver` still uses the shared per-camera `AnimalVisibility` path. The working tree already contained the user's Level1 scene/material edits and `Level1MainRiverMesh.asset`; they were preserved. Unity recompiled/reloaded the edited scripts and a live Level1 Play Mode view showed the river rendered with its blue custom surface rather than the observed gray runtime material. The Console also contains pre-existing EventSystem `m_CurrentSelected` errors; no new river-specific error was observed. The Editor pipeline endpoint was unreachable for command probes, so unbaked-object, SplineRiverDemo, split-screen, Android and repeated memory-cycle checks remain pending.

## River runtime intersection foam depth — 2026-12-07

Diagnosed the remaining Play Mode foam issue: the active Mobile URP asset does not require a depth texture, and Level 1 cameras inherit that setting (`m_RequiresDepthTextureOption: 2`, `m_RequiresDepthTexture: 0`). `StylizedSplineRiver` uses `SampleSceneDepth` for object intersection foam, so the sample was invalid at runtime. `SplineRiver` now enables the depth option on the existing rendering cameras only when intersection foam is enabled, including later split-screen/network cameras, without adding cameras or render passes. Baked and runtime mesh UV0 remain unchanged for edge foam. Source/configuration checks passed; full rendered foam comparison for Demo, Level 1, Fox/Monkey, split-screen, Online and Android remains awaiting manual Play Mode/build verification.

## River foam depth callback correction — 2026-12-07

The previous per-render depth setup threw at the camera EntityId-to-int assignment before reaching the URP override. Removed the callback and configured the three Level1_Final camera components explicitly; the demo already requests depth. The river shader now compares sampled eye depth directly and treats the far plane as no contact. Edge foam still uses UV0, with noise modulating strength instead of eroding the width. A live pre-refresh probe reproduced nine old-code exceptions and showed 1,922 UVs and both foam flags enabled. The post-refresh scene probe timed out, so rendered acceptance and a clean post-fix Console remain pending.

## River water and foam refinement — 2026-12-07

Implemented Bitgem-texture-based river normal blending, shallow/deep color, opacity, independent edge and depth intersection foam controls. Saved demo opaque test objects and camera depth override. Unity rendered the demo and ShaderUtil reported no shader errors. The image shows object and bank foam. Interactive animation, moving objects, split screen, night vision and mobile remain pending. Details in Docs/Spline_River.md.

## Stylized Spline River — 2026-12-07

Implemented the editor-authored river strip, shared URP material, UV-driven foam and flow, per-knot widths, and mesh baking. Unity Package Manager resolved Splines 2.9.2. The standalone demo was saved and reopened in Unity 6000.6.8f1. Its mesh has 152 vertices, 150 triangles, 152 normals and tangents, and 43.07 m of sampled path length. ShaderUtil reported no errors for the assigned shader, and final Console status reported no compilation failure and zero current errors. Interactive knot edits, Play Mode rendering, night vision, split screen and mobile profiling remain to be verified. See [Spline River](Spline_River.md).

## Blockout Toolkit marker label visibility — 2026-12-06

Implemented an Editor-only `Show Marker Labels` toggle in Tools > Two Tails > Blockout Toolkit. The preference is stored with `EditorPrefs` (default on) and gates only the existing `Handles.Label` call in `BlockoutVisuals`; marker shapes, geometry, category visibility, selection, metadata and blueprint export are unchanged. The Scene View is repainted immediately when the toggle changes. Unity compile/runtime verification remains to be performed in the current Editor session.

Last updated December 6, 2026 (Malaysia time).

## Level 1 showcase builds and checkpoints — 2026-12-03

The showcase uses the existing Night Forest online entry and a separate offline split-screen scene. Android uses the same Relay flow with safe-area joystick, Jump and Interact controls, plus Up and Down when Monkey grabs a rope. In split screen or as online host, G toggles 35% player gravity for both players. PgUp and PgDn select adjacent puzzle entrances. Normal traversal records independent recovery points. Both scenes have ten scene-authored checkpoint pairs with tested ground and clearance.

Unity Play Mode observed two local viewports with no NetworkManager. A same-floor Fox jump measured about 1.37 m normally and 3.40 m in the lower-gravity mode. Repeating G restored the original value. Both Windows Development packages and the Android Development APK built with zero errors. The Windows archive contents and Android signature, ABI and packaged touch-control code were checked. Android runtime touch and Relay are awaiting a physical device. Build names, controls and remaining test coverage are in [the showcase handoff](Level1_Showcase_Builds.md).

## Level 1 Night Forest environment and direct online entry — 2026-12-02

Implemented the saved `Assets/Scenes/Final Scenes/level1_prototype.unity` copy from the existing Level 1 playable greybox at baseline `a6a8b57`. Added stylized surface and cliff meshes, a night sky, light and water dressing, and 229 imported visual instances for E01–E10. Existing Level 1 colliders and puzzle objects remain the gameplay source. The source greybox still provides the local split-screen baseline. The new scene uses Sessions + Relay and opens directly on the room panel. In development, T toggles lighting and Y toggles Fox Vision A/B without on-screen developer buttons.

Verified in Unity 6000.6.8f1: scene loads, 0 Missing Scripts, local Sanctuary spawns settle, environment has no added colliders, and an Editor Host created a real Relay room and copied the invite to the system clipboard. T/Y altered the expected local settings when injected through the Input System. The Windows Development build completed with 0 errors. Two separate Windows players created, joined and left a same-PC Relay room with separate profiles, correct player counts, and distinct Fox/Monkey views. Unity captures and marker-to-asset mappings are saved. See [the environment handoff](Level1_NightForest_Environment.md) for test scope and the build archive. Next: complete the two-player E01–E10 route and measure Windows/mobile frame cost.

## Animal night visibility registration — 2026-11-27

Fixed PrototypeNightEnvironment initialization to prepare MeshRenderer and SkinnedMeshRenderer, including inactive children. MonkeyPresentation registers all renderer descendants when a species visual is instantiated (player, remote presentation and lobby share this path). Runtime cloned night materials now preserve Base Map, tiling, offset and culling; PrototypeAnimalVision shader samples UV/Base Map. Previously skinned animals bypassed the night shader while ordinary MeshRenderer geometry used camera-specific visibility. No renderer enabled toggles, shared source material edits or layer changes were introduced; existing per-camera constants and visibility/light functions are reused.

Verified in OnlineTest Play Mode with Developer Lights=false and FoxNightVision=false: active skinned renderer used Two Tails/Prototype Animal Vision, layer 0/rendering layer 1. Controlled runtime preparation of all six prefabs retained their same-animal Base Maps and enabled renderers. C# compilation passed and ShaderUtil reported no shader errors. These are runtime binding checks, not screenshot/pixel acceptance. No interactive bright-dark-bright path, actual species exchange, Fox Vision rendered toggle, independent Host/Client or split-screen divergent-camera render acceptance completed. Next: complete those visual scenarios, including accessories and local-light occlusion. No commit/push.
## Monkey rope grip follow-up — 2026-11-27

Implemented runtime hand targeting while Monkey is on a rope. Previously Vine_Hang_Idle only supplied an authored pose with no continuous rope contact constraint. Presentation now aligns the visual to the rope tangent, moves only the visual so the mean hand position reaches RopeGripPoint, then solves both forelimbs toward adjacent grip points. The solver runs after the animation request in presentation, including climb-to-hang transitions; it stops automatically when IsOnRope clears. Player collision, rope momentum and release mechanics are unchanged. Unity compilation completed with no errors. Rendered swing transitions, palm orientation, collision clearance and Host/Client remain unverified. Next: exercise real grab/climb/swing/release and inspect side views.
## Elephant torso tuning — 2026-11-27

Updated Run, Interact, Jump_Start, Jump_Air, Jump_Land and Strike in place using AgentScripts/TuneElephantBody.cs. Added model-axis hips/chest/neck rotation and hips translation without scale curves. Run has 3.6 cm authored local heave and small pitch/roll; interaction and kick have weight shift; takeoff/landing have 5.5/6.5 cm local compression. Air stays at fixed height with light chest motion. Original gameplay movement and clip GUIDs retained. Unity authoring executed successfully; rendered gameplay and foot-contact acceptance remain pending. Body curves are rebuilt from rest each pass to avoid accumulating offsets.
## Elephant first animation pass — 2026-11-27

Implemented independent Elephant visual prefab, Generic Avatar, controller and 13 authored clips under Assets/Art/Finished Animation/Elephant. Only rest exists in Assets/Prefabs/Elephant.fbx; source FBX/importer untouched. Uses existing same-animal Preview_URP material and BakedMaterial.001_baseColor. Shared presentation supports Elephant player and lobby. Motor selects grip hold/step blends and successful local Strike requests the kick cue without delaying board destruction. Build script is AgentScripts/BuildElephant.cs.

Verified: Unity compilation completed without errors. Controlled Play Mode Animator selection returned all 11 requested states with Elephant-only clips, valid Avatar, root motion off and correct non-null Base Map; Push/Pull selected hold clips at zero GripSpeed. This is binding/playback verification, not visual acceptance. The normal runtime player probe did not produce a reliable sequence (species/state changed before follow-up sampling). Lobby exchange, live gait/jump/lever/Strike contact, pushing/pulling against actual boxes, death, skin floor/contact, scarf rendering and independent Host/Client remain unverified. Strike cue currently originates on authority; remote cue parity needs further work. Generated clips are first-pass candidates, not accepted finished animation despite requested delivery directory. Next: preview each pose, calibrate ground/contact, complete real gameplay and network checks before accepting delivery.
## Rabbit stable airborne follow-up — 2026-11-27

Restored Rabbit's intended state order: Jump_Start on takeoff, Jump_Air after the short takeoff window, and Jump_Start replayed once for an accepted second jump. Inspection of Rabbit_Jump_Air.anim confirms a 0.36 s rotation-only clip with Loop Time enabled. User specified keeping source frames 2–4 and looping that segment. The Editor is currently unreachable, so the clip has not yet been cropped or seam-checked. Completed follow-up: Unity API froze all 168 curves at source frame 3 (60 fps), holding the selected airborne pose in a 0.6 s loop with no animated vertical motion. GUID retained. Editor connection succeeded outside the sandbox; prior unreachable reports were sandbox-related. Rendered gameplay acceptance remains pending.

## Rabbit jump presentation — 2026-11-26

Rabbit briefly plays Jump_Start on takeoff, then returns to Jump_Air; an accepted second jump reports Rejump briefly and restarts Rabbit_Jump_Start once. Other species' jump routing is unchanged. The runtime selection was code-checked, but a live Play Mode jump trace has not yet been observed. See the 2026-11-27 follow-up for the current stable-air pose work.

## Rabbit Idle reference skeleton — 2026-11-26

Replaced the adjusted seated pose in Rabbit_Seated_Idle with the original Bunny_character neutral pose across 41 matching bones. Added only a 0.4-degree lower spine breathing cycle and visual floor compensation. Unity sampled the 2.6 s loop with less than 0.4 mm difference between sampled front and rear toe heights and no head rotation change. Source skin weights and ribbon-area upper-body pose were retained. Gameplay rendering remains unchecked.

## Rabbit seated posture and ribbon — 2026-11-26

Adjusted Rabbit_Seated_Idle to raise the head and straighten the back using coordinated torso motion, retaining the breathing loop. Unity pose sampling measured about 0.11 m of head lift before floor compensation. No ribbon bones or weights were edited. A UV-based upper rear ribbon proxy measured approximately 2.4% edge-length change at the 95th percentile, with isolated edges around 15%. The proxy does not confirm zero stretch or in-game clearance. Side-view visual acceptance remains pending.

## Rabbit seated gameplay idle — 2026-11-26

Replaced the former standalone Rabbit_Idle clip with Rabbit_Seated_Idle, a 2.6 s forward-facing seated breathing loop. Verified the existing Rabbit Idle state plays the new clip and removed the old standalone asset. Unity sampled 25 poses and measured near-zero floor deviation. Lobby Sit remains separate.

## Rabbit standing and landing pose — 2026-11-26

Adjusted Rabbit_Idle and Rabbit_Jump_Land to lift the head and reach the forepaws down and slightly forward. Recalibrated the animated skin floor after the edit. Unity midpoint samples had mesh floor Y=0.000 and front-to-rear toe bone differences of 0.048 m in Idle and 0.032 m in Jump_Land. The newly enlarged presentation scale was retained. Rendered gameplay remains unchecked.

## Rabbit visual size — 2026-11-26

Increased Rabbit prefab scale to 1.3 and compensated the player-only half-size placeholder mount in presentation. Recalibrated six grounded clips against skinned vertex heights. The player-mount Idle comparison measured Rabbit 0.384 × 0.976 × 0.984 m and Fox 0.634 × 1.785 × 1.664 m. Rabbit mesh min Y was 0.000 m at the visual anchor. CharacterController settings were unchanged. Interactive crawlspace visibility remains unchecked.

## Rabbit visual, animations and double-jump cue — 2026-11-26

Delivered Rabbit prefab, Generic Avatar, textured material binding and nine action states. SplitScreen confirmed Lobby Sit and the normal Fox-to-Rabbit exchange with a 1.0 m collider. A controlled Play Mode presentation probe confirmed Idle, Run, Jump_Start, Jump_Air, Rejump and Jump_Land playback and a zero world offset between visual anchor and Player Root. The natural input trace did not capture a successful jump. See the audit for gameplay checks remaining.

## Otter limb and Beaver torso Run tuning — 2026-11-26

Adjusted rotation curves on 16 Otter forelimb and hindlimb nodes using Beaver stepping as a reference, leaving Otter torso and tail curves intact. Changed only Beaver hips and chest rotations. Both controllers retain the existing 0.533 s loops. Unity pose sampling measured a zero-degree Beaver seam and a 3.54-degree maximum whole-rig Otter seam. Rendered gameplay remains unverified.

## Beaver Run from Fox paw trajectories — 2026-11-26

Replaced the independent stride curves with sampled Fox paw trajectories and pelvis timing, baked through constrained Beaver leg chains. Kept the Beaver visual at 1.7 and the existing 0.533 s Run loop and GUID. Unity sampled 96 poses with mesh minima from 0.003 to 0.016 m relative to the anchor. The largest deviation from a requested paw target was 0.116 m under the joint limits. Rendered gameplay remains unverified.

## Beaver Run stride articulation — 2026-11-26

Refined the existing 0.533 s Beaver Run loop with larger strides and separate upper limb, lower limb and paw curves. The first and last keys share the same pose and slope. At visual scale 1.7, 96 Unity samples placed the lowest mesh point between -0.006 and +0.016 m relative to the visual anchor. Rendered gameplay was not checked.

## Beaver Run from Otter — 2026-11-26

Baked Otter_Run timing and joint motion onto 24 matching Beaver bones, centering the motion on Beaver's rest pose to avoid importing Otter's standing offsets. Kept the existing Run asset GUID and Beaver visual scale of 1.7. Unity verified the 0.533 s loop and sampled mesh minimum Y of -0.007 to +0.018 m across 64 frames. Rendered gameplay was not checked.

## Beaver visual scale and ground pose — 2026-11-26

Set TwoTailsBeaverVisual root scale to 1.7 uniformly. Rebuilt Idle and Run from Beaver's native rest pose after Unity found transferred rear leg deviations of 73° and 101°. New sampled maxima are 1.5° and 16°. Recalibrated visual-skeleton height for Idle, Run, Sit and grip actions. At the new scale, the sampled mesh floor offsets are +13 to +15 mm for Idle/Run and -31 to -21 mm for the grip steps, relative to the visual anchor. Rendered gameplay acceptance is pending.

## Beaver proportions, origin and grip blends — 2026-11-26

Rebuilt the existing Beaver visual prefab with the natural Beaver_character mesh and rig, baked motion onto that rest skeleton, and added grounded skeletal height compensation. Unity measured grounded clip mesh minima from -0.006 to +0.016 m relative to the visual anchor. Restored normal Lobby swap and observed the live Beaver_character Animator with Beaver controller. Forced Animator speed tests selected Beaver hold and step motions only. Controlled wood handlers passed pickup/place/reclaim/place. Interactive grip, side views and repeat Lobby Sit verification remain pending.

## Beaver visual, animation and dam cues — 2026-11-26

Delivered Beaver Generic Avatar, textured visual prefab, Animator and 12 states. Reused its six source actions and authored six missing actions. SplitScreen verified Lobby Sit, Fox-to-Beaver exchange and a controlled pickup/place/reclaim/place sequence through the actual gameplay handlers with correct inventory and dam progress and the expected animation requests. Rendered contact and independent Host/Client verification remain pending. See the animation audit.

## Monkey forepaw orientation — 2026-11-26

Unity pose sampling found backward-pointing forepaws early in Monkey Climb_End and upward-pointing forepaws in Push. Baked bilateral wrist compensation into the existing Climb_End and four Push/Pull clips, and added wrist alignment after mantle reach IK. At 27 samples per clip, both forepaw toe vectors had a forward component of at least 0.91. Side-view gameplay acceptance remains pending.

## Three-animal grip poses and Monkey mantle — 2026-11-26

Updated the existing Push/Pull states for Monkey, Fox and Otter with low-head push, raised-head pull and box-displacement blend input. Sampled the original Mixamo Braced Hang To Crouch FBX and hand-authored an in-place Monkey Climb_End. In SplitScreen, controlled top-edge tests on Air Catch Vine and Vine Wall each entered mantle and finished about 0.010 m from the authored landing in 43 steps of 0.02 s. At the real Weight 2 box, a controlled probe confirmed Push, Pull and release to Idle for all three species. Side-on paw contact and interactive gait sequences remain unverified. See the animation audit for scope.

## Otter locomotion and Fox/Otter grip gait — 2026-11-26

Baked Fox Run and three jump phases onto the Otter rest skeleton. Fox and Otter now blend grip poses and stepping from measured player displacement. Otter ascent pitches the visual along upward travel and smooths back at the surface. Unity inspected all four blend trees and rotation-only baked clips. A controlled SplitScreen pool dive reached Y=-3.0, but the ascent trace contained no visual samples. Full gameplay grip, locomotion and ascent visual acceptance remains pending.

## Otter animation and water presentation — 2026-11-26

Delivered 15 Otter-rig actions, the Otter Animator, Generic Avatar and textured prefab in Assets/Art/Finished Animation/Otter. The existing swimmer now reports surface and underwater motion through the normal species presentation. Unity sampled all clips and the SplitScreen pool probe observed entry, floating playback, movement and dive requests, submerged hold and return to the surface. The normal lobby exchange and rendered character acceptance remain pending. See the animation audit for timings and test scope.

## Fox paw lever and blend follow-up — 2026-11-26

Fox presentation now waits for an active Idle/Run blend before submitting the opposite locomotion request. Accepted lever use passes the actual lever to the paw solver. The ordinary interaction clip supplies the underlying pose and the left foreleg follows the moving handle grip. Door demand remains immediate. Unity loaded the revised scripts. The Play Mode scene returned to OnlineTest without a spawned player after the SplitScreen load attempt, so normal lever use, gameplay transition timing and recording remain unverified.

## Fox scale and animation corrections — 2026-11-26

Fox visual scale is 1.22. The controller uses a rotation-only Interact and a stable Push pose. Active grips override grounding-derived airborne motion; the Fox presentation can enter landing immediately from either airborne animation. In OnlineTest Play Mode a temporary side-by-side prefab probe measured near-zero visual floor offsets and sampled 13 Interact poses with zero bone position or scale change. Host start hit a Netcode missing NetworkManager exception and the alternate port reported timeout, so live player sequences and lobby swap remain unverified. See the audit.

## Fox visual and Animator — 2026-11-26

Implemented the independent Fox prefab, Generic Avatar and controller under Assets/Art/Finished Animation/Fox, with the existing player/lobby species presentation and network motion path. OnlineTest localhost Host showed the Fox Idle take, Fox Base Map, and mesh minimum Y=0.032 against player anchor Y=0.040. See the animation audit for clip mappings and outstanding gameplay checks.

## Monkey contact and grip block follow-up — 2026-11-26

Implemented wall-normal alignment and a visual standoff in MonkeyPresentation. PrototypeMotor clears wall and rope attachment when gripping and keeps Push selected with neutral input. PrototypeGripBlock now checks support, sweeps downward under gravity, releases grips while falling, replicates position and airborne state, and resets below its start height.

Verified Unity loaded the revised code and OnlineTest localhost Host swapped Fox to Monkey via the lobby display. Runtime diagnostic lifts of both original scene blocks from Y=0.550 to Y=2.550 settled at Y=0.551. Directional wall limb contact, mantle, vine and rope constraints, push head contact, player-driven edge and respawn checks, and independent Client acceptance remain pending. See the animation audit for scope.

## Monkey below-floor follow-up — 2026-11-26

**Implemented:** MonkeyPresentation now recalculates the model wrapper's local position from the Player root every frame. This handles changes to the capsule Visual mount position or scale after instantiation, including the swap transition, without moving the Player root or changing collision/network components.

**Verified in the live OnlineTest Host:** Before reload, Player root Y was 0.040 and CharacterController was grounded, but the Monkey wrapper local Y was -5.000 and its skinned feet were at Y=-3.960. Setting the wrapper to the root-relative Y=-1.000 immediately put the feet at Y=0.040. After leaving and restarting Play Mode, a new localhost Host exchanged Fox for Monkey through the Monkey Display (`Now playing Monkey`). The fresh source kept wrapper local Y=-1.000; subsequent samples showed the skinned feet matching the moving Player root (Y=3.761 and 3.420 during airborne motion). Animator Apply Root Motion remained false. The Player root, collision settings and network root were not edited. An independent Client view and an interactive on-ground screenshot remain unverified. No commit or push.

## Monkey swap visual correction — 2026-11-26

**Implemented:** `MonkeyPresentation` now places its model wrapper at the Player root in the Visual mount's local coordinates, keeps its local rotation aligned, and hides both the capsule renderer and child `FacingMarker` while Monkey is selected. The Player transform, CharacterController and network position are untouched.

**Verified in SplitScreen Play Mode:** The original regression measured Monkey model feet at the Player root Y and the yellow FacingMarker visible. After correction, initial Monkey feet and root both measured Y 0.04, with the marker hidden and Animator root motion disabled. Swapping Monkey to Otter restored the capsule and marker, and swapping back produced feet Y 0.04 with the marker hidden. The Player root displacement from the species swap was zero.

**Online limit:** An attempted Direct Host check in the current Editor did not reach a spawned player. The scene reported `CanStart=false`, and its Console then filled with unrelated `CooperativePuzzle.Paint` null references and `PrototypeOrbitDrag` EventSystem selected-object exceptions. Play Mode was stopped. Host/Client visual parity remains unverified in this correction; the same `MonkeyPresentation` component is used by both local and network Player prefabs through `PrototypeAnimal`. No commit or push.

## Playable animal animation audit and test actions — 2026-11-26

**Implemented in isolated assets:** Blender 5.3 generated `Fox_Interact_test_v1` and `Monkey_Climb_Loop_test_v1` on copies of their original rigs. Versioned `.blend` and FBX files are under `Assets/Art/AnimationTests`; sampled pose previews and an interactive frame viewer are under `Docs/AnimationPreviews`. The original FBXs, scenes, and playable Prefabs were not changed. See [the six-animal clip audit and proposed poses](Playable_Animal_Animation_Audit.md).

**Verified in Blender and the live Unity Editor:** Both actions rendered on their own skinned models. Unity imported each as Generic with a valid Avatar and one named clip. Fox Interact is nonlooping, 0.71 s; Monkey Climb_Loop is looping, 1.00 s, with a 0.000-degree sampled first/last front-foot pose difference. Sampling temporary Unity instances moved the left front foot by 0.170 m (Fox) and 0.293 m (Monkey). The captured Console cursor had one pre-existing error and no new entries during import. This confirms asset import and bone playback, not animation in the game.

**Needs repair and next step:** Monkey's first-pass climbing motion still reads too much like ground locomotion in the preview. The playable Prefabs currently use capsule Visuals and have no Animator; the motor's motion signal has no presentation listener. Review the preview direction and unresolved gameplay triggers before revising Monkey, wiring copied visuals/Animator presentation, or making the remaining clips. In-game animation, two-player presentation, and physical-device checks are pending. No Unity version/package change, commit, or push.

## Goals and development environment

Two Tails is a mobile two-player cooperative animal puzzle game. Players combine complementary animal abilities to solve environmental puzzles and rescue wildlife. The [Project Roadmap](https://app.notion.com/p/4120be84637f81958a18f28aabcaf369) describes the prototype scope and task order. The [Agent Operating Guide](https://app.notion.com/p/4120be84637f8140aa04c1aea2b376a7) describes where to save project decisions and development journals.

- **Verified in the repository.** Unity `6000.6.8f1`, revision `237b6593792b`, in `ProjectSettings/ProjectVersion.txt`. The project uses Universal RP.
- **Reported by the user.** Development on Windows 11 with JetBrains Rider. The available test phone is an iPhone. The Rider package is verified below. Rider configuration and the iPhone deployment path have yet to be verified.

### Package inventory

Rechecked `Packages/manifest.json` and `Packages/packages-lock.json` on November 14, 2026; no packages changed. Transport, Services Core, and Authentication resolve transitively.

| Package | Status |
| --- | --- |
| Input System (`com.unity.inputsystem`) | Installed `1.20.1` |
| Universal RP (`com.unity.render-pipelines.universal`) | Installed `17.6.0` |
| JetBrains Rider integration (`com.unity.ide.rider`) | Installed `3.1.0` |
| Unity Pipeline (`com.unity.pipeline`) | Installed `0.10.0-exp.1` |
| Netcode for GameObjects (`com.unity.netcode.gameobjects`) | Installed `2.13.3` |
| Unity Transport (`com.unity.transport`) | Resolved `6.6.0` |
| Multiplayer Services (`com.unity.services.multiplayer`) | Installed `2.4.1` |
| Services Core (`com.unity.services.core`) | Resolved `1.18.0` |
| Authentication (`com.unity.services.authentication`) | Resolved `3.8.0` |
| Multiplayer Play Mode (`com.unity.multiplayer.playmode`) | Installed `3.0.0` |

## Completed work and evidence

**T01 — Project foundation: reported complete by the user.**

- **Implemented in the repository.** The Unity project, URP settings, initial scene, and Git history are present. `ProjectSettings/EditorBuildSettings.asset` includes `Assets/Scenes/SampleScene.unity` as an enabled scene.
- **Verified in the November 8 live Editor check.** Unity Pipeline returned `SampleScene` as the active scene, with `Main Camera`, `Directional Light`, and `Global Volume` as roots. The Editor was idle, reported no script compilation failure, and showed zero current Console errors.
- **Verified in the Editor log.** `Logs/Editor.log` recorded a successful Windows player build at 10:02 PM Malaysia time on November 8. Launching that build and opening a Unity script in Rider were not independently tested during these checks.
- **Git reference.** Local `main` and the cached `origin/main` reference both pointed to `f2640f5` (`Add: Added folders for organization`). The remote was not queried.

## Current task and outstanding work

**Current: animal mechanics pass (2026-11-14).** Implemented the requested visibility/UI corrections, walkable animal exchanges, Otter swimming and Beaver dam test areas. T07-D expansion is paused and T08 is deferred. See [animal mechanics and evidence](Animal_Mechanics.md) for verified scope and remaining acceptance.

**Resolved T04 localhost connection follow-up (November 9, 2026).** The Windows player log identified the T03 executable, and the Editor Host logged `NetworkConfig mismatch`. The old network scene disabled NGO scene management and the current T04 scene enables it. A matching independent T04 Windows QA client connected to the live Editor Host on `127.0.0.1:7777`; both processes reported two players. The current T04 Windows player was opened for manual use. See [T04 network puzzles](T04_Network_Puzzles.md) for the executable path and rebuild steps.

**T02 — Local greybox.** Reported complete by the user. The scene has independent lever and two-plate doors, a P1 orbit and zoom camera, an English HUD, and an Editor/Development-only P2 test character. See [Prototype Greybox](Prototype_Greybox.md) for configuration, asset conventions, and acceptance checks.

- **Implemented.** The lever toggles its door and the plates use distinct-character AND occupancy to control a separate door. Both doors reverse smoothly. The camera supports wheel and pinch zoom without changing FOV.
- **Verified.** Current Play Mode probes passed the plate truth table and occupancy cleanup, lever input and reversal, independent doors, panel collider recovery, and desktop wheel zoom with UI isolation and obstruction recovery. A prior non-development Windows player launched the prototype with only one active character and no active P2.
- **Awaiting testing on a physical device.** Confirm the iPhone build, signing, and installation path. Verify pinch, simultaneous touches, the safe area, and background/resume.
- The prototype uses installed Input System `1.20.1` and uGUI `2.6.0`.

**T03 — Local Host/Client movement.** Reported fully accepted by the user. NGO automatically spawns one player per approved connection. Owners drive movement, the root position and visual yaw replicate, and the server assigns both player slots. See [T03 local networking](T03_Network.md) for setup and validation.

- **Verified.** Editor Host and independent headless Windows Development Players passed three connection, disconnect, and rejoin cycles. Both owners' movement and visible facing replicated. Late-join position, color, independent camera state, capacity rejection, wrong-port recovery, and local greybox regression passed.
- **Historical evidence scope.** The recorded T03 automation used headless Windows Development Players. It did not independently test physical-device touch.

**T04 — Network puzzles.** Reported complete by the user. [T04 network puzzles](T04_Network_Puzzles.md) records the implementation and acceptance tests. The independent Lever and two-plate doors use server-write state. A server-only trigger proxy lets the Host detect the remote player's plate and passage occupancy.

- **Verified.** Editor Host and independent headless Windows Development Client passed the Lever and two-plate tests, including rejection/cooldown, late join, disconnection cleanup, three rejoin rounds, and synchronized anti-crush pause/resume. Editor input and local Lever regressions passed.
- **Awaiting interactive and physical-device testing.** Two visible windows, touch controls, and a join during an in-progress door transition remain manual checks.

**T05 — Online Relay rooms.** Implemented in the network prototype. Online Relay creates private two-player Sessions and joins by Session code. It uses separate cached test identities, gates the gameplay UI on a connected local NGO player, and shares the existing player and puzzle authority. Direct Test remains available from the idle menu. See [T05 online rooms](T05_Online_Rooms.md).

- **Verified in the live Editor.** The existing Two Tails cloud project initialized against `production`, signed in anonymously, created a room with a code and one NGO player using `RelayUnityTransport`, and returned to Ready after deleting the room.
- **Verified with independent processes on one PC.** The Editor and a headless Windows Development Player completed three two-player Relay rounds with distinct identities. Copy, bad and deleted codes, capacity, rejoin, Host process loss, cancellation, and Direct after Relay passed. Scripted poses verified owner replication, both Lever owners, the two-plate gate, passage blocking, occupancy cleanup, and late-join door state.
- **Verified delivery build.** `Builds/T05_Windows/TwoTailsOnline.exe` was built from Windows Network Prototype without the temporary probe, with zero errors and warnings. The online scene has zero Missing Scripts.
- **Awaiting interactive and physical-device testing.** Repeat the input and camera checks in two visible windows. Test physical network interruption and two separate networks. iPhone deployment remains pending.

## T06-A — Mobile readiness

**Implemented:** existing room UI enlarged for touch; input editing isolates movement/camera, pause clears local input and virtual controls, foreground checks reuse existing network cleanup. Landscape-only IL2CPP/ARM64 iOS Development profile and export menu added. Mobile FPS target is 30; desktop configuration retained. See [mobile readiness and Mac handoff](T06_Mobile_Readiness.md).

**Verified:** pre-export C# compilation had zero errors/warnings; live scene had no Missing Scripts. Four aspect layouts, compact input layout, synthetic pause/pinch/reset probes, Direct Host and Relay create/leave/Direct smoke tests passed within the documented scope. Windows exported an Xcode project to ignored `Builds/iOS/Prototype`. Export is not native compilation or installation.

**Reported by the user:** iPhone 15 Pro running iOS 26.5; no Mac. T03/T04 and T05 core/same-PC Relay have user acceptance. **Awaiting testing on a physical device:** iOS native build/install, multi-touch, keyboard, clipboard, background networking, cross-network and performance. Baseline commit `38f6ba4`; T06 changes are uncommitted.

## Next steps and acceptance criteria

1. Follow [T06 mobile readiness](T06_Mobile_Readiness.md) for Mac/Xcode signing and iPhone checks.
2. Run remaining physical-device and interactive checks in [T04 network puzzles](T04_Network_Puzzles.md).
3. Run the remaining T05 interactive and cross-network checks with the same Windows Development Build on both machines. iPhone installation and physical input validation remain separate.

## T07-A delivery (2026-11-10)

Implemented separate MainMenu, SplitScreen and OnlineTest scenes, a Windows Friends Test profile, development-only offline entry, two independent cameras and per-viewport HUD, reserved Jump bindings, and cleanup back to menu. Baseline scenes, network ownership and puzzle validation code remain unchanged. See [friends test instructions](T07_Friends_Test.md).

Verified: zero-error/warning compile, successful Windows x64 Development Build; initial headless executable startup log contained no exception; final build was regenerated after the camera adapter adjustment (not an interactive graphical test). Live Editor measured two actors, 50/50 camera rectangles, preserved 54-degree FOV, one AudioListener, no network manager in Local. W/arrow state injection isolated motors. Distinct actors on separate plates opened the door; P1 and P2 validated Lever interactions succeeded. P2 camera probe rotated only P2 after explicitly resuming the background-paused Editor. Local -> menu -> Relay Connected (one player) -> menu -> Local completed, then another local re-entry kept two actors/one listener/zero Missing Scripts. No UGS/Relay operation is called by Local, but no physical internet-disconnection test was performed.

Distribution: `Builds/TwoTails_Friends_T07A_Windows.zip`, full runnable dependencies and README; private cache folders and Unity DontShip backup omitted. Not sent to anyone.

Pending: interactive mouse/resize and keyboard rollover, physical P2 interaction-key input and full plate truth table regression, actual non-development executable entry denial, two-instance Relay join/rejoin/puzzle regression on this build, different-network friends acceptance, Android physical device tests. Historical T03-T05 results do not substitute for these checks. No jump/climb/night vision/new puzzles implemented. No commit/push.

Follow-up verification (2026-11-10): final rebuilt Windows executable launched headless; startup log had no exception. Main Menu screenshot inspected in Editor: Local Play, Online Play, Quit and version label visible without overlap. This does not verify interactive executable input or two-instance networking. Test processes stopped; Editor left out of Play Mode.

## T07-B (2026-11-10)

T07-A is now **reported complete by the user**. **Implemented:** Fox/Monkey identity (Weight 2), server-slot identity assignment, jump inputs/mobile button, shared Motor jump/climb, explicit vine surface, test geometry, optional motion events and network presentation state. **Verified:** compile and Windows build; local component edge-case probes and injected Space/Enter callbacks; independent Windows Client Monkey climb observed on Editor Host. See [animal ability evidence](T07_Animal_Abilities.md). **Pending:** complete interactive/Relay regression, friends across networks and Android physical-device tests. Existing owner movement authority is retained; no movement anti-cheat claim. No commit/push.

## T07-C (2026-11-11)

**Implemented:** per-follow-camera Fox/Monkey world-space night visibility in SplitScreen and OnlineTest, ordinary shadowed spot lighting, development-only local daylight toggle, suspended vine with airborne catch, and corrected online touch Jump creation/binding. Baseline scenes and package versions retained. T07-B's previous mobile-button claim was not supported by the actual OnlineTest hierarchy; corrected in this task.

**Verified:** Editor night/day same-position screenshots; ascent/descent climb component probes clear vertical speed; ground/Fox/back/side rejection and reset; saved scenes have zero Missing Scripts. Windows Development build succeeded. Independent headless Client jumped/caught/climbed to y=3.93 and Host observed its final position; this was Direct, not Relay. Build has an existing DEVELOPMENT_BUILD deprecation warning; Client logged Unity diagnostic endpoint timeouts. See [T07-C setup and evidence](T07_Night_Vision.md).

**Pending:** full human-control regression, rendered two-window identity/night comparison, Relay/cross-network regression, actual non-development executable check, Android/iPhone rendering and multi-touch. Future opposed tablet layout is recorded only. No commit/push. Next: manually accept the T07-C checklist and physical touch behavior; do not treat component probes as device acceptance.

## T07-C supplement / T07-D / T07-E (2026-11-11)

**Implemented:** URP Lit/PBR night pass with low cool shape-dependent fill, independent development Fox A/B and local daylight; three cooperative areas in actual SplitScreen/OnlineTest entrances. Switchback and Bridge lock after distinct-player handoff. Counterweight uses explicit 2/1/1 crates, controlled pushing/riding and 4/4 lock. Shared offline/server rule engine plus persistent network snapshots; independent reset tiles. Existing baseline scenes/inputs/abilities retained; no version upgrade or commit/push.

**Verified:** zero-error compile; matched-view Editor night A/B screenshots; automatic actual-controller traversal of both relay routes; interrupt/reset/retry; crate pushing, weight imbalance, passenger movement and balance lock. Gate anti-crush and per-area reset isolation. Existing Lever/AND/jump/air-catch/pause/exit regression and two cameras/one listener. Windows Development build succeeded. Two independent Client runs through real Sessions Relay completed all three key Client operations, with Host Fox/Client Monkey then swapped identities. Developer light states remained process-local. Disconnect timeout cleaned occupancy/attempts, new room/rejoin kept two actors, normal Host leave returned Ready/idle.

**Pending / awaiting physical device testing:** graphical Windows executable automation was blocked by Computer Use app-approval timeout; headless results are not graphical acceptance. Different-network friends tests, Android touch/performance, rendered swapped-role Client view, full late-join/reset matrix and exhaustive lag/crush cases remain pending. Mobile URP additional-light shadows are disabled; desktop visual evidence does not validate mobile parity. See [cooperative tests and exact evidence](T07_Cooperative_Tests.md) and [lighting diagnosis](T07_Night_Vision.md). Next: manual graphical and physical-device acceptance, using the final complete Builds/CooperativeTest folder.

Final evidence: final Windows rebuild after label-spacing changes succeeded; current running SplitScreen audit found 0 Missing Scripts, 0 broken serialized references, 0 unsupported materials and exactly 3 puzzle controllers. Editor was left in the observed Play Mode state to avoid interrupting possible user testing. Base commit d289c71; no new commit. Decision journal: https://app.notion.com/p/4140be84637f81219726d6a77589e090


## Animal mechanics pass — 2026-11-14

**Implemented:** strict Monkey PBR/transparent/world-label masking with greybox near-view occlusion; Fox-only brightness/gamma; corrected Jump/Interact placement and contextual Dive/Surface; server-validated lobby animal/position exchange; Otter swimming; Beaver unique-log inventory and dam; authoritative rising water; ordinary pool and ramp reservoir; synchronized developer reset. Existing scene/prefab/action GUIDs and the user's uncommitted NetworkSession identity code were preserved. Unity and package versions unchanged. Base commit inspected: `e55d69f`; no commit/push.

**Verified:** final compile and Windows Development Build; both saved scenes zero Missing Scripts/broken references; controlled Fox brightness change produced zero pixel difference in Monkey's matched world crop. Local swap/concurrency/inventory protection/swim probes passed. An independent Windows Client over Sessions + Relay completed the actual collect/deposit/raise-water/swim/exit path, normal Leave/Join persistence, repeated Client resets and unspent-log return. Existing network Lever/AND gate and local Jump/airborne Monkey catch probes passed. Final local menu re-entry had 2 actors, 2 cameras, 1 listener, fresh Console 0 errors/warnings. Detailed evidence and its limits are in [Animal_Mechanics.md](Animal_Mechanics.md).

**Known limits:** the automated Client was headless, not a rendered two-window graphics test. Two earlier auto-positioned swap-back requests were rejected; focused and subsequent complete runs passed, but the earlier rejection cause was not captured. Abrupt Client process termination can leave cloud membership temporarily conflicting (`SessionConflict`); normal Leave/Join passed. Mobile URP additional-light shadows differ from the PC profile. Owner-authoritative movement and BoxCollider-based near-view occlusion retain their documented limitations.

**Awaiting testing on a physical device:** Android/iPhone multi-touch, graphics/shadow parity, performance and real different-network play. **Next acceptance:** interactive controls/UI, rendered online views after swaps, all-angle blackout/wall occlusion, simultaneous peer exchanges under latency. Continue animal mechanism acceptance; do not resume T07-D expansion or T08 without a new request.

Build: `Builds/FriendsTest/TwoTails.exe` plus its complete sibling folder. Editor left at `Prototype_MainMenu`, outside Play Mode; QA processes and rooms closed.

## Near-view rendering follow-up (2026-11-18)

Implemented an independent fixed diffuse near reveal for ordinary animals. The original player-origin visibility rays used every nearby solid BoxCollider and therefore projected moving occlusion silhouettes, even without a player light. The prototype now restricts the ray blockers to wall, divider and door/gate objects using the current scene naming convention. Ordinary props still use camera depth and real light shadows. New room barriers must follow that convention or receive explicit blocker authoring in a future pass. The ordinary-animal PBR scene light contribution no longer scales with the player radius.

Verified: source inspection and git diff whitespace check. Unity CLI reported the Editor unreachable. Unity 6000.6.8f1 batch startup exited 1 before import with a refused licensing IPC connection and an ERROR_SUCCESS assertion (Logs/TweaksVerify.log). Shader compilation and rendered Local/Online acceptance remain pending. Contextual Beaver HUD, per-slot build/reclaim and reversible water are not present in this checkout. The untracked ACTIVE_TASK.md checklist describes work that could not be confirmed in the current source tree.

## Beaver and near-view tweaks — 2026-11-18

**Reported complete by the user:** the pre-tweak blackout and local lighting, lobby exchange, and Beaver pickup/deposit baseline. Rabbit and Elephant follow this acceptance round.

**Implemented:** retained the pending fixed diffuse near reveal and wall-only occlusion correction. Added per-view Beaver inventory, contextual Pickup and Build/Surface, persistent slot-to-log IDs, ordered build/reclaim, runtime depth-tested outlines and reversible authoritative water. The shared test dam now sits on the dry apron. Existing GUIDs were retained. Base 8c6a1b2.

**Verified after the earlier blocked startup:** live Editor shader inspection and fixed-camera rendered reveal comparison, local Play Mode swap and complete dam loop, online HUD and active-swimmer reset in an Editor Host, and successful Windows Development Build. An independent matching Windows Client over Direct completed the dam loop and duplicate-request checks. Host observed the same completed state. A fresh Client received the retained result after the old slot released. See [November 18 evidence and Inspector configuration](Animal_Mechanics.md#november-18--beaver-and-ordinary-animal-tweaks).

**Next acceptance:** interactive controls and rendered online view, Fox and wall/transparent occlusion at additional angles, Relay and different networks. **Awaiting testing on a physical device:** mobile touch and performance.

## Night lighting follow-up — 2026-11-18

**Implemented:** in `PrototypeNightEnvironment`, night mode temporarily disables realtime shadows on the scene lights and the PC URP Screen Space Ambient Occlusion feature. Developer Lights and component teardown restore their captured original modes. No scene or shared Renderer asset was edited. `Local Light Fade Width` (default 0.2) now smooths the visibility mask used by opaque/transparent night rendering. The existing camera-local near reveal, local lights, and Fox controls remain.

**Cause verified:** the loaded SplitScreen scene had eight realtime `Soft` shadow lights (including the Lever, dam, pool, route and lit-area lamps); the directional daylight was also `Soft` but is disabled at night. The scene has a null LightingDataAsset, ruling out assigned baked lightmaps. PC Renderer has an active SSAO feature (intensity 0.4, radius 0.3), explaining additional contact darkening. Live object-ray blocker filtering only handles the player-centered reveal and was not the floor projection source.

**Verified in the live Editor:** successful Unity script compile with 0 errors and two pre-existing `UAC0009` probe-script warnings; fresh Console after tests had 0 errors/0 warnings. Runtime reflection confirmed all eight night shadow modes `None`, PC SSAO inactive, Developer Lights restoration to `Soft`/active, and reapplication on return to night. Captured Game View with the LeverDoor open and closed; the moving panel collider stayed enabled. Existing Beaver flow was exercised through its handler: collected 3 logs, built all 3 slots, reclaimed the middle slot and restored its outline, observed water target reverse from 0 to -4, then rebuilt and restored target 0. Play Mode state was discarded; Editor returned to `Prototype_MainMenu`. See [night lighting evidence and settings](Animal_Mechanics.md#november-18--night-shadow-and-light-edge-follow-up).

**Awaiting user validation:** walking around a fixed object while observing both live split views, multiple local-light edge positions, rendered Online/Relay view isolation, a Windows Development player, and mobile URP parity. No physical-device, Relay or player-build visual test ran in this task. No commit/push.

## Rabbit and Elephant — 2026-11-19

**Implemented:** Rabbit collider and two-jump movement, Elephant weight, guided push and Strike, four lobby displays, replicated and resettable course state, and shared graybox geometry in SplitScreen and OnlineTest. See Animal_Mechanics.md for dimensions, controls and entrance.

**Verified:** cached Roslyn source compilation and analytical jump/geometry checks. **Pending:** full Unity import and NGO postprocessing, Play Mode measurement and gameplay regression, and Host/Client validation. Pipeline could not reach the Editor and batch mode stopped before import (Logs/RabbitElephantCompile.log). T07-D and T08 remain paused.

### Saved course and HUD lifecycle

Both prototype scenes now contain the two display objects and the course in Edit Mode. Animal Mechanisms binds serialized scene references, uses the Heavy Gap Block's saved position as the reset origin and keeps its existing network snapshot for offset and board state. The historical runtime builder remains available as fallback.

The local historical Editor log records PrototypeNetworkPuzzleHud.Update (old line 32), AnimalMechanicsActor.HasStrikeTarget (21), AnimalMechanicsWorld.FindTarget (121), then Component.transform on a destroyed actor. The HUD now clears its player bindings when there is no spawned local player and when disabled, and respects Unity destroyed-object checks. The exact historical trigger sequence was not reproduced.

Verified through the live Editor: saved and reopened both scenes and found all three children. In SplitScreen Play Mode there was exactly one of each; invoked Reset and requested exit. The Pipeline connection dropped during the subsequent online verification attempt. Online Host/Client, full animal gameplay checks and repeated exception regression remain pending.

## Elephant free push follow-up — 2026-11-19

Implemented a separately authored free push test block in both prototype scenes. The guided gap block remains available. The new kinematic Rigidbody and BoxCollider allow Elephant-only movement with an individual delayed fall respawn. Dam slot outlines now render white. Unity script compile succeeded with no errors and Edit Mode checks found one test block in each scene. Physical play and online synchronization are pending. Details and Inspector settings are in Docs/Animal_Mechanics.md.

## Elephant push corrections — 2026-11-22

Implemented bidirectional gap-block pushes, actual support sensing, falling and individual respawn in the authoritative Animal Mechanics snapshot. Replaced the free block's flush-ground SweepTest support probe with a downward ground ray. Unity scripts compiled with zero errors. Physics acceptance and Host/Client synchronization remain unverified. See Docs/Animal_Mechanics.md for root causes and parameters.

## Night reveal barriers — 2026-11-23

The old near reveal classified walls, dividers and named doors and gates by object name. On OnlineTest in Play Mode with Developer Lights off, a ray against the actual Vine Wall hit from one test position and missed from the other, for the same ground point at respective distances 1.20 m and 0.50 m. Both were inside the 3 m clear radius. The old shader returned zero reveal on the hit. The updated environment uses only explicitly assigned puzzle barriers and the observed scene reported zero authored and rendered blockers. Existing camera collision, local light terms, Fox vision and developer toggles retain their code paths. The runtime comparison was a ray and shader input check. Rendered screenshots, camera rotation, two-instance and split-screen visual acceptance remain pending.

## Monkey rope course — 2026-11-23

Implemented Monkey air grab, climbing, pendulum movement and momentum release through the existing local motor. Both saved prototype scenes have a climb rope and a two-rope course with safety floor. Online ropes use server-written swing state. Updated contextual HUD and Otter action order. Unity compile, local species/rope/transfer probes and Direct Host contextual labels were observed. Human route, device input, and independent Client remain pending. See Docs/Animal_Mechanics.md.

## Monkey lobby display — 2026-11-23

Implemented a saved fifth lobby display in both OnlineTest and SplitScreen. The networked animal snapshot now includes its species, position and reservation. The Host keeps player animal identities unique: a solo Fox can exchange for Monkey, while a later joiner is assigned Fox; an exchange into an animal held by the other player is rejected. Unity compilation passed with zero errors, and the saved display and scene references were observed in both scenes. The Play Mode scene loaded with two actors, but the unfocused Editor did not advance beyond frame 2. Host-alone Interact, rope use and two-instance join-order acceptance remain to be tested interactively. See Docs/Animal_Mechanics.md.

## Monkey vine, rope and weak moonlight — 2026-11-23

Implemented horizontal and diagonal vine climbing, scaled wall-edge limits and Jump release; an eight-link rope with a simulated free tail and server-written link snapshot; and a scene-saved weak moonlight plus solid roof test in both Prototype entries. The moon alone retains night shadow maps, and ordinary-animal far visibility uses its shadowed main-light contribution. Unity compilation and saved-scene Missing Script checks passed. Controlled Play Mode component probes observed lateral/diagonal climbing and Jump release, stronger timed rope oscillation than continuous input, transient tail bending and low link-length error. An exposed moon ray was clear while the cave-center ray hit its roof. Direct OnlineTest Host started with one player and all three rope NetworkObjects spawned; no current Console errors appeared. Interactive movement, rendered night views, two-instance Client parity, Windows build and device input remain pending. See Docs/Animal_Mechanics.md.
## Strict night visibility envelope — 2026-11-23

Implemented a shader-only correction: Fox no longer bypasses the distance envelope, and moon/local lights cannot reveal opaque or transparent world content beyond its fade end. Existing range parameters and moon/roof lighting configuration retained. Live Editor shader refresh reported zero shader messages and current Console zero errors. Rendered screenshot-route, split-screen and Host/Client acceptance remain pending; see Animal_Mechanics.md. No commit or push.
## Fox night vision regression fix — 2026-11-23

Restored full-view visibility only for the current camera's active Fox night vision; ordinary animals and Fox A/B-off keep strict distance masking. This supersedes the prior strict-distance requirement for Fox. Live split-camera bindings and A/B restoration were observed, both shader imports had zero diagnostics and current Console zero errors. Rendered dark-region comparison, swapped identities and independent Online views remain pending. No lighting settings changed; no commit/push.
## Distant local guide lights — 2026-11-23

Implemented additional-light-only far reveal for opaque surfaces; moon excluded from that exception. Transparent labels, water and dam outlines remain distance limited. Runtime Point/Spot sources receive a small depth-tested Unlit bulb tied to enabled state and intensity. Fox and Developer bypass remain. Unity C# compilation succeeded. Domain reload during the user's running Play Mode produced Input System assertions at PrototypeLocalInput.OnEnable line 45; interactive rendered checks were not completed. Local lights with shadows suppressed still have no wall-shadow rejection for their surface reveal: this remains an unresolved limitation requiring follow-up. Host/Client, split-screen visual acceptance and physical-device tests pending. No commit/push.
## Prototype hold-to-grip blocks — 2026-11-24

Saved Weight 2 and Weight 3 in Grip Block Test in Prototype_SplitScreen and Prototype_OnlineTest, at (17, 0.55, -10) and (20, 0.55, -10). Hold Interact facing the block and move toward or away from it. Release Interact to let go. Weight 2 accepts a non-Rabbit. Weight 3 requires Elephant or two eligible aligned moving players. The Host advances each block and replicates its position. The earlier gap course, free push block, and counterweight crates retain their original logic.

Verified Unity compilation and a scripted SplitScreen Play Mode check on Weight 3. Monkey alone produced no displacement and Elephant moved it 0.08 m in one step. Current Console reported zero errors. Pending interactive keyboard and touch, Weight 2 and Rabbit, two-player alignment and opposing input, release while moving, wall constraints, and independent Host/Client synchronization.
## Prototype migration audit — 2026-11-24

The user reported the current prototype mechanics accepted. See [migration audit](Prototype_Migration_Audit.md) and [actual Inspector inventory](Prototype_Inspector_Inventory.md). Unity inspected five scenes and two player prefabs with zero missing scripts, broken serialized Prototype references or repeated MonoBehaviour types on the same object. SplitScreen Play Mode confirmed separate Fox and Monkey camera targets. An unsaved runtime scene copy preserved the pool's shore reference and accepted a level change. Removed one unused shader helper and Unity reported zero diagnostics for both shaders. No scene or prefab edits. Independent Online Host/Client and visual regression remain unverified in this audit.

## Animation preparation follow-up — 2026-11-26
Fox animated FBX is now present with nine clips; no restoration performed. Full Unity subclip inventory saved to Docs/Animation_Source_Inventory.txt. Six independent URP materials and preview Prefabs use reliable same-animal Base Maps; Elephant/Monkey/Otter packed textures extracted separately. Original importers, models and Player Prefabs unchanged. Finished Animation animal directories prepared, empty. Rendered Unity material acceptance and full Console-message diagnosis remain pending. See audit follow-up before starting an animal. No commit/push.


## Monkey animation and Lobby presentation — 2026-11-26

Implemented 15 Monkey actions on a copy of its source rig, imported a valid Generic Avatar, added the Animator and routed the Monkey visual through existing local/network species identities. Lobby slots show Monkey Sit while holding Monkey. Finished Animation placeholders are Git-visible. SplitScreen checked Sit, Run/Idle, jump phases, wall hold/climb/top exit and rope hold/climb/swing input. Direct localhost Host used the existing exchange to select Monkey and confirmed its Idle Animator and Base Map. See the animation audit and raw Play Mode notes for scope. Independent Client/Relay, visual contact and loop inspection, and specific Interact/Death/Push/Pull gameplay checks remain pending. No commit or push.

Follow-up probes confirmed transient rope release before regrab and matching sampled start/near-end rotations for all ten looping Unity clips (0.000 degrees at reported precision).






## Codex-Ready Level Blockout Toolkit — 2026-11-29

Implemented the Editor authoring window, semantic markers, six editable profiles, scene validation and topology-aware JSON export. Read the Notion handoff and checked confirmed defaults into Profile assets. Verified Unity C# compilation, disposable scene save/reopen, creation Undo, filtering state, JSON file export, distinct Tutorial and Level 1 visibility defaults, validation diagnostics and non-readable irregular mesh topology. Full visual sweep, native ProBuilder authoring and player build stripping remain unverified. See [toolkit usage and handoff](Level_Blockout_Toolkit.md).
## Blockout marker identities and geometry registration

Implemented world-origin marker placement, scene/type high-water numbering, duplicate and move reconciliation, batch static mesh registration, and schema 2 terrain metadata. Unity compilation passed. Two-preview-scene checks passed transformed-parent spawn, independent counters, duplication, move, deletion, geometry preservation, registration Undo and JSON export. Saving the new counters across scene reload or restart remains unverified because an unsaved additive user scene blocked disposable regular-scene testing and preview scenes cannot be saved. See [toolkit notes](Level_Blockout_Toolkit.md).
## Tutorial Phase 1 playable graybox — 2026-11-30

Saved a separate playable copy from the latest dirty Editor source. Local split screen has authored spawns, per-player cave night mask, two wired climb faces, a provisional trunk seat and death/reset. Controlled Play Mode checks verified grounding, animator and camera targets, zone membership, Monkey mantle and Fox rejection, trunk landing, a controller crossing and individual respawn. The second climb marker has no verified landing and remains a design marker. Full-route manual, rendered cave, touch and old-scene regressions remain untested. The Tutorial-specific Host/Client entry and trunk authority are incomplete. See [delivery and marker mapping](Tutorial_Phase1_Playable.md).
## Level 1 detailed graybox — 2026-12-02

Saved an independent local split-screen Level 1 scene from the authored rough scene. Wired a first pass for E01–E10, with new traversal geometry and a prototype E04/E05 crate loop. Unity compiled and entered Play Mode. Controlled probes passed the first ravine jump, a six-metre lethal landing and the exact threshold, bridge plate states, crate-only transport and recognition of two crates at the tail. A full traversal, physical crate return, complete river reunion, Monkey's P1 return and online authority remain incomplete or unverified. See [Level 1 marker mapping and acceptance checklist](Level1_Detailed_Playable.md).
## Level 1 Playtest Feedback Pass — 2026-12-02

Applied the latest Notion feedback to the current detailed scene and preserved the original rough scene. The user's E02 pads, speed 6, view radius/fade 2/3 and existing E09 swing anchors matched the pre-edit backup. Authored the river groups, local fall zones, marker-based controls and updated E04–E10 mechanics. Controlled Play Mode probes exercised bridge reversal, torque math, waterwheel cargo, rescue and boarding, ferry and trolley carriage, threshold scope, and Beaver dialogue. Full river navigation, physical two-crate recovery, tree corner traversal and independent Host/Client remain unverified. See [feedback handoff](Level1_Playtest_Feedback.md).

## Level 1 Playtest Round 3 — 2026-12-02

Implemented Monkey access via Geometry/46, the 2.21 s log release delay, bidirectional crate approach geometry, visual fulcrum alignment, individual Otter hints, shared local hold controls for Elevator/Trolley, landing-based fall sampling that resets on recovery, and missing vine root repairs. Controlled Unity Play Mode probes exercised Monkey mantle and Fox rejection, both hold endpoints and cancellation, fall thresholds and physical respawn, hints, Left-route Vine and Crate 2 returning from its far-bank spawn to the actual basin. The full two-crate loop, complete Pattern Match timing, moving-platform boarding from the normal route, and Host/Client remain pending. Level 1 is still a local split-screen scene. See the [Round 3 handoff](Level1_Playtest_Round3.md).

## Level 1 DeathZone and seesaw correction — 2026-12-02

Implemented four authored DeathZone triggers with independent respawns, and a midpoint physical hinge with contact loads for E04. Unity Play Mode verified all four triggers, axle settling, weight-dependent torque, both crates pushed up from the basin floor and retained, Reset, ordinary one-load Platform 1 access and consecutive dual-load Platform 2 access. A deliberately far-tail single crate still permits a timed Platform 2 bypass. Full E04/E05 progression into Otter Pond and Host/Client remain unverified. See the [correction handoff and measurements](Level1_DeathZone_Seesaw.md).

## E04 seesaw balance follow-up — 2026-12-02

Added a bounded tail bay and side loading ramp, corrected support carry at the rising deck and sampled the grounded footprint at edges. Unity Play Mode reproduced the original tail-animal bypass in both roles and verified that the tested extreme one-animal and one-crate configurations could no longer reach Platform 2. Both animals reached Platform 1 with one crate kept loaded, and reached the main Platform 2 cliff in sequence after two crates were physically pushed into the bay. Full level progression and networking remain outside those checks. See the [balance settings and measurements](Level1_Seesaw_Balance.md).
## Windows final export

- Status: **implemented and smoke-verified** on Unity `6000.6.8f1`; no APK was built.
- Export: [`Builds/Windows/TwoTails.exe`](../Builds/Windows/TwoTails.exe) plus its adjacent `TwoTails_Data` runtime folder and Unity player dependencies.
- Build target: Windows 64-bit using the project's saved build scenes (MainMenu, Level1_Final_Online, Level1_Final, Sanctuary).
- Evidence: executable and runtime data were generated on 11 Dec 2026; the exported executable launched successfully for an 8-second smoke check and was then closed.
- Not Tested: connected Host/Client multiplayer session, physical-device input/layout validation, and full end-to-end completion of every chapter/ability path.

### Windows black-screen follow-up

- Root cause identified from the exported Player log: the project had both the global `DefaultRenderPipeline` and the PC quality `PC_RPAsset`, which caused URP to initialise twice and repeatedly throw `Blitter is already initialized`.
- Fix implemented in project settings: global GraphicsSettings now references `PC_RPAsset`; PC and Mobile renderer assets also disable Native Render Pass for standalone compatibility.
- The existing executable was produced before this fix. A clean post-fix export is **Not Tested** because the local Unity project database retains a stale lock from the previous editor session and the temporary-copy batch export did not produce a replacement package.

