using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using StaticBloom.Core;

namespace StaticBloom.UI
{
    public class UIHoverAudio : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Graphic targetGraphic;
        public Outline borderOutline;
        public Color normalColor = new Color(0.08f, 0.065f, 0.10f, 0.55f);
        public Color hoverColor = new Color(0.20f, 0.14f, 0.08f, 0.92f);
        public Color normalBorderColor = new Color(0.32f, 0.25f, 0.22f, 0.35f);
        public Color hoverBorderColor = new Color(1.0f, 0.72f, 0.02f, 1.0f);

        private bool hovered;
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
            if (borderOutline == null) borderOutline = GetComponent<Outline>();
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            hovered = false;
            transform.localScale = baseScale;
            if (targetGraphic != null) targetGraphic.color = normalColor;
            if (borderOutline != null) borderOutline.effectColor = normalBorderColor;
        }

        private void Update()
        {
            Vector3 targetScale = hovered ? baseScale * 1.032f : baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);

            if (targetGraphic != null)
            {
                Color tc = hovered ? hoverColor : normalColor;
                targetGraphic.color = Color.Lerp(targetGraphic.color, tc, Time.unscaledDeltaTime * 18f);
            }
            if (borderOutline != null)
            {
                Color bc = hovered ? hoverBorderColor : normalBorderColor;
                borderOutline.effectColor = Color.Lerp(borderOutline.effectColor, bc, Time.unscaledDeltaTime * 18f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            AudioManager.Instance?.PlayUiHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            AudioManager.Instance?.PlayUiClick();
        }
    }
}
