using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Moves a character along a fixed path once Begin() is called (cinematics). Kinematic: no physics, no AI.
    /// A small bob makes a sliding pose read as tiptoeing.
    public class ScriptedWalk : MonoBehaviour
    {
        public Vector3[] path;
        public float speed = 1.3f, bob = 0.04f;
        int _next = -1;
        float _phase;
        Vector3 _base;
        Animator _anim;
        static readonly int WalkingId = Animator.StringToHash("Walking");

        void Awake() => _anim = GetComponentInChildren<Animator>();
        static readonly int SpeedId = Animator.StringToHash("Speed");
        /// Drives either a "Walking" bool or the locomotion blend tree's "Speed" float, whichever the controller has.
        void SetWalking(bool on)
        {
            if (!_anim || !_anim.runtimeAnimatorController) return;
            foreach (var p in _anim.parameters)
            {
                if (p.nameHash == WalkingId) _anim.SetBool(WalkingId, on);
                if (p.nameHash == SpeedId) _anim.SetFloat(SpeedId, on ? speed : 0f);
            }
        }

        public bool Walking => _next >= 0;

        [Tooltip("Keeps the planted foot on the floor after animation (bind-pose bounds don't match the walk pose).")]
        public bool groundFeet = true;
        public float floorY = 0f;
        float _lift;

        void LateUpdate()
        {
            if (!groundFeet || !_anim || !_anim.isHuman) return;
            float Sole(HumanBodyBones toes, HumanBodyBones foot)
            {
                var t = _anim.GetBoneTransform(toes);
                if (t) return t.position.y - 0.03f;
                var f = _anim.GetBoneTransform(foot);
                return f ? f.position.y - 0.09f : float.NaN;
            }
            float l = Sole(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot), r = Sole(HumanBodyBones.RightToes, HumanBodyBones.RightFoot);
            if (float.IsNaN(l) || float.IsNaN(r)) return;
            float err = floorY - Mathf.Min(l, r);           // >0: foot below floor, <0: hovering
            _lift = Mathf.Lerp(_lift, _lift + err, 1f - Mathf.Exp(-Time.deltaTime * 12f));
            var m = _anim.transform;
            m.position += Vector3.up * (_lift - _applied);
            _applied = _lift;
        }
        float _applied;

        public void Begin()
        {
            if (path == null || path.Length == 0) return;
            if (TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
            _base = path[0];
            transform.position = _base;
            _next = 1;
            SetWalking(true);
        }

        void Update()
        {
            if (_next < 0) return;
            if (_next >= path.Length) { _next = -1; transform.position = _base; SetWalking(false); return; }
            Vector3 to = path[_next] - _base; to.y = 0f;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step) { _base = path[_next]; _next++; }
            else
            {
                _base += to.normalized * step;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
            }
            _phase += Time.deltaTime * speed * 7f;
            transform.position = _base + Vector3.up * Mathf.Abs(Mathf.Sin(_phase)) * bob;
        }
    }
}
