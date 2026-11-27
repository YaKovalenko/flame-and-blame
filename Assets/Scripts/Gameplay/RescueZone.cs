using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Shared objective contract: "bring the real civilian here". Anything with a RescueTarget that enters is
    /// checked by its kind – only Kind.Civilian completes the objective. Wrong deliveries are acknowledged once each
    /// (no repeated reward), which is where "RESCUED: 1 MANNEQUIN" comes from.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RescueZone : MonoBehaviour
    {
        [SerializeField] string objective = "Find and rescue the civilian from the smoke-filled building.";

        int _wrong;
        string _message;
        float _messageUntil;
        GUIStyle _big, _small;

        public bool Completed { get; private set; }
        public event System.Action<RescueTarget> Delivered;

        void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var t = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<RescueTarget>() : other.GetComponentInParent<RescueTarget>();
            if (!t || t.Delivered) return;
            t.Delivered = true;
            Delivered?.Invoke(t);

            Fx.Burst(t.kind == RescueTarget.Kind.Civilian ? FxType.Confetti : FxType.Puff, transform.position, Vector3.up, t.kind == RescueTarget.Kind.Civilian ? 120 : 15);
            if (t.kind == RescueTarget.Kind.Civilian)
            {
                Completed = true;
                Show("CIVILIAN RESCUED!  Objective complete.", 8f);
            }
            else
            {
                _wrong++;
                Show($"RESCUED: 1 {t.deliveryName}" + (_wrong > 1 ? $"   (wrong rescues: {_wrong})" : "") + "\nThe civilian is still inside.", 5f);
            }
            Debug.Log($"[Rescue] delivered {t.name} ({t.kind})", this);
        }

        void Show(string m, float seconds) { _message = m; _messageUntil = Time.time + seconds; }

        void OnGUI()
        {
            if (_big == null)
            {
                _big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            }
            if (_message != null && Time.time < _messageUntil)
            {
                _big.normal.textColor = Completed ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.85f, 0.3f);
                GUI.Label(new Rect(Screen.width * 0.5f - 400, Screen.height * 0.25f, 800, 80), _message, _big);
            }
        }
    }
}
