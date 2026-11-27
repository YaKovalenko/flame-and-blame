using UnityEngine;

namespace FlameAndBlame.Pass
{
    public enum ShakeSide { Left = -1, Right = 1 }

    /// A shake impulse produced by a firefighter's body (self or applied by a teammate).
    public readonly struct ShakeEvent
    {
        public readonly ShakeSide Side;
        /// 0..1 – alternating shakes are 1, same-direction repeats are weaker, buddy shakes scaled by transfer.
        public readonly float Strength;
        /// Seconds since the previous accepted shake.
        public readonly float Interval;
        public readonly bool Alternating;
        public readonly bool External;

        public ShakeEvent(ShakeSide side, float strength, float interval, bool alternating, bool external)
        {
            Side = side; Strength = strength; Interval = interval; Alternating = alternating; External = external;
        }
    }

    /// Data passed to objects reacting to a shake.
    public readonly struct ShakeContext
    {
        public readonly Transform Source;
        /// World-space direction of the swing (character right * side).
        public readonly Vector3 Direction;
        public readonly float Strength;
        public readonly Vector3 Point;
        /// True for objects connected to the shaker (held), false for contacts.
        public readonly bool Attached;

        public ShakeContext(Transform source, Vector3 direction, float strength, Vector3 point, bool attached)
        {
            Source = source; Direction = direction; Strength = strength; Point = point; Attached = attached;
        }
    }

    /// Optional contract for objects that want custom behaviour when shaken.
    /// Plain Rigidbodies don't need it – they get a clamped physical impulse instead.
    public interface IShakeReactive
    {
        void OnShake(in ShakeContext context);
    }

    /// Something in the hands that can be "used" (hose nozzle, extinguisher...).
    public interface IHeldUsable
    {
        void SetUsing(bool usingNow);
    }
}
