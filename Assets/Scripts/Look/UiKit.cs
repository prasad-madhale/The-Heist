using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builders for the menu and the in-game display
public static class UiKit
{
    public static readonly Color PanelColor = new Color(0.03f, 0.045f, 0.09f, 0.9f);
    public static readonly Color Muted = new Color(0.62f, 0.69f, 0.84f);

    public static RectTransform NewCanvas(string name, int order)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (EventSystem.current == null && UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return (RectTransform)go.transform;
    }

    // anchor is also the pivot: (0,1) is top left, (0.5,0.5) the middle
    public static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = position;
        r.sizeDelta = size;
        return r;
    }

    public static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Sprite sprite, Color color, float corner = 0)
    {
        Image i = Box(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
        i.sprite = sprite;
        i.color = color;
        i.raycastTarget = false;
        if (corner > 0)
        {
            i.type = Image.Type.Sliced;
            i.pixelsPerUnitMultiplier = 40 / corner;
        }
        return i;
    }

    public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color edge, float corner = 18)
    {
        Image back = Picture(name, parent, anchor, position, size, LookAssets.Get.panel, PanelColor, corner);
        Image line = Picture("Edge", back.transform, Vector2.one / 2, Vector2.zero, size, LookAssets.Get.outline, edge, corner);
        Stretch(line.rectTransform);
        return back;
    }

    public static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    public static TextMeshProUGUI Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string text, TMP_FontAsset font, float fontSize, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = Box(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    public static Button Clickable(Image image, Action action)
    {
        image.raycastTarget = true;
        Button b = image.gameObject.AddComponent<Button>();
        ColorBlock c = b.colors;
        c.normalColor = new Color(0.86f, 0.86f, 0.86f);
        c.highlightedColor = c.selectedColor = Color.white;
        c.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        b.colors = c;
        b.onClick.AddListener(() => action());
        image.gameObject.AddComponent<HoverGrow>();
        return b;
    }
}

public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    float target = 1;

    public void OnPointerEnter(PointerEventData e) => target = 1.035f;
    public void OnPointerExit(PointerEventData e) => target = 1;
    public void OnSelect(BaseEventData e) => target = 1.035f;
    public void OnDeselect(BaseEventData e) => target = 1;

    void Update()
    {
        transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime));
    }
}
