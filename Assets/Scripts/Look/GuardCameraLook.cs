using UnityEngine;

// Gives a security camera a beam that sweeps while it is idle and locks on when it has spotted the
// thief. The beam shows how far the camera sees, but the camera itself notices the thief from any side.
public class GuardCameraLook : MonoBehaviour
{
    const float BeamAngle = 46;
    const float SweepAngle = 38, SweepSpeed = 0.8f;
    const float FollowSpeed = 9, ReturnSpeed = 3;
    const float LampIntensity = 60;

    Turret turret;
    Transform beam;
    Material beamMaterial;
    Light lamp;
    float restingAngle, alarm;

    void Start()
    {
        turret = GetComponent<Turret>();
        foreach (SpriteRenderer oldAlert in turret.alert.GetComponentsInChildren<SpriteRenderer>(true))
            oldAlert.enabled = false;
        Material steel = LookKit.Surface(new Color(0.22f, 0.24f, 0.32f), 0.7f);
        foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, _ => steel);

        Vector3 position = new Vector3(transform.position.x, LevelLook.FloorHeight + 0.06f, transform.position.z);
        restingAngle = AngleOf(-position); // towards the middle of the level
        beamMaterial = new Material(LookAssets.Get.additive);
        Color faintRed = new Color(1, 0.25f, 0.22f, 0.55f);
        beam = LookKit.ShadowlessPart(null, "Camera beam", LookMeshes.Fan(turret.range, BeamAngle, faintRed), beamMaterial,
            new Placement(position, Vector3.one, Quaternion.Euler(0, restingAngle, 0)));
        lamp = LookKit.SpotLight(null, "Camera lamp", position + Vector3.up * 3, beam.rotation,
            new Lamp { Color = LookAssets.Red, Intensity = LampIntensity, Range = turret.range * 1.1f }, BeamAngle);
    }

    static float AngleOf(Vector3 direction)
    {
        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        bool spotted = turret.target != null;
        float angle = spotted
            ? AngleOf(turret.target.position - beam.position)
            : restingAngle + Mathf.Sin(Time.time * SweepSpeed) * SweepAngle;
        float turnSpeed = spotted ? FollowSpeed : ReturnSpeed;
        beam.rotation = Quaternion.Slerp(beam.rotation, Quaternion.Euler(0, angle, 0), LookKit.Smoothing(turnSpeed, Time.deltaTime));
        lamp.transform.rotation = beam.rotation * Quaternion.Euler(24, 0, 0);

        alarm = Mathf.MoveTowards(alarm, spotted ? 1 : 0, Time.deltaTime * 4);
        float brightness = 0.75f + alarm * (0.6f + 0.5f * Mathf.Sin(Time.time * 14));
        beamMaterial.SetColor("_BaseColor", new Color(brightness, brightness, brightness, 1));
        lamp.intensity = LampIntensity * brightness;
    }
}
