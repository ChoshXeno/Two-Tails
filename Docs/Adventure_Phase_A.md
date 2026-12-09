# Two Tails Phase A

`MainMenu.unity` is the first enabled scene in the default Build Settings. The opening storybook leads to `Level1_Final` in split screen and `Level1_Final_Online` in a Relay session. `Sanctuary.unity` remains available for Phase B.

## Navigation

| Path | Result |
| --- | --- |
| Main Menu → Play → Split Screen → New Game | Two local Ready buttons, each accepting its player's Interact binding. Both Ready starts a cancellable countdown. |
| Main Menu → Play → Online Play → New Game | Create or join a private Relay room. Tap Fox or Monkey to reserve the animal, then press Ready. Tap your selection again before Ready to release it. |
| Main Menu → Settings → Keybinds | Read-only keyboard controls derived from the two existing action maps and the authored camera controls. |
| Main Menu → Settings → Sound Settings | Master, Music, and SFX sliders from 0–100%, applied live and saved separately from adventure progress. |
| Main Menu → Exit | Confirmation with Exit and Cancel. Editor confirms without quitting. iOS uses the OS Home gesture. |
| Both Ready → Storybook → Level 1 | Fullscreen click/tap intro, then fade to Level 1. The host loads the online variant through NGO scene management and the established Relay room supplies the two Level 1 seats. |

## Authoring

- Select **Opening Storybook** under `Assets/Art/Adventure` to edit the eleven pages. The asset points to the original PNGs under `Assets/Media/Cutscene Images`, in numeric order. Each page has an ID, illustration, narration or ordered speaker entries, optional SFX and ambience, and a fade override.
- The Inspector defaults are 0.7 seconds for image crossfade, 0.25 for text fade, 0.2 for debounce, 1 for the final fade, and 3 for the chapter title. Opening music and chapter music route to Music. The page-turn cue, page SFX, and looped ambience route to SFX. All audio slots can be left empty.
- The illustrated pages use TextMeshPro, a fullscreen paper background, and safe-area anchors. The project uses Liberation Sans because it had no authored handwriting font. Android uses an ASTC 6×6 baseline with a 1536-pixel maximum dimension. Texture pixels and GUIDs were preserved, and UI mips are off.
- **Adventure Session and Relay** in MainMenu holds `AdventureFlow` and the countdown and Demo Mode settings. It reuses the existing UGS environment and session components. It remains alive through scene changes. The hidden lobby players remain registered for seat ownership while Level 1 Online drives its authored actors.
- **Adventure Audio.mixer** exposes `MasterVolume`, `MusicVolume`, and `SFXVolume`. Music and SFX route to separate children of Master. Intro music routes to Music and optional panel cues route to SFX. Zero maps to −80 dB. The existing Level 1 audio routing is untouched.
- **Main Menu UI** contains the background, portrait, keybind, and audio-settings references. It builds a single active screen under the existing uGUI safe-area pattern.
- **Sanctuary Entry** enables the authored release-capable split-screen rig or binds the online camera to the existing owned network player. No Sanctuary logic creates a second network manager.
- `AdventureProgress` is session-scoped. It tracks the intro, independent completion flags for Levels 1–3, rescued animals, available animals, Sanctuary phase, and Demo Mode. `MarkLevelComplete(1)` exposes the Level 1 unlock and Sunrise transition state for Phase B. Demo-only Rabbit and Elephant availability does not set Level 2 completion or mark them rescued. A new progress object is created when both ready players start the intro. Browsing menu pages does not reset it.

## Code and assets

- `AdventureMenu.cs` builds the screens, controller-specific ready controls, and shared intro UI.
- `AdventureFlow.cs` owns room ready flags, countdown, page and dialogue indices, revisions, and shared server timestamps. The host accepts a Continue request only for the current revision after its transition gate. Only the host initiates the online scene load.
- `StorybookIntro.cs`, `AdventureAudio.cs`, `AdventureProgress.cs`, and `SanctuaryEntry.cs` hold data or bridge to the existing level, input, camera, and audio systems.
- `BuildAdventureScenes.cs` creates the first-time assets and scene configuration. It refuses to overwrite existing MainMenu and Sanctuary scenes.
- The shared NGO player, room feedback, and split-screen components gain Phase A entry handling. Existing split-screen scenes retain their previous release setting.

## Verification

