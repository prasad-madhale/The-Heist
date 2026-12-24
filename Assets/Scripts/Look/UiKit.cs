using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builders for the menu and the in-game display.
// An anchor is also the pivot: (0, 1) is the top left, (0.5, 0.5) the middle.
public static class UiKit
{
    public static readonly Color Muted = new Color(0.62f, 0.69f, 0.84f);
    public static readonly Color FaintEdge = new Color(1, 1, 1, 0.25f);

    public static readonly Vector2 TopLeft = new Vector2(0, 1);
    public static readonly Vector2 Top = new Vector2(0.5f, 1);
    public static readonly Vector2 TopRight = new Vector2(1, 1);
    public static readonly Vector2 Left = new Vector2(0, 0.5f);
    public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 Right = new Vector2(1, 0.5f);
    public static readonly Vector2 BottomLeft = new Vector2(0, 0);
    public static readonly Vector2 Bottom = new Vector2(0.5f, 0);

    const float SpriteCornerRadius = 40;

    static readonly Color PanelColor = new Color(0.03f, 0.045f, 0.09f, 0.9f);

    public static RectTransform NewCanvas(string name)
    {
        GameObject holder = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        holder.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = holder.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return (RectTransform)holder.transform;
    }

    public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent, false);
        box.anchorMin = box.anchorMax = box.pivot = anchor;
        box.anchoredPosition = position;
        box.sizeDelta = size;
        return box;
    }

    public static Image Picture(RectTransform box, Sprite sprite, Color color)
    {
        Image picture = box.gameObject.AddComponent<Image>();
        picture.sprite = sprite;
        picture.color = color;
        picture.raycastTarget = false;
        return picture;
    }

    public static Image RoundedBox(RectTransform box, Color color, float cornerRadius)
    {
        return Rounded(box, LookAssets.Get.panel, color, cornerRadius);
    }

    // A dark see-through box with a coloured outline. Returns the outline.
    public static Image Panel(RectTransform box, Color edge, float cornerRadius)
    {
        RoundedBox(box, PanelColor, cornerRadius);
        RectTransform outline = Box(box, "Edge", Middle, Vector2.zero, box.sizeDelta);
        Stretch(outline);
        return Rounded(outline, LookAssets.Get.outline, edge, cornerRadius);
    }

    static Image Rounded(RectTransform box, Sprite sprite, Color color, float cornerRadius)
    {
        Image picture = Picture(box, sprite, color);
        picture.type = Image.Type.Sliced;
        picture.pixelsPerUnitMultiplier = SpriteCornerRadius / cornerRadius;
        return picture;
    }

    public static void Stretch(RectTransform box)
    {
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.offsetMin = box.offsetMax = Vector2.zero;
    }

    public static TextMeshProUGUI Heading(RectTransform box, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        return Label(box, LookAssets.Get.heading, text, size, color, align);
    }

    public static TextMeshProUGUI Body(RectTransform box, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        return Label(box, LookAssets.Get.body, text, size, color, align);
    }

    static TextMeshProUGUI Label(RectTransform box, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI label = box.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        return label;
    }

    public static TextMeshProUGUI TextButton(RectTransform box, string text, float textSize, Action onClick)
    {
        MakeClickable(box, onClick);
        return Heading(Box(box, "Text", Middle, Vector2.zero, box.sizeDelta), text, textSize, Color.white);
    }

    public static void MakeClickable(RectTransform box, Action onClick)
    {
        box.GetComponent<Image>().raycastTarget = true;
        Button button = box.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.86f, 0.86f, 0.86f);
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        button.colors = colors;
        button.onClick.AddListener(() => onClick());
        box.gameObject.AddComponent<HoverGrow>();
    }
}
