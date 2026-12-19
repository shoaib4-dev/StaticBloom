using System;
using UnityEngine;

namespace StaticBloom.Core
{
    public class InputReader : MonoBehaviour
    {
        public Vector2 MoveVector { get; private set; }
        public Vector2 AimWorldPosition { get; private set; }
        public bool IsHackHeld { get; private set; }

        public event Action OnHackPressed;
        public event Action OnHackReleased;
        public event Action OnInteractPressed;
        public event Action OnPausePressed;
        public event Action OnDashPressed;

        private bool gameplayInputEnabled = true;
        private Camera cachedCamera;

        public void SetGameplayEnabled(bool enabled)
        {
            gameplayInputEnabled = enabled;
            if (!enabled)
            {
                MoveVector = Vector2.zero;
                IsHackHeld = false;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                OnPausePressed?.Invoke();
            }

            if (!gameplayInputEnabled)
            {
                MoveVector = Vector2.zero;
                IsHackHeld = false;
                return;
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector2 raw = new Vector2(h, v);
            MoveVector = raw.sqrMagnitude > 1f ? raw.normalized : raw;

            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera != null)
            {
                Vector3 mp = Input.mousePosition;
                mp.z = Mathf.Abs(cachedCamera.transform.position.z);
                Vector3 wp = cachedCamera.ScreenToWorldPoint(mp);
                AimWorldPosition = new Vector2(wp.x, wp.y);
            }

            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null &&
                                 UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            bool mouseHackDown = !pointerOverUi && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1));
            bool mouseHackHeld = !pointerOverUi && (Input.GetMouseButton(0) || Input.GetMouseButton(1));
            bool hackDown = mouseHackDown || Input.GetKeyDown(KeyCode.Space);
            bool hackHeldNow = mouseHackHeld || Input.GetKey(KeyCode.Space);

            if (hackDown)
            {
                IsHackHeld = true;
                OnHackPressed?.Invoke();
            }
            else if (IsHackHeld && !hackHeldNow)
            {
                IsHackHeld = false;
                OnHackReleased?.Invoke();
            }
            else
            {
                IsHackHeld = hackHeldNow;
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
            {
                OnInteractPressed?.Invoke();
            }

            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            {
                OnDashPressed?.Invoke();
            }
        }
    }
}
