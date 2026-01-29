using Shared.Runtime;
using System;
using Unity.Burst;
using Unity.CharacterController;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;


namespace Server.Runtime
{


    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
   // [BurstCompile]
    public partial struct InGameServerSystem : ISystem
    {
        public struct Singleton : IComponentData
        {
            public Unity.Mathematics.Random Random;
        }

        public struct JoinedClient : IComponentData
        {
            public Entity PlayerEntity;
        }

        private EntityQuery _joinRequestQuery;
        private EntityQuery _connectionsQuery;


        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GameResources>();
            state.RequireForUpdate<ServerConnectionInitializationSystem.Singleton>();

            _joinRequestQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<JoinRequest, ReceiveRpcCommandRequest>()
                .Build(ref state);

            _connectionsQuery = new EntityQueryBuilder(Allocator.Temp)
             .WithAll<NetworkId>()
             .Build(state.EntityManager);

            uint randomSeed = (uint)DateTime.Now.Millisecond;
            var singletonEntity = state.EntityManager.CreateEntity();
            state.EntityManager.SetName(singletonEntity, new FixedString64Bytes("InGameServer-Singleton"));

            state.EntityManager.AddComponentData(singletonEntity, new Singleton
            {
                Random = Unity.Mathematics.Random.CreateFromIndex(randomSeed),
            });
        }

     //   [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            ref var singleton = ref SystemAPI.GetSingletonRW<Singleton>().ValueRW;

            if (SystemAPI.HasSingleton<DisableCharacterDynamicContacts>())
            {
                state.EntityManager.DestroyEntity(SystemAPI.GetSingletonEntity<DisableCharacterDynamicContacts>());
            }

            HandleJoinRequest(ref state, ref singleton);
            HandleCharacter(ref state, ref singleton);
        }

      //  [BurstCompile]
        private void HandleCharacter(ref SystemState state, ref Singleton singleton)
        {
            EntityCommandBuffer ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>()
                .ValueRW.CreateCommandBuffer(state.WorldUnmanaged);

            var gameResources = SystemAPI.GetSingleton<GameResources>();

            // Spawn character requests
            if (SystemAPI.QueryBuilder().WithAll<CharacterSpawnRequest>().Build().CalculateEntityCount() > 0)
            {
                foreach (var (spawnRequest, entity) in SystemAPI.Query<RefRW<CharacterSpawnRequest>>()
                             .WithEntityAccess())
                {
                    if (spawnRequest.ValueRW.Delay > 0f)
                    {
                        spawnRequest.ValueRW.Delay -= SystemAPI.Time.DeltaTime;
                    }
                    else
                    {
                        if (SystemAPI.HasComponent<NetworkId>(spawnRequest.ValueRW.ForConnection) &&
                            SystemAPI.HasComponent<JoinedClient>(spawnRequest.ValueRW.ForConnection))
                        {
                            int connectionId = SystemAPI.GetComponent<NetworkId>(spawnRequest.ValueRW.ForConnection)
                                .Value;
                            Entity playerEntity = SystemAPI
                                .GetComponent<JoinedClient>(spawnRequest.ValueRW.ForConnection)
                                .PlayerEntity;
                            float3 randomSpawnPosition = new float3(singleton.Random.NextFloat(-2, 2), 1, singleton.Random.NextFloat(-2, 2));

                            // Spawn character
                            Entity characterEntity = ecb.Instantiate(gameResources.CharacterGhost);
                            ecb.SetComponent(characterEntity, new GhostOwner { NetworkId = connectionId });
                            ecb.SetComponent(characterEntity, LocalTransform.FromPosition(randomSpawnPosition));
                            //   ecb.SetComponent(characterEntity, new OwningPlayer { Entity = playerEntity });
                            ecb.AppendToBuffer(spawnRequest.ValueRW.ForConnection,
                                new LinkedEntityGroup() { Value = characterEntity });

                            // Assign character to player
                            var player = SystemAPI.GetComponent<Player>(playerEntity);
                            player.ControlledCharacter = characterEntity;
                            ecb.SetComponent(playerEntity, player);
                        }

                        ecb.DestroyEntity(entity);
                    }
                }
            }
        }

       // [BurstCompile]
        private void HandleJoinRequest(ref SystemState state, ref Singleton singleton)
        {
            var connectionSingleton = SystemAPI.GetSingleton<ServerConnectionInitializationSystem.Singleton>();

            if (connectionSingleton.AcceptJoins && _joinRequestQuery.CalculateEntityCount() > 0)
            {
                var gameResources = SystemAPI.GetSingleton<GameResources>();

                EntityCommandBuffer ecb = SystemAPI.GetSingletonRW<BeginSimulationEntityCommandBufferSystem.Singleton>()
                    .ValueRW.CreateCommandBuffer(state.WorldUnmanaged);

                // Process join requests
                foreach (var (request, rpcReceive, entity) in SystemAPI
                             .Query<JoinRequest, ReceiveRpcCommandRequest>().WithEntityAccess())
                {
                    if (SystemAPI.HasComponent<NetworkId>(rpcReceive.SourceConnection) &&
                        !SystemAPI.HasComponent<JoinedClient>(rpcReceive.SourceConnection))
                    {
                        int ownerConnectionId = SystemAPI.GetComponent<NetworkId>(rpcReceive.SourceConnection).Value;

                        // Mark connection as joined
                        //  ecb.RemoveComponent<PendingClient>(rpcReceive.SourceConnection);

                        Entity playerEntity = Entity.Null;
                        // Spawn player
                        playerEntity = ecb.Instantiate(gameResources.PlayerGhost);
                        ecb.SetComponent(playerEntity, new GhostOwner { NetworkId = ownerConnectionId });
                        ecb.AppendToBuffer(rpcReceive.SourceConnection,
                            new LinkedEntityGroup() { Value = playerEntity });

                        // Set player data
                        var player = SystemAPI.GetComponent<Player>(gameResources.PlayerGhost);
                        ecb.SetComponent(playerEntity, player);

                        Entity spawnCharacterRequestEntity = ecb.CreateEntity();
                        ecb.AddComponent(spawnCharacterRequestEntity,
                            new CharacterSpawnRequest { ForConnection = rpcReceive.SourceConnection, Delay = -1f });

                        // Remember player for connection
                        ecb.AddComponent(rpcReceive.SourceConnection, new JoinedClient { PlayerEntity = playerEntity });

                        // Accept join request by sending it back
                        Entity joinRequestAcceptedEntity = state.EntityManager.CreateEntity();
                        ecb.AddComponent(joinRequestAcceptedEntity, request);
                        ecb.AddComponent(joinRequestAcceptedEntity,
                            new SendRpcCommandRequest { TargetConnection = rpcReceive.SourceConnection });

                        // Stream in game
                        ecb.AddComponent(rpcReceive.SourceConnection, new NetworkStreamInGame());
                    }

                    ecb.DestroyEntity(entity);
                }
            }
        }
    }
}
