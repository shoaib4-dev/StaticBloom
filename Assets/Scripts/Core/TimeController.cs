using System.Collections;
using UnityEngine;

namespace StaticBloom.Core
{
    public static class TimeController
    {
        private static bool isPausing;

        public static void RequestHitPause(float duration)
        {
            if (isPausing || Time.timeScale == 0f) return;
            if (GameManager.Instance == null) return;
            GameManager.Instance.StartCoroutine(HitPause(duration));
        }

        private static IEnumerator HitPause(float duration)
        {
            isPausing = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            if (GameManager.Instance.CurrentState != GameState.Paused)
                Time.timeScale = 1f;
            isPausing = false;
        }
    }
}
