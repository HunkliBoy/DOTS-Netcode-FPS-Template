using Unity.Entities;
using UnityEngine;


namespace Shared.Runtime
{

    public sealed class FirstPersonCharacterCameraAuthoring : MonoBehaviour
    {
        [field: SerializeField] public GameObject Character { get; private set; }

        public sealed class FirstPersonCharacterCameraBaker : Baker<FirstPersonCharacterCameraAuthoring>
        {
            public override void Bake(FirstPersonCharacterCameraAuthoring authoring)
            {
                if (authoring.transform.parent != authoring.Character.transform)
                {
                    Debug.LogError(
                        "ERROR: the Character View must be a direct 1st-level child of the character authoring GameObject. Conversion will be aborted");
                    return;
                }

                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new CharacterControllerEntity
                {
                    CharacterEntity = GetEntity(authoring.Character, TransformUsageFlags.Dynamic)
                });
            }
        }
    }
}
