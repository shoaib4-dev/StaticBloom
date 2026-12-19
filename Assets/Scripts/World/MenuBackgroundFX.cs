using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace StaticBloom.World
{
    public class MenuBackgroundFX : MonoBehaviour
    {
        public Transform rotatingRingOuter;
        public Transform rotatingRingInner;
        public Light2D coreLight;
        public Text liveTelemetryText;
        public float outerSpeed = 9f;
        public float innerSpeed = -16f;

        private void Update()
        {
            if (rotatingRingOuter != null)
                rotatingRingOuter.Rotate(0f, 0f, outerSpeed * Time.deltaTime);
            if (rotatingRingInner != null)
                rotatingRingInner.Rotate(0f, 0f, innerSpeed * Time.deltaTime);

            if (coreLight != null)
            {
                coreLight.intensity = 1.25f + Mathf.Sin(Time.time * 2.1f) * 0.35f;
            }

            if (liveTelemetryText != null)
            {
                int blink = Mathf.FloorToInt(Time.time * 2f) % 2;
                string cursor = blink == 0 ? "_" : " ";
                float sporePct = 82.4f + Mathf.Sin(Time.time * 0.7f) * 1.8f;
                liveTelemetryText.text = $"STATION LINK: ISOLATED  //  SPORE DENSITY: {sporePct:0.0}%  //  REACTOR: CRITICAL{cursor}";
            }
        }
    }
}
