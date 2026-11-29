using UnityEditor;

namespace FlameAndBlame.EditorTools
{
    public abstract class EditorTask
    {
        protected double Next = EditorApplication.timeSinceStartup;

        public void Start() => EditorApplication.update += Update;

        protected virtual void Stop() => EditorApplication.update -= Update;

        void Update()
        {
            if (EditorApplication.timeSinceStartup >= Next) Tick();
        }

        protected abstract void Tick();
    }
}
