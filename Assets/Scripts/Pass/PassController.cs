using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    public enum PassState { Idle, Warning, Alarm, Reset }

    /// <summary>
    /// PASS device state machine: triggers, shake-based reset progress, cooldown.
    /// Knows nothing about input, animation or audio – it only listens to the shake motor and raises events.
    /// </summary>
    [RequireComponent(typeof(FirefighterShakeMotor))]
    public class PassController : MonoBehaviour
    {
        [Header("Timing")]
        [Tooltip("Seconds in Warning before escalating to Alarm.")]
        [SerializeField] float warningDuration = 3f;
        [Tooltip("Seconds the Reset confirmation lasts before returning to Idle.")]
        [SerializeField] float resetDuration = 0.8f;
        [Tooltip("Automatic triggers are ignored for this long after a reset. Manual triggers ignore it.")]
        [SerializeField] float cooldown = 4f;

        [Header("Shake progress")]
        [Tooltip("Number of valid alternating self-shakes needed to reset from 0.")]
        [SerializeField, Min(1)] int requiredShakes = 10;
        [Tooltip("A gap longer than this breaks the rhythm: the next shake only counts half and decay starts.")]
        [SerializeField] float maxInterval = 0.6f;
        [Tooltip("Progress lost per second while the rhythm is broken.")]
        [SerializeField] float progressDecayPerSecond = 0.15f;
        [Tooltip("Progress added per external (buddy) shake at strength 1.")]
        [SerializeField, Range(0f, 1f)] float buddyShakeContribution = 0.12f;
        [Tooltip("Progress needed to reset the device.")]
        [SerializeField, Range(0.1f, 1f)] float completionThreshold = 1f;

        [Header("Debug")]
        [SerializeField] bool startInAlarm;
        [SerializeField] bool logTransitions = true;

        FirefighterShakeMotor _motor;
        float _stateTime;
        float _cooldownUntil;
        float _lastCountedShake = -999f;

        public PassState State { get; private set; } = PassState.Idle;
        public float Progress { get; private set; }
        public bool IsActive => State == PassState.Warning || State == PassState.Alarm;
        public bool InCooldown => Time.time < _cooldownUntil;
        public FirefighterShakeMotor Motor => _motor;

        /// (previous, current)
        public event Action<PassState, PassState> StateChanged;

        static readonly List<PassController> _active = new List<PassController>();
        /// All enabled PASS devices (lightweight registry for teammate lookups; no physics queries needed).
        public static IReadOnlyList<PassController> Active => _active;

        void Awake() => _motor = GetComponent<FirefighterShakeMotor>();
        void OnEnable() { _motor.Shaken += OnShaken; _active.Add(this); }
        void OnDisable() { _motor.Shaken -= OnShaken; _active.Remove(this); }

        void Start()
        {
            if (startInAlarm) TriggerAlarm();
        }

        void Update()
        {
            _stateTime += Time.deltaTime;
            switch (State)
            {
                case PassState.Warning:
                    TickDecay();
                    if (_stateTime >= warningDuration) SetState(PassState.Alarm);
                    break;
                case PassState.Alarm:
                    TickDecay();
                    break;
                case PassState.Reset:
                    if (_stateTime >= resetDuration) SetState(PassState.Idle);
                    break;
            }
        }

        // ------------------------------------------------------------ public API

        public void TriggerWarning() { if (State == PassState.Idle || State == PassState.Reset) SetState(PassState.Warning); }
        public void TriggerAlarm() { if (State != PassState.Alarm) SetState(PassState.Alarm); }

        /// For automatic sources (impacts, inactivity, stun): respects cooldown.
        public void AutoTrigger(bool escalateToAlarm)
        {
            if (InCooldown || IsActive) { if (escalateToAlarm && State == PassState.Warning) TriggerAlarm(); return; }
            if (escalateToAlarm) TriggerAlarm(); else TriggerWarning();
        }

        /// Knockdown / stun from other gameplay systems.
        public void Stun() => AutoTrigger(true);

        public bool TryShake(ShakeSide side) => _motor.TryShake(side);
        public void ApplyExternalShake(ShakeSide side, float strength) => _motor.ApplyExternalShake(side, strength);

        /// Successful reset (plays confirmation).
        public void ResetAlarm() { if (IsActive) SetState(PassState.Reset); }

        /// Hard reset without feedback (respawn, scene logic, tests).
        public void ForceReset()
        {
            Progress = 0f;
            SetState(PassState.Idle);
        }

        // ------------------------------------------------------------ progress

        void OnShaken(in ShakeEvent e)
        {
            if (!IsActive) return;

            float gain;
            if (e.External)
                gain = buddyShakeContribution * e.Strength;
            else if (!e.Alternating)
                gain = 0f; // same-direction spam never counts
            else
                gain = (e.Interval <= maxInterval ? 1f : 0.5f) / requiredShakes;

            if (gain <= 0f) return;
            _lastCountedShake = Time.time;
            Progress = Mathf.Min(1f, Progress + gain);
            if (Progress >= completionThreshold) ResetAlarm();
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

            if (next == PassState.Warning && prev != PassState.Alarm) Progress = 0f;
            if (next == PassState.Alarm && prev != PassState.Warning) Progress = 0f;
            if (next == PassState.Reset) _cooldownUntil = Time.time + resetDuration + cooldown;
            if (next == PassState.Idle) Progress = 0f;

            if (logTransitions) Debug.Log($"[PASS] {name}: {prev} -> {next}", this);
            StateChanged?.Invoke(prev, next);
        }

        void OnValidate()
        {
            maxInterval = Mathf.Max(0.05f, maxInterval);
            warningDuration = Mathf.Max(0f, warningDuration);
        }
    }
}
