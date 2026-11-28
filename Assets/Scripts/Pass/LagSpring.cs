namespace FlameAndBlame.Pass
{
    public struct LagSpring
    {
        public float X, V;

        public void Step(float target, float stiffness, float damping, float dt)
        {
            V += (stiffness * (target - X) - damping * V) * dt;
            X += V * dt;
        }
    }
}
