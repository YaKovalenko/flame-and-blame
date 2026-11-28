using UnityEngine;
using UnityEngine.AI;

namespace FlameAndBlame.Pass
{
    public class BuddyNavigator
    {
        readonly Transform _self;
        readonly float _speed;
        readonly NavMeshPath _path = new NavMeshPath();
        readonly Vector3[] _corners = new Vector3[32];
        int _cornerCount, _corner;
        Vector3 _pathTarget, _progressPos;
        float _nextRepath, _progressTime, _sidestepUntil, _sidestepSign = 1f;

        public BuddyNavigator(Transform self, float speed)
        {
            _self = self;
            _speed = speed;
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        public void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            _self.rotation = Quaternion.Slerp(_self.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
        }

        public Vector3 Steer(Vector3 target, float speed)
        {
            if (Time.time >= _nextRepath || (target - _pathTarget).sqrMagnitude > 1f) Repath(target);
            Vector3 dir = Flat(NextCorner(target) - _self.position);
            Face(dir);
            return dir.sqrMagnitude > 0.0001f ? dir.normalized * speed : Vector3.zero;
        }

        void Repath(Vector3 target)
        {
            _nextRepath = Time.time + 0.5f;
            _pathTarget = target;
            _cornerCount = _corner = 0;
            if (!TryPath(target)) return;
            _cornerCount = _path.GetCornersNonAlloc(_corners);
            _corner = 1;
        }

        bool TryPath(Vector3 target)
        {
            if (!NavMesh.SamplePosition(_self.position, out var a, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(target, out var b, 2.5f, NavMesh.AllAreas)) return false;
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path) && _path.status != NavMeshPathStatus.PathInvalid;
        }

        Vector3 NextCorner(Vector3 fallback)
        {
            for (; _corner < _cornerCount; _corner++)
                if (Flat(_corners[_corner] - _self.position).magnitude > 0.35f) return _corners[_corner];
            return fallback;
        }

        public Vector3 Unstick(Vector3 move)
        {
            if (Time.time < _sidestepUntil) return (_self.right * _sidestepSign + move.normalized * 0.3f).normalized * _speed;
            if (move.sqrMagnitude < 0.01f) { MarkProgress(); return move; }
            if (Time.time - _progressTime > 1.2f) CheckStuck();
            return move;
        }

        void CheckStuck()
        {
            if ((_self.position - _progressPos).sqrMagnitude < 0.25f * 0.25f)
            {
                _sidestepUntil = Time.time + 0.9f;
                _sidestepSign = -_sidestepSign;
            }
            MarkProgress();
        }

        void MarkProgress()
        {
            _progressTime = Time.time;
            _progressPos = _self.position;
        }
    }
}
