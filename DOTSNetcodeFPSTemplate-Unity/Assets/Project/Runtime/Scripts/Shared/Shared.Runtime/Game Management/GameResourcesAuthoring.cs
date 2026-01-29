using System;
using Unity.Entities;
using UnityEngine;


namespace Shared.Runtime
{
    [DisallowMultipleComponent]
    public sealed class GameResourcesAuthoring : MonoBehaviour
    {
        [field: SerializeField] public GameObject CharacterGhost { get; private set; }
        [field: SerializeField] public GameObject PlayerGhost { get; private set; }

        public sealed class GameResourcesBaker : Baker<GameResourcesAuthoring>
        {
            public override void Bake(GameResourcesAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);

                AddComponent(entity, new GameResources
                {
                    CharacterGhost = GetEntity(authoring.CharacterGhost, TransformUsageFlags.Dynamic),
                    PlayerGhost = GetEntity(authoring.PlayerGhost, TransformUsageFlags.None)
                });
            }
        }
    }

    [Serializable]
    public struct GameResources : IComponentData
    {
        public Entity CharacterGhost;
        public Entity PlayerGhost;
    }
}
