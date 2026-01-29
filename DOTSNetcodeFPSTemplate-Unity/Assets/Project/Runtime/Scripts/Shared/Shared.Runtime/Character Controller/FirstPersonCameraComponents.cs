using System;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using UnityEngine;


namespace Shared.Runtime
{

    [Serializable]
    public struct FirstPersonCameraEntity : IComponentData
    {
        public Entity CameraEntity;
    }

    [Serializable]
    [GhostComponent]
    public struct FirstPersonCamera : IComponentData
    {
        public float BaseFoV;
        public float MinViewAngle;
        public float MaxViewAngle;
        public float ViewRollAmount;
        public float ViewRollSharpness;

        [HideInInspector]
        [GhostField(Quantization = 1000, Smoothing = SmoothingAction.InterpolateAndExtrapolate)]
        public float CharacterYDegrees;

        [HideInInspector]
        [GhostField(Quantization = 1000, Smoothing = SmoothingAction.InterpolateAndExtrapolate)]
        public float ViewPitchDegrees;

        [HideInInspector]
        public quaternion ViewLocalRotation;
        [HideInInspector]
        public float ViewRollDegrees;
    }

    public struct FirstPersonCameraControl : IComponentData
    {
        public float2 LookYawPitchDegreesDelta;
    }
}
