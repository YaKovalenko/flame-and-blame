using System.Linq;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    [DefaultExecutionOrder(50)]
    public class FirefighterShakeAnimation : MonoBehaviour
    {
        const float Step = 1f / 120f, Rest = 0.0005f;

        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] Transform characterRoot;

        [Header("Bones (top-down order matters: parents first)")]
        [SerializeField] Transform[] spine = new Transform[0];
        [SerializeField] float[] spineWeights = { 0.3f, 0.35f, 0.35f };
        [SerializeField] Transform head;
        [SerializeField] Transform shoulderLeft, shoulderRight;
        [SerializeField] Transform upperArmLeft, upperArmRight;
        [SerializeField] Transform backpackBone;

        [Header("Shape")]
        [SerializeField] float shakeAngle = 32f;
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

        BonePose _pose;
        LagSpring _head, _arms, _pack;
        float _acc;

        void Awake()
        {
            if (!characterRoot) characterRoot = transform;
            _pose = new BonePose(spine.Concat(new[] { head, shoulderLeft, shoulderRight, upperArmLeft, upperArmRight, backpackBone }).ToArray());
        }

        void LateUpdate()
        {
            float x = motor.Offset * maxIntensity;
            StepSprings(x);
            _pose.Sync();
            if (!AtRest(x)) Apply(x, characterRoot.forward, characterRoot.up);
            _pose.Record();
        }

        void StepSprings(float x)
        {
            for (_acc = Mathf.Min(_acc + Time.deltaTime, 0.1f); _acc >= Step; _acc -= Step)
            {
                _head.Step(x, headLagStiffness, headLagDamping, Step);
                _arms.Step(x, armInertiaStiffness, armInertiaDamping, Step);
                _pack.Step(x, backpackStiffness, backpackDamping, Step);
            }
        }

        bool AtRest(float x) => Mathf.Abs(x) < Rest && Mathf.Abs(_head.X) < Rest && Mathf.Abs(_arms.X) < Rest && Mathf.Abs(_pack.X) < Rest;

        void Apply(float x, Vector3 fwd, Vector3 up)
        {
            ApplySpine(x, fwd, up);
            Rotate(backpackBone, fwd, -(_pack.X - x) * backpackAngle);
            Rotate(shoulderLeft, fwd, -x * shoulderAngle);
            Rotate(shoulderRight, fwd, -x * shoulderAngle);
            float arm = -(_arms.X - x) * armAngle - x * armAngle * 0.35f;
            Rotate(upperArmLeft, fwd, arm);
            Rotate(upperArmRight, fwd, arm);
            Rotate(head, fwd, (x - _head.X) * headAngle * 1.5f - x * headAngle * 0.3f);
        }

        void ApplySpine(float x, Vector3 fwd, Vector3 up)
        {
            for (int i = 0; i < spine.Length; i++)
            {
                float w = i < spineWeights.Length ? spineWeights[i] : 1f / spine.Length;
                Rotate(spine[i], fwd, -x * shakeAngle * w);
                Rotate(spine[i], up, x * twistAngle * w);
            }
        }

        static void Rotate(Transform bone, Vector3 axis, float degrees)
        {
            if (bone) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

        void OnDisable()
        {
            _pose?.Restore();
            _head = _arms = _pack = default;
        }

        public void Configure(FirefighterShakeMotor m, Transform root, Transform[] spineBones, Transform headBone,
            Transform shL, Transform shR, Transform armL, Transform armR, Transform pack)
        {
            motor = m; characterRoot = root; spine = spineBones; head = headBone;
            shoulderLeft = shL; shoulderRight = shR; upperArmLeft = armL; upperArmRight = armR; backpackBone = pack;
        }
    }
}
