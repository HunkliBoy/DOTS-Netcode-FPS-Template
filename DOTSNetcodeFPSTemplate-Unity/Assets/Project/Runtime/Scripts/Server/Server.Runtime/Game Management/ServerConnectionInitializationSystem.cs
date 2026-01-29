using Shared.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;


namespace Server.Runtime
{

    [UpdateInGroup(typeof(InitializationSystemGroup))]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    public partial struct ServerConnectionInitializationSystem : ISystem
    {
        public struct Singleton : IComponentData
        {
            public NetworkEndpoint ListenEndPoint;

            public bool HasHandledListen;
            public bool AcceptJoins;
        }


        public void OnCreate(ref SystemState state)
        {
            var singletonEntity = state.EntityManager.CreateEntity();
            state.EntityManager.SetName(singletonEntity, new FixedString64Bytes("ServerConnection-Singleton"));

            state.EntityManager.AddComponent(singletonEntity, ComponentType.ReadWrite<Singleton>());
        }


        public void OnUpdate(ref SystemState state)
        {
            HandleListening(ref state);
        }

        private void HandleListening(ref SystemState state)
        {
            using var severSingletonQuery = new EntityQueryBuilder(Allocator.Temp).WithAllRW<Singleton>().Build(state.EntityManager);
            ref var singleton = ref severSingletonQuery.GetSingletonRW<Singleton>().ValueRW;

            if (!singleton.HasHandledListen)
            {
                var serverEndpoint = NetworkEndpoint.AnyIpv4.WithPort(ConnectionConstants.PORT);

                singleton.ListenEndPoint = serverEndpoint;
                singleton.HasHandledListen = true;
                singleton.AcceptJoins = true;

                using var drvQuery = state.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<NetworkStreamDriver>());
                drvQuery.GetSingletonRW<NetworkStreamDriver>().ValueRW.Listen(serverEndpoint);
            }
        }
    }
}
