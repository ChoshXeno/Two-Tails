# Level 1 showcase builds

Each build starts in Night Forest. Extract the entire Windows ZIP before running `TwoTails.exe`.

| Build | Startup and controls |
| --- | --- |
| Windows Online | Select **Create Room**, then **Copy Code**. The other player enters the code and selects **Join Room**. Use WASD, Space, E and mouse drag or wheel. |
| Windows Offline Split Screen | Play starts immediately with two local seats. P1 uses WASD, Space, E and mouse drag or wheel. P2 uses arrows, Enter and 0, and uses the numpad for the camera. |
| Mobile Online | Open or join a room using the same online flow. The safe-area HUD shows the joystick, Jump and Interact after connecting. Monkey's grip uses **Up** and **Down** on the rope. Drag or pinch over the scene to operate the camera. Use landscape orientation. |

Press **G** in local split screen, or on the online host's keyboard, to toggle player gravity for both seats. Low gravity is 35% of normal acceleration while initial jump speed stays the same. The same-floor Editor probe observed a Fox jump reaching approximately 1.37 m normally and 3.40 m with the shortcut. A second **G** restored normal gravity. The offline HUD shows the active state. T and Y retain their development lighting and Fox vision behavior.

The offline scene is `Assets/Scenes/Final Scenes/Level1_Showcase_SplitScreen.unity`. It shares the saved Night Forest environment assets and uses the level's preplaced Fox and Monkey. It starts with both 50% viewports and no NetworkManager. On-site, keep the offline build extracted so it can be started immediately if the room cannot connect.

## Puzzle checkpoints

The level starts at Sanctuary. Grounded players record the nearest checkpoint as they walk through its entrance. A fall restores that player's last recorded entrance. Both scenes have two separate standing positions at every E01–E10 checkpoint. The authoring probe checks floor, capsule clearance and nearby footing on the actual scene colliders. Coordinates are written to `Builds/Level1Showcase/checkpoints.txt`.

In split screen or as online host, **PgDn** moves active players to the next section and **PgUp** moves them to the previous one. A late client can spawn at the host's selected section. Shortcut travel leaves existing puzzle progress as it was. Android displays the gameplay touch controls on connection. The showcase shortcuts use a physical keyboard on the host.

On the same computer, use separate `-authProfile` arguments for two online players. The mobile package for this showcase is an Android APK.

## Final packages and checks

Unity 6000.6.8f1 built all three showcase packages with zero errors. Files in `Builds/Level1Showcase/Final` are `TwoTails-Windows-Online.zip`, `TwoTails-Windows-Offline-SplitScreen.zip` and `Android/TwoTails.apk`. The Windows ZIPs include an optional `Start Two Tails (DX11).cmd` launcher.

Both Windows archives were checked for the exe and scene data. A standalone smoke test displayed the two split-screen cameras before the checkpoint revision. The final checkpoint coordinates were checked against the scene's colliders. Full puzzle traversal, checkpoint recovery in the built players and a new two-player Relay session with these final packages remain pending.

The APK is debug-signed, ARM64, and targets API 36 with minimum API 26. Its signature was verified with the installed Android SDK tools. The packaged IL2CPP metadata contains the on-screen buttons, joystick, gravity and checkpoint code. Android runtime touch and Relay remain awaiting a physical device. Burst was disabled for the Android build process to recover from a compiler queue timeout. No project Burst settings were changed.
