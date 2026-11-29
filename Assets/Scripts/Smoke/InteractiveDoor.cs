using UnityEngine;

namespace FlameAndBlame.Smoke
{
    [RequireComponent(typeof(Rigidbody))]
    public class InteractiveDoor : MonoBehaviour, IOpenable, IInteractable
    {
        public enum Kind { Hinged, Sliding }

        public Kind kind = Kind.Hinged;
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
            float amount = openAmount * Smooth(_current);
            if (kind == Kind.Hinged) ApplyRotation(_closedRot * Quaternion.Euler(0f, amount, 0f));
            else ApplyPosition(_closedPos + _closedRot * Vector3.right * amount);
        }

        void ApplyRotation(Quaternion local)
        {
            if (!Application.isPlaying) { transform.localRotation = local; return; }
            var parent = transform.parent;
            _rb.MoveRotation(parent ? parent.rotation * local : local);
        }

        void ApplyPosition(Vector3 local)
        {
            if (!Application.isPlaying) { transform.localPosition = local; return; }
            var parent = transform.parent;
            _rb.MovePosition(parent ? parent.TransformPoint(local) : local);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
