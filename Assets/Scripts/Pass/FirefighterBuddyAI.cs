using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Minimal AI teammate: when a nearby firefighter's PASS is beeping, walk over, grab them and shake
    /// (through the same BuddyShakeInteraction / motor API the player uses), then walk back.
    /// Its own PASS has to be reset by someone else – it just flails while waiting.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirefighterBuddyAI : MonoBehaviour
    {
        [SerializeField] PassController pass;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] float detectRadius = 9f;
        [SerializeField] float moveSpeed = 2.6f;
        [SerializeField] float stopDistance = 1.15f;
        [Tooltip("Seconds between the AI's alternating shakes.")]
        [SerializeField] float shakeInterval = 0.2f;
        [SerializeField] float gravity = -15f;

        CharacterController _cc;
        Vector3 _home;
        Quaternion _homeRot;
        PassController _helping;
        float _nextScan, _nextShake, _vy;
        ShakeSide _side = ShakeSide.Left;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _home = transform.position;
            _homeRot = transform.rotation;
        }

        void Update()
        {
            Vector3 move = Vector3.zero;

            if (pass.IsActive)
            {
                // waiting for help: drop any task, flail occasionally (weak, same side → no self progress)
                _helping = null;
                buddy.Release();
                if (Time.time >= _nextShake) { _nextShake = Time.time + 0.7f; pass.TryShake(ShakeSide.Right); }
            }
            else
            {
                if (Time.time >= _nextScan) { _nextScan = Time.time + 0.25f; Scan(); }

                if (_helping)
                {
                    Vector3 to = _helping.transform.position - transform.position; to.y = 0f;
                    Face(to);
                    if (to.magnitude > stopDistance) move = to.normalized * moveSpeed;
                    else
                    {
                        if (!buddy.IsEngaged) buddy.Engage(_helping);
                        if (Time.time >= _nextShake)
                        {
                            _nextShake = Time.time + shakeInterval;
                            _side = _side == ShakeSide.Left ? ShakeSide.Right : ShakeSide.Left;
                            pass.TryShake(_side);
                        }
                    }
                }
                else
                {
                    Vector3 to = _home - transform.position; to.y = 0f;
                    if (to.magnitude > 0.3f) { Face(to); move = to.normalized * moveSpeed; }
                    else transform.rotation = Quaternion.Slerp(transform.rotation, _homeRot, Time.deltaTime * 4f);
                }
            }

            _vy = _cc.isGrounded ? -2f : _vy + gravity * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
        }

        void Scan()
        {
            if (_helping && !_helping.IsActive) { _helping = null; buddy.Release(); }
            if (_helping) return;
            var all = PassController.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p != pass && p.IsActive && (p.transform.position - transform.position).sqrMagnitude <= detectRadius * detectRadius)
                { _helping = p; return; }
            }
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
        }

        public void Configure(PassController p, BuddyShakeInteraction b) { pass = p; buddy = b; }
    }
}
