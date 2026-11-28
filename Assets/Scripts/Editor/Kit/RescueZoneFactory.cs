using FlameAndBlame.Gameplay;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class RescueZoneFactory
    {
        public static RescueZone Create(Transform parent, Vector3 ground, float size)
        {
            SceneKit.Box("RescueZone", ground, new Vector3(size, 0.04f, size), MaterialKit.Mat("M_RescueZone", new Color(0.2f, 0.75f, 0.3f)), parent, collider: false);
            var trig = SceneKit.Point("RescueZoneTrigger", parent, ground + Vector3.up);
            trig.gameObject.AddComponent<BoxCollider>().size = new Vector3(size, 2f, size);
            return trig.gameObject.AddComponent<RescueZone>();
        }
    }
}
