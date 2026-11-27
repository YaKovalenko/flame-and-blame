using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// What an object really is, for the rescue objective. Never shown to the player before it is delivered:
    /// thermal cameras and smoke only show temperature and shape.
    /// </summary>
    public class RescueTarget : MonoBehaviour
    {
        public enum Kind { Civilian, Mannequin, Toy, Object }
        public Kind kind = Kind.Civilian;
        [Tooltip("Name used in the delivery message, e.g. 'MANNEQUIN'.")]
        public string deliveryName = "CIVILIAN";
        public bool Delivered { get; internal set; }
    }
}
