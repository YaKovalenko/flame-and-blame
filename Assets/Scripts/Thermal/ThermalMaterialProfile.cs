using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Shared thermal behaviour of a surface type (wood, metal, glass, gear...). Gameplay-oriented, not physical units.
    /// </summary>
    [CreateAssetMenu(menuName = "Flame And Blame/Thermal Material Profile", fileName = "ThermalProfile")]
    public class ThermalMaterialProfile : ScriptableObject
    {
        [Tooltip("0..1. How much of the surface's own temperature the camera sees. Low = shiny metal (mostly reflects surroundings).")]
        [Range(0.02f, 1f)] public float emissivity = 0.95f;
        [Tooltip("Fraction of the apparent signal that is a mirror reflection of the scene (glass, polished metal). 0 = diffuse.")]
        [Range(0f, 1f)] public float reflectivity;
        [Tooltip("Thermal inertia. Higher = heats up and cools down more slowly.")]
        [Min(0.1f)] public float heatCapacity = 1f;
        [Tooltip("Rate of relaxation towards ambient/internal temperature (per second, before capacity).")]
        [Min(0f)] public float coolingRate = 0.05f;
        [Tooltip("How well external heat (fire, emitters) is absorbed. Insulation < 1.")]
        [Min(0f)] public float conductivity = 1f;
        [Tooltip("Extra cooling multiplier while wet.")]
        [Min(0f)] public float wetCoolingBonus = 3f;
        [Tooltip("Degrees removed per unit of water (before capacity).")]
        [Min(0f)] public float waterCooling = 60f;
    }
}
