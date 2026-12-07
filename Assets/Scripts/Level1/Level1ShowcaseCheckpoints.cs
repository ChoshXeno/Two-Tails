using System;
using TwoTails.Prototype;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TwoTails.Level1
{
    public sealed class Level1ShowcaseCheckpoints : MonoBehaviour
    {
        [Serializable]
        private struct Checkpoint
        {
            public string label;
            public Vector3 fox;
            public Vector3 monkey;
            public Vector3 facing;
        }

        [SerializeField] private PrototypeMotor[] players;
        [SerializeField] private Checkpoint[] points;
        [SerializeField, Min(.5f)] private float activationRadius = 2.2f;
        [SerializeField] private bool showStatus = true;
        private readonly int[] current = { 0, 0 };
        private readonly bool[] present = new bool[2];
        private int manuallySelected;
        private InputAction previous, next;
        private Text status;

        internal static bool HasLocalAuthority =>
            NetworkManager.Singleton == null || NetworkManager.Singleton.IsHost;

        internal static bool CanUseShortcuts
        {
            get
            {
                if (!HasLocalAuthority || !Application.isFocused) return false;
                var events = EventSystem.current;
                var selected = events != null ? events.currentSelectedGameObject : null;
                return selected == null || !selected.TryGetComponent<InputField>(out var field) || !field.isFocused;
            }
        }

        private void OnEnable()
        {
            previous = new InputAction("Previous checkpoint", InputActionType.Button, "<Keyboard>/pageUp");
            next = new InputAction("Next checkpoint", InputActionType.Button, "<Keyboard>/pageDown");
            previous.performed += Previous;
            next.performed += Next;
            previous.Enable();
            next.Enable();
        }

        private void Start()
        {
            if (!showStatus) return;
            var canvas = PrototypeTestMenu.CanvasRoot("Showcase Checkpoint HUD");
            canvas.transform.SetParent(transform, false);
            status = PrototypeTestMenu.TextAt(canvas.transform, "", new Vector2(.5f, .097f), new Vector2(800, 45), 24);
            status.gameObject.AddComponent<Outline>().effectColor = Color.black;
            RefreshStatus();
        }

        private void Update()
        {
            if (!HasLocalAuthority)
            {
                manuallySelected = 0;
                Array.Clear(present, 0, present.Length);
                return;
            }
            for (int seat = 0; seat < players.Length; seat++)
            {
                var player = players[seat];
                bool active = player != null && player.isActiveAndEnabled;
                if (active && !present[seat] && seat == 1 && manuallySelected > 0)
                    Place(seat);
                present[seat] = active;
                if (!active || !player.CanLoadMovingSupport) continue;
                int nearest = -1;
                float distance = activationRadius * activationRadius;
                for (int i = 0; i < points.Length; i++)
                {
                    var offset = player.transform.position - Destination(i, seat);
                    if (Mathf.Abs(offset.y) > 1f || offset.sqrMagnitude > distance) continue;
                    nearest = i;
                    distance = offset.sqrMagnitude;
                }
                if (nearest < 0 || player.ShowcaseCheckpoint == Destination(nearest, seat)) continue;
                player.ShowcaseCheckpoint = Destination(nearest, seat);
                current[seat] = nearest;
                if (seat == 0) manuallySelected = nearest;
                RefreshStatus();
            }
        }

        private Vector3 Destination(int index, int seat) => seat == 0 ? points[index].fox : points[index].monkey;
        private void Previous(InputAction.CallbackContext _) => MoveParty(-1);
        private void Next(InputAction.CallbackContext _) => MoveParty(1);

        private void MoveParty(int direction)
        {
            if (!CanUseShortcuts || !players[0].isActiveAndEnabled || points.Length == 0) return;
            manuallySelected = Mathf.Clamp(manuallySelected + direction, 0, points.Length - 1);
            for (int seat = 0; seat < players.Length; seat++)
            {
                var player = players[seat];
                if (player == null || !player.isActiveAndEnabled) continue;
                Place(seat);
            }
            RefreshStatus();
        }

        private void Place(int seat)
        {
            var player = players[seat];
            Vector3 point = Destination(manuallySelected, seat);
            player.ShowcaseCheckpoint = point;
            player.Warp(point);
            player.Facing.rotation = Quaternion.LookRotation(points[manuallySelected].facing);
            current[seat] = manuallySelected;
        }

        private void RefreshStatus()
        {
            if (status == null || points.Length == 0) return;
            status.text = $"Checkpoint: {points[current[0]].label}  |  PgUp / PgDn";
        }

        private void OnDisable()
        {
            previous?.Dispose();
            next?.Dispose();
            foreach (var player in players)
                if (player != null) player.ShowcaseCheckpoint = null;
        }
    }
}
