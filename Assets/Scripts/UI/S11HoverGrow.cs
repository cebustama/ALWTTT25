using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ALWTTT.UI
{
    /// <summary>[S11] A painted button has no hover state: show one by drawing a soft
    /// highlight over it while the mouse is on top.</summary>
    public class S11HoverGrow : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler
    {
        private Image img;
        private void Awake() => img = GetComponent<Image>();
        public void OnPointerEnter(PointerEventData e)
        { if (img != null) img.color = new Color(1f, 1f, 0.6f, 0.28f); }
        public void OnPointerExit(PointerEventData e)
        { if (img != null) img.color = new Color(1, 1, 1, 0); }
        private void OnDisable() { if (img != null) img.color = new Color(1, 1, 1, 0); }
    }
}
