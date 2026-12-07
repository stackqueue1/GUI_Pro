using UnityEngine;
using UnityEngine.EventSystems;

// The test list was laid out on the 2560 x 1440 lobby artwork.
public sealed class PopupTestPanelLayout : UIBehaviour
{
    private RectTransform panel;
    private Canvas canvas;
    protected override void OnEnable()
    {
        base.OnEnable();
        panel = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        Fit();
    }

    protected override void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        if (!panel || !canvas) return;
        Rect pixels = canvas.pixelRect;
        if (pixels.width <= 0 || pixels.height <= 0) return;
        float scale = Mathf.Min(pixels.width / 2560f, pixels.height / 1440f);
        var center = pixels.center + new Vector2(-1024f, -188f) * scale;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)panel.parent, center, camera, out var point))
            panel.position = point;
        float parentScale = ((RectTransform)panel.parent).lossyScale.x;
        if (parentScale > 0f) panel.localScale = Vector3.one * (scale / parentScale);
    }
}
