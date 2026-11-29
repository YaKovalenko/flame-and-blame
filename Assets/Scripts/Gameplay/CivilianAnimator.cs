using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class CivilianAnimator : MonoBehaviour
    {
        [SerializeField] Animator animator;
        static readonly int CarriedHash = Animator.StringToHash("Carried");
        Grabbable _grab;

        void Awake()
        {
            TryGetComponent(out _grab);
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator) animator.applyRootMotion = false;
        }

        void Update()
        {
            if (animator && _grab) animator.SetBool(CarriedHash, _grab.IsHeld);
        }
    }
}
