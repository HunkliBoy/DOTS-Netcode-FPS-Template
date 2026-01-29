using Unity.CharacterController;
using Unity.Entities;
using UnityEngine;


namespace Shared.Runtime
{

    [DisallowMultipleComponent]
    public sealed class CharacterControllerAuthoring : MonoBehaviour
    {
        [field: SerializeField] public CharacterController CharacterController { get; private set; }
        [field: SerializeField] public AuthoringKinematicCharacterProperties CharacterProperties { get; private set; } = AuthoringKinematicCharacterProperties.GetDefault();


        public sealed class CharacterControllerBaker : Baker<CharacterControllerAuthoring>
        {
            public override void Bake(CharacterControllerAuthoring authoring)
            {
                KinematicCharacterUtilities.BakeCharacter(this, authoring, authoring.CharacterProperties);

                Entity entity = GetEntity(TransformUsageFlags.Dynamic);

                AddComponent(entity, authoring.CharacterController);
                AddComponent(entity, new CharacterControllerControl());
                AddComponent(entity, new OwningCharacter());
            }
        }
    }
}
