using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class SeededPlacement : MonoBehaviour
    {
        public int seed;
        public Transform[] objects;
        public Transform[] points;

        void Awake()
        {
            if (seed == 0 || objects == null || points == null || points.Length < objects.Length) return;
            var order = Shuffled(points.Length, new System.Random(seed));
            for (int i = 0; i < objects.Length; i++)
                if (objects[i]) Place(objects[i], points[order[i]]);
        }

        static int[] Shuffled(int count, System.Random rng)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            return order;
        }

        static void Place(Transform obj, Transform p)
        {
            obj.SetPositionAndRotation(p.position, p.rotation);
            if (!obj.TryGetComponent(out Rigidbody rb)) return;
            rb.position = p.position;
            rb.rotation = p.rotation;
        }
    }
}
