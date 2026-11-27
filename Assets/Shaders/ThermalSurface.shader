// Writes APPARENT (radiometric) TEMPERATURE (°C) into the red channel of a float render target.
// L = e(θ)·B(T_surface) + (1−e(θ))·L_reflected, then smoke: L = τ·L + (1−τ)·B(T_gas); output B⁻¹(L).
// B is a T⁴ band-radiance proxy. Visible albedo/lighting never enter this shader.
// Used only by ThermalCameraRenderer through CommandBuffer draws; values are set as globals per draw.
Shader "Hidden/FlameAndBlame/ThermalSurface"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            ZWrite On
            ZTest LEqual
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _ThermalTemp;
            float _ThermalEmissivity;
            float _ThermalReflectivity;
            float _ThermalAmbient;
            float _ThermalUseReflection;
            float3 _ThermalCamPos;
            float4x4 _ThermalMirrorVP;
            sampler2D _ThermalReflectionTex;

            // smoke field (SmokeSimulation): room boxes with IR optical density per metre in .x
            float4 _SmokeBoxMin[8];
            float4 _SmokeBoxMax[8];
            float4 _SmokeBoxDensity[8];
            int _SmokeBoxCount;
            float _SmokeGasTemp;

            // optical depth of the camera→surface segment through all smoke boxes (slab test)
            float SmokeTau(float3 ro, float3 p)
            {
                float3 d = p - ro;
                float len = length(d);
                if (len < 1e-4) return 0;
                float3 rd = d / len;
                float3 inv = 1.0 / (abs(rd) < 1e-5 ? (rd >= 0 ? 1e-5 : -1e-5) : rd);
                float tau = 0;
                for (int k = 0; k < 8; k++)
                {
                    if (k >= _SmokeBoxCount) break;
                    float3 t0 = (_SmokeBoxMin[k].xyz - ro) * inv;
                    float3 t1 = (_SmokeBoxMax[k].xyz - ro) * inv;
                    float3 tmin = min(t0, t1), tmax = max(t0, t1);
                    float enter = max(max(max(tmin.x, tmin.y), tmin.z), 0);
                    float exit = min(min(min(tmax.x, tmax.y), tmax.z), len);
                    tau += max(0, exit - enter) * _SmokeBoxDensity[k].x;
                }
                return tau;
            }

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 n : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // Band radiance proxy. LWIR radiance grows roughly like T^4 over the temperatures we care about;
            // all mixing (emission + reflection + smoke medium) happens in radiance, then is converted back
            // to an apparent (radiometric) temperature – which is what a TIC displays.
            float Rad(float tc) { float k = max(tc + 273.15, 1.0); return k * k * k * k * 1e-10; }
            float App(float l) { return pow(max(l, 1e-12) * 1e10, 0.25) - 273.15; }

            float4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.n);
                float3 V = normalize(_ThermalCamPos - i.wpos);
                float ndv = saturate(abs(dot(N, V)));
                // directional emissivity: drops at grazing angles (Fresnel-like), reflectance = 1 - e (opaque surface)
                float e = _ThermalEmissivity * lerp(0.55, 1.0, ndv);

                // reflected environment: up-facing surfaces see the colder sky/ceiling, down-facing the warmer room
                float reflT = _ThermalAmbient - 6.0 * saturate(N.y) + 2.0 * saturate(-N.y);
                float Lrefl = Rad(reflT);
                if (_ThermalUseReflection > 0.5)
                {
                    // specular surface: reflected radiance is the mirrored thermal view (apparent °C → radiance)
                    float4 c = mul(_ThermalMirrorVP, float4(i.wpos, 1.0));
                    float2 uv = c.xy / c.w * 0.5 + 0.5;
                    float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                    Lrefl = lerp(Rad(_ThermalAmbient), Rad(tex2D(_ThermalReflectionTex, uv).r), inside);
                    // a specular surface reflects more at grazing angles; keep e + r = 1
                    e = min(e, 1.0 - lerp(_ThermalReflectivity, 1.0, pow(1.0 - ndv, 5.0)));
                }
                float L = e * Rad(_ThermalTemp) + (1.0 - e) * Lrefl;

                // LWIR path through smoke/steam: Beer–Lambert transmission + emission of the hot gas layer
                float trans = exp(-SmokeTau(_ThermalCamPos, i.wpos));
                float ymid = (i.wpos.y + _ThermalCamPos.y) * 0.5;
                float gasT = lerp(_ThermalAmbient, _SmokeGasTemp, saturate((ymid - 0.6) / 2.2));
                L = trans * L + (1.0 - trans) * Rad(gasT);
                return float4(App(L), 0, 0, 1);
            }
            ENDCG
        }
    }
}
