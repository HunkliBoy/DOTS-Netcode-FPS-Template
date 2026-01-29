using System;
using Unity.CharacterController;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;


namespace Shared.Runtime
{
    [Serializable]
    [GhostComponent]
    public struct CharacterController : IComponentData
    {
        public float GroundMaxSpeed;
        public float GroundedMovementSharpness;
        public float AirAcceleration;
        public float AirMaxSpeed;
        public float AirDrag;
        public float JumpSpeed;
        public float3 Gravity;
        public bool PreventAirAccelerationAgainstUngroundedHits;
        public BasicStepAndSlopeHandlingParameters StepAndSlopeHandling;
    }

    [Serializable]
    public struct CharacterControllerControl : IComponentData
    {
        public float3 MoveVector;
        public bool Jump;
    }

    [Serializable]
    public struct CharacterControllerEntity : IComponentData
    {
        public Entity CharacterEntity;
    }

    [Serializable]
    [GhostComponent]
    public struct OwningCharacter : IComponentData
    {
        [GhostField()]
        public Entity Entity;
    }
}
