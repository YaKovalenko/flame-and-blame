using UnityEngine;

namespace FlameAndBlame.Gameplay
{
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
            Vector3 move = Walk();
            _vy = _cc.isGrounded ? -2f : _vy + gravity * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
        }

        Vector3 Walk()
        {
            Vector3 to = (_toB ? b : a) - transform.position;
            to.y = 0f;
            if (_wait > 0f) { _wait -= Time.deltaTime; return Vector3.zero; }
            if (to.magnitude < 0.2f) { _toB = !_toB; _wait = pause; return Vector3.zero; }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6f);
            return to.normalized * speed;
        }
    }
}
