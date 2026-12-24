using UnityEngine;
using UnityEngine.EventSystems;

// Makes a button grow a little while the pointer or keyboard is on it
public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    const float GrownScale = 1.035f;
    const float Speed = 16;

    float targetScale = 1;

    public void OnPointerEnter(PointerEventData e) => targetScale = GrownScale;
    public void OnPointerExit(PointerEventData e) => targetScale = 1;
    public void OnSelect(BaseEventData e) => targetScale = GrownScale;
    public void OnDeselect(BaseEventData e) => targetScale = 1;

    void Update()
    {
        float scale = Mathf.Lerp(transform.localScale.x, targetScale, LookKit.Smoothing(Speed, Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * scale;
    }
}
