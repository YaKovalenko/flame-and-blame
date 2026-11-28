using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class HoseFactory
    {
        const string Equipment = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Equipment/";

        public static void CreateHose(Transform parent, Vector3 originPos, Vector3 nozzlePos)
        {
            var outlet = CreateReel(parent, originPos);
            var nozzle = new GameObject("HoseNozzle");
            nozzle.transform.position = nozzlePos;
            NozzleVisual(nozzle.transform);
            NozzleBody(nozzle);
            var muzzle = Child(nozzle.transform, "Muzzle", new Vector3(0, 0, 0.3f));
            var ps = CreateSpray(muzzle, "M_Water", new Color(0.6f, 0.8f, 1f, 0.7f), 13f);
            nozzle.AddComponent<HoseNozzle>().Configure(muzzle, outlet, ps, CreateLine(parent));
            nozzle.transform.SetParent(parent, true);
        }

        static Transform CreateReel(Transform parent, Vector3 pos)
        {
            var reel = SceneKit.Place(Equipment + "CoiledFireHoseYellow.prefab", pos, 0, parent);
            SceneKit.FitSize(reel, 0.8f);
            SceneKit.StripColliders(reel);
            reel.AddComponent<BoxCollider>();
            var outlet = Child(reel.transform, "HoseOutlet", Vector3.zero);
            outlet.position = reel.transform.position + Vector3.up * 0.3f;
            return outlet;
        }

        static Transform Child(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static void NozzleVisual(Transform nozzle)
        {
            var visual = SceneKit.Place(Equipment + "Nozzle.prefab", nozzle.position, 0, nozzle);
            SceneKit.StripColliders(visual);
            SceneKit.FitSize(visual, 0.55f);
            var vb = SceneKit.GetBounds(visual);
            if (vb.size.x > vb.size.z && vb.size.x > vb.size.y) visual.transform.Rotate(0, -90, 0, Space.World);
            else if (vb.size.y > vb.size.z) visual.transform.Rotate(90, 0, 0, Space.World);
            visual.transform.position += nozzle.position - SceneKit.GetBounds(visual).center;
        }

        static void NozzleBody(GameObject nozzle)
        {
            var col = nozzle.AddComponent<CapsuleCollider>();
            col.direction = 2; col.height = 0.55f; col.radius = 0.06f;
            var rb = nozzle.AddComponent<Rigidbody>();
            rb.mass = 2.5f; rb.linearDamping = 0.5f; rb.angularDamping = 2f;
            nozzle.AddComponent<RespawnBelow>();
            var g = nozzle.AddComponent<Grabbable>();
            g.gripPoint = new Vector3(0, 0, -0.12f);
            g.followSpring = 1200f; g.followDamper = 60f; g.rotationSpring = 220f; g.rotationDamper = 10f;
            g.breakForce = 2500f; g.shakeImpulse = 2.2f;
        }

        static LineRenderer CreateLine(Transform parent)
        {
            var go = new GameObject("HoseLine");
            go.transform.SetParent(parent);
            var line = go.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.08f;
            line.sharedMaterial = MaterialKit.Mat("M_Hose", new Color(0.95f, 0.75f, 0.1f));
            line.numCapVertices = 2;
            line.useWorldSpace = true;
            return line;
        }

        public static void AddExtinguisherSpray(GameObject go)
        {
            var b = SceneKit.GetBounds(go);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.position = new Vector3(b.center.x, b.max.y - 0.05f, b.center.z) + go.transform.forward * (b.extents.z + 0.05f);
            muzzle.rotation = Quaternion.LookRotation(go.transform.forward, Vector3.up);
            var ps = CreateSpray(muzzle, "M_Foam", new Color(0.95f, 0.95f, 0.95f, 0.85f), 8f);
            go.AddComponent<HoseNozzle>().Configure(muzzle, null, ps, null, sprayRange: 5.5f, extinguishPerSecond: 40f, push: 25f, recoilNozzle: 10f, recoilHolder: 0.2f);
        }

        static ParticleSystem CreateSpray(Transform muzzle, string matName, Color color, float speed)
        {
            var go = new GameObject("WaterSpray");
            go.transform.SetParent(muzzle, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SprayMain(ps, color, speed);
            SprayShape(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MaterialKit.Particle(matName, color);
            return ps;
        }

        static void SprayMain(ParticleSystem ps, Color color, float speed)
        {
            var main = ps.main;
            main.playOnAwake = false; main.loop = true;
            main.startLifetime = 0.8f; main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = color; main.gravityModifier = 0.7f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;
        }

        static void SprayShape(ParticleSystem ps)
        {
            var em = ps.emission; em.rateOverTime = 220f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.02f;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World;
            col.bounce = 0.1f; col.lifetimeLoss = 0.5f; col.quality = ParticleSystemCollisionQuality.Low;
        }
    }
}
