using UnityEngine;

namespace FlameAndBlame.Pass
{
    [DefaultExecutionOrder(100)]
    public class HeldObjectHolder : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] Transform chestBone;
        [SerializeField] Vector3 holdOffset = new Vector3(0f, -0.25f, 0.5f);
        [SerializeField] float shakeYaw = 30f;
        [SerializeField] float shakeRoll = 20f;
        [SerializeField] float grabRadius = 1.3f;
        [SerializeField] bool showMarker = true;
        [SerializeField] Material markerMaterial;
        [SerializeField] LayerMask grabMask = ~0;

        Rigidbody _anchor;
        Vector3 _socketPos;
        Quaternion _socketRot;
        ConfigurableJoint _joint;
        Collider[] _ownColliders, _heldColliders;
        GrabScanner _scanner;
        GrabMarker _marker;
        bool _aimWithCamera;
        float _nextScan;

        public Grabbable Held { get; private set; }
        public Grabbable Candidate { get; private set; }

        Vector3 ReachCenter => transform.position + transform.up * 0.7f + transform.forward * 0.6f;

        void Awake()
        {
            _anchor = CreateAnchor();
            _ownColliders = GetComponentsInChildren<Collider>(true);
            _aimWithCamera = GetComponent<PassInputAdapter>() != null;
            _scanner = new GrabScanner(grabRadius, grabMask);
            if (showMarker) _marker = new GrabMarker(name, markerMaterial);
            CacheSocket();
            _anchor.position = _socketPos;
            _anchor.rotation = _socketRot;
        }

        Rigidbody CreateAnchor()
        {
            var rb = new GameObject($"{name}_HandAnchor").AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return rb;
        }

        void OnEnable() { if (motor) motor.Shaken += OnShaken; }
        void OnDisable() { if (motor) motor.Shaken -= OnShaken; Release(); }

        void OnDestroy()
        {
            if (_anchor) Destroy(_anchor.gameObject);
            _marker?.Destroy();
        }

        void LateUpdate() => CacheSocket();

        void FixedUpdate()
        {
            _anchor.MovePosition(_socketPos);
            _anchor.MoveRotation(_socketRot);
        }

        void CacheSocket()
        {
            float x = motor ? motor.Offset : 0f;
            Quaternion sway = Quaternion.AngleAxis(x * shakeYaw, transform.up) * Quaternion.AngleAxis(-x * shakeRoll, transform.forward);
            _socketRot = sway * CameraPitch() * transform.rotation;
            _socketPos = chestBone.position + sway * transform.TransformDirection(holdOffset);
        }

        Quaternion CameraPitch()
        {
            if (!_aimWithCamera || !Camera.main) return Quaternion.identity;
            float p = Mathf.DeltaAngle(0f, Camera.main.transform.eulerAngles.x);
            return Quaternion.AngleAxis(Mathf.Clamp(p - 8f, -35f, 45f), transform.right);
        }

        void Update()
        {
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + 0.1f;
                Candidate = Held ? null : _scanner.Nearest(ReachCenter);
            }
            _marker?.Show(Candidate);
        }

        public bool TryGrabNearest()
        {
            var best = Held ? null : _scanner.Nearest(ReachCenter);
            if (!best) return false;
            Grab(best);
            Candidate = null;
            return true;
        }

        public void Grab(Grabbable g)
        {
            Release();
            Held = g;
            g.Holder = this;
            Snap(g);
            _joint = GrabJoint.Attach(g, _anchor);
            _heldColliders = g.GetComponentsInChildren<Collider>();
            SetIgnore(true);
        }

        void Snap(Grabbable g)
        {
            Quaternion holdRot = _socketRot * Quaternion.Euler(g.holdEuler);
            g.transform.SetPositionAndRotation(_socketPos - holdRot * g.gripPoint, holdRot);
            _anchor.transform.SetPositionAndRotation(_socketPos, _socketRot);
            _anchor.position = _socketPos;
            _anchor.rotation = _socketRot;
            g.Body.position = g.transform.position;
            g.Body.rotation = holdRot;
            g.Body.linearVelocity = g.Body.angularVelocity = Vector3.zero;
        }

        public void Release()
        {
            if (!Held) return;
            SetUsing(false);
            if (_joint) Destroy(_joint);
            SetIgnore(false);
            Held.Holder = null;
            Held = null;
            _joint = null;
            _heldColliders = null;
        }

        public void SetUsing(bool usingNow)
        {
            if (Held && Held.TryGetComponent(out IHeldUsable usable)) usable.SetUsing(usingNow);
        }

        internal void NotifyJointBroken(Grabbable g)
        {
            if (g != Held) return;
            _joint = null;
            Release();
        }

        void SetIgnore(bool ignore)
        {
            if (_heldColliders == null) return;
            foreach (var own in _ownColliders)
                foreach (var c in _heldColliders)
                    if (own && c) Physics.IgnoreCollision(own, c, ignore);
        }

        void OnShaken(in ShakeEvent e)
        {
            if (!Held) return;
            var ctx = new ShakeContext(transform, transform.right * (float)e.Side, e.Strength, _socketPos, true);
            foreach (var r in Held.GetComponents<IShakeReactive>()) r.OnShake(ctx);
        }

        public void Configure(FirefighterShakeMotor m, Transform chest, bool marker, Material markerMat) { motor = m; chestBone = chest; showMarker = marker; markerMaterial = markerMat; }
    }
}
