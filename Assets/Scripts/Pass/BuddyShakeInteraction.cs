using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Grab a teammate by the shoulders and shake them. While engaged, every own shake is transferred
    /// to the teammate: their body swings (motor), their PASS progress grows and they get a physical shove
    /// through their CharacterImpulseReceiver. Nobody loses control – the teammate can walk away and break the grip.
    /// </summary>
    public class BuddyShakeInteraction : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] float engageRange = 1.6f;
        [Tooltip("Grip breaks above this distance.")]
        [SerializeField] float breakDistance = 2.3f;
        [SerializeField, Range(0f, 180f)] float engageAngle = 80f;
        [Tooltip("Fraction of own shake strength transferred to the teammate.")]
        [SerializeField, Range(0f, 1f)] float transfer = 1f;
        [Tooltip("Sideways shove applied to the teammate per shake (m/s).")]
        [SerializeField] float shove = 1.1f;
        [Tooltip("Reaction shove back to the shaker (m/s).")]
        [SerializeField] float recoil = 0.35f;

        CharacterImpulseReceiver _selfImpulse;

        public PassController Target { get; private set; }
        public bool IsEngaged => Target != null;

        void Awake() => TryGetComponent(out _selfImpulse);
        void OnEnable() => motor.Shaken += OnShaken;
        void OnDisable() { motor.Shaken -= OnShaken; Release(); }

        /// Finds the best teammate in front (prefers one with an active PASS).
        public PassController FindCandidate()
        {
            PassController best = null;
            float bestScore = float.MaxValue;
            var all = PassController.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var pass = all[i];
                if (pass.gameObject == gameObject) continue;
                Vector3 to = pass.transform.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > engageRange * engageRange) continue;
                if (Vector3.Angle(transform.forward, to) > engageAngle) continue;
                float score = to.sqrMagnitude - (pass.IsActive ? 100f : 0f);
                if (score < bestScore) { bestScore = score; best = pass; }
            }
            return best;
        }

        public bool TryEngage()
        {
            var c = FindCandidate();
            if (!c) return false;
            Target = c;
            return true;
        }

        public void Engage(PassController target) => Target = target;
        public void Release() => Target = null;

        void Update()
        {
            if (!Target) return;
            if (!Target.isActiveAndEnabled || (Target.transform.position - transform.position).sqrMagnitude > breakDistance * breakDistance)
                Release();
        }

        void OnShaken(in ShakeEvent e)
        {
            if (!Target || e.External) return; // no chains of external shakes
            float strength = e.Strength * transfer;
            Target.ApplyExternalShake(e.Side, strength);

            Vector3 side = transform.right * (float)e.Side;
            if (Target.TryGetComponent(out CharacterImpulseReceiver targetImpulse)) targetImpulse.AddImpulse(side * (shove * strength));
            if (_selfImpulse) _selfImpulse.AddImpulse(-side * (recoil * strength));
        }

        public void Configure(FirefighterShakeMotor m) => motor = m;
    }
}
