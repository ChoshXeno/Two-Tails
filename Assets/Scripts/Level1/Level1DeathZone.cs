using TwoTails.Prototype;
using UnityEngine;

namespace TwoTails.Level1
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class Level1DeathZone : MonoBehaviour
    {
        [SerializeField] private Transform foxRespawn;
        [SerializeField] private Transform monkeyRespawn;

        private void OnTriggerEnter(Collider other)
        {
            if (!Level1CrateLoop.HasAuthority()) return;
            if (other.attachedRigidbody is { } body)
            {
                foreach (var loop in FindObjectsByType<Level1CrateLoop>())
                    if (loop.gameObject.scene == gameObject.scene && loop.TryRespawnCrate(body))
                        return;
            }
            CheckPlayer(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (Level1CrateLoop.HasAuthority()) CheckPlayer(other);
        }

        private void CheckPlayer(Collider other)
        {
            if (other is not CharacterController || !other.TryGetComponent<PrototypeMotor>(out var motor) ||
                motor.UsesLowGravity ||
                !other.TryGetComponent<PrototypeAnimal>(out var animal)) return;

            motor.DieAndRespawn(animal.Species == PrototypeSpecies.Monkey ? monkeyRespawn : foxRespawn);
        }
    }
}
