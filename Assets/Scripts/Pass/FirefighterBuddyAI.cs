using FlameAndBlame.Gameplay;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// AI teammate built only from the shared systems the player uses:
    ///  1. a teammate's PASS is beeping nearby → walk over, grab them (BuddyShakeInteraction) and shake (motor);
    ///  2. otherwise fight fires: fetch its tool (Grabbable + HoseNozzle via HeldObjectHolder), walk to a standoff
    ///     point, face the nearest burning FireSource and spray until it is out, then pick the next one;
    ///  3. nothing to do → go back to its post.
    /// Its own PASS can go off (inactivity/impacts) – then it freezes and flails until someone shakes it.
    /// Says short lines in a speech bubble so viewers understand what it's doing.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirefighterBuddyAI : MonoBehaviour
    {
        [SerializeField] PassController pass;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] HeldObjectHolder holder;
        [Tooltip("The tool this firefighter fetches and sprays with (extinguisher / nozzle).")]
        [SerializeField] Grabbable tool;
        [SerializeField] float detectRadius = 12f;
        [SerializeField] float fireSearchRadius = 45f;
        [Tooltip("Distance kept from the fire while spraying (≈ spray range − 1.5 m).")]
        [SerializeField] float standoff = 3.2f;
        [SerializeField] float moveSpeed = 2.8f;
        [SerializeField] float stopDistance = 1.15f;
        [SerializeField] float shakeInterval = 0.2f;
        [SerializeField] float gravity = -15f;

        enum Task { Idle, HelpTeammate, FetchTool, Firefight, Stuck }

        CharacterController _cc;
        Vector3 _home;
        Quaternion _homeRot;
        PassController _helping;
        FireSource _fire;
        FireSource[] _fires;
        Task _task;
        FireSource _progressFire;
        float _fireHp, _fireHpTime;
        float _nextScan, _nextShake, _vy, _nextFireScan;
        ShakeSide _side = ShakeSide.Left;
        // simple unstuck: if we barely moved while trying to, side-step for a moment
        Vector3 _progressPos;
        float _progressTime, _sidestepUntil;
        float _sidestepSign = 1f;
        // speech
        TextMesh _bubble;
        float _bubbleUntil;
        Camera _cam;

        public string CurrentTask => _task.ToString();

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _home = transform.position;
            _homeRot = transform.rotation;
            if (!holder) TryGetComponent(out holder);
            CreateBubble();
        }

        void Start() => _fires = FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        void Update()
        {
            Vector3 move = Vector3.zero;

            if (pass.IsActive)
            {
                SetSpray(false);
                if (_task != Task.Stuck) Say(Random.value < 0.5f ? "HELP! I'm beeping!" : "Somebody shake me!!");
                _task = Task.Stuck;
                _helping = null;
                buddy.Release();
                if (Time.time >= _nextShake) { _nextShake = Time.time + 0.7f; pass.TryShake(ShakeSide.Right); }
            }
            else
            {
                if (Time.time >= _nextScan) { _nextScan = Time.time + 0.25f; ScanTeammates(); }

                if (_helping) move = HelpTeammate();
                else if (tool && !holder.Held && !tool.IsHeld) move = FetchTool();
                else if (holder.Held && holder.Held == tool) move = Firefight();
                else move = GoHome();
            }

            move = Unstick(move);
            Vector3 v = move;
            _vy = _cc.isGrounded ? -2f : _vy + gravity * Time.deltaTime;
            v.y = _vy;
            _cc.Move(v * Time.deltaTime);
            UpdateBubble();
        }

        // ------------------------------------------------------------------ tasks

        Vector3 HelpTeammate()
        {
            if (_task != Task.HelpTeammate) { SetSpray(false); Say("Hold still, I'll shake you!"); }
            _task = Task.HelpTeammate;
            Vector3 to = Flat(_helping.transform.position - transform.position);
            Face(to);
            if (to.magnitude > stopDistance) return Steer(_helping.transform.position, moveSpeed);
            if (!buddy.IsEngaged)
            {
                if (holder.Held) holder.Release(); // free hands to grab the teammate
                buddy.Engage(_helping);
            }
            if (Time.time >= _nextShake)
            {
                _nextShake = Time.time + shakeInterval;
                _side = _side == ShakeSide.Left ? ShakeSide.Right : ShakeSide.Left;
                pass.TryShake(_side);
            }
            return Vector3.zero;
        }

        Vector3 FetchTool()
        {
            if (_task != Task.FetchTool) Say("Grabbing my extinguisher.");
            _task = Task.FetchTool;
            Vector3 to = Flat(tool.Body.worldCenterOfMass - transform.position);
            Face(to);
            if (to.magnitude > 1.0f) return Steer(tool.Body.worldCenterOfMass, moveSpeed);
            holder.Grab(tool);
            return Vector3.zero;
        }

        Vector3 Firefight()
        {
            if (Time.time >= _nextFireScan || !_fire || !_fire.IsBurning)
            {
                _nextFireScan = Time.time + 1f;
                var next = NearestFire();
                if (next != _fire)
                {
                    if (_fire && !_fire.IsBurning) Say(Random.value < 0.5f ? "Out! Next one!" : "Ha! Take that, fire!");
                    else if (next) Say("Fire! I've got this one!");
                    _fire = next;
                }
            }
            if (!_fire) { SetSpray(false); return GoHome(); }
            _task = Task.Firefight;

            Vector3 firePos = _fire.transform.position;
            if (_fire != _progressFire || _needSpot)
            {
                if (_blockedTries >= 4 && _fire == _progressFire)
                {
                    // unreachable for now: give up on this one for a while, the next scan picks another fire
                    _skipFire = _fire; _skipUntil = Time.time + 30f; _blockedTries = 0;
                    Say("Can't reach that one. Next!");
                    _fire = null; _nextFireScan = 0f;
                    return Vector3.zero;
                }
                if (_fire != _progressFire) _blockedTries = 0;
                _progressFire = _fire; _needSpot = false;
                _fireHp = _fire.health; _fireHpTime = Time.time;
                _hasSpot = FindSprayingSpot(firePos, out _spot);
            }
            Vector3 stand = _hasSpot ? _spot : firePos + Flat(transform.position - firePos).normalized * standoff;
            Vector3 to = Flat(stand - transform.position);
            Vector3 look = Flat(firePos - transform.position);
            if (to.magnitude > 0.5f)
            {
                SetSpray(false);
                if (Time.time - _fireHpTime > 8f) { _needSpot = true; _blockedTries++; } // couldn't get there – pick another spot
                return Steer(stand, moveSpeed);
            }
            Face(look);
            bool spraying = Vector3.Angle(transform.forward, look) < 20f;
            SetSpray(spraying);
            if (_fire.health < _fireHp - 1f) { _fireHp = _fire.health; _fireHpTime = Time.time; }
            else if (spraying && Time.time - _fireHpTime > 2.5f)
            {
                _needSpot = true; _blockedTries++;
                Say(Random.value < 0.5f ? "Something's in the way…" : "Hmm, wrong angle.");
            }
            return Vector3.zero;
        }

        bool _hasSpot, _needSpot;
        Vector3 _spot;
        int _blockedTries;
        FireSource _skipFire;
        float _skipUntil;

        /// A walkable spot 1.6–3 m from the fire with a clear line of sight to it, closest to us. Spots already
        /// tried are skipped by rotating the start angle with every failed attempt.
        bool FindSprayingSpot(Vector3 fire, out Vector3 spot)
        {
            spot = default;
            float best = float.MaxValue;
            Vector3 target = fire + Vector3.up * 1.0f;
            for (int ring = 0; ring < 2; ring++)
            {
                float r = ring == 0 ? Mathf.Min(standoff, 2.6f) : 1.6f;
                for (int i = 0; i < 12; i++)
                {
                    float a = (i * 30f + _blockedTries * 47f) * Mathf.Deg2Rad;
                    Vector3 c = fire + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(c, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    Vector3 eye = hit.position + Vector3.up * 1.1f;
                    if (Physics.Linecast(eye, target, out RaycastHit block, ~0, QueryTriggerInteraction.Ignore)
                        && !block.transform.IsChildOf(_fire.transform) && block.distance < Vector3.Distance(eye, target) - 0.6f) continue;
                    float d = Flat(hit.position - transform.position).magnitude + (_blockedTries > 0 ? Random.value : 0f);
                    if (d < best) { best = d; spot = hit.position; }
                }
                if (best < float.MaxValue) return true;
            }
            return false;
        }

        Vector3 GoHome()
        {
            _task = Task.Idle;
            SetSpray(false);
            Vector3 to = Flat(_home - transform.position);
            if (to.magnitude > 0.4f) return Steer(_home, moveSpeed * 0.8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, _homeRot, Time.deltaTime * 4f);
            return Vector3.zero;
        }

        // ------------------------------------------------------------------ navigation (baked NavMesh, straight line fallback)

        UnityEngine.AI.NavMeshPath _navPath;
        readonly Vector3[] _corners = new Vector3[32];
        int _cornerCount, _corner;
        Vector3 _pathTarget;
        float _nextRepath;

        Vector3 Steer(Vector3 target, float speed)
        {
            if (_navPath == null) _navPath = new UnityEngine.AI.NavMeshPath();
            if (Time.time >= _nextRepath || (target - _pathTarget).sqrMagnitude > 1f)
            {
                _nextRepath = Time.time + 0.5f;
                _pathTarget = target;
                _cornerCount = 0; _corner = 0;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var a, 1.5f, UnityEngine.AI.NavMesh.AllAreas) &&
                    UnityEngine.AI.NavMesh.SamplePosition(target, out var b, 2.5f, UnityEngine.AI.NavMesh.AllAreas) &&
                    UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, _navPath) &&
                    _navPath.status != UnityEngine.AI.NavMeshPathStatus.PathInvalid)
                {
                    _cornerCount = _navPath.GetCornersNonAlloc(_corners);
                    _corner = 1;
                }
            }
            Vector3 next = target;
            while (_corner < _cornerCount)
            {
                if (Flat(_corners[_corner] - transform.position).magnitude > 0.35f) { next = _corners[_corner]; break; }
                _corner++;
            }
            Vector3 dir = Flat(next - transform.position);
            Face(dir);
            return dir.sqrMagnitude > 0.0001f ? dir.normalized * speed : Vector3.zero;
        }

        // ------------------------------------------------------------------ helpers

        void ScanTeammates()
        {
            if (_helping && !_helping.IsActive) { _helping = null; buddy.Release(); Say("You're welcome. Back to work!"); }
            if (_helping) return;
            var all = PassController.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p != pass && p.IsActive && (p.transform.position - transform.position).sqrMagnitude <= detectRadius * detectRadius)
                { _helping = p; return; }
            }
        }

        FireSource NearestFire()
        {
            if (_fires == null) return null;
            FireSource best = null;
            float bestD = fireSearchRadius * fireSearchRadius;
            for (int i = 0; i < _fires.Length; i++)
            {
                var f = _fires[i];
                if (!f || !f.IsBurning || !f.gameObject.activeInHierarchy) continue;
                if (f == _skipFire && Time.time < _skipUntil) continue;
                float d = (f.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        Vector3 Unstick(Vector3 move)
        {
            if (Time.time < _sidestepUntil)
                return (transform.right * _sidestepSign + move.normalized * 0.3f).normalized * moveSpeed;
            if (move.sqrMagnitude < 0.01f) { _progressTime = Time.time; _progressPos = transform.position; return move; }
            if (Time.time - _progressTime > 1.2f)
            {
                if ((transform.position - _progressPos).sqrMagnitude < 0.25f * 0.25f)
                {
                    _sidestepUntil = Time.time + 0.9f;
                    _sidestepSign = -_sidestepSign;
                }
                _progressTime = Time.time;
                _progressPos = transform.position;
            }
            return move;
        }

        void SetSpray(bool on)
        {
            if (holder && holder.Held) holder.SetUsing(on);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
        }

        // ------------------------------------------------------------------ speech bubble

        void CreateBubble()
        {
            var go = new GameObject("SpeechBubble");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 2.15f;
            _bubble = go.AddComponent<TextMesh>();
            _bubble.fontSize = 64; _bubble.characterSize = 0.025f;
            _bubble.anchor = TextAnchor.LowerCenter; _bubble.alignment = TextAlignment.Center;
            _bubble.color = Color.white;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _bubble.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.AddComponent<Thermal.ThermalIgnore>();
            go.SetActive(false);
        }

        void Say(string line)
        {
            Debug.Log($"[AI] {name}: {line} (fire={(_fire ? _fire.transform.position.ToString() : "-")} hp={(_fire ? _fire.health : 0):0})");
            SayBubble(line);
        }

        void SayBubble(string line)
        {
            _bubble.text = line;
            _bubbleUntil = Time.time + 2.5f;
            _bubble.gameObject.SetActive(true);
        }

        void UpdateBubble()
        {
            if (!_bubble.gameObject.activeSelf) return;
            if (Time.time > _bubbleUntil) { _bubble.gameObject.SetActive(false); return; }
            if (!_cam) _cam = Camera.main;
            if (_cam) _bubble.transform.rotation = Quaternion.LookRotation(_bubble.transform.position - _cam.transform.position);
        }

        public void Configure(PassController p, BuddyShakeInteraction b) { pass = p; buddy = b; }
        public void SetTool(Grabbable t) => tool = t;
    }
}
