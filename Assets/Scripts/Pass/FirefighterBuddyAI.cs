using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    [RequireComponent(typeof(CharacterController))]
    public class FirefighterBuddyAI : MonoBehaviour
    {
        enum Task { Idle, HelpTeammate, FetchTool, Firefight, Stuck }

        [SerializeField] PassController pass;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] Grabbable tool;
        [SerializeField] float detectRadius = 12f;
        [SerializeField] float fireSearchRadius = 45f;
        [SerializeField] float standoff = 3.2f;
        [SerializeField] float moveSpeed = 2.8f;
        [SerializeField] float stopDistance = 1.15f;
        [SerializeField] float shakeInterval = 0.2f;
        [SerializeField] float gravity = -15f;

        CharacterController _cc;
        BuddyNavigator _nav;
        SpeechBubble _bubble;
        BuddyFirefight _firefight;
        Vector3 _home;
        Quaternion _homeRot;
        PassController _helping;
        Task _task;
        float _nextScan, _nextShake, _vy;
        ShakeSide _side = ShakeSide.Left;

        public string CurrentTask => _task.ToString();

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _home = transform.position;
            _homeRot = transform.rotation;
            if (!holder) TryGetComponent(out holder);
            _nav = new BuddyNavigator(transform, moveSpeed);
            _bubble = new SpeechBubble(transform);
            _firefight = new BuddyFirefight(transform, _nav, Say, fireSearchRadius, standoff, moveSpeed);
        }

        void Start() => _firefight.CollectFires();

        void Update()
        {
            Vector3 move = pass.IsActive ? Stuck() : Decide();
            move = _nav.Unstick(move);
            _vy = _cc.isGrounded ? -2f : _vy + gravity * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
            _bubble.Update();
        }

        Vector3 Stuck()
        {
            SetSpray(false);
            if (_task != Task.Stuck) Say(Random.value < 0.5f ? "HELP! I'm beeping!" : "Somebody shake me!!");
            _task = Task.Stuck;
            _helping = null;
            buddy.Release();
            if (Time.time >= _nextShake) { _nextShake = Time.time + 0.7f; pass.TryShake(ShakeSide.Right); }
            return Vector3.zero;
        }

        Vector3 Decide()
        {
            if (Time.time >= _nextScan) { _nextScan = Time.time + 0.25f; ScanTeammates(); }
            if (_helping) return HelpTeammate();
            if (tool && !holder.Held && !tool.IsHeld) return FetchTool();
            if (holder.Held && holder.Held == tool) return Firefight();
            return GoHome();
        }

        Vector3 HelpTeammate()
        {
            if (_task != Task.HelpTeammate) { SetSpray(false); Say("Hold still, I'll shake you!"); }
            _task = Task.HelpTeammate;
            Vector3 to = BuddyNavigator.Flat(_helping.transform.position - transform.position);
            _nav.Face(to);
            if (to.magnitude > stopDistance) return _nav.Steer(_helping.transform.position, moveSpeed);
            if (!buddy.IsEngaged) Engage();
            if (Time.time >= _nextShake) ShakeTeammate();
            return Vector3.zero;
        }

        void Engage()
        {
            if (holder.Held) holder.Release();
            buddy.Engage(_helping);
        }

        void ShakeTeammate()
        {
            _nextShake = Time.time + shakeInterval;
            _side = _side == ShakeSide.Left ? ShakeSide.Right : ShakeSide.Left;
            pass.TryShake(_side);
        }

        Vector3 FetchTool()
        {
            if (_task != Task.FetchTool) Say("Grabbing my extinguisher.");
            _task = Task.FetchTool;
            Vector3 to = BuddyNavigator.Flat(tool.Body.worldCenterOfMass - transform.position);
            _nav.Face(to);
            if (to.magnitude > 1.0f) return _nav.Steer(tool.Body.worldCenterOfMass, moveSpeed);
            holder.Grab(tool);
            return Vector3.zero;
        }

        Vector3 Firefight()
        {
            if (!_firefight.HasTarget()) { SetSpray(false); return GoHome(); }
            _task = Task.Firefight;
            var move = _firefight.Tick(out bool spray);
            SetSpray(spray);
            return move;
        }

        Vector3 GoHome()
        {
            _task = Task.Idle;
            SetSpray(false);
            if (BuddyNavigator.Flat(_home - transform.position).magnitude > 0.4f) return _nav.Steer(_home, moveSpeed * 0.8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, _homeRot, Time.deltaTime * 4f);
            return Vector3.zero;
        }

        void ScanTeammates()
        {
            if (_helping && !_helping.IsActive) { _helping = null; buddy.Release(); Say("You're welcome. Back to work!"); }
            if (_helping) return;
            foreach (var p in PassController.Active)
                if (NeedsHelp(p)) { _helping = p; return; }
        }

        bool NeedsHelp(PassController p) => p != pass && p.IsActive && (p.transform.position - transform.position).sqrMagnitude <= detectRadius * detectRadius;

        void SetSpray(bool on) { if (holder && holder.Held) holder.SetUsing(on); }

        void Say(string line)
        {
            Debug.Log($"[AI] {name}: {line}");
            _bubble.Say(line);
        }

        public void Configure(PassController p, BuddyShakeInteraction b) { pass = p; buddy = b; }
        public void SetTool(Grabbable t) => tool = t;
    }
}
