using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Physics grab: a kinematic anchor follows a hand socket (which moves with the animated + shaking body),
    /// and the held Grabbable is attached to it with a ConfigurableJoint driven by springs.
    /// The held object is never teleported; it reacts to body motion through the joint and to shakes via IShakeReactive.
    /// </summary>
    [DefaultExecutionOrder(100)] // after FirefighterShakeAnimation so the socket pose includes the shake
    public class HeldObjectHolder : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [Tooltip("Upper-body bone the hands follow (position only – it carries the procedural shake).")]
        [SerializeField] Transform chestBone;
        [Tooltip("Hand position relative to the chest, in character space (x right, y up, z forward).")]
        [SerializeField] Vector3 holdOffset = new Vector3(0f, -0.25f, 0.5f);
        [Tooltip("Hand yaw sweep (degrees) per unit of body shake – makes held items and the hose sweep sideways.")]
        [SerializeField] float shakeYaw = 30f;
        [Tooltip("Hand roll (degrees) per unit of body shake.")]
        [SerializeField] float shakeRoll = 20f;
        [SerializeField] float grabRadius = 1.3f;
        [SerializeField] bool showMarker = true;
        [SerializeField] Material markerMaterial;
        [SerializeField] LayerMask grabMask = ~0;

        Rigidbody _anchor;
        Vector3 _socketPos;
        Quaternion _socketRot;
        ConfigurableJoint _joint;
        Collider[] _ownColliders;
        readonly Collider[] _hits = new Collider[128];
        Collider[] _heldColliders;

        public Grabbable Held { get; private set; }

        bool _aimWithCamera;

        void Awake()
        {
            var go = new GameObject($"{name}_HandAnchor");
            _anchor = go.AddComponent<Rigidbody>();
            _anchor.isKinematic = true;
            _anchor.interpolation = RigidbodyInterpolation.Interpolate;
            _ownColliders = GetComponentsInChildren<Collider>(true);
            _aimWithCamera = GetComponent<PassInputAdapter>() != null;
            CacheSocket();
            _anchor.position = _socketPos;
            _anchor.rotation = _socketRot;
        }

        void OnEnable() { if (motor) motor.Shaken += OnShaken; }
        void OnDisable() { if (motor) motor.Shaken -= OnShaken; Release(); }
        void OnDestroy() { if (_anchor) Destroy(_anchor.gameObject); if (_marker) Destroy(_marker.gameObject); }

        void LateUpdate() => CacheSocket();

        void FixedUpdate()
        {
            _anchor.MovePosition(_socketPos);
            _anchor.MoveRotation(_socketRot);
        }

        void CacheSocket()
        {
            // orientation comes from the character (rig-agnostic) plus the same shake signal that drives the body
            float x = motor ? motor.Offset : 0f;
            Quaternion sway = Quaternion.AngleAxis(x * shakeYaw, transform.up) * Quaternion.AngleAxis(-x * shakeRoll, transform.forward);
            // local player: the hands (and so a hose nozzle) tilt with the camera pitch, so you can aim low or high
            Quaternion pitch = Quaternion.identity;
            if (_aimWithCamera && Camera.main)
            {
                float p = Mathf.DeltaAngle(0f, Camera.main.transform.eulerAngles.x);
                pitch = Quaternion.AngleAxis(Mathf.Clamp(p - 8f, -35f, 45f), transform.right);
            }
            _socketRot = sway * pitch * transform.rotation;
            _socketPos = chestBone.position + sway * transform.TransformDirection(holdOffset);
        }

        /// The free Grabbable currently in reach (refreshed a few times per second), or null.
        public Grabbable Candidate { get; private set; }
        float _nextScan;
        Transform _marker;

        /// Reach volume: in front of the character, from the feet up to the hands (items usually lie on the ground).
        Vector3 ReachCenter => transform.position + transform.up * 0.7f + transform.forward * 0.6f;

        void Update()
        {
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + 0.1f;
                Candidate = Held ? null : FindNearest();
            }
            UpdateMarker();
        }

        Grabbable FindNearest()
        {
            Vector3 c = ReachCenter;
            int n = Physics.OverlapSphereNonAlloc(c, grabRadius, _hits, grabMask, QueryTriggerInteraction.Ignore);
            Grabbable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var rb = _hits[i].attachedRigidbody;
                if (!rb || !rb.TryGetComponent(out Grabbable g) || g.IsHeld) continue;
                Vector3 to = rb.worldCenterOfMass - c; to.y *= 0.5f; // height matters less than distance
                float d = to.sqrMagnitude;
                if (d < bestD) { bestD = d; best = g; }
            }
            return best;
        }

        /// Grabs the closest free Grabbable in reach. Returns false if none.
        public bool TryGrabNearest()
        {
            if (Held) return false;
            var best = FindNearest();
            if (!best) return false;
            Grab(best);
            Candidate = null;
            return true;
        }

        // small bobbing marker above the item that F would pick up
        void UpdateMarker()
        {
            if (!showMarker) return;
            if (!_marker)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = $"{name}_GrabMarker";
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = Vector3.one * 0.14f;
                var r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (markerMaterial) r.sharedMaterial = markerMaterial;
                _marker = go.transform;
            }
            bool on = Candidate != null;
            if (_marker.gameObject.activeSelf != on) _marker.gameObject.SetActive(on);
            if (!on) return;
            var b = Candidate.GetComponentInChildren<Renderer>().bounds;
            _marker.position = new Vector3(b.center.x, b.max.y + 0.35f + Mathf.Sin(Time.time * 5f) * 0.07f, b.center.z);
        }

        public void Grab(Grabbable g)
        {
            Release();
            Held = g;
            g.Holder = this;

            // one-time alignment so the joint's rest pose is the hold pose (no per-frame teleporting)
            var body = g.Body;
            Quaternion holdRot = _socketRot * Quaternion.Euler(g.holdEuler);
            // the joint captures its rest pose from the Transform, so move the Transform too (rb.position alone isn't synced yet)
            g.transform.SetPositionAndRotation(_socketPos - holdRot * g.gripPoint, holdRot);
            _anchor.transform.SetPositionAndRotation(_socketPos, _socketRot);
            body.position = g.transform.position;
            body.rotation = holdRot;
            _anchor.position = _socketPos;
            _anchor.rotation = _socketRot;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;

            _joint = g.gameObject.AddComponent<ConfigurableJoint>();
            _joint.connectedBody = _anchor;
            _joint.autoConfigureConnectedAnchor = false;
            _joint.anchor = g.gripPoint;
            _joint.connectedAnchor = Vector3.zero;
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Free;
            _joint.angularXMotion = _joint.angularYMotion = _joint.angularZMotion = ConfigurableJointMotion.Free;
            var lin = new JointDrive { positionSpring = g.followSpring, positionDamper = g.followDamper, maximumForce = g.maxHoldForce };
            _joint.xDrive = _joint.yDrive = _joint.zDrive = lin;
            _joint.rotationDriveMode = RotationDriveMode.Slerp;
            _joint.slerpDrive = new JointDrive { positionSpring = g.rotationSpring, positionDamper = g.rotationDamper, maximumForce = g.maxHoldForce };
            _joint.breakForce = g.breakForce;
            _joint.enableCollision = false;

            _heldColliders = g.GetComponentsInChildren<Collider>();
            SetIgnore(true);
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
            _joint = null; // already destroyed by physics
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
            Vector3 dir = transform.right * (float)e.Side;
            ((IShakeReactive)Held).OnShake(new ShakeContext(transform, dir, e.Strength, _socketPos, true));
            foreach (var r in Held.GetComponents<IShakeReactive>())
                if (!ReferenceEquals(r, Held)) r.OnShake(new ShakeContext(transform, dir, e.Strength, _socketPos, true));
        }

        public void Configure(FirefighterShakeMotor m, Transform chest, bool marker, Material markerMat) { motor = m; chestBone = chest; showMarker = marker; markerMaterial = markerMat; }
    }
}
