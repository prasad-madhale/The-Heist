using UnityEngine;

// Keeps the whole level in view at any window size, with a slow drift and a jolt when shaken
public class LevelCamera : MonoBehaviour
{
    const float Pitch = 64;
    const float FieldOfView = 24;
    const float NearestDistance = 30, FurthestDistance = 200;
    const float ShakeFade = 1.4f;

    // The part of the screen the level may fill; the display sits above it
    static readonly Rect FreeScreen = Rect.MinMaxRect(0.02f, 0.035f, 0.98f, 0.88f);

    Camera view;
    Bounds subject;
    Quaternion angle;
    Vector3 restPosition;
    float fittedAspect, shake;

    public Camera View => view;

    public void Show(Bounds floor, Vector3 van)
    {
        const float vanLength = 1.2f;
        subject = floor;
        subject.Encapsulate(van + (van - floor.center).normalized * vanLength);

        view = GetComponent<Camera>();
        view.fieldOfView = FieldOfView;
        view.nearClipPlane = 1;
        view.farClipPlane = 260;
        angle = Quaternion.Euler(Pitch, transform.eulerAngles.y, 0);
        transform.rotation = angle;
        FitSubject();
    }

    public void Shake(float strength)
    {
        shake = strength;
    }

    // Halves the range of distances until it has the closest one that fits
    void FitSubject()
    {
        const int halvings = 24;
        fittedAspect = view.aspect;
        float tooClose = NearestDistance, farEnough = FurthestDistance;
        for (int i = 0; i < halvings; i++)
        {
            float distance = (tooClose + farEnough) / 2;
            transform.position = subject.center - angle * Vector3.forward * distance;
            if (SubjectFits())
                farEnough = distance;
            else
                tooClose = distance;
        }
        restPosition = transform.position;
    }

    bool SubjectFits()
    {
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Vector3 corner = subject.center + new Vector3(subject.extents.x * x, 0, subject.extents.z * z);
                if (!FreeScreen.Contains((Vector2)view.WorldToViewportPoint(corner)))
                    return false;
            }
        return true;
    }

    void LateUpdate()
    {
        if (!Mathf.Approximately(fittedAspect, view.aspect))
            FitSubject();
        // unscaled, because the game is paused behind the end card
        float time = Time.unscaledTime;
        shake = Mathf.MoveTowards(shake, 0, ShakeFade * Time.unscaledDeltaTime);
        Vector3 drift = new Vector3(Mathf.Sin(time * 0.21f), 0, Mathf.Sin(time * 0.17f)) * 0.18f;
        Vector3 jolt = new Vector3(Mathf.Sin(time * 71), 0, Mathf.Cos(time * 83)) * shake * shake;
        transform.position = restPosition + drift + jolt;
    }
}
