using UnityEngine;

namespace FlameAndBlame.Smoke
{
    static class SmokeShaderGlobals
    {
        const int Max = 8;

        static readonly Vector4[] Min = new Vector4[Max], MaxV = new Vector4[Max], Dens = new Vector4[Max];
        static readonly int MinId = Shader.PropertyToID("_SmokeBoxMin");
        static readonly int MaxId = Shader.PropertyToID("_SmokeBoxMax");
        static readonly int DensId = Shader.PropertyToID("_SmokeBoxDensity");
        static readonly int CountId = Shader.PropertyToID("_SmokeBoxCount");
        static readonly int GasId = Shader.PropertyToID("_SmokeGasTemp");

        public static void Push(SmokeSimulation s)
        {
            int n = Fill(s);
            Shader.SetGlobalVectorArray(MinId, Min);
            Shader.SetGlobalVectorArray(MaxId, MaxV);
            Shader.SetGlobalVectorArray(DensId, Dens);
            Shader.SetGlobalInt(CountId, n);
            Shader.SetGlobalFloat(GasId, s.smokeGasTemperature);
        }

        static int Fill(SmokeSimulation s)
        {
            int n = 0;
            foreach (var r in SmokeRegistry.Rooms)
                if (r && n < Max) Write(n++, r, s);
            return n;
        }

        static void Write(int i, SmokeRoom r, SmokeSimulation s)
        {
            Min[i] = r.Bounds.min;
            MaxV[i] = r.Bounds.max;
            Dens[i] = new Vector4(r.SmokeVisual * s.smokeInfrared + r.SteamVisual * s.steamInfrared, 0, 0, 0);
        }

        public static void Clear() => Shader.SetGlobalInt(CountId, 0);
    }
}
