using System;
using UnityEngine;

namespace TwoTails.Prototype
{
    [DisallowMultipleComponent]
    public sealed class ClimbableGeometry : MonoBehaviour
    {
        [Flags]
        public enum Faces { Front = 1, Back = 2, Left = 4, Right = 8 }

        [SerializeField] private bool cylinder;
        [SerializeField] private Collider solid;
        [SerializeField, Min(.1f)] private float width = 4f;
        [SerializeField, Min(.1f)] private float height = 3f;
        [SerializeField, Min(.1f)] private float thickness = 1.2f;
        [SerializeField, Min(.1f)] private float radius = 1f;
        [SerializeField, Min(0f)] private float surfaceOffset = .03f;
        [SerializeField] private Faces climbableFaces = Faces.Front;

        public Collider Solid => solid;
        public bool IsCylinder => cylinder;

        public void Configure(Collider geometry, bool round)
        {
            solid = geometry;
            cylinder = round;
            ApplyDimensions();
        }

        private void Awake() => ApplyDimensions();

        public void ApplyDimensions()
        {
            if (solid == null || solid.transform.parent != transform) return;
            solid.transform.localPosition = Vector3.up * (height * .5f);
            solid.transform.localScale = cylinder
                ? new Vector3(2f * radius, height * .5f, 2f * radius)
                : new Vector3(width, height, thickness);
        }

        private Vector3 WorldNormal(Vector3 local) =>
            transform.worldToLocalMatrix.transpose.MultiplyVector(local).normalized;

        internal bool TryAttach(RaycastHit hit, out Vector3 face)
        {
            face = default;
            if (!isActiveAndEnabled || hit.collider != solid) return false;
            Vector3 n = transform.localToWorldMatrix.transpose.MultiplyVector(hit.normal).normalized;
            if (Mathf.Abs(n.y) > .35f) return false;
            if (cylinder) return true;
            face = Mathf.Abs(n.x) > Mathf.Abs(n.z)
                ? Vector3.right * Mathf.Sign(n.x) : Vector3.forward * Mathf.Sign(n.z);
            Faces flag = face.x < 0 ? Faces.Left : face.x > 0 ? Faces.Right :
                face.z < 0 ? Faces.Front : Faces.Back;
            return (climbableFaces & flag) != 0;
        }

        internal Vector3 Step(Vector3 feet, Vector3 face, Vector2 axes, float distance,
            float clearance, Vector3 cameraRight, float cylinderDirection, ref float angle,
            out Vector3 normal, out Vector3 edge, out bool atTop)
        {
            Vector3 local = transform.InverseTransformPoint(feet);
            float axisScale = transform.TransformVector(Vector3.up).magnitude;
            float top = Mathf.Max(0f, height - .9f / axisScale);
            local.y = Mathf.Clamp(local.y + axes.y * distance / axisScale, 0f, top);
            atTop = axes.y > 0 && local.y >= top - .015f;
            if (cylinder)
            {
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 worldTangent = transform.TransformVector(tangent);
                angle = Mathf.Repeat(angle + cylinderDirection * axes.x * distance /
                    (radius * worldTangent.magnitude + clearance), 2f * Mathf.PI);
                face = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                local.x = face.x * radius;
                local.z = face.z * radius;
            }
            else
            {
                bool alongX = face.z != 0f;
                Vector3 tangent = alongX ? Vector3.right : Vector3.forward;
                Vector3 worldTangent = transform.TransformVector(tangent);
                float sign = Vector3.Dot(worldTangent, cameraRight) < 0 ? -1f : 1f;
                float margin = clearance / worldTangent.magnitude;
                float limit = Mathf.Max(0f, (alongX ? width : thickness) * .5f - margin);
                float side = Mathf.Clamp((alongX ? local.x : local.z) +
                    sign * axes.x * distance / worldTangent.magnitude, -limit, limit);
                local.x = alongX ? side : face.x * width * .5f;
                local.z = alongX ? face.z * thickness * .5f : side;
            }
            normal = WorldNormal(face);
            edge = transform.TransformPoint(new Vector3(local.x, height, local.z));
            return transform.TransformPoint(local) + normal * (clearance + surfaceOffset);
        }
    }
}
