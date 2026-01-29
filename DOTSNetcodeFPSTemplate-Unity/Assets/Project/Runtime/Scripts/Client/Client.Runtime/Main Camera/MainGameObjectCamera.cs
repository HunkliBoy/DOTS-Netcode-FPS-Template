using UnityEngine;

namespace Client.Runtime
{
    public sealed class MainGameObjectCamera : MonoBehaviour
    {
        public static Camera Instance;

        private void Awake()
        {
            Instance = GetComponent<Camera>();
        }
    }
}
