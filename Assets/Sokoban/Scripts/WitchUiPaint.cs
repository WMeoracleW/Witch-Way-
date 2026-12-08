using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class WitchUiPaint
{
    internal static readonly Color Night = Hex("#160E22");
    internal static readonly Color Plum = Hex("#2E1C3F");
    internal static readonly Color Lavender = Hex("#DBC4E2");
    internal static readonly Color Ivory = Hex("#FAEACA");
    internal static readonly Color Gold = Hex("#D2A35F");
    internal static readonly Color LightGold = Hex("#F5D9A4");

    internal static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    internal static RectTransform Place(Transform parent, string name, float x, float y, float w, float h,
        Vector2? anchor = null)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = parent.gameObject.layer;
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor ?? new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    internal static RectTransform Stretch(Transform parent, string name)
    {
        RectTransform rect = Place(parent, name, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static void Flat(RectTransform rect, Color color, bool hit = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = hit;
    }

    internal static void Frame(RectTransform rect, Color fill)
    {
        float cut = Mathf.Min(16, rect.sizeDelta.y * .16f);
        Flat(Place(rect, "Shadow", 0, -5, rect.sizeDelta.x + 2, rect.sizeDelta.y + 3), Hex("#0B0612"));
        Bevel(rect, Gold, cut);
        RectTransform inner = Place(rect, "Inset", 0, 0, rect.sizeDelta.x - 4, rect.sizeDelta.y - 4);
        Bevel(inner, fill, cut - 1);
    }

    private static void Bevel(RectTransform rect, Color fill, float cut)
    {
        var graphic = rect.gameObject.AddComponent<WitchBevelGraphic>();
        graphic.Cut = cut;
        graphic.color = fill;
        graphic.raycastTarget = false;
    }

    internal static TMP_Text Text(Transform parent, string name, string value, float x, float y,
        float w, float h, float size, Color color, TMP_FontAsset font,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var label = Place(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    internal static Button Button(RectTransform rect, UnityAction action, Color fill)
    {
        Frame(rect, fill);
        RectTransform hit = Stretch(rect, "Input and state");
        Flat(hit, Color.white, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = hit.GetComponent<Image>();
        // A translucent top layer leaves the frame artwork readable in every state.
        var colors = button.colors;
        colors.normalColor = new Color(1, 1, 1, .015f);
        colors.highlightedColor = new Color(1, .82f, .7f, .13f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.4f, .15f, .55f, .45f);
        colors.disabledColor = new Color(.22f, .18f, .23f, .67f);
        button.colors = colors;
        button.targetGraphic.CrossFadeColor(colors.normalColor, 0, true, true);
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(action);
        return button;
    }

    internal static void Line(Transform parent, string name, Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 mid = (a + b) * .5f;
        RectTransform rect = Place(parent, name, mid.x, mid.y, (b - a).magnitude, width);
        rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        Flat(rect, color);
    }

    internal static RectTransform Glyph(Transform parent, string shape, float x, float y, float scale, Color tint)
    {
        RectTransform icon = Place(parent, shape, x, y, 44, 44);
        icon.localScale = new Vector3(scale, scale, 1);
        Vector2[] path;
        if (shape == "Undo")
            path = new[] { new Vector2(-15, 5), new Vector2(6, 5), new Vector2(13, 0), new Vector2(13, -8), new Vector2(7, -14), new Vector2(-5, -14) };
        else if (shape == "Hint")
            path = new[] { new Vector2(0, 16), new Vector2(5, 5), new Vector2(16, 0), new Vector2(5, -5), new Vector2(0, -16), new Vector2(-5, -5), new Vector2(-16, 0), new Vector2(-5, 5), new Vector2(0, 16) };
        else if (shape == "Arrow")
            path = new[] { new Vector2(-14, 0), new Vector2(12, 0) };
        else
            path = new[] { new Vector2(0, 16), new Vector2(12, 0), new Vector2(0, -16), new Vector2(-12, 0), new Vector2(0, 16) };
        for (int i = 1; i < path.Length; i++)
            Line(icon, "Stroke", path[i - 1], path[i], 2.8f, tint);
        if (shape == "Undo")
        {
            Line(icon, "Arrowhead", new Vector2(-15, 5), new Vector2(-5, 14), 3, tint);
            Line(icon, "Arrowhead", new Vector2(-15, 5), new Vector2(-5, -4), 3, tint);
        }
        if (shape == "Arrow")
        {
            Line(icon, "Arrowhead", new Vector2(12, 0), new Vector2(2, 9), 3.5f, tint);
            Line(icon, "Arrowhead", new Vector2(12, 0), new Vector2(2, -9), 3.5f, tint);
        }
        if (shape == "Rune")
            Line(icon, "Rune mark", new Vector2(0, 8), new Vector2(0, -8), 2.5f, tint);
        return icon;
    }
}
