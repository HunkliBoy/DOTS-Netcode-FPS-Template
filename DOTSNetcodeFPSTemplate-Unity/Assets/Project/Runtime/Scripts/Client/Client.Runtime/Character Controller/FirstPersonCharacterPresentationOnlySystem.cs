using Shared.Runtime;
using Unity.Burst;
using Unity.CharacterController;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;


namespace Client.Runtime
{

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TransformSystemGroup))]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [BurstCompile]
    public partial struct FirstPersonCharacterPresentationOnlySystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            FirstPersonCharacterViewRollJob viewJob = new FirstPersonCharacterViewRollJob
            {
                DeltaTime = SystemAPI.Time.DeltaTime,
                LocalTransformLookup = SystemAPI.GetComponentLookup<LocalTransform>(false),
            };
            state.Dependency = viewJob.Schedule(state.Dependency);
        }

        [BurstCompile]
        [WithAll(typeof(Simulate))]
        public partial struct FirstPersonCharacterViewRollJob : IJobEntity
        {
            public float DeltaTime;
            public ComponentLookup<LocalTransform> LocalTransformLookup;

            void Execute(Entity entity,
                ref FirstPersonCameraEntity cameraEntity,
                ref FirstPersonCamera camera,
                ref CharacterController character,
                in KinematicCharacterBody characterBody)
            {
                if (LocalTransformLookup.TryGetComponent(entity, out LocalTransform characterTransform) &&
                    LocalTransformLookup.TryGetComponent(cameraEntity.CameraEntity,
                        out LocalTransform viewTransform))
                {
                    {
                        float3 characterRight = MathUtilities.GetRightFromRotation(characterTransform.Rotation);
                        float characterMaxSpeed = characterBody.IsGrounded
                            ? character.GroundMaxSpeed
                            : character.AirMaxSpeed;
                        float3 characterLateralVelocity =
                            math.projectsafe(characterBody.RelativeVelocity, characterRight);
                        float characterLateralVelocityRatio =
                            math.clamp(math.length(characterLateralVelocity) / characterMaxSpeed, 0f, 1f);
                        bool velocityIsRight = math.dot(characterBody.RelativeVelocity, characterRight) > 0f;
                        float targetTiltAngle = math.lerp(0f, camera.ViewRollAmount,
                            characterLateralVelocityRatio);
                        targetTiltAngle = velocityIsRight ? -targetTiltAngle : targetTiltAngle;
                        camera.ViewRollDegrees = math.lerp(camera.ViewRollDegrees,
                            targetTiltAngle,
                            MathUtilities.GetSharpnessInterpolant(camera.ViewRollSharpness, DeltaTime));
                    }

                    camera.ViewLocalRotation =
                        FirstPersonCharacterUtilities.CalculateLocalViewRotation(camera.ViewPitchDegrees,
                            camera.ViewRollDegrees);

                    viewTransform.Rotation = camera.ViewLocalRotation;
                    LocalTransformLookup[cameraEntity.CameraEntity] = viewTransform;
                }
            }
        }
    }
}