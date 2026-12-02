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
            if (other is not CharacterController || !other.TryGetComponent<PrototypeMotor>(out var motor) ||
                !other.TryGetComponent<PrototypeAnimal>(out var animal)) return;

            motor.DieAndRespawn(animal.Species == PrototypeSpecies.Monkey ? monkeyRespawn : foxRespawn);
        }
    }
}
