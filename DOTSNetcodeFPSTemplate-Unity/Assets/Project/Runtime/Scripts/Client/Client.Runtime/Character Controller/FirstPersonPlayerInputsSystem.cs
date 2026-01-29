using Shared.Runtime;
using Client.Runtime.Input;
using Shared.Runtime.Utilities;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;


namespace Client.Runtime
{
    [UpdateInGroup(typeof(GhostInputSystemGroup))]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    public sealed partial class FirstPersonPlayerInputsSystem : SystemBase
    {
        private UserInput _input;

        protected override void OnCreate()
        {
            RequireForUpdate(SystemAPI.QueryBuilder().WithAll<Player, FirstPersonCharacterCommands>()
               .Build());
            RequireForUpdate<GameResources>();
            RequireForUpdate<NetworkTime>();

            _input = new UserInput();
            _input.Enable();
        }

        protected override void OnUpdate()
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            float elapsedTime = (float)SystemAPI.Time.ElapsedTime;
            UserInput.FPSInputActions defaultActionsMap = _input.FPSInput;

            foreach (var (playerCommands, player, entity) in SystemAPI
                         .Query<RefRW<FirstPersonCharacterCommands>, RefRW<Player>>()
                         .WithAll<GhostOwnerIsLocal>().WithEntityAccess())
            {
                playerCommands.ValueRW.MoveInput =
                    UnityEngine.Vector2.ClampMagnitude(defaultActionsMap.Move.ReadValue<UnityEngine.Vector2>(), 1f);

                {
                    if (math.lengthsq(defaultActionsMap.LookConst.ReadValue<UnityEngine.Vector2>()) >
                        math.lengthsq(defaultActionsMap.LookDelta.ReadValue<UnityEngine.Vector2>()))
                    {
                        InputDeltaUtilities.AddInputDelta(ref playerCommands.ValueRW.LookYawPitchDegrees,
                            (float2)defaultActionsMap.LookConst.ReadValue<UnityEngine.Vector2>() * deltaTime *
                            0.5f);
                    }
                    else
                    {
                        InputDeltaUtilities.AddInputDelta(ref playerCommands.ValueRW.LookYawPitchDegrees,
                            (float2)defaultActionsMap.LookDelta.ReadValue<UnityEngine.Vector2>() *
                            0.5f);
                    }
                }

                playerCommands.ValueRW.JumpPressed = default;
                if (defaultActionsMap.Jump.WasPressedThisFrame())
                {
                    playerCommands.ValueRW.JumpPressed.Set();

                }
            }
        }

        protected override void OnDestroy()
        {
            _input.Disable();
            _input.Dispose();
        }
    }
}

