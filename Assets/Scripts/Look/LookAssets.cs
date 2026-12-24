using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Everything the visual layer needs, loaded from Assets/Look/Resources/LookAssets.asset
public class LookAssets : ScriptableObject
{
    public VolumeProfile post;
    public Material surface;    // lit, tinted per use
    public Material glow;       // unlit, tinted per use; brighter than 1 makes it bloom
    public Material floor;
    public Material lawn;
    public Material additive;   // unlit, vertex coloured, for beams and particles
    public Material gold;
    public Material thiefSkin, thiefGear, chest;
    public Mesh chestClosed;
    public GameObject chestOpen;
    public GameObject coins;
    public GameObject thief;
    public RuntimeAnimatorController thiefAnimator;
    public TMP_FontAsset heading;
    public TMP_FontAsset body;
    public Sprite panel, outline, circle, ring, soft, fade;

    static LookAssets loaded;
    public static LookAssets Get
    {
        get
        {
            if (loaded == null)
                loaded = Resources.Load<LookAssets>("LookAssets");
            return loaded;
        }
    }

    public static readonly Color Ink = new Color(0.035f, 0.045f, 0.085f);
    public static readonly Color Gold = new Color(1f, 0.76f, 0.28f);
    public static readonly Color Cyan = new Color(0.25f, 0.85f, 1f);
    public static readonly Color Red = new Color(1f, 0.2f, 0.22f);
    public static readonly Color Green = new Color(0.3f, 1f, 0.6f);

    // Indexed by QLearning's agent types, 1 to 4
    public static readonly string[] AgentNames = { "", "Tactical", "Smart", "Naive", "Safe" };
    public static readonly string[] AgentMethods = { "", "DECISION TREE", "Q-LEARNING", "Q-LEARNING", "SARSA" };
    public static readonly Color[] AgentColors = { Color.white, Cyan, new Color(0.72f, 0.5f, 1f), new Color(1f, 0.55f, 0.35f), Green };
}
