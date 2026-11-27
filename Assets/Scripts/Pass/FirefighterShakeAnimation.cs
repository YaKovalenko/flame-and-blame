using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Additive procedural upper-body shake applied in LateUpdate on top of the Animator pose.
    /// Rotations are applied around the character's own axes (rig-agnostic), each frame from the
    /// animated pose, so nothing accumulates and the body returns to the animated pose when the motor settles.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class FirefighterShakeAnimation : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [Tooltip("Character root whose forward/up define the shake axes.")]
        [SerializeField] Transform characterRoot;

        [Header("Bones (top-down order matters: parents first)")]
        [SerializeField] Transform[] spine = new Transform[0];
        [SerializeField] float[] spineWeights = { 0.3f, 0.35f, 0.35f };
        [SerializeField] Transform head;
        [SerializeField] Transform shoulderLeft, shoulderRight;
        [SerializeField] Transform upperArmLeft, upperArmRight;
        [Tooltip("Upper back bone carrying the SCBA / backpack.")]
        [SerializeField] Transform backpackBone;

        [Header("Shape")]
        [Tooltip("Total side lean of the torso at offset 1 (degrees).")]
        [SerializeField] float shakeAngle = 32f;
        [Tooltip("Torso twist at offset 1 (degrees).")]
        [SerializeField] float twistAngle = 18f;
        [SerializeField] float shoulderAngle = 18f;
        [SerializeField] float headAngle = 18f;
        [SerializeField] float armAngle = 35f;
        [SerializeField] float backpackAngle = 10f;
        [Range(0f, 1f)] [SerializeField] float maxIntensity = 1f;

        [Header("Secondary motion (lagging springs)")]
        [SerializeField] float headLagStiffness = 70f;
        [SerializeField] float headLagDamping = 6f;
        [SerializeField] float armInertiaStiffness = 45f;
        [SerializeField] float armInertiaDamping = 4f;
        [SerializeField] float backpackStiffness = 90f;
        [SerializeField] float backpackDamping = 5f;

        struct Spring
        {
            public float X, V;
            public void Step(float target, float k, float c, float dt)
            {
                V += (k * (target - X) - c * V) * dt;
                X += V * dt;
            }
        }

        // detection of bones the Animator does not write (avoid accumulation)
        Transform[] _all;
        Quaternion[] _lastApplied, _base;

        Spring _head, _arms, _pack;
        float _acc;
        const float Step = 1f / 120f;

        void Awake()
        {
            if (!characterRoot) characterRoot = transform;
            int n = spine.Length + 6;
            _all = new Transform[n];
            for (int i = 0; i < spine.Length; i++) _all[i] = spine[i];
            _all[spine.Length] = head;
            _all[spine.Length + 1] = shoulderLeft;
            _all[spine.Length + 2] = shoulderRight;
            _all[spine.Length + 3] = upperArmLeft;
            _all[spine.Length + 4] = upperArmRight;
            _all[spine.Length + 5] = backpackBone;
            _lastApplied = new Quaternion[n];
            _base = new Quaternion[n];
            for (int i = 0; i < n; i++)
                if (_all[i]) { _base[i] = _all[i].localRotation; _lastApplied[i] = _base[i]; }
        }

        void LateUpdate()
        {
            float x = motor.Offset * maxIntensity;

            _acc = Mathf.Min(_acc + Time.deltaTime, 0.1f);
            while (_acc >= Step)
            {
                _head.Step(x, headLagStiffness, headLagDamping, Step);
                _arms.Step(x, armInertiaStiffness, armInertiaDamping, Step);
                _pack.Step(x, backpackStiffness, backpackDamping, Step);
                _acc -= Step;
            }

            // restore the animated pose for bones the Animator didn't touch this frame
            for (int i = 0; i < _all.Length; i++)
            {
                var b = _all[i];
                if (!b) continue;
                if (b.localRotation == _lastApplied[i]) b.localRotation = _base[i];
                else _base[i] = b.localRotation;
            }

            if (Mathf.Abs(x) < 0.0005f && Mathf.Abs(_head.X) < 0.0005f && Mathf.Abs(_arms.X) < 0.0005f && Mathf.Abs(_pack.X) < 0.0005f)
            {
                Record();
                return;
            }

            Vector3 fwd = characterRoot.forward, up = characterRoot.up;

            // torso: lean (roll around forward) + twist (yaw), distributed down the chain
            for (int i = 0; i < spine.Length; i++)
            {
                if (!spine[i]) continue;
                float w = i < spineWeights.Length ? spineWeights[i] : 1f / spine.Length;
                Rotate(spine[i], fwd, -x * shakeAngle * w);
                Rotate(spine[i], up, x * twistAngle * w);
            }

            // backpack: lags behind the torso and overshoots
            if (backpackBone) Rotate(backpackBone, fwd, -(_pack.X - x) * backpackAngle);

            // shoulders: leading shoulder rises
            if (shoulderLeft) Rotate(shoulderLeft, fwd, -x * shoulderAngle);
            if (shoulderRight) Rotate(shoulderRight, fwd, -x * shoulderAngle);

            // arms: inertia – they lag and fling outward
            float armLag = _arms.X - x;
            if (upperArmLeft) Rotate(upperArmLeft, fwd, -armLag * armAngle - x * armAngle * 0.35f);
            if (upperArmRight) Rotate(upperArmRight, fwd, -armLag * armAngle - x * armAngle * 0.35f);

            // head: follow-through, counter-rotates while the body leads, then catches up
            if (head) Rotate(head, fwd, (x - _head.X) * headAngle * 1.5f - x * headAngle * 0.3f);

            Record();
        }

        static void Rotate(Transform bone, Vector3 axis, float degrees)
        {
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

        void Record()
        {
            for (int i = 0; i < _all.Length; i++)
                if (_all[i]) _lastApplied[i] = _all[i].localRotation;
        }

        void OnDisable()
        {
            if (_all == null) return;
            for (int i = 0; i < _all.Length; i++)
                if (_all[i]) _all[i].localRotation = _base[i];
            _head = _arms = _pack = default;
        }

        /// Editor/builder helper.
        public void Configure(FirefighterShakeMotor m, Transform root, Transform[] spineBones, Transform headBone,
            Transform shL, Transform shR, Transform armL, Transform armR, Transform pack)
        {
            motor = m; characterRoot = root; spine = spineBones; head = headBone;
            shoulderLeft = shL; shoulderRight = shR; upperArmLeft = armL; upperArmRight = armR; backpackBone = pack;
        }
    }
}
