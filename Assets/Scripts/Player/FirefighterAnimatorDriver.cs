using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Player
{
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

        HeldObjectHolder _holder;
        BuddyShakeInteraction _buddy;
        FirefighterShakeMotor _motor;
        PassController _pass;
        bool _hasCarry, _hasShake, _hasAlarm, _wasShaking;
        int _danceLayer = -1;

        bool Alarm => _pass && _pass.IsActive;
        float Shake => _motor ? _motor.Intensity : 0f;

        void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!characterController) characterController = GetComponentInParent<CharacterController>();
            TryGetComponent(out _holder); TryGetComponent(out _buddy); TryGetComponent(out _motor); TryGetComponent(out _pass);
            if (animator) DetectParameters();
        }

        void DetectParameters()
        {
            animator.applyRootMotion = false;
            foreach (var p in animator.parameters)
            {
                _hasCarry |= p.nameHash == CarryHash;
                _hasShake |= p.nameHash == ShakeHash;
                _hasAlarm |= p.nameHash == AlarmHash;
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
            if (_hasShake) animator.SetFloat(ShakeHash, Shake, 0.05f, Time.deltaTime);
            if (_hasAlarm) animator.SetBool(AlarmHash, Alarm);
            if (_danceLayer >= 0) UpdateDance();
        }

        void UpdateDance()
        {
            bool shaking = Shake > 0.5f;
            if (shaking && !_wasShaking) PickDance();
            _wasShaking = shaking;
            float target = Shake > 0.05f || Alarm ? 1f : 0f;
            animator.SetLayerWeight(_danceLayer, Mathf.MoveTowards(animator.GetLayerWeight(_danceLayer), target, Time.deltaTime * 6f));
        }

        void PickDance()
        {
            int n = Mathf.Max(1, animator.GetInteger(DanceCountHash));
            animator.SetInteger(DanceIndexHash, Random.Range(0, n));
        }
    }
}
