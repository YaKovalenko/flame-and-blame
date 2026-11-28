using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    [RequireComponent(typeof(BoxCollider))]
    public class RescueZone : MonoBehaviour
    {
        [SerializeField] string objective = "Find and rescue the civilian from the smoke-filled building.";

        int _wrong;
        string _message;
        float _messageUntil;
        GUIStyle _big;

        public bool Completed { get; private set; }
        public event System.Action<RescueTarget> Delivered;

        void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var t = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<RescueTarget>() : other.GetComponentInParent<RescueTarget>();
            if (!t || t.Delivered) return;
            t.Delivered = true;
            Delivered?.Invoke(t);
            if (t.kind == RescueTarget.Kind.Civilian) RescueCivilian();
            else RescueWrong(t);
            Debug.Log($"[Rescue] delivered {t.name} ({t.kind})", this);
        }

        void RescueCivilian()
        {
            Completed = true;
            FxLibrary.Burst(FxType.Confetti, transform.position, Vector3.up, 120);
            Show("CIVILIAN RESCUED!  Objective complete.", 8f);
        }

        void RescueWrong(RescueTarget t)
        {
            _wrong++;
            FxLibrary.Burst(FxType.Puff, transform.position, Vector3.up, 15);
            Show($"RESCUED: 1 {t.deliveryName}" + (_wrong > 1 ? $"   (wrong rescues: {_wrong})" : "") + "\nThe civilian is still inside.", 5f);
        }

        void Show(string m, float seconds) { _message = m; _messageUntil = Time.time + seconds; }

        void OnGUI()
        {
            if (_message == null || Time.time >= _messageUntil) return;
            _big ??= new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Completed ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(Screen.width * 0.5f - 400, Screen.height * 0.25f, 800, 80), _message, _big);
        }
    }
}
