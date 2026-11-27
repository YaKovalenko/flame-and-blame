using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// Training smoke generator: a SmokeEmitter you can switch on/off with G.
    [RequireComponent(typeof(SmokeEmitter))]
    public class SmokeMachine : MonoBehaviour, IInteractable
    {
        SmokeEmitter _emitter;
        void Awake() => _emitter = GetComponent<SmokeEmitter>();
        void OnEnable() => Interactables.Add(this);
        void OnDisable() => Interactables.Remove(this);
        public Vector3 InteractPoint => transform.position;
        public string Prompt => _emitter.emitting ? "stop smoke machine" : "start smoke machine";
        public void Interact(GameObject who) => _emitter.emitting = !_emitter.emitting;
    }
}
