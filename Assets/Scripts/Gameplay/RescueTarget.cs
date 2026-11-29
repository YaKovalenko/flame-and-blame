using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class RescueTarget : MonoBehaviour
    {
        public enum Kind { Civilian, Mannequin, Toy, Object }
        public Kind kind = Kind.Civilian;
        [Tooltip("Name used in the delivery message, e.g. 'MANNEQUIN'.")]
        public string deliveryName = "CIVILIAN";
        public bool Delivered { get; internal set; }
    }
}
