# Two Tails mobile performance

## Reproduction baseline

Unity 6000.6.8f1, URP Forward+, PC quality, DX12 Editor, 1920×1080 Game View. Start at Level 1's authored spawn. Match the Fox camera at approximately (-2.010, 24.485, 4.922), pitch 25°, yaw 180°. Record split-screen with both half-width views and Online with one full-width view. Online baseline used a loopback host only.

| Sample | FPS | Draw calls | GPU |
| --- | ---: | ---: | ---: |
| Split-screen baseline | 38.7–40.5 | 3,241 | 24.69 ms in first normal sample |
| Split-screen foliage off | 80.2 | 1,469 | 12.39 ms |
| Split-screen camera shadows off | 41.6 | 2,876 | Timing unreliable |
| Online host baseline | 40.4–42.4 | ~2,379 | 23.6–24.7 ms |
| Online host terrain trees off | 60.5 | 967 | 16.42 ms |
| Online host terrain grass off | 52.1 | 2,360 | 19.14 ms |

These are prior observed Editor samples, not device targets. All diagnostic toggles were restored. Native Graphics Jobs blocked pass-level GPU Profiler timing and Frame Debugger returned no events. The user-reported client frame was 60.2 ms with 33.4 ms GPU and 2,460 draws. That snapshot measures frame delivery, not network RTT.

## Audit and priority

1. **Trees and grass.** The main terrain has 1,658 painted trees. Two repeated tree prototypes use leaf and trunk Shader Graph materials. This is the highest measured rendering cost. Grass removal cut GPU time with little draw-call change, suggesting pixel or geometry work deserves investigation alongside batching. Toggling tree material instancing and shortening grass draw distance to 65 m or 55 m gave no repeatable improvement at the baseline pose. Test a render-only far tree LOD or alternate batching path on one prototype before wider adoption. Preserve tree placement, collisions and Monkey silhouette. Keep per-object visibility, Fox Signal, X-Ray and moving/puzzle objects independently renderable.
2. **URP and cameras.** Mobile already uses 0.75 render scale, 1× MSAA, Forward+, SRP Batcher and no pipeline-wide depth or opaque texture. Retain the runtime depth request for visible-only Fox Signal. PC uses 0.90 scale. Monitor active outline passes separately from idle. GPU Resident Drawer is currently disabled. A standalone capture should identify shadow/transparent pass costs before any change to lighting, post or camera settings.
3. **Memory and loading.** No Memory Profiler captures or device loading timings were obtained in this batch. Capture menu, fresh Level 1 and return-to-menu snapshots. Rank textures, mesh CPU copies, materials and audio by resident bytes. Pilot platform texture overrides only for verified large assets. Keep readable meshes where camera occlusion and Fox Signal perform mesh hit tests. Audit animation rigs and audio loading after identifying actual hot or large assets.
4. **Script and network.** Existing authority, snapshots and input behavior remain in place. Benchmark held movement, jump, interact and moving puzzles on two peers. Log RTT, packet gaps and input-to-visible response separately from FPS. Verify CPU allocation and frametime spikes in motion, during signals and at scene load.

## Changes in this batch

Fox Signal Render Graph pass data reuses the material list and property blocks instead of allocating material arrays per outlined renderer and creating fresh blocks per pass. Target selection, pass count, mask format, depth behavior, colors and fade are unchanged. Allocation savings are expected from the removed calls. Frame time and GC impact have not been measured.

## Mobile quality and device validation

Use the existing Mobile profile as the Medium reference. Low and High remain proposed, pending measurements. For Low, target sustained 30 FPS and evaluate inexpensive, visually equivalent settings before lowering resolution. For High, target sustained 60 FPS with adequate thermal headroom. Keep the same scene, abilities, darkness, local lights and signal behavior across quality levels. Do not add auto-selection without device evidence.

Use an Android development player and an iOS development player when signing and hardware are available. Fix resolution, quality, spawn, camera pose, zoom, device orientation and refresh rate. Capture CPU/GPU frame median and p95, draws/SetPass, GC, resident memory and scene load duration. Record device, OS, build revision and initial temperature. Run cold start, wide forest view, split-screen, two-peer gameplay and active Fox Signal. Repeat after 15–20 minutes and compare thermal state, frame pacing and battery change against the same baseline. Use separately hosted devices for Wi-Fi testing. Recheck movement, switching, jump/climb, crate interactions, puzzle state, all animal abilities, outline transitions, night vision, touch input and scene progression.

## Development checklist

- Reuse assets and materials. Split meshes only where animation, physics, interaction, synchronization or visibility requires it. Check material slots, batching, culling and mobile LOD.
- Check platform texture resolution, mipmaps, compression, mesh readability, rig cost and expected residency. Preserve editable sources.
- Check per-camera draws and passes, CPU/GPU work, allocations and network traffic. Scope and profile meaningful changes at the same scene and pose before lowering quality.
- Preserve gameplay, night vision and Fox Signal across quality modes. Verify split-screen, multiplayer, touch and transitions when affected. Record Editor, standalone and physical-device results separately.
- For new multiplayer mechanics, document the movement and shared-physics authority, local feedback, remote presentation, replication cadence, and behavior under loss and jitter. Budget bandwidth and CPU on both peers.

## Client movement validation

Level 1 Online uses NGO 2.13.3 and the installed Unity Transport 6.6.0. The host runs both scene CharacterControllers and sends world poses at 15 Hz, independently of NGO's 30 Hz tick. The guest sends input and presents host poses. Level 1 scene actors do not use NetworkTransform to apply a second pose stream. Timestamped actor poses now reject stale samples and blend over a bounded interval. No simulation authority or send rate changed.

Use matching rebuilt peers. Press F8 in Editor or a development player to compare frame time, transport RTT, the guest's snapshot arrival interval and hard pose corrections. Use the existing direct test connection for loopback and LAN, then repeat with Relay. In a simulator run the same movement and shared puzzle path at 0, 30, 60, 100 and 150 ms one-way delays and record the actual reported RTT. Add jitter and loss separately. Record input-to-visible motion, remote pacing, snaps, camera and animation behavior. Byte rates are not shown by F8. Capture those separately from network profiling when available. No connected results were collected for this change.
