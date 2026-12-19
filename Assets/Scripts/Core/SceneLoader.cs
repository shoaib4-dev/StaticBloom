using UnityEngine;
using UnityEngine.SceneManagement;

namespace StaticBloom.Core
{
    public static class SceneLoader
    {
        public static float LoadingProgress { get; private set; }

        public static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            LoadingProgress = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public static void LoadSceneByName(string sceneName)
        {
            Time.timeScale = 1f;
            LoadingProgress = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static void ReloadCurrentScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void LoadNext()
        {
            Time.timeScale = 1f;
            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextIndex);
            }
        }
    }
}
