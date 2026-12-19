using System.Collections;
using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.World
{
    public class ScreenShake : MonoBehaviour
    {
        private Coroutine activeShake;
        private Vector3 baseLocalPos;
        private bool hasStoredHome;

        private void OnEnable()
        {
            GameEvents.OnScreenShakeRequested += Shake;
        }

        private void OnDisable()
        {
            GameEvents.OnScreenShakeRequested -= Shake;
        }

        public void Shake(float duration, float magnitude)
        {
            if (activeShake != null)
            {
                StopCoroutine(activeShake);
                if (hasStoredHome) transform.localPosition = baseLocalPos;
            }
            activeShake = StartCoroutine(DoShake(duration, magnitude));
        }

        private IEnumerator DoShake(float duration, float magnitude)
        {
            if (!hasStoredHome)
            {
                baseLocalPos = transform.localPosition;
                hasStoredHome = true;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;
                transform.localPosition = baseLocalPos + new Vector3(x, y, 0f);
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.localPosition = baseLocalPos;
            hasStoredHome = false;
            activeShake = null;
        }
    }
}
