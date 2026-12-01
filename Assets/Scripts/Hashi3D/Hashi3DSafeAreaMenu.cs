using UnityEngine;

// Mantiene el menú dentro de la zona visible en vertical y horizontal.
[RequireComponent(typeof(RectTransform))]
public sealed class Hashi3DSafeAreaMenu : MonoBehaviour
{
    private Rect last;
    private int lastWidth, lastHeight;
    private void OnEnable() { lastWidth = -1; Apply(); }
    private void Update() { Apply(); }
    private void Apply()
    {
        int w = Screen.width, h = Screen.height;
        if (w <= 0 || h <= 0) return;
        Rect safe = Screen.safeArea;
        if (w == lastWidth && h == lastHeight && safe == last) return;
        lastWidth = w; lastHeight = h; last = safe;
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
        rect.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
