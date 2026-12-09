using Unity.Netcode;
using UnityEngine;

namespace TwoTails.Prototype
{
    [RequireComponent(typeof(PrototypeMotor), typeof(PrototypeLocalInput), typeof(CharacterController))]
    public sealed class NetworkPlayerPrototype : NetworkBehaviour
    {
        [SerializeField] private Renderer capsule;
        [SerializeField] private Material hostMaterial;
        [SerializeField] private Material clientMaterial;
        [SerializeField] private CapsuleCollider serverProxy;

        private readonly NetworkVariable<byte> motion = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private void Update() { if(IsSpawned && IsOwner && Motor.enabled) motion.Value=(byte)Motor.Motion; }
        private void ApplyMotion(byte previous,byte current) { if(!IsOwner && TryGetComponent<PrototypeAnimal>(out var animal)) animal.ApplyMotion((PrototypeMotion)current); }
        private readonly NetworkVariable<byte> slot = new();
        private readonly NetworkVariable<int> heldLogs=new();
        public int HeldLogs=>heldLogs.Value;
        public void SetHeldLogs(int value){if(IsServer)heldLogs.Value=value;}
        public void Exchange(PrototypeSpecies species,Vector3 position){if(!IsServer)return;slot.Value=(byte)species;transform.position=position;ExchangeRpc(position);}
        [Rpc(SendTo.Everyone,InvokePermission=RpcInvokePermission.Server)]
        private void ExchangeRpc(Vector3 position){GetComponent<AnimalMechanicsActor>().Transition(position);}
        private PrototypeNetworkSession session;
        public PrototypeMotor Motor { get; private set; }
        private PrototypeLocalInput input;
        private CharacterController controller;

        internal void ResizeCollisionProxy(CharacterController controller)
        {
            if (serverProxy == null) return;
            serverProxy.height = controller.height;
            serverProxy.radius = controller.radius;
            serverProxy.center = serverProxy.transform.InverseTransformPoint(transform.TransformPoint(controller.center));
        }

        private void Awake()
        {
            Motor = GetComponent<PrototypeMotor>();
            input = GetComponent<PrototypeLocalInput>();
            controller = GetComponent<CharacterController>();
        }

        public override void OnNetworkSpawn()
        {
            motion.OnValueChanged+=ApplyMotion;
            ApplyMotion(0,motion.Value);
            session = NetworkManager.GetComponent<PrototypeNetworkSession>();
            if (IsServer)
                slot.Value = (byte)(AnimalMechanicsWorld.Instance!=null?AnimalMechanicsWorld.Instance.AvailableSpecies((PrototypeSpecies)session.AnimalSlotFor(OwnerClientId),this):(PrototypeSpecies)session.AnimalSlotFor(OwnerClientId));
            if (session.UseScenePlayers)
            {
                input.enabled = false;
                Motor.enabled = false;
                controller.enabled = false;
                Motor.Facing.gameObject.SetActive(false);
                if (serverProxy != null) serverProxy.enabled = false;
                session.Register(this, IsOwner);
                return;
            }

            slot.OnValueChanged += ApplySlot;
            ApplySlot(0, slot.Value);
            if (TwoTails.Adventure.AdventureFlow.Instance is { HoldNetworkPlayers: true })
            {
                NetworkObject.DestroyWithScene = false;
                input.enabled = false;
                Motor.enabled = false;
                controller.enabled = false;
                Motor.Facing.gameObject.SetActive(false);
                if (TryGetComponent<PrototypeAnimal>(out var animal)) animal.enabled = false;
                if (serverProxy != null) serverProxy.enabled = false;
                session.Register(this, IsOwner);
                return;
            }
            if (IsOwner)
            {
                Motor.SetLocalContext(Camera.main.transform);
                controller.enabled = true;
                Motor.enabled = true;
                input.enabled = true;
            }
            if (serverProxy != null)
                serverProxy.enabled = IsServer && !IsOwner;

            session.Register(this, IsOwner);
        }

        internal void ActivateAdventurePlayer(PrototypeFollowCamera follow)
        {
            if (!IsSpawned) return;
            Motor.Facing.gameObject.SetActive(true);
            if (TryGetComponent<PrototypeAnimal>(out var animal)) animal.enabled = true;
            if (serverProxy != null) serverProxy.enabled = IsServer && !IsOwner;
            if (!IsOwner) return;
            follow.Bind(transform, Motor.Facing);
            Motor.SetLocalContext(follow.transform);
            controller.enabled = true;
            Motor.enabled = true;
            input.enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if(IsServer)AnimalMechanicsWorld.Instance?.ReturnLogs(heldLogs.Value);
            motion.OnValueChanged-=ApplyMotion;
            slot.OnValueChanged -= ApplySlot;
            input.enabled = false;
            Motor.enabled = false;
            controller.enabled = false;
            if (serverProxy != null)
                serverProxy.enabled = false;
            if (session != null)
                session.Unregister(this);
        }

        private void ApplySlot(byte previous, byte current)
        {
            if(TryGetComponent<PrototypeAnimal>(out var animal)) animal.Apply((PrototypeSpecies)current);
            capsule.sharedMaterial = current == 0 ? hostMaterial : clientMaterial;
            var night=FindAnyObjectByType<PrototypeNightEnvironment>();
            if(night!=null)foreach(var renderer in GetComponentsInChildren<MeshRenderer>())night.Prepare(renderer);
        }
    }
}




