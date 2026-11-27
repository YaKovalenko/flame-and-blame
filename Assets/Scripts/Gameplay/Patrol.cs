using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Walks a CharacterController back and forth between two points (with a short pause) – a warm moving target
    /// for reflection tests. No gameplay logic, no fake thermal effects: its ThermalBody is just carried along.
    [RequireComponent(typeof(CharacterController))]
    public class Patrol : MonoBehaviour
    {
        public Vector3 a, b;
        public float speed = 1.4f, pause = 1.5f, gravity = -15f;
        CharacterController _cc;
        bool _toB = true;
        float _wait, _vy;

        void Awake() => _cc = GetComponent<CharacterController>();

        void Update()
        {
            Vector3 target = _toB ? b : a;
            Vector3 to = target - transform.position; to.y = 0f;
            Vector3 move = Vector3.zero;
            if (_wait > 0f) _wait -= Time.deltaTime;
            else if (to.magnitude < 0.2f) { _toB = !_toB; _wait = pause; }
            else
            {
                move = to.normalized * speed;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6f);
            }
            _vy = _cc.isGrounded ? -2f : _vy + gravity * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
        }
    }
}
