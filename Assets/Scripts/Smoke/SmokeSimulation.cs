using System.Collections.Generic;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Room-based smoke & steam transport at a fixed tick (default 7 Hz).
    ///  • emitters add smoke to the room they stand in;
    ///  • openings exchange concentration (diffusive, ∝ area × open fraction × Δc) and carry forced flow from fans;
    ///  • every transfer is bounded by what the source room actually holds, concentrations never go negative;
    ///  • steam comes from real water-on-hot-surface events (ThermalSimulation.SteamEmitted) and condenses quickly.
    /// The same field drives gameplay visibility (Transmittance), camera fog, room particles and thermal-camera IR attenuation.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class SmokeSimulation : MonoBehaviour
    {
        [SerializeField] float tickInterval = 0.14f;

        [Header("Optics (per density unit per metre)")]
        [Tooltip("Visible-light extinction of combustion smoke.")]
        public float smokeVisible = 0.9f;
        [Tooltip("Long-wave IR attenuation of combustion smoke (thermal cameras see much further).")]
        public float smokeInfrared = 0.025f;
        [Tooltip("Visible-light extinction of steam.")]
        public float steamVisible = 1.2f;
        [Tooltip("IR attenuation of steam (water droplets hurt LWIR more than soot).")]
        public float steamInfrared = 0.45f;
        [Tooltip("Apparent temperature of the hot gas layer seen by thermal cameras where it is optically thick.")]
        public float smokeGasTemperature = 45f;

        [Header("Steam")]
        [Tooltip("Steam units produced per unit of 'steam strength' reported by the thermal system.")]
        public float steamPerEvent = 0.5f;

        static readonly List<SmokeRoom> _rooms = new List<SmokeRoom>();
        static readonly List<SmokeOpening> _openings = new List<SmokeOpening>();
        static readonly List<SmokeEmitter> _emitters = new List<SmokeEmitter>();
        static readonly List<SmokeFan> _fans = new List<SmokeFan>();
        static SmokeSimulation _active;

        public static SmokeSimulation Active => _active;
        public static IReadOnlyList<SmokeRoom> Rooms => _rooms;
        public static IReadOnlyList<SmokeOpening> Openings => _openings;
        public static IReadOnlyList<SmokeEmitter> Emitters => _emitters;

        public static void Register(SmokeRoom r) { if (!_rooms.Contains(r)) _rooms.Add(r); }
        public static void Unregister(SmokeRoom r) => _rooms.Remove(r);
        public static void Register(SmokeOpening o) { if (!_openings.Contains(o)) _openings.Add(o); }
        public static void Unregister(SmokeOpening o) => _openings.Remove(o);
        public static void Register(SmokeEmitter e) { if (!_emitters.Contains(e)) _emitters.Add(e); }
        public static void Unregister(SmokeEmitter e) => _emitters.Remove(e);
        public static void Register(SmokeFan f) { if (!_fans.Contains(f)) _fans.Add(f); }
        public static void Unregister(SmokeFan f) => _fans.Remove(f);

        float _acc;

        void OnEnable()
        {
            _active = this;
            ThermalSimulation.SteamEmitted += OnSteam;
        }

        void OnDisable()
        {
            ThermalSimulation.SteamEmitted -= OnSteam;
            if (_active == this) _active = null;
            ShaderGlobals.Clear();
        }

        void Update()
        {
            _acc += Time.deltaTime;
            if (_acc >= tickInterval)
            {
                float dt = Mathf.Min(_acc, 0.5f);
                _acc = 0f;
                Step(dt);
            }
            ShaderGlobals.Push(this);
        }

        void Step(float dt)
        {
            // sources
            for (int i = 0; i < _emitters.Count; i++)
            {
                var e = _emitters[i];
                float r = e.CurrentRate;
                if (r <= 0f) continue;
                var room = RoomAt(e.transform.position + Vector3.up * 0.5f);
                if (room) room.smoke += r * dt / room.Volume;
            }

            // forced flow from fans
            for (int i = 0; i < _openings.Count; i++) _openings[i].ForcedFlow = 0f;
            for (int i = 0; i < _fans.Count; i++) _fans[i].ApplyToOpening();
            for (int i = 0; i < _rooms.Count; i++) _rooms[i].Airflow = Vector3.zero;

            // transport through openings
            for (int i = 0; i < _openings.Count; i++)
            {
                var o = _openings[i];
                var a = o.roomA;
                if (!a) continue;
                var b = o.roomB;
                float open = o.OpenFraction;
                if (open <= 0.001f) { o.LastTransfer = 0f; continue; }

                float ds = Exchange(o, a, b, open, dt, a.smoke, b ? b.smoke : 0f, out float newAS, out float newBS);
                Exchange(o, a, b, open, dt, a.steam, b ? b.steam : 0f, out float newAW, out float newBW);
                a.smoke = newAS; a.steam = newAW;
                if (b) { b.smoke = newBS; b.steam = newBW; }
                o.LastTransfer = ds / dt;

                // airflow vectors (for particles/debug): towards where air goes
                float flow = o.ForcedFlow + o.flowCoefficient * o.area * open * Mathf.Sign(ds) * 0.5f;
                Vector3 dirA = (o.transform.position - a.transform.position); dirA.y = 0f;
                a.Airflow += dirA.normalized * flow;
                if (b) { Vector3 dirB = (b.transform.position - o.transform.position); dirB.y = 0f; b.Airflow += dirB.normalized * flow; }
            }

            // fans: one-way pressurised flow (positive-pressure ventilation)
            for (int i = 0; i < _openings.Count; i++)
            {
                var o = _openings[i];
                if (Mathf.Abs(o.ForcedFlow) < 0.001f || !o.roomA) continue;
                var src = o.ForcedFlow > 0f ? o.roomA : o.roomB;
                var dst = o.ForcedFlow > 0f ? o.roomB : o.roomA;
                float F = Mathf.Abs(o.ForcedFlow) * o.OpenFraction;
                // air must be able to get in to src and out of dst, otherwise there is no through-flow
                if (src) F *= Mathf.Clamp01(OtherOpenArea(src, o) / 1.5f);
                if (dst) F *= Mathf.Clamp01(OtherOpenArea(dst, o) / 1.5f);
                if (F <= 0.001f) continue;
                Forced(o, src, dst, F, dt, steam: false);
                Forced(o, src, dst, F, dt, steam: true);
                o.LastTransfer += (o.ForcedFlow > 0f ? 1f : -1f) * F * (src ? src.smoke : 0f);
            }

            // losses
            for (int i = 0; i < _rooms.Count; i++)
            {
                var r = _rooms[i];
                r.smoke = Mathf.Max(0f, r.smoke * Mathf.Exp(-r.smokeLeak * dt));
                r.steam = Mathf.Max(0f, r.steam * Mathf.Exp(-r.steamDecay * dt));
            }
        }

        /// Moves an aerosol between A and B through one opening. Returns amount moved A→B (units, not concentration).
        static float Exchange(SmokeOpening o, SmokeRoom a, SmokeRoom b, float open, float dt, float cA, float cB, out float newA, out float newB)
        {
            float vA = a.Volume, vB = b ? b.Volume : float.PositiveInfinity;
            float mA = cA * vA, mB = b ? cB * vB : 0f;

            // diffusive mixing: m³/s of air exchanged both ways
            float exch = o.flowCoefficient * o.area * open / (1f + Mathf.Abs(o.ForcedFlow) * open); // a fan jet suppresses back-mixing
            float moved = exch * (cA - cB) * dt;

            // bounds: never more than the source holds, never past equilibrium
            float eq = b ? (mA + mB) / (vA + vB) : 0f;
            float maxAtoB = Mathf.Max(0f, mA - eq * vA);
            float maxBtoA = b ? Mathf.Max(0f, mB - eq * vB) : 0f;
            moved = Mathf.Clamp(moved, -maxBtoA, maxAtoB);

            newA = Mathf.Max(0f, (mA - moved) / vA);
            newB = b ? Mathf.Max(0f, (mB + moved) / vB) : 0f;
            return moved;
        }

        static float Get(SmokeRoom r, bool steam) => r ? (steam ? r.steam : r.smoke) : 0f;
        static void Set(SmokeRoom r, bool steam, float c) { if (!r) return; c = Mathf.Max(0f, c); if (steam) r.steam = c; else r.smoke = c; }

        /// Open area of a room's openings other than 'except'.
        static float OtherOpenArea(SmokeRoom r, SmokeOpening except)
        {
            float a = 0f;
            for (int i = 0; i < _openings.Count; i++)
            {
                var o = _openings[i];
                if (o == except || (o.roomA != r && o.roomB != r)) continue;
                a += o.area * o.OpenFraction;
            }
            return a;
        }

        /// F m³/s of src air pushed into dst; dst exhausts the same volume of its own air through its other openings,
        /// src draws make-up air through its other openings. All amounts bounded by what each room holds.
        static void Forced(SmokeOpening through, SmokeRoom src, SmokeRoom dst, float F, float dt, bool steam)
        {
            float vol = F * dt;
            float cSrc = Get(src, steam), cDst = Get(dst, steam);

            // exhaust from dst (before receiving), to its other openings weighted by open area
            if (dst)
            {
                float out_ = Mathf.Min(vol * cDst, cDst * dst.Volume * 0.5f);
                float total = OtherOpenArea(dst, through);
                if (total > 0f)
                {
                    for (int i = 0; i < _openings.Count; i++)
                    {
                        var o = _openings[i];
                        if (o == through || (o.roomA != dst && o.roomB != dst)) continue;
                        float w = o.area * o.OpenFraction / total;
                        if (w <= 0f) continue;
                        var other = o.roomA == dst ? o.roomB : o.roomA; // null = outdoors (sink)
                        if (other) Set(other, steam, Get(other, steam) + out_ * w / other.Volume);
                    }
                    Set(dst, steam, cDst - out_ / dst.Volume);
                }
            }

            // transport src → dst
            if (src)
            {
                float moved = Mathf.Min(vol * cSrc, cSrc * src.Volume * 0.5f);
                Set(src, steam, cSrc - moved / src.Volume);
                if (dst) Set(dst, steam, Get(dst, steam) + moved / dst.Volume);
                // make-up air into src from its other openings (their concentration; outdoors = clean)
                float total = OtherOpenArea(src, through);
                for (int i = 0; i < _openings.Count && total > 0f; i++)
                {
                    var o = _openings[i];
                    if (o == through || (o.roomA != src && o.roomB != src)) continue;
                    float w = o.area * o.OpenFraction / total;
                    var other = o.roomA == src ? o.roomB : o.roomA;
                    if (w <= 0f || !other) continue;
                    float take = Mathf.Min(vol * w * Get(other, steam), Get(other, steam) * other.Volume * 0.5f);
                    Set(other, steam, Get(other, steam) - take / other.Volume);
                    Set(src, steam, Get(src, steam) + take / src.Volume);
                }
            }
            else if (dst) Set(dst, steam, Get(dst, steam)); // outdoor air pushed in: clean, nothing to add
        }

        void OnSteam(Vector3 point, float strength)
        {
            var room = RoomAt(point);
            if (room) room.steam = Mathf.Min(3f, room.steam + strength * steamPerEvent / room.Volume * 10f);
        }

        // ------------------------------------------------------------------ queries (shared by visuals & gameplay)

        public static SmokeRoom RoomAt(Vector3 p)
        {
            for (int i = 0; i < _rooms.Count; i++) if (_rooms[i] && _rooms[i].Contains(p)) return _rooms[i];
            return null;
        }

        /// ∫density along a→b, separately for smoke and steam (analytic ray/box overlap per room).
        public static void Integrate(Vector3 a, Vector3 b, out float smoke, out float steam)
        {
            smoke = steam = 0f;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            var ray = new Ray(a, d / len);
            for (int i = 0; i < _rooms.Count; i++)
            {
                var r = _rooms[i];
                if (!r || (r.smoke < 0.001f && r.steam < 0.001f)) continue;
                float inside = SegmentInBox(ray, len, r.Bounds);
                smoke += inside * r.smoke;
                steam += inside * r.steam;
            }
        }

        /// Fraction of light that survives a→b. infrared = thermal camera band.
        public static float Transmittance(Vector3 a, Vector3 b, bool infrared)
        {
            var s = _active;
            if (!s) return 1f;
            Integrate(a, b, out float sm, out float st);
            float tau = infrared ? sm * s.smokeInfrared + st * s.steamInfrared : sm * s.smokeVisible + st * s.steamVisible;
            return Mathf.Exp(-tau);
        }

        static float SegmentInBox(Ray ray, float len, Bounds box)
        {
            if (box.Contains(ray.origin))
            {
                // exit distance
                var back = new Ray(ray.GetPoint(len), -ray.direction);
                if (box.Contains(back.origin)) return len;
                return box.IntersectRay(back, out float dBack) ? Mathf.Max(0f, len - dBack) : len;
            }
            if (!box.IntersectRay(ray, out float enter) || enter > len) return 0f;
            var rev = new Ray(ray.GetPoint(len), -ray.direction);
            if (box.Contains(rev.origin)) return len - enter;
            return box.IntersectRay(rev, out float exitFromEnd) ? Mathf.Max(0f, (len - exitFromEnd) - enter) : 0f;
        }

        public void ClearAll()
        {
            foreach (var r in _rooms) { r.smoke = 0f; r.steam = 0f; }
        }

        /// Room boxes + densities as shader globals, so the thermal renderer can attenuate per pixel with the same data.
        static class ShaderGlobals
        {
            const int Max = 8;
            static readonly Vector4[] Min = new Vector4[Max], MaxV = new Vector4[Max], Dens = new Vector4[Max];
            static readonly int MinId = Shader.PropertyToID("_SmokeBoxMin"), MaxId = Shader.PropertyToID("_SmokeBoxMax"),
                DensId = Shader.PropertyToID("_SmokeBoxDensity"), CountId = Shader.PropertyToID("_SmokeBoxCount"),
                GasId = Shader.PropertyToID("_SmokeGasTemp");

            public static void Push(SmokeSimulation s)
            {
                int n = 0;
                for (int i = 0; i < _rooms.Count && n < Max; i++)
                {
                    var r = _rooms[i];
                    if (!r) continue;
                    var b = r.Bounds;
                    Min[n] = b.min; MaxV[n] = b.max;
                    // x = IR optical density per metre (smoke + steam)
                    Dens[n] = new Vector4(r.SmokeVisual * s.smokeInfrared + r.SteamVisual * s.steamInfrared, 0, 0, 0);
                    n++;
                }
                Shader.SetGlobalVectorArray(MinId, Min);
                Shader.SetGlobalVectorArray(MaxId, MaxV);
                Shader.SetGlobalVectorArray(DensId, Dens);
                Shader.SetGlobalInt(CountId, n);
                Shader.SetGlobalFloat(GasId, s.smokeGasTemperature);
            }

            public static void Clear() => Shader.SetGlobalInt(CountId, 0);
        }
    }
}
