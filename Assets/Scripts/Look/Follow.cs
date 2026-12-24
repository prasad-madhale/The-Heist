using UnityEngine;

// Stays at a fixed offset from a target without turning with it
public class Follow : MonoBehaviour
{
    public Transform Target;
    public Vector3 Offset;

    void LateUpdate()
    {
        transform.position = Target.position + Offset;
    }
}
