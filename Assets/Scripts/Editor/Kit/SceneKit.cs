using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlameAndBlame.EditorTools
{
    public static class SceneKit
    {
        public static Scene NewScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = GameObject.Find("Main Camera");
            if (cam) Object.DestroyImmediate(cam);
            return scene;
        }

        public static void Save(Scene scene, string path, GameObject select, string tag)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(scene, path);
            AddToBuildSettings(path);
            if (select) Selection.activeGameObject = select;
            Debug.Log($"[{tag}] Scene created: {path}");
        }

        public static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static Transform Group(string n, Transform p)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p);
            return t;
        }

        public static Transform Point(string n, Transform parent, Vector3 pos) => Pivot(n, parent, pos, Quaternion.identity);

        public static Transform Pivot(string n, Transform parent, Vector3 pos, Quaternion rot)
        {
            var t = Group(n, parent);
            t.SetPositionAndRotation(pos, rot);
            return t;
        }

        public static GameObject Primitive(PrimitiveType type, string n, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = n;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Spawn(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogError($"[SceneKit] Prefab not found: {path}"); return null; }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        public static GameObject Place(string path, Vector3 pos, float yaw, Transform parent)
        {
            var go = TryPlace(path, pos, yaw, parent);
            return go ? go : new GameObject("MISSING " + path);
        }

        public static GameObject TryPlace(string path, Vector3 pos, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogWarning($"[SceneKit] Missing prefab {path}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * prefab.transform.rotation);
            return go;
        }

        public static void Pose(GameObject go, string name, Vector3 pos, float yaw)
        {
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        public static void Unpack(GameObject go)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        public static GameObject Box(string n, Vector3 pos, Vector3 size, Material mat, Transform parent, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static void Label(string text, Vector3 pos, Transform parent, float yaw = 0f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.06f;
            tm.fontSize = 60;
            StyleLabel(tm);
        }

        static void StyleLabel(TextMesh tm)
        {
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.15f, 0.15f, 0.15f);
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        public static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        public static void FitSize(GameObject go, float maxDim)
        {
            var b = GetBounds(go);
            float m = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (m > 0.001f) go.transform.localScale *= maxDim / m;
        }

        public static Bounds GetBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static void SetProperty(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetProperty(Object target, string property, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetProperty(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
