using Unity.Entities;
using UnityEngine;


namespace Shared.Runtime
{

    public sealed class FirstPersonCameraAuthoring : MonoBehaviour
    {
        [field: SerializeField] public GameObject CameraEntity { get; private set; }
        [field: SerializeField] public FirstPersonCamera Camera { get; private set; }


        public sealed class FirstPersonCameraBaker : Baker<FirstPersonCameraAuthoring>
        {
            public override void Bake(FirstPersonCameraAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);

                AddComponent(entity, authoring.Camera);
                AddComponent(entity, new FirstPersonCameraControl());
                AddComponent(entity, new FirstPersonCameraEntity
                {
                    CameraEntity = GetEntity(authoring.CameraEntity, TransformUsageFlags.Dynamic),
                });
            }
        }
    }
}
