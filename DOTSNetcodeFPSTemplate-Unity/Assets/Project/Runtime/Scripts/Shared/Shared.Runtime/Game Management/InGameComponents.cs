using Unity.Entities;
using Unity.NetCode;
using UnityEngine;


namespace Shared.Runtime
{

    public struct JoinRequest : IRpcCommand { }

    public struct CharacterSpawnRequest : IComponentData
    {
        public Entity ForConnection;
        public float Delay;
    }

}
