using Shared.Runtime;
using Unity.Burst;
using Unity.CharacterController;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;


namespace Client.Runtime
{

    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
    [BurstCompile]
    public partial struct InGameClientSystem : ISystem
    {

        public struct Singleton : IComponentData
        {
            public Unity.Mathematics.Random Random;

            public bool HasSentJoinRequest;
        }

        private EntityQuery _singletonQuery;


        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GameResources>();
            state.RequireForUpdate<ClientConnectionInitializationSystem.Singleton>();

            _singletonQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<Singleton>()
                .Build(state.EntityManager);

            var singletonEntity = state.EntityManager.CreateEntity();
            state.EntityManager.SetName(singletonEntity, new FixedString64Bytes("InGameClient-Singleton"));

            state.EntityManager.AddComponentData(singletonEntity, new Singleton
            {
                Random = Unity.Mathematics.Random.CreateFromIndex(0),
            });
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            ref var singleton = ref _singletonQuery.GetSingletonRW<Singleton>().ValueRW;

            if (SystemAPI.HasSingleton<DisableCharacterDynamicContacts>())
            {
                state.EntityManager.DestroyEntity(SystemAPI.GetSingletonEntity<DisableCharacterDynamicContacts>());
            }

            HandleSendJoinRequest(ref state, ref singleton);
            HandleWaitForJoinConfirmation(ref state, ref singleton);
            HandleCharacter(ref state, ref singleton);
        }

        [BurstCompile]
        private void HandleWaitForJoinConfirmation(ref SystemState state, ref Singleton singleton)
        {
            var ecb = SystemAPI.GetSingletonRW<EndSimulationEntityCommandBufferSystem.Singleton>().ValueRW.CreateCommandBuffer(state.WorldUnmanaged);

            if (SystemAPI.HasSingleton<NetworkId>() && !SystemAPI.HasSingleton<NetworkStreamInGame>())
            {
                foreach (var (requestAccepted, rpcReceive, entity) in SystemAPI
                       .Query<JoinRequest, ReceiveRpcCommandRequest>()
                       .WithEntityAccess())
                {
                    ecb.AddComponent(SystemAPI.GetSingletonEntity<NetworkId>(), new NetworkStreamInGame());

                    ecb.DestroyEntity(entity);
                }
            }
        }

        [BurstCompile]
        private void HandleSendJoinRequest(ref SystemState state, ref Singleton singleton)
        {
            if (!singleton.HasSentJoinRequest && SystemAPI.HasSingleton<NetworkId>())
            {
                var ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>().ValueRW.CreateCommandBuffer(state.WorldUnmanaged);

                var joinRequestEntity = ecb.CreateEntity();
                ecb.AddComponent(joinRequestEntity, new JoinRequest());
                ecb.AddComponent(joinRequestEntity, new SendRpcCommandRequest());

                singleton.HasSentJoinRequest = true;
            }

            var connectionSingleton = SystemAPI.GetSingleton<ClientConnectionInitializationSystem.Singleton>();

            if (!connectionSingleton.HasHandledConnect)
            {
                singleton.HasSentJoinRequest = false;
            }
        }

        [BurstCompile]
        private void HandleCharacter(ref SystemState state, ref Singleton singleton)
        {
            if (SystemAPI.HasSingleton<NetworkId>())
            {
                EntityCommandBuffer ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>().ValueRW.CreateCommandBuffer(state.WorldUnmanaged);


                foreach (var (camera, cameraEntity, owner, entity) in SystemAPI
                                 .Query<FirstPersonCamera, FirstPersonCameraEntity, GhostOwner>()
                                 .WithAll<GhostOwnerIsLocal>()
                                 .WithNone<MainEntityCamera>()
                                 .WithEntityAccess())
                {
                    ecb.AddComponent(cameraEntity.CameraEntity, new MainEntityCamera
                    {
                        BaseFoV = camera.BaseFoV,
                        CurrentFoV = camera.BaseFoV
                    });
                }
            }
        }
    }
}
