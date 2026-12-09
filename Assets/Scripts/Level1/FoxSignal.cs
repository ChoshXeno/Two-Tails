using System;
using System.Collections.Generic;
using TwoTails.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    public sealed class FoxSignal : MonoBehaviour
    {
        [Serializable]
        internal sealed class Target
        {
            public string id;
            public Transform root, anchor;
            [NonSerialized] public Renderer[] renderers;
            [NonSerialized] public float preview;
            public bool Active => root != null && root.gameObject.activeInHierarchy &&
                Array.Exists(renderers, Visible);
        }

        [SerializeField, Min(0)] private float signalRadius = 12;
        [SerializeField] private Color previewColor = Color.white;
        [SerializeField] private Color signalColor = new(.24f, .83f, 1);
        [SerializeField, Range(1, 6)] private int outlineWidth = 3;
        [SerializeField, Min(.1f)] private float signalDuration = 5;
        [SerializeField, Min(0)] private float previewFade = .16f;
        [SerializeField, Min(0)] private float whiteToSignal = .25f;
        [SerializeField, Min(0)] private float teammateFade = .25f;
        [SerializeField, Min(0)] private float endFade = .4f;
        [SerializeField] private Target[] targets = Array.Empty<Target>();

        private static readonly Dictionary<Scene, FoxSignal> instances = new();
        private Transform fox;
        private int recovery;
        private bool selecting;
        private Target marked;
        private double endsAt;
        private Func<double> clock;
        private Action<string> submit;
        private bool pending;
        private double pendingUntil;
        private PrototypeMotor authorityActor;
        private Target authorityTarget;
        private int authorityRecovery;
        private double Now => clock?.Invoke() ?? Time.unscaledTimeAsDouble;
        internal bool Selecting => selecting;
        internal static FoxSignal For(Scene scene) => instances.TryGetValue(scene, out var value) ? value : null;
        internal int Width => outlineWidth;
        internal static bool Visible(Renderer r) => r != null && r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff;

        private void OnEnable()
        {
            instances[gameObject.scene] = this;
#if UNITY_EDITOR
            if (gameObject.scene.name == "Level1_Final") LoadAuthoredMarkers();
#endif
            foreach (var target in targets)
                target.renderers = target.root != null ? target.root.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
        }

#if UNITY_EDITOR
        public void LoadAuthoredMarkers()
        {
            var entries = new List<Target>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var marker in root.GetComponentsInChildren<TwoTails.Blockout.BlockoutMarker>(true))
            {
                if (!marker.isActiveAndEnabled || marker.markerType != TwoTails.Blockout.MarkerType.XRay) continue;
                var target = marker.xrayTarget != null ? marker.xrayTarget : marker.transform;
                if (target.gameObject.scene != gameObject.scene || target.CompareTag("EditorOnly") ||
                    !target.GetComponentInChildren<Renderer>(true)) continue;
                entries.Add(new Target { id = marker.markerId, root = target,
                    anchor = marker.transform != target ? marker.transform : null });
            }
            targets = entries.ToArray();
        }
