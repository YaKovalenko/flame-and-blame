using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class TrailerCameraRig
    {
        readonly Camera _cam;
        Vector3 _fromPos, _fromLook, _curLook;
        float _fromFov;

        public TrailerCameraRig(Camera cam) => _cam = cam;

        public void Remember()
        {
            _fromPos = _cam.transform.position;
            _fromLook = _curLook;
            _fromFov = _cam.fieldOfView;
        }

        public void SnapTo(TrailerShot s)
        {
            _fromPos = s.pos;
            _fromLook = s.look;
            _fromFov = s.fov;
        }

        public void Move(TrailerShot s, float t)
        {
            float u = Ease(t, s.dur);
            Vector3 pos = Vector3.Lerp(_fromPos, s.pos, u);
            _curLook = Vector3.Lerp(_fromLook, s.follow ? s.follow.position + Vector3.up * 1.1f : s.look, u);
            _cam.transform.position = pos + _cam.transform.TransformDirection(HandShake());
            _cam.transform.rotation = Quaternion.LookRotation(_curLook - pos + Vector3.up * (Mathf.PerlinNoise(Time.time * 0.4f, 7f) - 0.5f) * 0.04f);
            _cam.fieldOfView = Mathf.Lerp(_fromFov, s.fov, u);
        }

        public void Carry(Transform body)
        {
            var yaw = Quaternion.Euler(0f, _cam.transform.eulerAngles.y, 0f);
            body.SetPositionAndRotation(_cam.transform.position - Vector3.up * 1.62f - yaw * Vector3.forward * 0.25f, yaw);
        }

        static float Ease(float t, float dur)
        {
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, Mathf.Min(dur * 0.5f, 1.2f)));
            return u * u * (3f - 2f * u);
        }

        static Vector3 HandShake()
        {
            float t = Time.time;
            return new Vector3(Mathf.PerlinNoise(t * 0.6f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t * 0.5f) - 0.5f, 0f) * 0.05f;
        }
    }
}
