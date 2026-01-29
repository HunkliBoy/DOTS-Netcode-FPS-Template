using Shared.Runtime;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;


namespace Client.Runtime
{

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TransformSystemGroup))]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [BurstCompile]
    public partial struct BuildCharacterInterpolatedRotationSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate(SystemAPI.QueryBuilder().WithAll<LocalTransform, FirstPersonCameraEntity, FirstPersonCamera>()
                .Build());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            BuildCharacterInterpolatedRotationJob job = new BuildCharacterInterpolatedRotationJob
            {
                LocalTransformLookup = SystemAPI.GetComponentLookup<LocalTransform>(false),
            };
            state.Dependency = job.Schedule(state.Dependency);
        }

        [BurstCompile]
        [WithNone(typeof(GhostOwnerIsLocal))]
        public partial struct BuildCharacterInterpolatedRotationJob : IJobEntity
        {
            public ComponentLookup<LocalTransform> LocalTransformLookup;

            void Execute(Entity entity, in FirstPersonCameraEntity cameraEntity, in FirstPersonCamera camera)
            {
                if (LocalTransformLookup.TryGetComponent(entity, out LocalTransform characterLocalTransform))
                {
                    FirstPersonCharacterUtilities.ComputeRotationFromYAngleAndUp(camera.CharacterYDegrees,
                        math.up(), out quaternion tmpRotation);
                    characterLocalTransform.Rotation = tmpRotation;
                    LocalTransformLookup[entity] = characterLocalTransform;

                    if (LocalTransformLookup.TryGetComponent(cameraEntity.CameraEntity,
                            out LocalTransform viewLocalTransform))
                    {
                        viewLocalTransform.Rotation =
                            FirstPersonCharacterUtilities.CalculateLocalViewRotation(
                                camera.ViewPitchDegrees, 0f);
                        LocalTransformLookup[cameraEntity.CameraEntity] = viewLocalTransform;
                    }
                }
            }
        }
    }
}