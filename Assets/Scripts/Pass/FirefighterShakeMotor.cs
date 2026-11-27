using UnityEngine;

namespace FlameAndBlame.Pass
{
    public delegate void ShakeHandler(in ShakeEvent e);

    /// <summary>
    /// The physical shake action. Validates timing (anti-spam + small input buffer), simulates a
    /// damped spring that represents the side-to-side body swing and broadcasts accepted shakes.
    /// Gameplay validation uses timestamps only, so it is frame-rate independent;
    /// the spring is purely the motion signal consumed by animation and physics reactions.
    /// </summary>
    public class FirefighterShakeMotor : MonoBehaviour
    {
        [Header("Validation")]
        [Tooltip("Minimum seconds between accepted shakes (anti-spam).")]
        [SerializeField] float minInterval = 0.1f;
        [Tooltip("A press arriving earlier than minInterval is buffered for this long instead of dropped.")]
        [SerializeField] float inputBuffer = 0.12f;
        [Tooltip("Strength of a shake to the same side as the previous one.")]
        [SerializeField, Range(0f, 1f)] float sameSideStrength = 0.35f;
        [Tooltip("Shakes slower than this are no longer considered part of one alternating sequence.")]
        [SerializeField] float sequenceTimeout = 0.8f;

        [Header("Motion (spring)")]
        [Tooltip("Spring stiffness – higher = faster swing.")]
        [SerializeField] float stiffness = 160f;
        [Tooltip("Damping – lower gives more overshoot.")]
        [SerializeField] float damping = 11f;
        [Tooltip("Velocity kick added on each shake (acceleration).")]
        [SerializeField] float kick = 7f;
        [Tooltip("How long the swing target is held at the side before returning to centre.")]
        [SerializeField] float holdTime = 0.16f;
        [Tooltip("Small counter-motion before the swing.")]
        [SerializeField, Range(0f, 0.5f)] float anticipation = 0.15f;
        [SerializeField] float anticipationTime = 0.035f;
        [SerializeField] float maxOffset = 1.3f;

        const float SimStep = 1f / 120f;

        float _offset, _velocity, _target;
        float _simAccumulator;
        float _targetUntil, _anticipationUntil;
        float _pendingSide;
        float _lastAcceptedTime = -999f;
        float _pendingUntil = -1f;
        ShakeSide _lastSide;
        ShakeSide _pendingSide2;
        float _intensity;

        /// Normalised body swing, roughly -1 (left) .. 1 (right), with overshoot.
        public float Offset => _offset;
        public float Velocity => _velocity;
        /// 0..1 smoothed shake energy, useful for secondary reactions.
        public float Intensity => _intensity;
        public ShakeSide LastSide => _lastSide;

        public event ShakeHandler Shaken;

        /// Self-initiated shake (player input, AI). Returns true if accepted immediately.
        public bool TryShake(ShakeSide side)
        {
            float now = Time.time;
            if (now - _lastAcceptedTime < minInterval)
            {
                _pendingSide2 = side;
                _pendingUntil = now + inputBuffer;
                return false;
            }
            Accept(side, now);
            return true;
        }

        /// Shake applied by someone else (buddy). Moves the body but bypasses self anti-spam.
        public void ApplyExternalShake(ShakeSide side, float strength)
        {
            strength = Mathf.Clamp01(strength);
            StartSwing(side, strength);
            Shaken?.Invoke(new ShakeEvent(side, strength, 0f, true, true));
        }

        void Accept(ShakeSide side, float now)
        {
            float interval = now - _lastAcceptedTime;
            bool inSequence = interval <= sequenceTimeout;
            bool alternating = !inSequence || side != _lastSide;
            float strength = alternating ? 1f : sameSideStrength;

            _lastAcceptedTime = now;
            _lastSide = side;
            _pendingUntil = -1f;

            StartSwing(side, strength);
            Shaken?.Invoke(new ShakeEvent(side, strength, interval, alternating, false));
        }

        void StartSwing(ShakeSide side, float strength)
        {
            float s = (float)side;
            float now = Time.time;
            _anticipationUntil = now + anticipationTime;
            _pendingSide = s * strength;
            _target = -s * anticipation * strength;
            _targetUntil = now + anticipationTime + holdTime;
            _velocity += s * kick * strength;
            _intensity = Mathf.Max(_intensity, strength);
        }

        void Update()
        {
            float now = Time.time;
            if (_pendingUntil > 0f && now >= _lastAcceptedTime + minInterval)
            {
                if (now <= _pendingUntil) Accept(_pendingSide2, now);
                _pendingUntil = -1f;
            }

            if (now >= _anticipationUntil && _pendingSide != 0f) { _target = _pendingSide; _pendingSide = 0f; }
            if (now >= _targetUntil) _target = 0f;

            // fixed-step spring for stable, frame-rate independent motion
            _simAccumulator = Mathf.Min(_simAccumulator + Time.deltaTime, 0.1f);
            while (_simAccumulator >= SimStep)
            {
                float acc = stiffness * (_target - _offset) - damping * _velocity;
                _velocity += acc * SimStep;
                _offset = Mathf.Clamp(_offset + _velocity * SimStep, -maxOffset, maxOffset);
                _simAccumulator -= SimStep;
            }

            _intensity = Mathf.MoveTowards(_intensity, 0f, Time.deltaTime * 1.5f);
        }

        void OnDisable()
        {
            _offset = _velocity = _target = 0f;
            _pendingUntil = -1f;
            _pendingSide = 0f;
        }
    }
}
