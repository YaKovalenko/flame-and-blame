using System;
using UnityEngine;

namespace FlameAndBlame.Core
{
    public static class HeatEvents
    {
        public static event Action<Vector3, float> SteamEmitted;

        public static void EmitSteam(Vector3 point, float strength) => SteamEmitted?.Invoke(point, strength);
    }
}
