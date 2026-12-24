using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Short messages that rise from a place in the level and fade out
public class FloatingTexts : MonoBehaviour
{
    class Message
    {
        public TextMeshProUGUI Text;
        public Vector3 Origin;
        public float Age;
    }

    const float Lifetime = 1.3f;
    const float StartHeight = 18, RiseHeight = 46;

    readonly List<Message> messages = new List<Message>();
    RectTransform canvas;
    Camera view;

    public void Build(RectTransform displayCanvas, Camera levelView)
    {
        canvas = displayCanvas;
        view = levelView;
    }

    public void Show(Vector3 origin, string text, Color color)
    {
        RectTransform box = UiKit.Box(transform, "Message", UiKit.Middle, Vector2.zero, new Vector2(300, 50));
        messages.Add(new Message { Text = UiKit.Heading(box, text, 30, color), Origin = origin });
    }

    // Where a place in the level is on the canvas, from its middle
    public Vector2 OnCanvas(Vector3 place)
    {
        Vector3 fromMiddle = view.WorldToViewportPoint(place) - Vector3.one / 2;
        return Vector2.Scale(fromMiddle, canvas.rect.size);
    }

    void LateUpdate()
    {
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            Message message = messages[i];
            message.Age += Time.unscaledDeltaTime;
            if (message.Age < Lifetime)
            {
                Animate(message);
                continue;
            }
            Destroy(message.Text.gameObject);
            messages.RemoveAt(i);
        }
    }

    void Animate(Message message)
    {
        float progress = message.Age / Lifetime, left = 1 - progress;
        float height = StartHeight + RiseHeight * (1 - left * left);
        message.Text.rectTransform.anchoredPosition = OnCanvas(message.Origin) + Vector2.up * height;
        message.Text.alpha = Mathf.Clamp01(left * 2.5f);
        message.Text.transform.localScale = Vector3.one * LookKit.EaseOutBack(progress * 5);
    }
}
