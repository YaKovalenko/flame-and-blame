using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class RespawnBelow : MonoBehaviour
    {
        [SerializeField] float killY = -5f;

        Vector3 _pos;
        Quaternion _rot;
        Rigidbody _rb;
        CharacterController _cc;
        float _nextCheck;

        void Awake()
        {
            _pos = transform.position + Vector3.up * 0.2f;
            _rot = transform.rotation;
            TryGetComponent(out _rb);
            TryGetComponent(out _cc);
        }

        void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.5f;
            if (transform.position.y < killY) Respawn();
        }

        void Respawn()
        {
            if (_cc) _cc.enabled = false;
            if (_rb && !_rb.isKinematic) ResetBody();
            transform.SetPositionAndRotation(_pos, _rot);
            if (_cc) _cc.enabled = true;
        }

        void ResetBody()
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.position = _pos;
            _rb.rotation = _rot;
        }
    }
}
