using System;
using System.Collections.Generic;
using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Splines;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    public sealed class Level1GameplayAudio : MonoBehaviour
    {
        internal enum EventCue : byte { Lever, CrateDrop, StoneGroupSwap, RescueSplash }

        [Serializable]
        private sealed class Cue
        {
            public AudioClip clip;
            [Range(0, 1)] public float volume = .65f;
            [Min(.1f)] public float distance = 22f;
            [Tooltip("Optional Transform to use instead of the default 3D sound position.")]
            public Transform sourceAnchor;
            [Tooltip("Offset from the sound position. Local to Source Anchor when assigned, otherwise in world axes.")]
            public Vector3 sourceOffset;
            [Range(.25f, 3f), Tooltip("Playback speed. Higher values also raise pitch.")] public float playbackSpeed = 1f;
            [Range(500f, 22000f), Tooltip("Lower values soften the high frequencies.")] public float toneCutoffHz = 22000f;
        }

        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private TwoTails.Adventure.AdventureAudio adventureAudio;
        internal TwoTails.Adventure.AdventureAudio AdventureAudioSettings => adventureAudio;
        [Header("Ambience")]
        [SerializeField] private Cue forestLoop = new() { volume = .32f };
        [SerializeField] private Cue riverLoop = new() { volume = .48f, distance = 32f };
        [SerializeField] private Cue streamLoop = new() { volume = .42f, distance = 18f };
        [SerializeField] private Cue waterwheelLoop = new() { volume = .52f, distance = 24f };
        [SerializeField] private Cue suspensionBridgeLoop = new() { volume = .45f, distance = 14f };
        [Header("Moving platforms")]
        [SerializeField] private Cue cableCarLoop = new();
        [SerializeField] private Cue elevatorLoop = new();
        [Header("Animals and interactions")]
        [SerializeField] private Cue walkLoop = new();
        [SerializeField] private Cue woodWalkLoop = new();
        [Tooltip("Optional additional roots whose solid colliders use the wood walk sound.")]
        [SerializeField] private Transform[] extraWoodWalkingSurfaces = Array.Empty<Transform>();
        [SerializeField] private Cue monkeyClimbLoop = new();
        [SerializeField] private Cue animalJump = new();
        [SerializeField] private Cue seesawCreak = new();
        [SerializeField] private Cue seesawWoodDrop = new();
        [SerializeField] private Cue rescueSplash = new();
        [SerializeField, Range(-180f, 180f)] private float creakLocalXAngle = -90f;
        [SerializeField] private Cue crateDragLoop = new();
        [SerializeField] private Cue crateDrop = new();
        [SerializeField] private Cue lever = new();
        [SerializeField] private Cue stoneGroupSwap = new();
        [SerializeField] private Cue pressurePlate = new();
        [SerializeField] private Cue patternLogStart = new();
        [Header("World anchors")]
        [SerializeField] private SplineContainer[] rivers = Array.Empty<SplineContainer>();
        [SerializeField] private SplineContainer stream;
        [SerializeField] private Transform suspensionBridge;

        private sealed class Loop
        {
            public AudioSource source;
        }
        private sealed class Sample
        {
            public Vector3 position;
            public bool initialized;
            public bool moving;
            public float stillTime;
            public PrototypeMotion motion;
            public int recovery;
        }

        private readonly Dictionary<(Cue, Transform), Loop> loops = new();
        private readonly Dictionary<Transform, Sample> samples = new();
        private readonly Dictionary<SplineContainer, Vector3[]> waterways = new();
        private Level1Traversal traversal;
        private Level1CrateLoop cratePuzzle;
        private Level1OnlinePlay online;
        private AudioListener[] listeners;
        private Transform splitMonkey;
        private Vector3 listenerPosition;
        private Renderer[] bridgeRenderers;
        private float? previousSeesawAngle;
        private bool creakArmed;
        private bool leftDropArmed, rightDropArmed;
        private int lastBridgeMask, lastSymbolMask;
        private bool connected;
        private readonly List<AudioSource> shots = new();
        private readonly RaycastHit[] walkingHits = new RaycastHit[16];

        private void Start()
        {
            if (adventureAudio != null)
                gameObject.AddComponent<TwoTails.Adventure.AdventurePause>().Initialize(adventureAudio);
            traversal = GetComponent<Level1Traversal>();
            listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (cratePuzzle == null) cratePuzzle = root.GetComponentInChildren<Level1CrateLoop>(true);
                if (online == null) online = root.GetComponentInChildren<Level1OnlinePlay>(true);
            }
            bridgeRenderers = suspensionBridge != null ? suspensionBridge.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
            foreach (var river in rivers) CacheWaterway(river);
            CacheWaterway(stream);
            if (cratePuzzle != null)
                foreach (var body in cratePuzzle.AudioCrates)
                    if (body != null) body.gameObject.AddComponent<Level1CrateImpact>().Configure(this);
        }

        private void OnDisable() => ClearPlayback();

        private void ClearPlayback()
        {
            foreach (var loop in loops.Values) loop.source.Stop();
            foreach (var shot in shots) shot.Stop();
            lastBridgeMask = lastSymbolMask = 0;
            samples.Clear();
            previousSeesawAngle = null;
            connected = false;
        }

        private void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            bool canPlay = online == null || online.AudioConnected;
            if (!canPlay)
            {
                if (connected) ClearPlayback();
                return;
            }
            connected = true;
            var ear = Array.Find(listeners, item => item != null && item.isActiveAndEnabled);
            if (ear == null) return;
            listenerPosition = ear.transform.position;
            Vector3 position = listenerPosition;
            var actors = traversal.AudioPlayers;
            RefreshMonkeyListener();
            PlayLoop(forestLoop, transform, position, Array.Exists(actors, actor => actor != null && actor.gameObject.activeInHierarchy), false);
            if (riverLoop.sourceAnchor != null)
            {
                PlayLoop(riverLoop, transform, position, true);
                foreach (var river in rivers)
                    if (river != null) PlayLoop(riverLoop, river.transform, position, false);
            }
            else
            {
                PlayLoop(riverLoop, transform, position, false);
                foreach (var river in rivers) PlayWater(river, riverLoop, position);
            }
            PlayWater(stream, streamLoop, position);
            if (suspensionBridge != null)
                PlayLoop(suspensionBridgeLoop, suspensionBridge, NearestBridgePoint(position), suspensionBridge.gameObject.activeInHierarchy);

            PlayPlatformLoop(cableCarLoop, traversal.AudioCableCar);
            PlayPlatformLoop(elevatorLoop, traversal.AudioElevator);

            foreach (var actor in actors) UpdateActor(actor);
            foreach (var log in traversal.AudioLogs)
                if (log?.mover != null && SampleMovement(log.mover, .005f, out bool logStarted) && logStarted)
                    OneShot(patternLogStart, log.mover.position);
            if (cratePuzzle == null) return;
            var axle = cratePuzzle.AudioWheel;
            if (axle != null)
                PlayLoop(waterwheelLoop, axle, axle.position, axle.gameObject.activeInHierarchy);
            UpdateSeesawCreak(cratePuzzle.AudioSeesaw);
            foreach (var crate in cratePuzzle.AudioCrates)
            {
                if (crate == null) continue;
                bool moving = SampleMovement(crate.transform, .012f, out _, horizontal: true);
                bool dragging = online != null && !online.IsServer
                    ? online.AudioCrateDragging(crate)
                    : cratePuzzle.IsAudioDragging(crate);
                PlayLoop(crateDragLoop, crate.transform, crate.position, moving && dragging);
            }
        }

        private void PlayPlatformLoop(Cue cue, Level1Traversal.Motion platform)
        {
            if (platform == null || !platform.IsConfigured) return;
            var mover = platform.mover;
            PlayLoop(cue, mover, mover.position, mover.gameObject.activeInHierarchy && platform.IsAwayFromRest);
        }

        private void UpdateSeesawCreak(Transform plank)
        {
            if (plank == null || !plank.gameObject.activeInHierarchy)
            {
                previousSeesawAngle = null;
                return;
            }
            // The plank rotates around its local X axis. Euler decomposition folds at -90°.
            var rotation = plank.localRotation;
            float angle = 2f * Mathf.Atan2(rotation.x, rotation.w) * Mathf.Rad2Deg;
            PlayAtAngle(seesawCreak, creakLocalXAngle, .6f, ref creakArmed);
            PlayAtAngle(seesawWoodDrop, -62.8f, .25f, ref leftDropArmed);
            PlayAtAngle(seesawWoodDrop, -117f, .25f, ref rightDropArmed);
            previousSeesawAngle = angle;

            void PlayAtAngle(Cue cue, float threshold, float tolerance, ref bool armed)
            {
                float distance = Mathf.Abs(Mathf.DeltaAngle(threshold, angle));
                if (!previousSeesawAngle.HasValue) armed = distance >= 2f;
                else if (armed && (distance <= tolerance ||
                    Mathf.DeltaAngle(threshold, previousSeesawAngle.Value) * Mathf.DeltaAngle(threshold, angle) < 0f))
                {
                    OneShot(cue, plank.position);
                    armed = false;
                }
                else if (distance >= 2f) armed = true;
            }
        }

        private void UpdateActor(PrototypeMotor actor)
        {
            if (actor == null) return;
            var target = actor.transform;
            bool active = actor.gameObject.activeInHierarchy && !actor.IsRecovering;
            var animal = actor.GetComponent<PrototypeAnimal>();
            var state = animal.Motion;
            bool walking = active && state == PrototypeMotion.Run;
            bool climbing = active && animal.Species == PrototypeSpecies.Monkey &&
                state is PrototypeMotion.Climb or PrototypeMotion.Vine_Climb;
            bool moving = SampleMovement(target, .004f, out _);
            bool isWalking = walking && moving;
            bool onWood = isWalking && woodWalkLoop.clip != null && IsWalkingOnWood(target);
            PlayLoop(walkLoop, target, target.position, isWalking && !onWood);
            PlayLoop(woodWalkLoop, target, target.position, onWood);
            PlayLoop(monkeyClimbLoop, target, target.position, climbing && moving);
            var sample = samples[target];
            if (active && actor.RecoveryRevision == sample.recovery &&
                (state is PrototypeMotion.Jump or PrototypeMotion.Jump_Start or PrototypeMotion.Rejump) &&
                sample.motion != state && (sample.motion is not PrototypeMotion.Jump and not PrototypeMotion.Jump_Start ||
                    state == PrototypeMotion.Rejump))
                OneShot(animalJump, target.position);
            sample.motion = state;
            sample.recovery = actor.RecoveryRevision;
        }

        private bool IsWalkingOnWood(Transform actor)
        {
            Vector3 feet = actor.position;
            int hitCount = Physics.RaycastNonAlloc(feet + Vector3.up * .18f, Vector3.down,
                walkingHits, .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Transform support = null;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                var hit = walkingHits[i];
                if (hit.distance >= nearest || hit.normal.y < .25f || hit.collider is CharacterController ||
                    hit.transform.IsChildOf(actor)) continue;
                nearest = hit.distance;
                support = hit.collider.transform;
            }
            if (support == null) return false;

            // The thin plate visuals are not always the colliders that support the character.
            if (OnPressurePlate(feet, traversal.AudioSymbolPlates) ||
                (cratePuzzle != null && OnPressurePlate(feet, cratePuzzle.AudioBridgePlates))) return true;
            if (cratePuzzle != null && cratePuzzle.AudioSeesaw != null && support.IsChildOf(cratePuzzle.AudioSeesaw))
                return true;
            if (OnMover(traversal.AudioRescueFloat) || OnMover(traversal.AudioCableCar)) return true;
            foreach (var log in traversal.AudioLogs)
                if (OnMover(log)) return true;
            foreach (var extra in extraWoodWalkingSurfaces)
                if (extra != null && support.IsChildOf(extra)) return true;

            for (var node = support; node != null; node = node.parent)
            {
                string name = node.name.ToUpperInvariant().Replace(" ", "");
                int suffix = name.LastIndexOf('(');
                if (suffix >= 0 && name.EndsWith(")") &&
                    int.TryParse(name.Substring(suffix + 1, name.Length - suffix - 2), out _))
                    name = name.Substring(0, suffix);
                if (name is "FOXTREEROUTESPIRALRAMP" or "FOXTREEROUTE" or "PLANKPLATFORM" or "BRIDGE01" or
                    "RAFT" or "WOODENRAFT" or "WOODPLANK" or "X-RAY44(WOODPLANK)" or "PRESSUREPLATES" or
                    "FITTEDPLANK" or "STAIR" or "STAIRS" or "X-RAY47")
                    return true;
            }
            return false;

            bool OnMover(Level1Traversal.Motion motion) =>
                motion?.mover != null && support.IsChildOf(motion.mover);
        }

        private static bool OnPressurePlate(Vector3 feet, BoxCollider[] plates)
        {
            foreach (var plate in plates)
            {
                if (plate == null || !plate.enabled || !plate.gameObject.activeInHierarchy) continue;
                Vector3 point = plate.transform.InverseTransformPoint(feet) - plate.center;
                Vector3 half = plate.size * .5f;
                if (Mathf.Abs(point.x) <= half.x && Mathf.Abs(point.z) <= half.z &&
                    Mathf.Abs(point.y + half.y) * Mathf.Abs(plate.transform.lossyScale.y) <= .25f) return true;
            }
            return false;
        }

        private bool SampleMovement(Transform target, float threshold, out bool started, bool horizontal = false)
        {
            if (!samples.TryGetValue(target, out var sample)) samples[target] = sample = new Sample();
            Vector3 delta = target.position - sample.position;
            if (horizontal) delta.y = 0;
            bool changed = sample.initialized && target.gameObject.activeInHierarchy &&
                delta.sqrMagnitude > threshold * threshold && delta.sqrMagnitude < 4f;
            sample.position = target.position;
            sample.initialized = target.gameObject.activeInHierarchy;
            started = changed && !sample.moving;
            sample.stillTime = changed ? 0 : sample.stillTime + Time.unscaledDeltaTime;
            sample.moving = sample.initialized && (changed || sample.moving && sample.stillTime < .18f);
            return sample.moving;
        }

        internal void PlateMask(BoxCollider[] plates, int mask, bool symbol)
        {
            int previous = symbol ? lastSymbolMask : lastBridgeMask;
            if (symbol) lastSymbolMask = mask;
            else lastBridgeMask = mask;
            int pressed = mask & ~previous;
            for (int i = 0; i < plates.Length; i++)
                if ((pressed & (1 << i)) != 0 && plates[i] != null) OneShot(pressurePlate, plates[i].bounds.center);
        }

        internal void LeverUsed(Vector3 position) => Emit(EventCue.Lever, position);
        internal void CrateLanded(Vector3 position) => Emit(EventCue.CrateDrop, position);
        internal void StonesSwapped(Vector3 position) => Emit(EventCue.StoneGroupSwap, position);
        internal void RescueLogSplashed(Vector3 position) => Emit(EventCue.RescueSplash, position);
        private void Emit(EventCue cue, Vector3 position)
        {
            if (online != null && (!online.IsSpawned || !online.IsServer)) return;
            PlayReplicated(cue, position);
            if (online != null && ClipFor(cue)?.clip != null)
                online.SendGameplayAudio(cue, position);
        }
        private Cue ClipFor(EventCue cue) => cue switch
        {
            EventCue.Lever => lever,
            EventCue.CrateDrop => crateDrop,
            EventCue.StoneGroupSwap => stoneGroupSwap,
            EventCue.RescueSplash => rescueSplash,
            _ => null
        };

        internal void PlayReplicated(EventCue cue, Vector3 position)
        {
            if (ClipFor(cue) is { } settings) OneShot(settings, position);
        }

        private void CacheWaterway(SplineContainer water)
        {
            if (water == null || water.Spline.Count < 2) return;
            int count = Mathf.Clamp(water.Spline.Count * 16 + 1, 33, 513);
            var points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = water.EvaluatePosition((float)i / (count - 1));
            waterways[water] = points;
        }

        private void PlayWater(SplineContainer water, Cue cue, Vector3 listener)
        {
            if (water == null || cue.clip == null || !waterways.TryGetValue(water, out var points)) return;
            if (cue.sourceAnchor != null)
            {
                PlayLoop(cue, water.transform, listener, water.gameObject.activeInHierarchy);
                return;
            }
            Vector3 best = points[0];
            float distance = float.PositiveInfinity;
            for (int i = 1; i < points.Length; i++)
            {
                Consider(points[i - 1], points[i], listener);
                if (splitMonkey != null) Consider(points[i - 1], points[i], splitMonkey.position);
            }
            PlayLoop(cue, water.transform, best, water.gameObject.activeInHierarchy && distance <= cue.distance * cue.distance);

            void Consider(Vector3 from, Vector3 to, Vector3 ear)
            {
                Vector3 segment = to - from;
                float t = Mathf.Clamp01(Vector3.Dot(ear - cue.sourceOffset - from, segment) /
                    Mathf.Max(segment.sqrMagnitude, .0001f));
                Vector3 point = from + segment * t;
                float candidate = (SourcePosition(cue, point) - ear).sqrMagnitude;
                if (candidate >= distance) return;
                distance = candidate;
                best = point;
            }
        }

        private Vector3 NearestBridgePoint(Vector3 listener)
        {
            Vector3 best = suspensionBridge.position;
            float nearest = float.PositiveInfinity;
            foreach (var renderer in bridgeRenderers)
            {
                if (renderer == null || !renderer.enabled) continue;
                var point = renderer.bounds.ClosestPoint(listener);
                float distance = ListeningDistanceSquared(SourcePosition(suspensionBridgeLoop, point), listener);
                if (distance >= nearest) continue;
                nearest = distance;
                best = point;
            }
            if (splitMonkey != null)
                foreach (var renderer in bridgeRenderers)
                {
                    if (renderer == null || !renderer.enabled) continue;
                    var point = renderer.bounds.ClosestPoint(splitMonkey.position);
                    float distance = ListeningDistanceSquared(SourcePosition(suspensionBridgeLoop, point), listener);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    best = point;
                }
            return best;
        }

        private void RefreshMonkeyListener()
        {
            splitMonkey = null;
            if (online != null) return;
            foreach (var actor in traversal.AudioPlayers)
                if (actor != null && actor.gameObject.activeInHierarchy &&
                    actor.TryGetComponent<PrototypeAnimal>(out var animal) && animal.Species == PrototypeSpecies.Monkey)
                {
                    splitMonkey = actor.transform;
                    break;
                }
        }

        private float ListeningDistanceSquared(Vector3 position, Vector3 listener) => splitMonkey == null
            ? (position - listener).sqrMagnitude
            : Mathf.Min((position - listener).sqrMagnitude, (position - splitMonkey.position).sqrMagnitude);

        private float SplitScreenGain(AudioSource source, Cue cue)
        {
            // Mix the stronger of the two listening positions into the shared output once.
            float distance = Mathf.Sqrt(ListeningDistanceSquared(source.transform.position, listenerPosition));
            float minimum = Mathf.Min(source.minDistance, cue.distance * .5f);
            return 1f - Mathf.InverseLerp(minimum, cue.distance, distance);
        }

        private AudioSource Source(string label, bool spatial)
        {
            var emitter = new GameObject(label);
            emitter.transform.SetParent(transform);
            var source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        private void PlayLoop(Cue cue, Transform key, Vector3 position, bool play, bool spatial = true)
        {
            if (!loops.TryGetValue((cue, key), out var loop))
            {
                if (cue.clip == null || !play) return;
                loop = new Loop { source = Source(cue.clip.name + " Loop", spatial) };
                loop.source.loop = true;
                loop.source.volume = 0;
                loops.Add((cue, key), loop);
            }
            var source = loop.source;
            source.transform.position = spatial ? SourcePosition(cue, position) : position;
            source.maxDistance = cue.distance;
            source.spatialBlend = spatial && splitMonkey == null ? 1f : 0f;
            ApplySoundSettings(source, cue);
            if (source.clip != cue.clip) source.clip = cue.clip;
            float target = play && cue.clip != null ? cue.volume : 0;
            if (spatial && splitMonkey != null) target *= SplitScreenGain(source, cue);
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 5);
            if (target > 0 && !source.isPlaying) source.Play();
            else if (target <= 0 && source.volume <= 0 && source.isPlaying) source.Stop();
        }

        private void OneShot(Cue cue, Vector3 position)
        {
            if (!isActiveAndEnabled || cue.clip == null || (online != null && !online.AudioConnected)) return;
            var source = shots.Find(item => !item.isPlaying);
            if (source == null)
            {
                source = Source("Gameplay One Shot", true);
                shots.Add(source);
            }
            source.transform.position = SourcePosition(cue, position);
            source.maxDistance = cue.distance;
            var ear = Array.Find(listeners ?? Array.Empty<AudioListener>(), item => item != null && item.isActiveAndEnabled);
            if (ear != null) listenerPosition = ear.transform.position;
            RefreshMonkeyListener();
            source.spatialBlend = splitMonkey == null ? 1f : 0f;
            ApplySoundSettings(source, cue);
            source.PlayOneShot(cue.clip, cue.volume * (splitMonkey == null ? 1f : SplitScreenGain(source, cue)));
        }

        private static Vector3 SourcePosition(Cue cue, Vector3 fallback) => cue.sourceAnchor != null
            ? cue.sourceAnchor.position + cue.sourceAnchor.rotation * cue.sourceOffset
            : fallback + cue.sourceOffset;

        private static void ApplySoundSettings(AudioSource source, Cue cue)
        {
            source.pitch = cue.playbackSpeed;
            bool filterTone = cue.toneCutoffHz < 22000f;
            if (!source.TryGetComponent<AudioLowPassFilter>(out var filter))
            {
                if (!filterTone) return;
                filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            }
            filter.cutoffFrequency = cue.toneCutoffHz;
            filter.enabled = filterTone;
        }
    }

    internal sealed class Level1CrateImpact : MonoBehaviour
    {
        private Level1GameplayAudio audioRig;
        private Rigidbody body;
        private float nextImpact;
        internal void Configure(Level1GameplayAudio rig)
        {
            audioRig = rig;
            body = GetComponent<Rigidbody>();
        }
        private void OnCollisionEnter(Collision collision)
        {
            if (body == null || body.isKinematic || Time.time < nextImpact ||
                Mathf.Abs(collision.relativeVelocity.y) < .85f) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (contact.normal.y < .45f) continue;
                nextImpact = Time.time + .25f;
                audioRig.CrateLanded(contact.point);
                break;
            }
        }
    }
}
