using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Player
{
    /// <summary>
    /// Feeds gameplay state into the firefighter Animator. Parameters are optional – only those present in the
    /// controller are written, so the same driver works with the basic locomotion controller and with a Mixamo one:
    ///   Speed (float)      horizontal speed
    ///   Carrying (bool)    something in the hands / teammate grabbed  → upper-body carry layer
    ///   Shake (float)      0..1 shake intensity                        → silly dance layer weight
    ///   Alarm (bool)       PASS warning/alarm active                   → panic idle
    /// </summary>
    public class FirefighterAnimatorDriver : MonoBehaviour
    {
        public Animator animator;
        public CharacterController characterController;
        public float dampTime = 0.1f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int CarryHash = Animator.StringToHash("Carrying");
        static readonly int ShakeHash = Animator.StringToHash("Shake");
        static readonly int AlarmHash = Animator.StringToHash("Alarm");
        static readonly int DanceIndexHash = Animator.StringToHash("DanceIndex");
        static readonly int DanceCountHash = Animator.StringToHash("DanceCount");
        bool _wasShaking;

        HeldObjectHolder _holder;
        BuddyShakeInteraction _buddy;
        FirefighterShakeMotor _motor;
        PassController _pass;
        bool _hasCarry, _hasShake, _hasAlarm;
        int _danceLayer = -1;

        void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!characterController) characterController = GetComponentInParent<CharacterController>();
            if (animator) animator.applyRootMotion = false;
            TryGetComponent(out _holder); TryGetComponent(out _buddy); TryGetComponent(out _motor); TryGetComponent(out _pass);
            if (!animator) return;
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == CarryHash) _hasCarry = true;
                if (p.nameHash == ShakeHash) _hasShake = true;
                if (p.nameHash == AlarmHash) _hasAlarm = true;
            }
            _danceLayer = animator.GetLayerIndex("Dance");
        }

        void Update()
        {
            if (!animator || !characterController) return;
            Vector3 v = characterController.velocity;
            v.y = 0f;
            animator.SetFloat(SpeedHash, v.magnitude, dampTime, Time.deltaTime);

            if (_hasCarry) animator.SetBool(CarryHash, (_holder && _holder.Held) || (_buddy && _buddy.IsEngaged));
            float shake = _motor ? _motor.Intensity : 0f;
            if (_hasShake) animator.SetFloat(ShakeHash, shake, 0.05f, Time.deltaTime);
            bool shaking = shake > 0.5f;
            if (shaking && !_wasShaking && _danceLayer >= 0)
            {
                int n = Mathf.Max(1, animator.GetInteger(DanceCountHash));
                animator.SetInteger(DanceIndexHash, Random.Range(0, n)); // a new silly dance for every shaking fit
            }
            _wasShaking = shaking;
            if (_hasAlarm) animator.SetBool(AlarmHash, _pass && _pass.IsActive);
            if (_danceLayer >= 0)
                animator.SetLayerWeight(_danceLayer, Mathf.MoveTowards(animator.GetLayerWeight(_danceLayer), shake > 0.05f || (_pass && _pass.IsActive) ? 1f : 0f, Time.deltaTime * 6f));
        }
    }
}
