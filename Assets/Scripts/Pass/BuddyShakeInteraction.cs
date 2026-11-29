using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class BuddyShakeInteraction : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] float engageRange = 1.6f;
        [SerializeField] float breakDistance = 2.3f;
        [SerializeField, Range(0f, 180f)] float engageAngle = 80f;
        [SerializeField, Range(0f, 1f)] float transfer = 1f;
        [SerializeField] float shove = 1.1f;
        [SerializeField] float recoil = 0.35f;

        CharacterImpulseReceiver _selfImpulse;

        public PassController Target { get; private set; }
        public bool IsEngaged => Target != null;

        void Awake() => TryGetComponent(out _selfImpulse);
        void OnEnable() => motor.Shaken += OnShaken;
        void OnDisable() { motor.Shaken -= OnShaken; Release(); }

        public PassController FindCandidate()
        {
            PassController best = null;
            float bestScore = float.MaxValue;
            foreach (var pass in PassController.Active)
            {
                float score = Score(pass);
                if (score < bestScore) { bestScore = score; best = pass; }
            }
            return best;
        }

        float Score(PassController pass)
        {
            if (pass.gameObject == gameObject) return float.MaxValue;
            Vector3 to = pass.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > engageRange * engageRange || Vector3.Angle(transform.forward, to) > engageAngle) return float.MaxValue;
            return to.sqrMagnitude - (pass.IsActive ? 100f : 0f);
        }

        public bool TryEngage()
        {
            Target = FindCandidate();
            return Target;
        }

        public void Engage(PassController target) => Target = target;
        public void Release() => Target = null;

        void Update()
        {
            if (Target && (!Target.isActiveAndEnabled || TooFar())) Release();
        }

        bool TooFar() => (Target.transform.position - transform.position).sqrMagnitude > breakDistance * breakDistance;

        void OnShaken(in ShakeEvent e)
        {
            if (!Target || e.External) return;
            float strength = e.Strength * transfer;
            Target.ApplyExternalShake(e.Side, strength);
            Vector3 side = transform.right * (float)e.Side;
            if (Target.TryGetComponent(out CharacterImpulseReceiver targetImpulse)) targetImpulse.AddImpulse(side * (shove * strength));
            if (_selfImpulse) _selfImpulse.AddImpulse(-side * (recoil * strength));
        }

        public void Configure(FirefighterShakeMotor m) => motor = m;
    }
}
