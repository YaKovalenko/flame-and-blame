using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class ScriptedWalk : MonoBehaviour
    {
        static readonly int WalkingId = Animator.StringToHash("Walking");
        static readonly int SpeedId = Animator.StringToHash("Speed");

        public Vector3[] path;
        public float speed = 1.3f, bob = 0.04f;
        public bool groundFeet = true;
        public float floorY = 0f;

        int _next = -1;
        float _phase, _lift, _applied;
        Vector3 _base;
        Animator _anim;

        public bool Walking => _next >= 0;

        void Awake() => _anim = GetComponentInChildren<Animator>();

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
            if (_next >= path.Length) { Stop(); return; }
            Advance();
            _phase += Time.deltaTime * speed * 7f;
            transform.position = _base + Vector3.up * Mathf.Abs(Mathf.Sin(_phase)) * bob;
        }

        void Stop()
        {
            _next = -1;
            transform.position = _base;
            SetWalking(false);
        }

        void Advance()
        {
            Vector3 to = path[_next] - _base;
            to.y = 0f;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step) { _base = path[_next++]; return; }
            _base += to.normalized * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8f);
        }

        void SetWalking(bool on)
        {
            if (!_anim || !_anim.runtimeAnimatorController) return;
            foreach (var p in _anim.parameters)
            {
                if (p.nameHash == WalkingId) _anim.SetBool(WalkingId, on);
                if (p.nameHash == SpeedId) _anim.SetFloat(SpeedId, on ? speed : 0f);
            }
        }

        void LateUpdate()
        {
            if (!groundFeet || !_anim || !_anim.isHuman) return;
            float l = Sole(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot), r = Sole(HumanBodyBones.RightToes, HumanBodyBones.RightFoot);
            if (float.IsNaN(l) || float.IsNaN(r)) return;
            _lift = Mathf.Lerp(_lift, _lift + floorY - Mathf.Min(l, r), 1f - Mathf.Exp(-Time.deltaTime * 12f));
            _anim.transform.position += Vector3.up * (_lift - _applied);
            _applied = _lift;
        }

        float Sole(HumanBodyBones toes, HumanBodyBones foot)
        {
            var t = _anim.GetBoneTransform(toes);
            if (t) return t.position.y - 0.03f;
            var f = _anim.GetBoneTransform(foot);
            return f ? f.position.y - 0.09f : float.NaN;
        }
    }
}
