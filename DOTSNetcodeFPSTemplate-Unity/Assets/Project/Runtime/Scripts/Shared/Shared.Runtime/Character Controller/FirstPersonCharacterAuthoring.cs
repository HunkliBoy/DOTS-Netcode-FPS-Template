using Unity.Entities;
using UnityEngine;


namespace Shared.Runtime
{

    [DisallowMultipleComponent]
    public sealed class FirstPersonCharacterAuthoring : MonoBehaviour
    {
        [field: SerializeField] public GameObject ControlledCharacter { get; private set; }


        public sealed class FirstPersonCharacterBaker : Baker<FirstPersonCharacterAuthoring>
        {
            public override void Bake(FirstPersonCharacterAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);

                AddComponent(entity, new Player
                {
                    ControlledCharacter = GetEntity(authoring.ControlledCharacter, TransformUsageFlags.Dynamic)
                });

                AddComponent(entity, new FirstPersonCharacterNetworkInput());
                AddComponent(entity, new FirstPersonCharacterCommands());
            }
        }
    }
}