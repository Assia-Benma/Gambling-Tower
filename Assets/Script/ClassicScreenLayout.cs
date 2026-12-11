using UnityEngine;

[ExecuteAlways]
public class ClassicScreenLayout : MonoBehaviour
{
    public Camera contentCamera;
    [Range(0, 1)] public float bottomFraction;
    public RectTransform leftBar, rightBar, topBar, bottomBar;
    int width, height;

    void LateUpdate()
    {
        if (Screen.width != width || Screen.height != height) Refresh();
    }

    public void Refresh()
    {
        width = Screen.width;
        height = Screen.height;
        var viewport = FitViewport(width, height);
        if (contentCamera != null)
            contentCamera.rect = new Rect(viewport.x, viewport.y + viewport.height * bottomFraction,
                viewport.width, viewport.height * (1 - bottomFraction));
        SetBar(leftBar, Vector2.zero, new Vector2(viewport.xMin, 1));
        SetBar(rightBar, new Vector2(viewport.xMax, 0), Vector2.one);
        SetBar(bottomBar, new Vector2(viewport.xMin, 0), new Vector2(viewport.xMax, viewport.yMin));
        SetBar(topBar, new Vector2(viewport.xMin, viewport.yMax), new Vector2(viewport.xMax, 1));
    }

    static void SetBar(RectTransform bar, Vector2 min, Vector2 max)
    {
        if (bar == null) return;
        bar.anchorMin = min;
        bar.anchorMax = max;
        bar.offsetMin = bar.offsetMax = Vector2.zero;
    }

    public static Rect FitViewport(float width, float height)
    {
        var ratio = Mathf.Max(1, width) / Mathf.Max(1, height);
        const float target = 16f / 9;
        if (ratio > target)
        {
            var fittedWidth = target / ratio;
            return new Rect((1 - fittedWidth) * .5f, 0, fittedWidth, 1);
        }
        var fittedHeight = ratio / target;
        return new Rect(0, (1 - fittedHeight) * .5f, 1, fittedHeight);
    }
}
