using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace TwoTails.Prototype
{
    public sealed class PrototypeFollowCamera : MonoBehaviour
    {
        [SerializeField, Tooltip("P1's controller root.")] private Transform target;
        [SerializeField, Tooltip("P1's visual forward at spawn. Used to set the initial orbit yaw once.")] private Transform spawnFacing;
        [SerializeField, Tooltip("Orbit pivot height above P1's feet in metres.")] private float pivotHeight = 1.2f;
        [SerializeField, Min(0.1f), Tooltip("Initial unobstructed orbit distance in metres.")] private float distance = 5f;
        [SerializeField, Min(0.1f), Tooltip("Closest user-selected orbit distance in metres. Obstructions can bring the camera closer.")] private float minimumDistance = 2f;
        [SerializeField, Min(0.1f), Tooltip("Farthest user-selected orbit distance in metres.")] private float maximumDistance = 8f;
        [SerializeField, Min(0.01f), Tooltip("Smoothing time for wheel and pinch zoom.")] private float zoomTime = 0.12f;
        [SerializeField, Min(0f), Tooltip("Metres of zoom per standard mouse wheel tick.")] private float wheelSensitivity = 0.5f;
        [SerializeField, Min(0f), Tooltip("Metres of zoom per screen short edge of pinch movement.")] private float pinchSensitivity = 6f;
        [SerializeField, Tooltip("Initial downwards orbit angle in degrees.")] private float initialPitch = 25f;
        [SerializeField, Range(-85f, 85f), Tooltip("Minimum downwards orbit angle in degrees.")] private float minimumPitch = -10f;
        [SerializeField, Range(-85f, 85f), Tooltip("Maximum downwards orbit angle in degrees.")] private float maximumPitch = 65f;
        [SerializeField, Min(0f), Tooltip("Degrees of orbit per mouse drag pixel.")] private float mouseSensitivity = 0.22f;
        [SerializeField, Min(0f), Tooltip("Degrees of orbit per touch drag pixel.")] private float touchSensitivity = 0.16f;
        [SerializeField, Tooltip("Reverse the vertical direction of mouse and touch drags.")] private bool invertY;
        [SerializeField, Min(0.01f), Tooltip("Smoothing time for the position of the follow pivot.")] private float smoothTime = 0.10f;
        [SerializeField, Min(0.01f), Tooltip("Smoothing time for the drag angle.")] private float rotationTime = 0.075f;
        [SerializeField, Tooltip("Solid prototype geometry. Characters and decorative props are excluded.")] private LayerMask obstructionMask = 1;
        [SerializeField, Min(0.01f), Tooltip("SphereCast radius in metres.")] private float obstructionRadius = 0.2f;
        [SerializeField, Min(0f), Tooltip("Gap in metres to leave before a camera obstruction.")] private float obstructionPadding = 0.08f;
        [SerializeField, Min(0.01f), Tooltip("Smoothing time for returning to full distance after an obstruction.")] private float recoveryTime = 0.22f;
        [SerializeField, Range(.05f, 1f), Tooltip("Opacity of objects between this camera and its animal.")] private float occluderOpacity = .5f;
        [SerializeField, Min(.01f), Tooltip("Seconds to fade a blocker in or return it to full opacity.")] private float occluderFadeTime = .22f;

        public Transform Target => target;
        private Vector3 pivot;
        private Vector3 pivotVelocity;
        private float desiredYaw;
        private float desiredPitch;
        private float yaw;
        private float pitch;
        private float yawVelocity;
        private float pitchVelocity;
        private float desiredDistance;
        private float zoomDistance;
        private float zoomVelocity;
        private float obstructionLimit;
        private float obstructionVelocity;
        private Vector3 menuPosition;
        private Quaternion menuRotation;
        private Transform cinematicAnchor, cinematicFocus;
        private Vector3 cinematicStart, cinematicOffset;
        private Quaternion cinematicRotation;
        private AnimationCurve cinematicEasing;
        private Camera view;
        private readonly PrototypeCameraOcclusion occlusion = new();
        private float cinematicStarted, cinematicDuration, cinematicFov, originalFov;
        public bool IsCinematic => cinematicAnchor != null;

        private float DistanceLimit => Mathf.Max(minimumDistance, maximumDistance);

        private void Awake()
        {
            menuPosition = transform.position;
            menuRotation = transform.rotation;
            view = GetComponent<Camera>();
        }

        private void Start() => ResetOrbit();

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            occlusion.Dispose();
        }

        private void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == view && target != null && target.gameObject.activeInHierarchy && !IsCinematic)
                occlusion.Apply(camera, target, pivotHeight, occluderOpacity, occluderFadeTime);
        }

        private void AfterCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == view) occlusion.Restore();
        }

        public void Bind(Transform player, Transform facing)
        {
            target = player;
            spawnFacing = facing;
            if (target == null)
                transform.SetPositionAndRotation(menuPosition, menuRotation);
            else
                ResetOrbit();
        }

        private void ResetOrbit()
        {
            if (target == null)
                return;

            desiredYaw = yaw = (spawnFacing != null ? spawnFacing : target).eulerAngles.y;
            desiredPitch = pitch = Mathf.Clamp(initialPitch, minimumPitch, maximumPitch);
            pivotVelocity = Vector3.zero;
            yawVelocity = pitchVelocity = zoomVelocity = obstructionVelocity = 0f;
            pivot = target.position + Vector3.up * pivotHeight;
            desiredDistance = zoomDistance = Mathf.Clamp(distance, minimumDistance, DistanceLimit);
            obstructionLimit = DistanceLimit;
            PlaceCamera();
        }

        public void AddDrag(Vector2 pixelDelta, bool touch)
        {
            if (IsCinematic) return;
            float sensitivity = touch ? touchSensitivity : mouseSensitivity;
            desiredYaw = Mathf.Repeat(desiredYaw + pixelDelta.x * sensitivity, 360f);
            float vertical = pixelDelta.y * sensitivity * (invertY ? 1f : -1f);
            desiredPitch = Mathf.Clamp(desiredPitch + vertical, minimumPitch, maximumPitch);
        }

        public void AddOrbitDegrees(Vector2 delta)
        {
            if (IsCinematic) return;
            desiredYaw = Mathf.Repeat(desiredYaw + delta.x, 360f);
            desiredPitch = Mathf.Clamp(desiredPitch - delta.y, minimumPitch, maximumPitch);
        }
        public void AddZoomMetres(float delta) => ChangeZoom(delta);

        public void AddWheelZoom(float ticks) => ChangeZoom(ticks * wheelSensitivity);

        public void AddPinchZoom(float normalizedSpread) => ChangeZoom(normalizedSpread * pinchSensitivity);

        private void ChangeZoom(float amount)
        {
            if (IsCinematic) return;
            desiredDistance = Mathf.Clamp(desiredDistance - amount, minimumDistance, DistanceLimit);
        }

        internal void SetCinematic(Transform anchor, Transform focus, float duration,
            AnimationCurve easing, Vector3 offset, float optionalFov)
        {
            if (cinematicAnchor == anchor) return;
            if (anchor == null)
            {
                cinematicAnchor = null;
                if (view != null) view.fieldOfView = originalFov;
                ResetOrbit();
                return;
            }
            cinematicAnchor = anchor;
            cinematicFocus = focus;
            cinematicStart = transform.position;
            cinematicRotation = transform.rotation;
            cinematicStarted = Time.unscaledTime;
            cinematicDuration = Mathf.Max(.01f, duration);
            cinematicEasing = easing;
            cinematicOffset = offset;
            cinematicFov = optionalFov;
            if (view != null) originalFov = view.fieldOfView;
        }

        private void PlaceCinematic()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - cinematicStarted) / cinematicDuration);
            float blend = cinematicEasing != null ? Mathf.Clamp01(cinematicEasing.Evaluate(t)) : t;
            Vector3 focus = cinematicFocus != null ? cinematicFocus.position : cinematicAnchor.position + cinematicAnchor.forward;
            Vector3 destination = cinematicAnchor.TransformPoint(cinematicOffset);
            Vector3 sight = destination - focus;
            if (Physics.SphereCast(focus, obstructionRadius, sight.normalized, out var wall, sight.magnitude,
                    obstructionMask, QueryTriggerInteraction.Ignore))
                destination = focus + sight.normalized * Mathf.Max(.05f, wall.distance - obstructionPadding);
            Vector3 position = Vector3.Lerp(cinematicStart, destination, blend);
            Vector3 travel = position - transform.position;
            if (Physics.SphereCast(transform.position, obstructionRadius, travel.normalized, out var obstruction,
                    travel.magnitude, obstructionMask, QueryTriggerInteraction.Ignore))
                position = transform.position + travel.normalized * Mathf.Max(0f, obstruction.distance - obstructionPadding);
            Vector3 look = focus - position;
            Quaternion rotation = look.sqrMagnitude > .001f ? Quaternion.LookRotation(look) : cinematicAnchor.rotation;
            transform.SetPositionAndRotation(position, Quaternion.Slerp(cinematicRotation, rotation, blend));
            if (view != null && cinematicFov > 0f) view.fieldOfView = Mathf.Lerp(originalFov, cinematicFov, blend);
        }

        private void LateUpdate()
        {
            if (IsCinematic) { PlaceCinematic(); return; }
            if (target == null)
                return;

            pivot = Vector3.SmoothDamp(pivot, target.position + Vector3.up * pivotHeight,
                ref pivotVelocity, smoothTime);
            yaw = Mathf.SmoothDampAngle(yaw, desiredYaw, ref yawVelocity, rotationTime);
            pitch = Mathf.SmoothDamp(pitch, desiredPitch, ref pitchVelocity, rotationTime);
            zoomDistance = Mathf.SmoothDamp(zoomDistance, desiredDistance, ref zoomVelocity, zoomTime);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backwards = rotation * Vector3.back;
            float allowed = DistanceLimit;
            if (occlusion.TryGetHardObstruction(view, target, pivot, backwards, zoomDistance,
                    obstructionRadius, obstructionMask, pivotHeight, occluderOpacity, out float hitDistance))
                allowed = Mathf.Max(0.01f, hitDistance - obstructionPadding);

            if (obstructionLimit > allowed)
            {
                obstructionLimit = allowed;
                obstructionVelocity = 0f;
            }
            else
            {
                obstructionLimit = Mathf.SmoothDamp(obstructionLimit, allowed, ref obstructionVelocity, recoveryTime);
            }

            transform.SetPositionAndRotation(pivot + backwards * Mathf.Min(zoomDistance, obstructionLimit), rotation);
        }
    }

    internal sealed class PrototypeCameraOcclusion
    {
        private const string Opacity = "_CameraOcclusionOpacity";
        private static MeshRenderer[] sceneRenderers;
        private static readonly Dictionary<Mesh, (Vector3[] vertices, int[] triangles)> meshGeometry = new();
        private static Scene cachedScene;
        private static float refreshAt;
        private readonly HashSet<MeshRenderer> blockers = new();
        private readonly Dictionary<MeshRenderer, float> fades = new();
        private readonly List<MeshRenderer> fadeKeys = new();
        private readonly List<Material> slots = new();
        private readonly List<MeshRenderer> nearbyRenderers = new();
        private readonly List<Collider> nearbyColliders = new();
        private readonly List<(MeshRenderer renderer, List<Material> original)> changed = new();
        private readonly Stack<List<Material>> originalMaterialPool = new();
        private readonly Dictionary<(Material source, int step), Material> variants = new();
        private RaycastHit[] orbitHits = new RaycastHit[16];
        private float lastOpacity = 1f;
        private float checkAt;
        private Transform lastTarget;

        public void Apply(Camera camera, Transform target, float pivotHeight, float opacity, float fadeTime)
        {
            Restore();
            if (opacity >= 1f) return;
            if (lastOpacity != opacity)
            {
                DestroyVariants();
                lastOpacity = opacity;
            }

            float now = Time.unscaledTime;
            Scene scene = camera.gameObject.scene;
            if (sceneRenderers == null || cachedScene != scene || now >= refreshAt)
            {
                if (cachedScene != scene) meshGeometry.Clear();
                sceneRenderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
                cachedScene = scene;
                refreshAt = now + 2f;
            }
            if (lastTarget != target || now >= checkAt)
            {
                if (lastTarget != target) fades.Clear();
                lastTarget = target;
                checkAt = now + .05f;
                FindBlockers(camera, target, pivotHeight, scene);
            }

            foreach (var blocker in blockers)
                fades.TryAdd(blocker, 0f);
            fadeKeys.Clear();
            fadeKeys.AddRange(fades.Keys);
            float delta = Time.unscaledDeltaTime / Mathf.Max(.01f, fadeTime);
            foreach (var renderer in fadeKeys)
            {
                float progress = Mathf.MoveTowards(fades[renderer], blockers.Contains(renderer) ? 1f : 0f, delta);
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || progress <= 0f)
                {
                    fades.Remove(renderer);
                    continue;
                }
                fades[renderer] = progress;
                int step = Mathf.CeilToInt(Mathf.SmoothStep(0f, 64f, progress));
                renderer.GetSharedMaterials(slots);
                List<Material> original = null;
                for (int i = 0; i < slots.Count; i++)
                {
                    var source = slots[i];
                    if (source == null) continue;
                    var faded = VariantFor(source, step);
                    if (faded == null) continue;
                    if (original == null)
                    {
                        original = originalMaterialPool.Count > 0 ? originalMaterialPool.Pop() : new List<Material>();
                        original.AddRange(slots);
                    }
                    slots[i] = faded;
                }
                if (original == null) continue;
                changed.Add((renderer, original));
                renderer.SetSharedMaterials(slots);
            }
        }

        public bool TryGetHardObstruction(Camera camera, Transform target, Vector3 pivot, Vector3 direction,
            float distance, float radius, int mask, float pivotHeight, float opacity, out float nearest)
        {
            int count;
            while ((count = Physics.SphereCastNonAlloc(pivot, radius, direction, orbitHits,
                distance, mask, QueryTriggerInteraction.Ignore)) == orbitHits.Length)
                System.Array.Resize(ref orbitHits, orbitHits.Length * 2);

            nearest = float.PositiveInfinity;
            var origin = pivot + direction * distance;
            var focus = AnimalFocus(target, pivotHeight);
            for (int i = 0; i < count; i++)
            {
                var hit = orbitHits[i];
                if (hit.distance >= nearest) continue;
                var collider = hit.collider;
                if (opacity < 1f && camera != null && BlocksSight(collider, origin, focus) &&
                    HasFadeableRenderer(collider, camera, origin, focus))
                    continue;
                nearest = hit.distance;
            }
            return !float.IsPositiveInfinity(nearest);
        }

        private static Vector3 AnimalFocus(Transform target, float pivotHeight)
        {
            var body = target.GetComponent<CharacterController>();
            return body != null && body.enabled ? body.bounds.center :
                target.position + Vector3.up * (pivotHeight * .5f);
        }

        private static bool BlocksSight(Collider collider, Vector3 origin, Vector3 focus)
        {
            if (collider == null || !collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy) return false;
            var segment = focus - origin;
            return collider.Raycast(new Ray(origin, segment), out _, segment.magnitude) ||
                collider.Raycast(new Ray(focus, -segment), out _, segment.magnitude);
        }

        private bool HasFadeableRenderer(Collider collider, Camera camera, Vector3 origin, Vector3 focus)
        {
            if (collider is TerrainCollider || collider.GetComponentInParent<PrototypeMotor>() != null ||
                collider.GetComponentInParent<PrototypeAnimal>() != null) return false;
            var lod = collider.GetComponentInParent<LODGroup>();
            var owner = lod != null ? lod.transform : collider.transform;
            if (lod == null && collider.GetComponentInParent<MeshRenderer>() is { } parent) owner = parent.transform;
            var segment = focus - origin;
            var ray = new Ray(origin, segment);
            owner.GetComponentsInChildren(false, nearbyRenderers);
            foreach (var renderer in nearbyRenderers)
            {
                if (!renderer.enabled || renderer.forceRenderingOff ||
                    (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                    !renderer.bounds.IntersectRay(ray, out float hit) || hit >= segment.magnitude) continue;
                if (TryGetReadableMesh(renderer, out var mesh) &&
                    !HitsVisibleMesh(mesh, renderer.transform.InverseTransformPoint(origin),
                        renderer.transform.InverseTransformVector(segment))) continue;
                renderer.GetSharedMaterials(slots);
                foreach (var material in slots)
                    if (CanFade(material)) return true;
            }
            return false;
        }

        private void FindBlockers(Camera camera, Transform target, float pivotHeight, Scene scene)
        {
            blockers.Clear();
            Vector3 focus = AnimalFocus(target, pivotHeight);
            Vector3 origin = camera.transform.position;
            Vector3 toAnimal = focus - origin;
            float distance = toAnimal.magnitude;
            if (distance <= .001f) return;
            Vector3 direction = toAnimal / distance;
            float depth = Vector3.Dot(direction, camera.transform.forward);
            if (depth <= 0f) return;
            float clippedDistance = camera.nearClipPlane / depth;
            if (clippedDistance >= distance) return;
            origin += direction * clippedDistance;
            toAnimal = focus - origin;
            distance -= clippedDistance;
            var ray = new Ray(origin, direction);

            foreach (var renderer in sceneRenderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.forceRenderingOff ||
                    renderer.gameObject.scene != scene || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                    !renderer.bounds.IntersectRay(ray, out float hit) || hit >= distance)
                    continue;
                if (renderer.GetComponentInParent<PrototypeAnimal>() != null ||
                    renderer.GetComponentInParent<PrototypeMotor>() != null)
                    continue;

                // Local bounds avoid fading meshes whose rotated world bounds only graze the ray.
                var localOrigin = renderer.transform.InverseTransformPoint(origin);
                var localSegment = renderer.transform.InverseTransformVector(toAnimal);
                if (!renderer.localBounds.IntersectRay(new Ray(localOrigin, localSegment), out float localHit) ||
                    localHit >= localSegment.magnitude)
                    continue;
                var lod = renderer.GetComponentInParent<LODGroup>();
                var colliderRoot = lod != null ? lod.transform : renderer.transform;
                colliderRoot.GetComponentsInChildren(false, nearbyColliders);
                if (nearbyColliders.Count == 0 && renderer.transform.parent != null)
                    renderer.transform.parent.GetComponents(nearbyColliders);
                bool hasSolid = false;
                bool hitSolid = false;
                foreach (var collider in nearbyColliders)
                {
                    if (!collider.enabled || !collider.gameObject.activeInHierarchy || collider.isTrigger ||
                        collider is TerrainCollider) continue;
                    hasSolid = true;
                    if (BlocksSight(collider, origin, focus)) { hitSolid = true; break; }
                }
                if (hasSolid && !hitSolid) continue;
                // Bounds are only a broad-phase test. Readable meshes must also
                // intersect the ray, even when their physics collider is a rough proxy.
                if (TryGetReadableMesh(renderer, out var mesh))
                {
                    // Empty pixels in cutout foliage cards cannot confirm an obstruction.
                    if ((!hitSolid && HasCutout(renderer)) || !HitsVisibleMesh(mesh, localOrigin, localSegment))
                        continue;
                }
                else if (!hitSolid)
                    continue;
                blockers.Add(renderer);
            }
        }

        private static bool TryGetReadableMesh(MeshRenderer renderer, out Mesh mesh)
        {
            mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            return mesh != null && mesh.isReadable;
        }

        private static bool HitsVisibleMesh(Mesh mesh, Vector3 origin, Vector3 segment) =>
            HitMesh(mesh, origin, segment, false, out _);

        internal static bool TryHitMesh(Mesh mesh, Vector3 origin, Vector3 segment, out float fraction) =>
            HitMesh(mesh, origin, segment, true, out fraction);

        private static bool HitMesh(Mesh mesh, Vector3 origin, Vector3 segment, bool findNearest, out float fraction)
        {
            fraction = 1f;
            if (!meshGeometry.TryGetValue(mesh, out var geometry))
            {
                geometry = (mesh.vertices, mesh.triangles);
                meshGeometry.Add(mesh, geometry);
            }
            var (vertices, triangles) = geometry;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var edge1 = vertices[triangles[i + 1]] - a;
                var edge2 = vertices[triangles[i + 2]] - a;
                var cross = Vector3.Cross(segment, edge2);
                float determinant = Vector3.Dot(edge1, cross);
                // Compare relative to the operands so tiny imported coordinates and
                // large instance scales use the same parallel-ray tolerance.
                double toleranceSquared = 1e-12 * edge1.sqrMagnitude * cross.sqrMagnitude;
                if ((double)determinant * determinant <= toleranceSquared) continue;
                var offset = origin - a;
                float u = Vector3.Dot(offset, cross) / determinant;
                if (u < 0f || u > 1f) continue;
                var normalCross = Vector3.Cross(offset, edge1);
                float v = Vector3.Dot(segment, normalCross) / determinant;
                if (v < 0f || u + v > 1f) continue;
                float hit = Vector3.Dot(edge2, normalCross) / determinant;
                if (hit <= 0f || hit >= fraction) continue;
                fraction = hit;
                if (!findNearest) return true;
            }
            return fraction < 1f;
        }

        private static bool HasCutout(MeshRenderer renderer)
        {
            foreach (var material in renderer.sharedMaterials)
                if (material != null && material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > .5f)
                    return true;
            return false;
        }

        private static bool CanFade(Material material) => material != null &&
            material.renderQueue < (int)RenderQueue.Transparent &&
            (material.HasProperty(Opacity) || (material.HasProperty("_Surface") && material.HasProperty("_BaseColor") &&
                material.HasProperty("_SrcBlend") && material.HasProperty("_DstBlend") && material.HasProperty("_ZWrite")));

        private Material VariantFor(Material source, int step)
        {
            if (!CanFade(source)) return null;
            var key = (source, step);
            if (variants.TryGetValue(key, out var variant)) return variant;
            float opacity = Mathf.Lerp(1f, lastOpacity, step / 64f);
            variant = new Material(source) { hideFlags = HideFlags.HideAndDontSave, renderQueue = (int)RenderQueue.Transparent };
            variant.SetOverrideTag("RenderType", "Transparent");
            variant.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            variant.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            variant.SetFloat("_ZWrite", 0);
            variant.SetShaderPassEnabled("DepthOnly", false);
            variant.SetShaderPassEnabled("DepthNormals", false);
            if (source.HasProperty(Opacity)) variant.SetFloat(Opacity, opacity);
            else
            {
                variant.SetFloat("_Surface", 1);
                variant.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                variant.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                var color = variant.GetColor("_BaseColor");
                color.a *= opacity;
                variant.SetColor("_BaseColor", color);
                if (variant.HasProperty("_AlphaClip") && variant.GetFloat("_AlphaClip") > .5f &&
                    variant.HasProperty("_Cutoff"))
                    variant.SetFloat("_Cutoff", variant.GetFloat("_Cutoff") * opacity);
            }
            variants.Add(key, variant);
            return variant;
        }

        public void Restore()
        {
            foreach (var (renderer, original) in changed)
            {
                if (renderer != null) renderer.SetSharedMaterials(original);
                original.Clear();
                originalMaterialPool.Push(original);
            }
            changed.Clear();
        }

        public void Dispose()
        {
            Restore();
            DestroyVariants();
            blockers.Clear();
            fades.Clear();
            lastTarget = null;
        }

        private void DestroyVariants()
        {
            foreach (var material in variants.Values)
                if (material != null) Object.Destroy(material);
            variants.Clear();
        }
    }
}