#endif

        private void OnDisable()
        {
            instances.Remove(gameObject.scene);
            ResetSignal();
        }

        internal static bool CanUse(PrototypeMotor motor) => motor != null && motor.gameObject.activeInHierarchy &&
            motor.GetComponent<PrototypeAnimal>()?.Species == PrototypeSpecies.Fox &&
            !motor.IsRecovering && !motor.StoryLocked && !motor.IsOnRope;

        internal void ConfigureOnline(Func<double> time, Action<string> request)
        {
            clock = time;
            submit = request;
        }

        internal void ResetSignal()
        {
            marked = null;
            endsAt = 0;
            selecting = pending = false;
            fox = null;
            authorityActor = null;
            authorityTarget = null;
            foreach (var target in targets) target.preview = 0;
        }

        internal void Toggle(PrototypeMotor motor)
        {
            if (!CanUse(motor) || marked != null || pending) return;
            selecting = !selecting;
            fox = motor.transform;
            recovery = motor.RecoveryRevision;
        }

        private void Update()
        {
            if (fox != null)
            {
                var motor = fox.GetComponent<PrototypeMotor>();
                if (!CanUse(motor) || recovery != motor.RecoveryRevision)
                {
                    selecting = pending = false;
                    if (submit == null) ResetSignal();
                }
            }
            if (pending && Now >= pendingUntil) pending = false;
            if (marked != null && (!marked.Active || Now >= endsAt + endFade)) marked = null;
            foreach (var target in targets)
            {
                float desired = selecting && fox != null && InRange(target, fox.position) ? 1 : 0;
                target.preview = previewFade <= 0 ? desired :
                    Mathf.MoveTowards(target.preview, desired, Time.unscaledDeltaTime / previewFade);
            }
        }

        private bool InRange(Target target, Vector3 position)
        {
            if (!target.Active) return false;
            float limit = signalRadius * signalRadius;
            if (target.anchor != null) return (target.anchor.position - position).sqrMagnitude <= limit;
            foreach (var renderer in target.renderers)
                if (Visible(renderer) && renderer.bounds.SqrDistance(position) <= limit) return true;
            return false;
        }

        internal void Pick(PrototypeFollowCamera follow, Vector2 point)
        {
            if (!selecting || pending || fox == null || follow == null || follow.Target != fox || follow.IsCinematic) return;
            var camera = follow.GetComponent<Camera>();
            if (!camera.pixelRect.Contains(point)) return;
            var ray = camera.ScreenPointToRay(point);
            float nearest = camera.farClipPlane;
            Target chosen = null;
            foreach (var target in targets)
            {
                if (!InRange(target, fox.position)) continue;
                foreach (var renderer in target.renderers)
                {
                    if (!Visible(renderer) || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                        !renderer.bounds.IntersectRay(ray, out float boundsDistance) || boundsDistance >= nearest) continue;
                    if (!TryHit(renderer, ray, nearest, out float distance)) continue;
                    nearest = distance;
                    chosen = target;
                }
            }
            if (chosen == null) return;
            foreach (var hit in Physics.RaycastAll(ray, nearest, camera.cullingMask, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(chosen.root) && !hit.transform.IsChildOf(fox) &&
                    (hit.collider is TerrainCollider || hit.collider is MeshCollider &&
                     hit.collider.TryGetComponent<Renderer>(out var surface) && Visible(surface))) return;
            // Many dressed platforms and props have no collider. Test opaque
            // rendered geometry too, so a click cannot pass through those meshes.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!Visible(renderer) || renderer.transform.IsChildOf(chosen.root) ||
                    (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                    !renderer.bounds.IntersectRay(ray, out float distance) || distance >= nearest) continue;
                if (Array.Exists(renderer.sharedMaterials, material => material != null &&
                    material.renderQueue < 2450 && !material.IsKeywordEnabled("_ALPHATEST_ON")) &&
                    TryHit(renderer, ray, nearest - .015f, out _)) return;
            }
            if (submit != null)
            {
                pending = true;
                pendingUntil = Now + 2;
                submit(chosen.id);
            }
            else if (TryConfirm(fox.GetComponent<PrototypeMotor>(), chosen.id))
                selecting = false;
        }

        private static bool TryHit(Renderer renderer, Ray ray, float limit, out float distance)
        {
            distance = limit;
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh != null && mesh.isReadable)
            {
                var origin = renderer.transform.InverseTransformPoint(ray.origin);
                var segment = renderer.transform.InverseTransformVector(ray.direction * limit);
                if (!PrototypeCameraOcclusion.TryHitMesh(mesh, origin, segment, out float fraction)) return false;
                distance = fraction * limit;
                return true;
            }
            if (!renderer.TryGetComponent<Collider>(out var collider) || !collider.Raycast(ray, out var hit, limit)) return false;
            distance = hit.distance;
            return true;
        }

        internal bool TryConfirm(PrototypeMotor actor, string id)
        {
            if (!CanUse(actor) || marked != null) return false;
            var target = Find(id);
            if (target == null || !InRange(target, actor.transform.position)) return false;
            authorityActor = actor;
            authorityTarget = target;
            authorityRecovery = actor.RecoveryRevision;
            Apply(id, Now + signalDuration);
            return true;
        }

        internal bool InvalidAuthority => authorityActor != null &&
            (!CanUse(authorityActor) || authorityActor.RecoveryRevision != authorityRecovery ||
             (authorityTarget != null && !authorityTarget.Active));
        internal double EndsAt => endsAt;
        private Target Find(string id) => Array.Find(targets, target => target.id == id);

        internal void Apply(string id, double end)
        {
            marked = string.IsNullOrEmpty(id) ? null : Find(id);
            endsAt = end;
            selecting = pending = false;
            if (marked != null) marked.preview = 0;
        }

        internal void Collect(Camera camera, List<(Renderer renderer, Color color, bool through)> draws)
        {
            if (!camera.TryGetComponent<PrototypeFollowCamera>(out var follow) || follow.Target == null || follow.IsCinematic) return;
            bool foxView = fox != null && follow.Target == fox && CanUse(fox.GetComponent<PrototypeMotor>());
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            if (foxView)
                foreach (var target in targets)
                    if (target != marked && target.preview > 0 && target.Active)
                        Add(target, previewColor, target.preview, false);
            if (marked == null || !marked.Active) return;
            float age = (float)(Now - (endsAt - signalDuration));
            float opacity = Now <= endsAt ? 1 : 1 - Ramp((float)(Now - endsAt), endFade);
            float cyan = Ramp(age, foxView ? whiteToSignal : teammateFade);
            if (foxView) Add(marked, previewColor, opacity * (1 - cyan), false);
            Add(marked, signalColor, opacity * cyan, true);

            void Add(Target target, Color tint, float alpha, bool through)
            {
                tint.a *= alpha;
                if (tint.a <= 0) return;
                foreach (var r in target.renderers)
                    if (Visible(r) && (camera.cullingMask & (1 << r.gameObject.layer)) != 0 &&
                        GeometryUtility.TestPlanesAABB(planes, r.bounds))
                        draws.Add((r, tint, through));
            }
        }

        private static float Ramp(float elapsed, float duration) =>
            duration <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
    }
}
