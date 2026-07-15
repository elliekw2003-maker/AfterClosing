using AfterClosing.Core.Time;
using UnityEngine;

namespace AfterClosing.Core.Bootstrap
{
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap s_activeBootstrap;

        public ITimeSource TimeSource { get; private set; }

        public bool IsInitialized { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_activeBootstrap = null;
        }

        private void Awake()
        {
            if (s_activeBootstrap != null && s_activeBootstrap != this)
            {
                Destroy(gameObject);
                return;
            }

            s_activeBootstrap = this;
            DontDestroyOnLoad(gameObject);

            TimeSource = new UnityTimeSource();
            IsInitialized = true;
        }

        private void OnDestroy()
        {
            if (s_activeBootstrap != this)
            {
                return;
            }

            s_activeBootstrap = null;
            TimeSource = null;
            IsInitialized = false;
        }
    }
}
