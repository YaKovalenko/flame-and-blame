using System;
using FlameAndBlame.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FlameAndBlame.Pass
{
    public class BuddyFirefight
    {
        readonly Transform _self;
        readonly BuddyNavigator _nav;
        readonly Action<string> _say;
        readonly float _searchRadius, _standoff, _speed;

        FireSource[] _fires;
        FireSource _fire, _progressFire, _skipFire;
        float _nextFireScan, _fireHp, _fireHpTime, _skipUntil;
        bool _hasSpot, _needSpot;
        Vector3 _spot;
        int _blockedTries;

        public BuddyFirefight(Transform self, BuddyNavigator nav, Action<string> say, float searchRadius, float standoff, float speed)
        {
            _self = self; _nav = nav; _say = say;
            _searchRadius = searchRadius; _standoff = standoff; _speed = speed;
        }

        public void CollectFires() => _fires = UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        public bool HasTarget()
        {
            if (Time.time >= _nextFireScan || !_fire || !_fire.IsBurning) Retarget();
            return _fire;
        }

        void Retarget()
        {
            _nextFireScan = Time.time + 1f;
            var next = Nearest();
            if (next == _fire) return;
            if (_fire && !_fire.IsBurning) _say(Random.value < 0.5f ? "Out! Next one!" : "Ha! Take that, fire!");
            else if (next) _say("Fire! I've got this one!");
            _fire = next;
        }

        FireSource Nearest()
        {
            FireSource best = null;
            float bestD = _searchRadius * _searchRadius;
            foreach (var f in _fires ?? new FireSource[0])
            {
                float d = Eligible(f) ? (f.transform.position - _self.position).sqrMagnitude : float.MaxValue;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        bool Eligible(FireSource f) => f && f.IsBurning && f.gameObject.activeInHierarchy && !(f == _skipFire && Time.time < _skipUntil);

        public Vector3 Tick(out bool spray)
        {
            spray = false;
            Vector3 firePos = _fire.transform.position;
            if ((_fire != _progressFire || _needSpot) && !PlanApproach(firePos)) return Vector3.zero;
            Vector3 stand = _hasSpot ? _spot : firePos + BuddyNavigator.Flat(_self.position - firePos).normalized * _standoff;
            if (BuddyNavigator.Flat(stand - _self.position).magnitude > 0.5f) return Approach(stand);
            spray = Aim(BuddyNavigator.Flat(firePos - _self.position));
            TrackProgress(spray);
            return Vector3.zero;
        }

        bool PlanApproach(Vector3 firePos)
        {
            if (_blockedTries >= 4 && _fire == _progressFire) { GiveUp(); return false; }
            if (_fire != _progressFire) _blockedTries = 0;
            _progressFire = _fire;
            _needSpot = false;
            _fireHp = _fire.health;
            _fireHpTime = Time.time;
            _hasSpot = SprayPositionFinder.Find(firePos, _fire.transform, _self.position, _standoff, _blockedTries, out _spot);
            return true;
        }

        void GiveUp()
        {
            _skipFire = _fire;
            _skipUntil = Time.time + 30f;
            _blockedTries = 0;
            _say("Can't reach that one. Next!");
            _fire = null;
            _nextFireScan = 0f;
        }

        Vector3 Approach(Vector3 stand)
        {
            if (Time.time - _fireHpTime > 8f) Blocked();
            return _nav.Steer(stand, _speed);
        }

        bool Aim(Vector3 look)
        {
            _nav.Face(look);
            return Vector3.Angle(_self.forward, look) < 20f;
        }

        void TrackProgress(bool spraying)
        {
            if (_fire.health < _fireHp - 1f) { _fireHp = _fire.health; _fireHpTime = Time.time; return; }
            if (!spraying || Time.time - _fireHpTime <= 2.5f) return;
            Blocked();
            _say(Random.value < 0.5f ? "Something's in the way…" : "Hmm, wrong angle.");
        }

        void Blocked()
        {
            _needSpot = true;
            _blockedTries++;
        }
    }
}
