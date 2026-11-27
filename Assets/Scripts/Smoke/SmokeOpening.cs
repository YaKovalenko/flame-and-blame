using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Connection between two SmokeRooms (or a room and the outdoors when roomB is empty).
    /// How open it is comes from an optional IOpenable (door/window) – the real current state, partially open included.
    /// Forced airflow (fans) is added by SmokeFan components targeting this opening.
    /// </summary>
    public class SmokeOpening : MonoBehaviour
    {
        public SmokeRoom roomA;
        [Tooltip("Empty = outdoors (infinite clean-air sink).")]
        public SmokeRoom roomB;
        [Tooltip("Opening area when fully open (m²).")]
        public float area = 2f;
        [Tooltip("Mixing coefficient for concentration-driven exchange (m/s).")]
        public float flowCoefficient = 0.25f;
        [Tooltip("Door/window driving how open this is. Empty = always open (vent, archway).")]
        public MonoBehaviour openable;
        [Range(0f, 1f)] public float fixedOpenFraction = 1f;

        IOpenable _openable;

        /// Forced volumetric flow A→B (m³/s) set by fans this tick.
        internal float ForcedFlow;
        /// Last tick's net smoke transfer A→B (units/s), for debug.
        public float LastTransfer { get; internal set; }
        public float OpenFraction => _openable != null ? _openable.OpenFraction : fixedOpenFraction;
        public bool Outdoors => roomB == null;

        void Awake() => _openable = openable as IOpenable;
        void OnEnable() => SmokeSimulation.Register(this);
        void OnDisable() => SmokeSimulation.Unregister(this);

        void OnDrawGizmos()
        {
            float o = Application.isPlaying ? OpenFraction : fixedOpenFraction;
            Gizmos.color = Color.Lerp(Color.red, Color.green, o);
            Gizmos.DrawWireCube(transform.position, new Vector3(0.3f, Mathf.Sqrt(area), 0.3f));
            if (Mathf.Abs(LastTransfer) > 0.001f)
            {
                Vector3 a = roomA ? roomA.transform.position : transform.position;
                Vector3 dir = (transform.position - a).normalized * Mathf.Sign(LastTransfer);
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, transform.position + dir * Mathf.Clamp(Mathf.Abs(LastTransfer), 0.2f, 2f));
            }
        }
    }

    /// Anything whose current opening (0..1) drives an opening: doors, windows, hatches.
    public interface IOpenable
    {
        float OpenFraction { get; }
    }
}
