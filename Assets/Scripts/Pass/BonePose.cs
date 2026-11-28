using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class BonePose
    {
        readonly Transform[] _bones;
        readonly Quaternion[] _base, _applied;

        public BonePose(Transform[] bones)
        {
            _bones = bones;
            _base = new Quaternion[bones.Length];
            _applied = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) _base[i] = _applied[i] = bones[i].localRotation;
        }

        public void Sync()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                var b = _bones[i];
                if (!b) continue;
                if (b.localRotation == _applied[i]) b.localRotation = _base[i];
                else _base[i] = b.localRotation;
            }
        }

        public void Record()
        {
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i]) _applied[i] = _bones[i].localRotation;
        }

        public void Restore()
        {
            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i]) _bones[i].localRotation = _base[i];
        }
    }
}
