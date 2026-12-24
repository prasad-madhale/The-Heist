using UnityEngine;
using UnityEngine.UI;

// Fills up around the thief while it cracks or empties a chest
public class WorkRing : MonoBehaviour
{
    Image ring;
    float duration;

    public void Build()
    {
        UiKit.Picture((RectTransform)transform, LookAssets.Get.ring, new Color(0, 0, 0, 0.55f));
        RectTransform box = UiKit.Box(transform, "Progress", UiKit.Middle, Vector2.zero, ((RectTransform)transform).sizeDelta);
        ring = UiKit.Picture(box, LookAssets.Get.ring, Color.white);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        gameObject.SetActive(false);
    }

    public void Hide()
    {
        duration = 0;
        gameObject.SetActive(false);
    }

    public void Show(Vector2 position, float timeLeft, Color color)
    {
        gameObject.SetActive(true);
        duration = Mathf.Max(duration, timeLeft);
        ring.fillAmount = 1 - timeLeft / duration;
        ring.color = color;
        ((RectTransform)transform).anchoredPosition = position;
    }
}
