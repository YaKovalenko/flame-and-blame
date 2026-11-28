using UnityEngine;

namespace FlameAndBlame.Smoke
{
    public interface IOpenable
    {
        float OpenFraction { get; }
    }

    public class SmokeOpening : MonoBehaviour
    {
        public SmokeRoom roomA;
        public SmokeRoom roomB;
        public float area = 2f;
        public float flowCoefficient = 0.25f;
        public MonoBehaviour openable;
        [Range(0f, 1f)] public float fixedOpenFraction = 1f;

        IOpenable _openable;

        internal float ForcedFlow;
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
            if (Mathf.Abs(LastTransfer) > 0.001f) DrawFlow();
        }

        void DrawFlow()
        {
            Vector3 a = roomA ? roomA.transform.position : transform.position;
            Vector3 dir = (transform.position - a).normalized * Mathf.Sign(LastTransfer);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + dir * Mathf.Clamp(Mathf.Abs(LastTransfer), 0.2f, 2f));
        }
    }
}
