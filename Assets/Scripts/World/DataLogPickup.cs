using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Player;

namespace StaticBloom.World
{
    public class DataLogPickup : MonoBehaviour
    {
        public string logId;
        public string logTitle;
        [TextArea(2, 5)]
        public string logBody;

        private bool collected;
        private Vector3 basePos;

        private void Start()
        {
            basePos = transform.position;
            if (!string.IsNullOrEmpty(logId) && RunStats.CollectedLogIds.Contains(logId))
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (collected) return;
            transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 2.5f + 1.1f) * 0.08f, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            collected = true;
            if (!string.IsNullOrEmpty(logId))
            {
                RunStats.CollectedLogIds.Add(logId);
            }

            AudioManager.Instance?.PlayPickupLog();
            WorldEffects.Instance?.SpawnFloatingText(transform.position, "LOG RECOVERED", new Color(0.36f, 0.80f, 0.96f, 1f));
            WorldEffects.Instance?.SpawnShockwave(transform.position, new Color(0.36f, 0.80f, 0.96f, 0.8f), 2.2f, 0.35f);
            GameEvents.RaiseDataLogCollected(logTitle, logBody);
            GameEvents.RaiseLogsCountChanged(RunStats.CollectedLogIds.Count, 6);
            Destroy(gameObject);
        }
    }
}
