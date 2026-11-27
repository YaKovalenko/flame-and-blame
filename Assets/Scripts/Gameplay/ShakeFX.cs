using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Comic feedback for every shake: dust kicked up at the feet, speed lines off the shoulders, harder shakes = more.
    [RequireComponent(typeof(FirefighterShakeMotor))]
    public class ShakeFX : MonoBehaviour
    {
        FirefighterShakeMotor _motor;
        void Awake() => _motor = GetComponent<FirefighterShakeMotor>();
        void OnEnable() => _motor.Shaken += OnShaken;
        void OnDisable() => _motor.Shaken -= OnShaken;

        void OnShaken(in ShakeEvent e)
        {
            Vector3 side = transform.right * (float)e.Side;
            int n = Mathf.RoundToInt(3 + 6 * e.Strength);
            Fx.Burst(FxType.Dust, transform.position + side * 0.2f, Vector3.zero, n);
            Fx.Burst(FxType.Sparks, transform.position + Vector3.up * 1.35f + side * 0.35f, side + Vector3.up * 0.3f, Mathf.RoundToInt(2 + 4 * e.Strength));
        }
    }

}
