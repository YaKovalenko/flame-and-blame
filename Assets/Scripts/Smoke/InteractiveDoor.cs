using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Hinged door or sliding window. Animates towards its target; OpenFraction is the real current state,
    /// so a door that is half-way open lets half the smoke through. Kinematic Rigidbody so it pushes props.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class InteractiveDoor : MonoBehaviour, IOpenable, IInteractable
    {
        public enum Kind { Hinged, Sliding }
        public Kind kind = Kind.Hinged;
        [Tooltip("Hinged: open angle (deg). Sliding: travel along local X (m).")]
        public float openAmount = 100f;
        public float speed = 1.6f;
        public bool startOpen;
        public string label = "door";

        Rigidbody _rb;
        Quaternion _closedRot;
        Vector3 _closedPos;
        float _current, _target;

        public float OpenFraction => _current;
        public Vector3 InteractPoint => transform.TransformPoint(kind == Kind.Hinged ? new Vector3(0.5f, 0f, 0f) : Vector3.zero);
        public string Prompt => (_target > 0.5f ? "close " : "open ") + label;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _closedRot = transform.localRotation;
            _closedPos = transform.localPosition;
            _current = _target = startOpen ? 1f : 0f;
            Apply();
        }

        void OnEnable() => Interactables.Add(this);
        void OnDisable() => Interactables.Remove(this);

        public void Interact(GameObject who) => SetOpen(_target < 0.5f);
        public void SetOpen(bool open) => _target = open ? 1f : 0f;

        void FixedUpdate()
        {
            if (Mathf.Approximately(_current, _target)) return;
            _current = Mathf.MoveTowards(_current, _target, speed * Time.fixedDeltaTime);
            Apply();
        }

        void Apply()
        {
            var parent = transform.parent;
            if (kind == Kind.Hinged)
            {
                Quaternion local = _closedRot * Quaternion.Euler(0f, openAmount * Smooth(_current), 0f);
                Quaternion world = parent ? parent.rotation * local : local;
                if (Application.isPlaying) _rb.MoveRotation(world); else transform.localRotation = local;
            }
            else
            {
                Vector3 local = _closedPos + _closedRot * Vector3.right * (openAmount * Smooth(_current));
                Vector3 world = parent ? parent.TransformPoint(local) : local;
                if (Application.isPlaying) _rb.MovePosition(world); else transform.localPosition = local;
            }
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
