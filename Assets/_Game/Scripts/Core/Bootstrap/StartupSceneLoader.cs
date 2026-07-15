using UnityEngine;
using UnityEngine.SceneManagement;

namespace AfterClosing.Core.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class StartupSceneLoader : MonoBehaviour
    {
        [SerializeField, Min(0)]
        [Tooltip("Build Settings index loaded after the Boot scene starts.")]
        private int _startupSceneBuildIndex = 1;

        public bool IsLoading { get; private set; }

        private void Start()
        {
            TryLoadStartupScene();
        }

        public void Configure(int startupSceneBuildIndex)
        {
            _startupSceneBuildIndex = Mathf.Max(0, startupSceneBuildIndex);
        }

        public bool TryLoadStartupScene()
        {
            if (IsLoading || SceneManager.GetActiveScene().buildIndex == _startupSceneBuildIndex)
            {
                return false;
            }

            if (_startupSceneBuildIndex < 0 ||
                _startupSceneBuildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError(
                    "[After Closing] Startup scene build index is invalid: " +
                    _startupSceneBuildIndex + ".",
                    this);
                return false;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(
                _startupSceneBuildIndex,
                LoadSceneMode.Single);
            if (operation == null)
            {
                Debug.LogError("[After Closing] Startup scene loading could not begin.", this);
                return false;
            }

            IsLoading = true;
            operation.completed += HandleLoadCompleted;
            return true;
        }

        private void HandleLoadCompleted(AsyncOperation operation)
        {
            operation.completed -= HandleLoadCompleted;
            IsLoading = false;
        }
    }
}
