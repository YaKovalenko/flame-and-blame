using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Local-player input for environment objects (doors, windows, fans, smoke machine): G toggles the nearest one in front.
    /// Shows a one-line prompt. Other systems (AI, tests) can call IInteractable.Interact directly.
    /// </summary>
    public class EnvironmentInteractor : MonoBehaviour
    {
        [SerializeField] float range = 2f;
        [SerializeField] InputAction interact = new InputAction("EnvInteract", InputActionType.Button);

        IInteractable _current;
        float _nextScan;
        GUIStyle _style;

        void Awake()
        {
            if (interact.bindings.Count == 0) { interact.AddBinding("<Keyboard>/g"); interact.AddBinding("<Gamepad>/buttonNorth"); }
        }

        void OnEnable() { interact.performed += OnInteract; interact.Enable(); }
        void OnDisable() { interact.performed -= OnInteract; interact.Disable(); }

        void Update()
        {
            if (Time.time < _nextScan) return;
            _nextScan = Time.time + 0.1f;
            _current = Interactables.Nearest(transform.position, transform.forward, range);
        }

        void OnInteract(InputAction.CallbackContext _)
        {
            var it = Interactables.Nearest(transform.position, transform.forward, range);
            if (it == null) return;
            it.Interact(gameObject);
            Debug.Log($"[Env] {name}: {it.Prompt}", this);
        }

        void LateUpdate()
        {
            if (_current == null || (_current is Object o && !o)) return;
            FlameAndBlame.Gameplay.HudStyle.OfferPrompt(20, "G", _current.Prompt);
        }
    }
}