| Opening storybook check | Status | Evidence |
| --- | --- | --- |
| Illustration mapping, narration, dialogue, and aspect | PASS | Unity Play Mode observed images 1–11, all 10 narration paragraphs and four final dialogue lines, one tap surface, no text overflow, and zero aspect error at the tested 1265 × 712 Game view. |
| Continue and input guards | PASS | Simulated keyboard and mouse devices exercised E, 0, mouse click, holding E, simultaneous Interact, and rapid duplicate Continue calls. Each accepted input advanced one entry. |
| Chapter and Level 1 entry | PASS | One Ready stayed in the lobby. Both Ready led to the intro, title card, and `Level1_Final` with Fox, Monkey, two half-screen cameras, one AudioListener, and one EventSystem. The authored marker 9 triggered `E02_01_JourneyStart`. |
| Touch, two-peer Relay, and full Level 1 regression | NOT TESTED | Physical-device and two-peer acceptance remain pending. The storybook task did not change Level 1 scene assets. |

## Relay test packages

| Platform | Artifact in `Builds/Relay-Storybook-2026-12-09` | Build and package evidence |
| --- | --- | --- |
| Android ARM64, API 26+ | `Android/TwoTails-Relay.apk` | Unity succeeded with 0 errors and 17 warnings. APK signature v2, ARM64, and Internet permission verified. |
| Windows x64 | `TwoTails-Relay-Windows-x64.zip` | Unity succeeded with 0 errors and 10 warnings. All 212 runtime files and ZIP CRCs verified. Extract the archive and run `Two Tails.exe`. |

Use Online Play on both devices. Create a private room on one and join by invitation on the other. Pick different animals, Ready both seats, and verify either device can advance the opening before both arrive in Level 1. This two-device acceptance remains pending.

The online selection update passed isolated Play Mode checks for seat contention, releasing a selection, Ready locking, and host Monkey with guest Fox. The generated touch HUD uses the existing Gameplay action map. Its stick, Interact, Jump and contextual Down bindings were checked in Play Mode. Touch controls appear during online gameplay on mobile, with camera drag and pinch on the open screen area. Physical touch and a two-peer Relay run of this revision remain pending.

The Level 1 destination update passed the local opening flow in Unity Play Mode, including the gameplay stage and two split viewports. A loopback host loaded the online variant with one enabled NetworkManager, the same instance from MainMenu, and a spawned Level1OnlinePlay object. The updated route still needs a two-peer Relay check.

The original Phase A results below used Sanctuary. They cover the shared lobby and intro flow.

| Check | Status | Evidence |
| --- | --- | --- |
| Main Menu, settings navigation, exit confirmation, and keyboard display | PASS | Unity Play Mode traversed the menus through their actual button callbacks. The keybind display showed both serialized keyboard maps. |
| Mixer and persistence | PASS | Moving the sliders produced 0, −6.02, and −80 dB. A fresh Play Mode launch loaded 64%, 37%, and 0% and applied the expected dB values. Original test-machine preferences were restored. |
| Split screen and intro | PASS | Independent seats, countdown cancellation, duplicate panel advance rejection, fade, Sanctuary load, two half-width viewports, and independent Fox/Monkey motor movement. |
| UGS private room | PASS | The linked project created a real private invitation and connected with Relay. Leave returned the service to Ready. |
| Real Relay host and guest | PASS | The Editor host and a separate Windows Development player joined the same private room on one PC. Ready propagated independently, countdown cancellation synchronized, and the guest advanced the host's story panel. Duplicate requests advanced only once. Both peers reached Sanctuary with two network players. Fox was locally owned by the host and Monkey by the guest, with input enabled. |
| Invitation errors and host departure | PASS | Malformed and expired invitations showed distinct feedback. The guest returned to MainMenu after the host left. |
| Windows QA build | PASS | Unity built a temporary Windows x64 Development player with zero errors and six warnings. The temporary probe source was removed after verification. |
| Room full and guest-only departure | NOT TESTED | The two-process run covered the host leaving. |
| Menu framing | PARTIAL | Reviewed 1280 × 720. The final safe-area and lobby Return changes, plus the 19.5:9 and 20:9 layouts, still need a Play Mode pass. |
| Physical mobile input and hardware | NOT TESTED | No physical device was used. |
| Full Level 1 regression | NOT TESTED | Phase A does not edit the Level 1 scene assets. A full Level 1 playthrough was outside the controlled scene probes. |
