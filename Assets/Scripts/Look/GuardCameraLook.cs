using UnityEngine;

// Shows what a security camera covers. The beam sweeps while idle and locks on when the camera
// has spotted the thief; the camera's own aiming code is untouched.
public class GuardCameraLook : MonoBehaviour
{
    Turret turret;
    Transform beam;
    Material beamMaterial;
    Light lamp;
    float facing, alarm;

    void Start()
    {
        turret = GetComponent<Turret>();
        foreach (SpriteRenderer s in turret.alert.GetComponentsInChildren<SpriteRenderer>(true))
            s.enabled = false;
        Material steel = LookKit.Tint(LookAssets.Get.surface, new Color(0.22f, 0.24f, 0.32f), 0.7f);
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, _ => steel);
        Vector3 at = new Vector3(turret.transform.position.x, 0.56f, turret.transform.position.z);
        Vector3 inward = -at;
        facing = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg;
        beamMaterial = new Material(LookAssets.Get.additive);
        beam = LookKit.Part("Camera beam", LookKit.Fan(turret.range, 46, new Color(1, 0.25f, 0.22f, 0.55f)), beamMaterial, null, at, Quaternion.identity, Vector3.one, false).transform;
        lamp = LookKit.AddLight("Camera lamp", null, at + Vector3.up * 3, LightType.Spot, LookAssets.Red, 60, turret.range * 1.1f, 48);
    }

    void LateUpdate()
    {
        bool spotted = turret.target != null;
        alarm = Mathf.MoveTowards(alarm, spotted ? 1 : 0, Time.deltaTime * 4);
        float angle = facing + Mathf.Sin(Time.time * 0.8f) * 38;
        if (spotted)
        {
            Vector3 d = turret.target.position - beam.position;
            angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        Quaternion wanted = Quaternion.Euler(0, angle, 0);
        beam.rotation = Quaternion.Slerp(beam.rotation, wanted, Time.deltaTime * (spotted ? 9 : 3));
        lamp.transform.rotation = beam.rotation * Quaternion.Euler(24, 0, 0);
        float pulse = 0.75f + alarm * (0.6f + 0.5f * Mathf.Sin(Time.time * 14));
        beamMaterial.SetColor("_BaseColor", new Color(pulse, pulse, pulse, 1));
        lamp.intensity = 60 * pulse;
    }
}
