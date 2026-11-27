using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// A well-mixed air volume (axis-aligned box) holding combustion smoke and steam concentrations.
    /// Concentrations are in "density units" (≈ optical thickness per metre before extinction scaling).
    /// </summary>
    public class SmokeRoom : MonoBehaviour
    {
        public Vector3 size = new Vector3(8f, 3f, 6f);
        [Tooltip("Natural loss per second (leaks, deposition).")]
        public float smokeLeak = 0.004f;
        [Tooltip("Steam condensation per second – steam is short-lived.")]
        public float steamDecay = 0.18f;
        [Range(0f, 3f)] public float smoke;
        [Range(0f, 3f)] public float steam;

        /// Smoothed values for visuals (sim runs at a few Hz).
        public float SmokeVisual { get; private set; }
        public float SteamVisual { get; private set; }
        /// Net airflow through this room's openings (m/s-ish), for particle drift and debug.
        public Vector3 Airflow { get; internal set; }

        public float Volume => Mathf.Max(0.1f, size.x * size.y * size.z);
        public Bounds Bounds => new Bounds(transform.position, size);
        public bool Contains(Vector3 p) => Bounds.Contains(p);

        void OnEnable() => SmokeSimulation.Register(this);
        void OnDisable() => SmokeSimulation.Unregister(this);

        void Update()
        {
            float k = 1f - Mathf.Exp(-Time.deltaTime * 2.5f);
            SmokeVisual = Mathf.Lerp(SmokeVisual, smoke, k);
            SteamVisual = Mathf.Lerp(SteamVisual, steam, k);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.4f, 0.4f, Mathf.Clamp01(0.05f + smoke * 0.3f));
            Gizmos.DrawCube(transform.position, size);
            Gizmos.color = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            Gizmos.DrawWireCube(transform.position, size);
            if (Airflow.sqrMagnitude > 0.0001f)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, transform.position + Airflow);
            }
        }
    }
}
