using UnityEngine;

namespace FlameAndBlame.Pass
{
    public enum ShakeSide { Left = -1, Right = 1 }

    public readonly struct ShakeEvent
    {
        public readonly ShakeSide Side;
        public readonly float Strength;
        public readonly float Interval;
        public readonly bool Alternating;
        public readonly bool External;

        public ShakeEvent(ShakeSide side, float strength, float interval, bool alternating, bool external)
        {
            Side = side; Strength = strength; Interval = interval; Alternating = alternating; External = external;
        }
    }

    public readonly struct ShakeContext
    {
        public readonly Transform Source;
        public readonly Vector3 Direction;
        public readonly float Strength;
        public readonly Vector3 Point;
        public readonly bool Attached;

        public ShakeContext(Transform source, Vector3 direction, float strength, Vector3 point, bool attached)
        {
            Source = source; Direction = direction; Strength = strength; Point = point; Attached = attached;
        }
    }

    public interface IShakeReactive
    {
        void OnShake(in ShakeContext context);
    }

    public interface IHeldUsable
    {
        void SetUsing(bool usingNow);
    }
}
