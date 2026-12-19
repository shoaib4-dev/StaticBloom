using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Machines
{
    public class DoorController : MonoBehaviour
    {
        [Header("Door Parts")]
        public Transform doorLeaf;
        public Collider2D blockingCollider;
        public SpriteRenderer statusLight;

        public bool IsOpen { get; private set; }
        public Vector3 closedLocalPos = Vector3.zero;
        public Vector3 openLocalPos = new Vector3(1.9f, 0f, 0f);

        private bool pendingClose;

        private void Awake()
        {
            if (doorLeaf != null) closedLocalPos = doorLeaf.localPosition;
        }

        public void SetOpen(bool open, bool playAudio = true)
        {
            if (IsOpen == open && !pendingClose) return;
            if (open)
            {
                pendingClose = false;
                IsOpen = true;
                if (blockingCollider != null) blockingCollider.enabled = false;
                if (playAudio) AudioManager.Instance?.PlayDoorOpen();
            }
            else
            {
                if (IsPlayerBlockingDoorway())
                {
                    pendingClose = true;
                    return;
                }
                pendingClose = false;
                IsOpen = false;
                if (blockingCollider != null) blockingCollider.enabled = true;
                if (playAudio) AudioManager.Instance?.PlayDoorClose();
            }
        }

        private bool IsPlayerBlockingDoorway()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 1.05f);
            foreach (var h in hits)
            {
                if (h.GetComponentInParent<StaticBloom.Player.PlayerController>() != null)
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (pendingClose && !IsPlayerBlockingDoorway())
            {
                SetOpen(false, true);
            }

            if (doorLeaf != null)
            {
                Vector3 target = IsOpen ? openLocalPos : closedLocalPos;
                doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, target, 5.5f * Time.deltaTime);
            }

            if (statusLight != null)
            {
                statusLight.color = IsOpen
                    ? new Color(0.02f, 0.95f, 0.61f, 1f)
                    : new Color(1.0f, 0.165f, 0.427f, 1f);
            }
        }
    }
}
