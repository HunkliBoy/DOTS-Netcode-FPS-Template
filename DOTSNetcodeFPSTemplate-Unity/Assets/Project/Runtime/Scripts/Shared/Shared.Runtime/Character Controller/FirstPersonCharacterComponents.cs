using System;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;


namespace Shared.Runtime
{

    [Serializable]
    [GhostComponent]
    public struct Player : IComponentData
    {
        [GhostField] public Entity ControlledCharacter;
    }

    [Serializable]
    [GhostComponent(SendTypeOptimization = GhostSendType.OnlyPredictedClients)]
    public struct FirstPersonCharacterNetworkInput : IComponentData
    {
        [GhostField()] public float2 LastProcessedLookYawPitchDegrees;
    }

    [Serializable]
    public struct FirstPersonCharacterCommands : IInputComponentData
    {
        public float2 MoveInput;
        public float2 LookYawPitchDegrees;
        public InputEvent JumpPressed;
    }
}
