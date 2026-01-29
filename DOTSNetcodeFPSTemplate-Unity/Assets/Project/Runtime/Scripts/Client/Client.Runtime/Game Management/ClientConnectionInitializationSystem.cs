using Shared.Runtime;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;


namespace Client.Runtime
{

    [UpdateInGroup(typeof(InitializationSystemGroup))]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    public partial struct ClientConnectionInitializationSystem : ISystem
    {
        public struct Singleton : IComponentData
        {
            public Entity StreamConnection;
            public NetworkEndpoint ConnectEndPoint;

            public float TimeWithoutAConnection;
            public bool HasHandledConnect;
            public bool IsAwaitingDisconnect;
        }

        public void OnCreate(ref SystemState state)
        {
            var singletonEntity = state.EntityManager.CreateEntity();
            state.EntityManager.SetName(singletonEntity, new FixedString64Bytes("ClientConnection-Singleton"));

            state.EntityManager.AddComponentData(singletonEntity, new Singleton());
        }

        public void OnUpdate(ref SystemState state)
        {
            HandleConnectToServer(ref state);
            HandleDisconnect(ref state);
        }

        private void HandleDisconnect(ref SystemState state)
        {
            using var clientSingletonQuery = new EntityQueryBuilder(Allocator.Temp).WithAllRW<Singleton>().Build(state.EntityManager);
            ref var singleton = ref clientSingletonQuery.GetSingletonRW<Singleton>().ValueRW;

            using var drvQuery = state.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamDriver>());
            ref var driver = ref drvQuery.GetSingletonRW<NetworkStreamDriver>().ValueRW;

            if (!SystemAPI.HasSingleton<NetworkId>())
                if (!SystemAPI.HasSingleton<NetworkStreamConnection>() && singleton.IsAwaitingDisconnect)
                {
                    singleton.IsAwaitingDisconnect = false;
                    singleton.HasHandledConnect = false;
                }
                else
                {
                    singleton.TimeWithoutAConnection += SystemAPI.Time.DeltaTime;
                    if (singleton.TimeWithoutAConnection > 5f)
                    {
                        singleton.IsAwaitingDisconnect = true;
                    }
                }
            else
            {
                singleton.TimeWithoutAConnection = 0f;
            }
        }

        private void HandleConnectToServer(ref SystemState state)
        {
            using var clientSingletonQuery = new EntityQueryBuilder(Allocator.Temp).WithAllRW<Singleton>().Build(state.EntityManager);
            ref var singleton = ref clientSingletonQuery.GetSingletonRW<Singleton>().ValueRW;

            using var drvQuery = state.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamDriver>());
            ref var driver = ref drvQuery.GetSingletonRW<NetworkStreamDriver>().ValueRW;

            if (!singleton.HasHandledConnect)
            {
                var clientEndpoint = NetworkEndpoint.Parse(ConnectionConstants.IP, ConnectionConstants.PORT);

                singleton.ConnectEndPoint = clientEndpoint;
                singleton.HasHandledConnect = true;

                driver.Connect(state.EntityManager, clientEndpoint);
            }
        }
    }
}
