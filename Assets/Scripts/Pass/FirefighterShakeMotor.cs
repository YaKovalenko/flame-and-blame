using UnityEngine;

namespace FlameAndBlame.Pass
{
    public delegate void ShakeHandler(in ShakeEvent e);

    public class FirefighterShakeMotor : MonoBehaviour
    {
        const float SimStep = 1f / 120f;

        [Header("Validation")]
        [SerializeField] float minInterval = 0.1f;
        [SerializeField] float inputBuffer = 0.12f;
        [SerializeField, Range(0f, 1f)] float sameSideStrength = 0.35f;
        [SerializeField] float sequenceTimeout = 0.8f;

        [Header("Motion (spring)")]
        [SerializeField] float stiffness = 160f;
        [SerializeField] float damping = 11f;
        [SerializeField] float kick = 7f;
        [SerializeField] float holdTime = 0.16f;
        [SerializeField, Range(0f, 0.5f)] float anticipation = 0.15f;
        [SerializeField] float anticipationTime = 0.035f;
        [SerializeField] float maxOffset = 1.3f;

        float _offset, _velocity, _target, _simAccumulator;
        float _targetUntil, _anticipationUntil, _swingTarget;
        float _lastAcceptedTime = -999f, _bufferedUntil = -1f;
        ShakeSide _bufferedSide;

        public float Offset => _offset;
        public float Velocity => _velocity;
        public float Intensity { get; private set; }
        public ShakeSide LastSide { get; private set; }

        public event ShakeHandler Shaken;

        public bool TryShake(ShakeSide side)
        {
            float now = Time.time;
            if (now - _lastAcceptedTime >= minInterval) { Accept(side, now); return true; }
            _bufferedSide = side;
            _bufferedUntil = now + inputBuffer;
            return false;
        }

        public void ApplyExternalShake(ShakeSide side, float strength)
        {
            strength = Mathf.Clamp01(strength);
            StartSwing(side, strength);
            Shaken?.Invoke(new ShakeEvent(side, strength, 0f, true, true));
        }

        void Accept(ShakeSide side, float now)
        {
            float interval = now - _lastAcceptedTime;
            bool alternating = interval > sequenceTimeout || side != LastSide;
            float strength = alternating ? 1f : sameSideStrength;
            _lastAcceptedTime = now;
            LastSide = side;
            _bufferedUntil = -1f;
            StartSwing(side, strength);
            Shaken?.Invoke(new ShakeEvent(side, strength, interval, alternating, false));
        }

        void StartSwing(ShakeSide side, float strength)
        {
            float s = (float)side;
            _anticipationUntil = Time.time + anticipationTime;
            _targetUntil = _anticipationUntil + holdTime;
            _swingTarget = s * strength;
            _target = -s * anticipation * strength;
            _velocity += s * kick * strength;
            Intensity = Mathf.Max(Intensity, strength);
        }

        void Update()
        {
            ReleaseBuffered(Time.time);
            UpdateTarget(Time.time);
            Simulate();
            Intensity = Mathf.MoveTowards(Intensity, 0f, Time.deltaTime * 1.5f);
        }

        void ReleaseBuffered(float now)
        {
            if (_bufferedUntil <= 0f || now < _lastAcceptedTime + minInterval) return;
            if (now <= _bufferedUntil) Accept(_bufferedSide, now);
            _bufferedUntil = -1f;
        }

        void UpdateTarget(float now)
        {
            if (now >= _anticipationUntil && _swingTarget != 0f) { _target = _swingTarget; _swingTarget = 0f; }
            if (now >= _targetUntil) _target = 0f;
        }

        void Simulate()
        {
            _simAccumulator = Mathf.Min(_simAccumulator + Time.deltaTime, 0.1f);
            for (; _simAccumulator >= SimStep; _simAccumulator -= SimStep)
            {
                _velocity += (stiffness * (_target - _offset) - damping * _velocity) * SimStep;
                _offset = Mathf.Clamp(_offset + _velocity * SimStep, -maxOffset, maxOffset);
            }
        }

        void OnDisable()
        {
            _offset = _velocity = _target = _swingTarget = 0f;
            _bufferedUntil = -1f;
        }
    }
}
