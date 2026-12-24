using UnityEngine;

// One coin flying from a chest into the thief's bag
public class CoinFlight : MonoBehaviour
{
    const int CoinsPerChest = 12;
    const float Duration = 0.55f;
    const float DelayBetweenCoins = 0.035f;
    const float ArcHeight = 1.6f;

    static readonly Vector3 CoinSize = new Vector3(0.3f, 0.035f, 0.3f);

    Transform thief;
    Vector3 start;
    float age, spin;

    public static void Launch(Vector3 chest, Transform thief)
    {
        System.Random random = new System.Random(0);
        float Offset() => ((float)random.NextDouble() - 0.5f) * 0.9f;
        for (int i = 0; i < CoinsPerChest; i++)
        {
            Vector3 start = chest + new Vector3(Offset(), 0.45f, Offset());
            Transform coin = LookKit.Part(null, "Coin", LookMeshes.Cylinder, LookAssets.Get.gold, new Placement(start, CoinSize));
            CoinFlight flight = coin.gameObject.AddComponent<CoinFlight>();
            flight.thief = thief;
            flight.start = start;
            flight.age = -i * DelayBetweenCoins;
            flight.spin = i * 40;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        float progress = Mathf.Clamp01(age / Duration);
        if (progress >= 1)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 bag = thief.position + Vector3.up * 1.1f;
        Vector3 arc = Vector3.up * Mathf.Sin(progress * Mathf.PI) * ArcHeight;
        transform.position = Vector3.Lerp(start, bag, progress * progress) + arc;
        transform.rotation = Quaternion.Euler(progress * 720, spin, progress * 500);
    }
}
