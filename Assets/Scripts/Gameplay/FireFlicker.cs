using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    [RequireComponent(typeof(FireSource))]
    public class FireFlicker : MonoBehaviour
    {
        FireSource _fire;
        Light _light;
        float _base, _seed, _nextEmber;

        void Awake()
        {
            _fire = GetComponent<FireSource>();
            _light = GetComponentInChildren<Light>();
            _base = _light ? _light.intensity : 0f;
            _seed = Random.value * 100f;
        }

        void Update()
        {
            float k = _fire.IsBurning ? _fire.health / Mathf.Max(1f, _fire.maxHealth) : 0f;
            if (_light) _light.intensity = _base * k * Mathf.Lerp(0.6f, 1.3f, Mathf.PerlinNoise(_seed, Time.time * 6f));
            if (k > 0.05f && Time.time >= _nextEmber) Ember(k);
        }

        void Ember(float k)
        {
            _nextEmber = Time.time + Mathf.Lerp(0.6f, 0.15f, k);
            FxLibrary.Burst(FxType.Embers, transform.position + Vector3.up * 0.4f, Vector3.up, 1 + Mathf.RoundToInt(k * 2f));
        }
    }
}
