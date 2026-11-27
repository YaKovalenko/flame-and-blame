using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Splashes where the water/foam stream lands (one ray per few frames, pooled particles).
    [RequireComponent(typeof(HoseNozzle))]
    public class SprayFX : MonoBehaviour
    {
        [SerializeField] Transform muzzle;
        [SerializeField] float range = 9f;
        HoseNozzle _nozzle;
        float _next;

        void Awake() => _nozzle = GetComponent<HoseNozzle>();

        void Update()
        {
            if (!_nozzle.IsSpraying || !muzzle || Time.time < _next) return;
            _next = Time.time + 0.06f;
            if (Physics.Raycast(muzzle.position, muzzle.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
                Fx.Burst(FxType.Splash, hit.point + hit.normal * 0.05f, Vector3.Reflect(muzzle.forward, hit.normal) + hit.normal, 6);
        }

        public void Configure(Transform m, float r) { muzzle = m; range = r; }
    }

}
