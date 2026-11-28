using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    public enum PassState { Idle, Warning, Alarm, Reset }

    [RequireComponent(typeof(FirefighterShakeMotor))]
    public class PassController : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField] float warningDuration = 3f;
        [SerializeField] float resetDuration = 0.8f;
        [SerializeField] float cooldown = 4f;

        [Header("Shake progress")]
        [SerializeField, Min(1)] int requiredShakes = 10;
        [SerializeField] float maxInterval = 0.6f;
        [SerializeField] float progressDecayPerSecond = 0.15f;
        [SerializeField, Range(0f, 1f)] float buddyShakeContribution = 0.12f;
        [SerializeField, Range(0.1f, 1f)] float completionThreshold = 1f;

        [Header("Debug")]
        [SerializeField] bool startInAlarm;
        [SerializeField] bool logTransitions = true;

        static readonly List<PassController> ActiveList = new List<PassController>();

        FirefighterShakeMotor _motor;
        float _stateTime, _cooldownUntil, _lastCountedShake = -999f;

        public PassState State { get; private set; } = PassState.Idle;
        public float Progress { get; private set; }
        public bool IsActive => State == PassState.Warning || State == PassState.Alarm;
        public bool InCooldown => Time.time < _cooldownUntil;
        public FirefighterShakeMotor Motor => _motor;
        public static IReadOnlyList<PassController> Active => ActiveList;

        public event Action<PassState, PassState> StateChanged;

        void Awake() => _motor = GetComponent<FirefighterShakeMotor>();
        void OnEnable() { _motor.Shaken += OnShaken; ActiveList.Add(this); }
        void OnDisable() { _motor.Shaken -= OnShaken; ActiveList.Remove(this); }
        void Start() { if (startInAlarm) TriggerAlarm(); }

        void Update()
        {
            _stateTime += Time.deltaTime;
            if (IsActive) TickDecay();
            if (State == PassState.Warning && _stateTime >= warningDuration) SetState(PassState.Alarm);
            if (State == PassState.Reset && _stateTime >= resetDuration) SetState(PassState.Idle);
        }

        public void TriggerWarning() { if (State == PassState.Idle || State == PassState.Reset) SetState(PassState.Warning); }
        public void TriggerAlarm() { if (State != PassState.Alarm) SetState(PassState.Alarm); }

        public void AutoTrigger(bool escalateToAlarm)
        {
            if (InCooldown || IsActive) { if (escalateToAlarm && State == PassState.Warning) TriggerAlarm(); return; }
            if (escalateToAlarm) TriggerAlarm();
            else TriggerWarning();
        }

        public void Stun() => AutoTrigger(true);
        public bool TryShake(ShakeSide side) => _motor.TryShake(side);
        public void ApplyExternalShake(ShakeSide side, float strength) => _motor.ApplyExternalShake(side, strength);
        public void ResetAlarm() { if (IsActive) SetState(PassState.Reset); }

        public void ForceReset()
        {
            Progress = 0f;
            SetState(PassState.Idle);
        }

        void OnShaken(in ShakeEvent e)
        {
            float gain = IsActive ? Gain(e) : 0f;
            if (gain <= 0f) return;
            _lastCountedShake = Time.time;
            Progress = Mathf.Min(1f, Progress + gain);
            if (Progress >= completionThreshold) ResetAlarm();
        }

        float Gain(in ShakeEvent e)
        {
            if (e.External) return buddyShakeContribution * e.Strength;
            if (!e.Alternating) return 0f;
            return (e.Interval <= maxInterval ? 1f : 0.5f) / requiredShakes;
        }

        void TickDecay()
        {
            if (Time.time - _lastCountedShake > maxInterval)
                Progress = Mathf.Max(0f, Progress - progressDecayPerSecond * Time.deltaTime);
        }

        void SetState(PassState next)
        {
            var prev = State;
            if (prev == next) return;
            State = next;
            _stateTime = 0f;
            OnEnter(prev, next);
            if (logTransitions) Debug.Log($"[PASS] {name}: {prev} -> {next}", this);
            StateChanged?.Invoke(prev, next);
        }

        void OnEnter(PassState prev, PassState next)
        {
            bool freshAlarm = (next == PassState.Warning && prev != PassState.Alarm) || (next == PassState.Alarm && prev != PassState.Warning);
            if (freshAlarm || next == PassState.Idle) Progress = 0f;
            if (next == PassState.Reset) _cooldownUntil = Time.time + resetDuration + cooldown;
        }

        void OnValidate()
        {
            maxInterval = Mathf.Max(0.05f, maxInterval);
            warningDuration = Mathf.Max(0f, warningDuration);
        }
    }
}
