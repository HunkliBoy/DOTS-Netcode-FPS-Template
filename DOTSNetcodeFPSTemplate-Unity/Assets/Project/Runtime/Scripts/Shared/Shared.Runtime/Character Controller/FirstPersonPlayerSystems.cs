using Shared.Runtime.Utilities;
using Unity.Burst;
using Unity.CharacterController;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;


namespace Shared.Runtime
{


    [UpdateInGroup(typeof(PredictedSimulationSystemGroup))]
    [UpdateBefore(typeof(FirstPersonCharacterVariableUpdateSystem))]
    [UpdateAfter(typeof(BuildCharacterPredictedRotationSystem))]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ServerSimulation)]
    [BurstCompile]
    public partial struct FirstPersonPlayerVariableStepControlSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<NetworkTime>();
            state.RequireForUpdate(SystemAPI.QueryBuilder().WithAll<Player, FirstPersonCharacterCommands>()
              .Build());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            FirstPersonPlayerVariableStepControlJob job = new FirstPersonPlayerVariableStepControlJob
            {
                CharacterControlLookup = SystemAPI.GetComponentLookup<FirstPersonCameraControl>(false),
            };
            state.Dependency = job.Schedule(state.Dependency);
        }

        [BurstCompile]
        [WithAll(typeof(Simulate))]
        public partial struct FirstPersonPlayerVariableStepControlJob : IJobEntity
        {
            public ComponentLookup<FirstPersonCameraControl> CharacterControlLookup;

            void Execute(ref FirstPersonCharacterCommands playerCommands,
                ref FirstPersonCharacterNetworkInput playerNetworkInput, in Player player,
                in CommandDataInterpolationDelay interpolationDelay)
            {
                float2 lookYawPitchDegreesDelta = InputDeltaUtilities.GetInputDelta(
                    playerCommands.LookYawPitchDegrees,
                    playerNetworkInput.LastProcessedLookYawPitchDegrees);
                playerNetworkInput.LastProcessedLookYawPitchDegrees = playerCommands.LookYawPitchDegrees;

                if (CharacterControlLookup.HasComponent(player.ControlledCharacter))
                {
                    var characterControl = CharacterControlLookup[player.ControlledCharacter];
                    characterControl.LookYawPitchDegreesDelta = lookYawPitchDegreesDelta;

                    CharacterControlLookup[player.ControlledCharacter] = characterControl;
                }
            }
        }
    }


    [UpdateInGroup(typeof(PredictedFixedStepSimulationSystemGroup), OrderFirst = true)]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ServerSimulation)]
    [BurstCompile]
    public partial struct FirstPersonPlayerFixedStepControlSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<NetworkTime>();
            state.RequireForUpdate(SystemAPI.QueryBuilder().WithAll<Player, FirstPersonCharacterCommands>()
                .Build());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            FirstPersonPlayerFixedStepControlJob job = new FirstPersonPlayerFixedStepControlJob
            {
                LocalTransformLookup = SystemAPI.GetComponentLookup<LocalTransform>(true),
                CharacterControlLookup = SystemAPI.GetComponentLookup<CharacterControllerControl>(false),
            };
            state.Dependency = job.Schedule(state.Dependency);
        }

        [BurstCompile]
        [WithAll(typeof(Simulate))]
        public partial struct FirstPersonPlayerFixedStepControlJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<LocalTransform> LocalTransformLookup;
            public ComponentLookup<CharacterControllerControl> CharacterControlLookup;

            void Execute(in FirstPersonCharacterCommands playerCommands, in Player player)
            {
                if (CharacterControlLookup.HasComponent(player.ControlledCharacter))
                {
                    var characterControl = CharacterControlLookup[player.ControlledCharacter];

                    quaternion characterRotation = LocalTransformLookup[player.ControlledCharacter].Rotation;

                   float3 characterForward = math.mul(characterRotation, math.forward());
                    float3 characterRight = math.mul(characterRotation, math.right());
                    characterControl.MoveVector = (playerCommands.MoveInput.y * characterForward) +
                                                  (playerCommands.MoveInput.x * characterRight);
                    characterControl.MoveVector = MathUtilities.ClampToMaxLength(characterControl.MoveVector, 1f);

                    characterControl.Jump = playerCommands.JumpPressed.IsSet;

                    CharacterControlLookup[player.ControlledCharacter] = characterControl;
                }
            }
        }
    }
}

