using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace FlameAndBlame.EditorTools
{
    public static class SceneFixups
    {
        public static int SnapToGround(params Transform[] groups)
        {
            Physics.SyncTransforms();
            int moved = groups.Where(g => g).SelectMany(g => g.Cast<Transform>()).ToList().Count(SnapOne);
            Physics.SyncTransforms();
            return moved;
        }

        static bool SnapOne(Transform t)
        {
            if (!Snappable(t)) return false;
            var b = SceneKit.GetBounds(t.gameObject);
            var own = t.GetComponentsInChildren<Collider>();
            foreach (var c in own) c.enabled = false;
            Physics.SyncTransforms();
            bool moved = Drop(t, b);
            foreach (var c in own) c.enabled = true;
            return moved;
        }

        static bool Snappable(Transform t)
        {
            if (t.GetComponentsInChildren<Renderer>().Length == 0 || t.GetComponent<FireSource>() || t.GetComponent<LineRenderer>()) return false;
            return PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) || t.GetComponent<Rigidbody>() || t.GetComponent<Renderer>();
        }

        static bool Drop(Transform t, Bounds b)
        {
            var origin = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, b.size.y + 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            float dy = hit.point.y + 0.01f - b.min.y;
            if (Mathf.Abs(dy) <= 0.015f || Mathf.Abs(dy) >= 3f) return false;
            t.position += Vector3.up * dy;
            return true;
        }

        public static void AddMissingColliders(Transform root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (NeedsCollider(mf)) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        static bool NeedsCollider(MeshFilter mf)
        {
            if (!mf.sharedMesh || mf.GetComponent<Collider>()) return false;
            if (mf.GetComponentInParent<ParticleSystem>() || mf.GetComponentInParent<Rigidbody>() || mf.GetComponentInParent<CharacterController>()) return false;
            return mf.sharedMesh.bounds.size.magnitude >= 0.25f;
        }

        public static void BakeNavMesh(string assetPath)
        {
            var hidden = HideDynamic();
            var s = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            s.collectObjects = CollectObjects.All;
            s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            s.layerMask = ~0;
            s.overrideVoxelSize = true; s.voxelSize = 0.1f;
            s.BuildNavMesh();
            SaveNavMesh(s, assetPath);
            foreach (var g in hidden) g.SetActive(true);
        }

        static void SaveNavMesh(NavMeshSurface s, string path)
        {
            AssetDatabase.DeleteAsset(path);
            if (s.navMeshData) AssetDatabase.CreateAsset(s.navMeshData, path);
            Debug.Log("[SceneFixups] navmesh baked: " + (s.navMeshData ? "ok" : "FAILED"));
        }

        static List<GameObject> HideDynamic()
        {
            var bodies = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(rb => !rb.isKinematic).Select(rb => rb.gameObject);
            var chars = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Select(cc => cc.gameObject);
            var hidden = bodies.Concat(chars).Where(g => g.activeSelf).Distinct().ToList();
            foreach (var g in hidden) g.SetActive(false);
            return hidden;
        }
    }
}
