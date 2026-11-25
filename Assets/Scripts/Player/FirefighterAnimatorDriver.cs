using UnityEngine;

namespace FlameAndBlame.Player
{
    /// <summary>
    /// Feeds the First Person Controller's horizontal speed into the firefighter Animator ("Speed" float).
    /// </summary>
    public class FirefighterAnimatorDriver : MonoBehaviour
    {
        public Animator animator;
        public CharacterController characterController;
        public float dampTime = 0.1f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");

        void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!characterController) characterController = GetComponentInParent<CharacterController>();
            if (animator) animator.applyRootMotion = false;
        }

        void Update()
        {
            if (!animator || !characterController) return;
            Vector3 v = characterController.velocity;
            v.y = 0f;
            animator.SetFloat(SpeedHash, v.magnitude, dampTime, Time.deltaTime);
        }
    }
}
