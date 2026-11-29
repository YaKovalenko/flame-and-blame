using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class PassHitRelay : MonoBehaviour
    {
        PassTriggerSensor _sensor;
        public void Init(PassTriggerSensor s) => _sensor = s;
        void OnTriggerEnter(Collider other) { if (_sensor) _sensor.OnBodyEntered(other); }
    }
}
