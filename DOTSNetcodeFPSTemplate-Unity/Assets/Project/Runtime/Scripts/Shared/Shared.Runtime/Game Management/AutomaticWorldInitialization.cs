#if UNITY_DISABLE_AUTOMATIC_SYSTEM_BOOTSTRAP
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;


namespace Shared.Runtime
{

    public sealed class AutomaticWorldInitialization : ClientServerBootstrap
    {

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
           DefaultWorldInitialization.Initialize("Default World", false);
        }
    }
}
#endif
