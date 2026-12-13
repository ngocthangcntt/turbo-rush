using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>Tiện ích tạo UI (uGUI) hoàn toàn bằng code — không cần dựng Canvas thủ công.</summary>
public static class UIKit
{
    static Font _font;
    public static Font Font
    {
        get
        {
            if (_font == null)
            {
#if UNITY_2022_2_OR_NEWER
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            }
            return _font;
        }
    }

    public static Canvas CreateCanvas(string name, int order = 0)
    {
        var go = new GameObject(name);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
        return c;
    }

    public static RectTransform Rect(GameObject go, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = pivot.HasValue ? pivot.Value : anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    public static Text CreateText(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box,
                                  TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, bool bold = false)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Rect(go, anchor, pos, box);
        var t = go.AddComponent<Text>();
        t.font = Font; t.text = text; t.fontSize = size; t.alignment = align;
        t.color = color.HasValue ? color.Value : Color.white;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.85f); sh.effectDistance = new Vector2(2, -2);
        return t;
    }

    public static Image CreateImage(Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject("Image", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Rect(go, anchor, pos, size, pivot);
        var img = go.AddComponent<Image>();
        img.color = color; img.raycastTarget = false;
        return img;
    }

    public static Image CreatePanel(Transform parent, Color color)
    {
        var go = new GameObject("Panel", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, int fontSize = 38)
    {
        var go = new GameObject("Button", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Rect(go, anchor, pos, size);
        var img = go.AddComponent<Image>();
        img.color = Color.white;
        var b = go.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(0.10f, 0.12f, 0.18f, 0.92f);
        cb.highlightedColor = new Color(0.90f, 0.25f, 0.12f, 1f);
        cb.pressedColor = new Color(0.60f, 0.12f, 0.05f, 1f);
        cb.selectedColor = cb.normalColor;
        b.colors = cb;
        b.onClick.AddListener(onClick);
        CreateText(go.transform, label, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter, Color.white, true);
        return b;
    }
}
