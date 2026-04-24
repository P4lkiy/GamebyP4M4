using UnityEngine;

[CreateAssetMenu(fileName = "WeaponHighlightProfile", menuName = "Game/Weapons/Highlight Profile")]
public class WeaponHighlightProfile : ScriptableObject
{
    [Header("Outline")]
    [ColorUsage(true, true)]
    public Color highlightColor = new Color(0.35f, 0.9f, 1f, 1f);
    [Range(0f, 1f)] public float opacity = 1f;
    [Min(0.001f)] public float outlineWidth = 0.03f;

    [Header("Pulse")]
    public bool usePulse;
    [Min(0f)] public float pulseSpeed = 3f;
    [Min(0f)] public float pulseMinMultiplier = 0.8f;
    [Min(0f)] public float pulseMaxMultiplier = 1f;

    public float EvaluatePulseMultiplier(float time)
    {
        if (!usePulse || pulseSpeed <= 0f)
        {
            return 1f;
        }

        float wave = Mathf.Sin(time * pulseSpeed) * 0.5f + 0.5f;
        return Mathf.Lerp(pulseMinMultiplier, pulseMaxMultiplier, wave);
    }
}
