using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Translates local input into firefighter commands. No PASS logic lives here.
    /// Actions are serialized InputActions, so bindings can be edited in the Inspector;
    /// defaults are added only when an action has no bindings.
    /// Interact (F): release grip/held item, else grab a teammate with an active PASS, else grab a nearby item,
    /// else grab any teammate in front.
    /// </summary>
    public class PassInputAdapter : MonoBehaviour
    {
        [SerializeField] PassController pass;
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] BuddyShakeInteraction buddy;

        [SerializeField] InputAction shakeLeft = new InputAction("ShakeLeft", InputActionType.Button);
        [SerializeField] InputAction shakeRight = new InputAction("ShakeRight", InputActionType.Button);
        [SerializeField] InputAction triggerPass = new InputAction("TriggerPass", InputActionType.Button);
        [SerializeField] InputAction interact = new InputAction("Interact", InputActionType.Button);
        [SerializeField] InputAction use = new InputAction("UseHeld", InputActionType.Button);

        void Awake()
        {
            Default(shakeLeft, "<Keyboard>/q", "<Gamepad>/leftShoulder");
            Default(shakeRight, "<Keyboard>/e", "<Gamepad>/rightShoulder");
            Default(triggerPass, "<Keyboard>/t", "<Gamepad>/select");
            Default(interact, "<Keyboard>/f", "<Gamepad>/buttonWest");
            Default(use, "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        }

        static void Default(InputAction a, string kb, string pad)
        {
            if (a.bindings.Count > 0) return;
            a.AddBinding(kb);
            a.AddBinding(pad);
        }

        void OnEnable()
        {
            shakeLeft.performed += OnLeft;
            shakeRight.performed += OnRight;
            triggerPass.performed += OnTrigger;
            interact.performed += OnInteract;
            use.started += OnUseStart;
            use.canceled += OnUseStop;
            shakeLeft.Enable(); shakeRight.Enable(); triggerPass.Enable(); interact.Enable(); use.Enable();
        }

        void OnDisable()
        {
            shakeLeft.performed -= OnLeft;
            shakeRight.performed -= OnRight;
            triggerPass.performed -= OnTrigger;
            interact.performed -= OnInteract;
            use.started -= OnUseStart;
            use.canceled -= OnUseStop;
            shakeLeft.Disable(); shakeRight.Disable(); triggerPass.Disable(); interact.Disable(); use.Disable();
        }

        void OnLeft(InputAction.CallbackContext _) => pass.TryShake(ShakeSide.Left);
        void OnRight(InputAction.CallbackContext _) => pass.TryShake(ShakeSide.Right);
        void OnTrigger(InputAction.CallbackContext _) { if (pass.IsActive) pass.ForceReset(); else pass.TriggerAlarm(); }
        void OnUseStart(InputAction.CallbackContext _) => holder.SetUsing(true);
        void OnUseStop(InputAction.CallbackContext _) => holder.SetUsing(false);

        void OnInteract(InputAction.CallbackContext _) => Debug.Log($"[Interact] {name}: {Interact()}", this);

        string Interact()
        {
            if (buddy.IsEngaged) { buddy.Release(); return "released teammate"; }
            if (holder.Held) { var h = holder.Held.name; holder.Release(); return "dropped " + h; }
            var mate = buddy.FindCandidate();
            if (mate && mate.IsActive) { buddy.Engage(mate); return "grabbed teammate " + mate.name; }
            if (holder.TryGrabNearest()) return "picked up " + holder.Held.name;
            if (mate) { buddy.Engage(mate); return "grabbed teammate " + mate.name; }
            return "nothing in reach";
        }

        public void Configure(PassController p, HeldObjectHolder h, BuddyShakeInteraction b) { pass = p; holder = h; buddy = b; }
    }
}
