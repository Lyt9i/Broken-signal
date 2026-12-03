using UnityEngine;
using UnityEngine.UI;

namespace TornSignal
{
    // The content below this wrapper keeps its authored RectTransforms on phones with cutouts.
    public sealed class SafeAreaFrame : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] CanvasScaler scaler;

        void LateUpdate()
        {
            Rect area = Screen.safeArea;
            Vector2 size = scaler.referenceResolution;
            if (area.width <= 0 || area.height <= 0) return;
            float factor = Mathf.Min(area.width / size.x, area.height / size.y) / canvas.scaleFactor;
            var rect = (RectTransform)transform;
            rect.localScale = Vector3.one * factor;
            rect.anchoredPosition = (area.center - canvas.pixelRect.center) / canvas.scaleFactor;
        }
    }
}
