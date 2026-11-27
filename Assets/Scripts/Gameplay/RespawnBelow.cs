using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Safety net: if the object ends up below killY (fell through geometry), it is put back where it started.
    /// Works for Rigidbodies and CharacterController characters.
    /// </summary>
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
            _pos = transform.position;
            _rot = transform.rotation;
            TryGetComponent(out _rb);
            TryGetComponent(out _cc);
        }

        void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.5f;
            if (transform.position.y >= killY) return;

            if (_cc) _cc.enabled = false;
            if (_rb && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.position = _pos + Vector3.up * 0.2f;
                _rb.rotation = _rot;
            }
            transform.SetPositionAndRotation(_pos + Vector3.up * 0.2f, _rot);
            if (_cc) _cc.enabled = true;
        }
    }
}
