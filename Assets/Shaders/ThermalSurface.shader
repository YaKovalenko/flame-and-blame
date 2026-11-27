// Writes APPARENT TEMPERATURE (°C) into the red channel of a float render target.
// Used only by ThermalCameraRenderer through CommandBuffer.DrawRenderer/DrawMesh; values are set as globals per draw.
// apparent = e * T_surface + (1 - e) * T_reflected,   e falls off at grazing angles,
// T_reflected = ambient, or the mirrored thermal view for ThermalReflectionSurface bodies.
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

            float4 frag(v2f i) : SV_Target
            {
                float3 V = normalize(_ThermalCamPos - i.wpos);
                float ndv = saturate(abs(dot(normalize(i.n), V)));
                float e = _ThermalEmissivity * lerp(0.55, 1.0, ndv);

                // upward-facing surfaces reflect the cooler ceiling/sky: gives the room readable shape at ambient
                float reflected = _ThermalAmbient - 6.0 * saturate(normalize(i.n).y);
                float r = 1.0 - e;
                if (_ThermalUseReflection > 0.5)
                {
                    float4 c = mul(_ThermalMirrorVP, float4(i.wpos, 1.0));
                    float2 uv = c.xy / c.w * 0.5 + 0.5;
                    float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                    float m = tex2D(_ThermalReflectionTex, uv).r;
                    reflected = lerp(_ThermalAmbient, m, inside);
                    r = max(r, _ThermalReflectivity);
                    e = min(e, 1.0 - r);
                }
                float t = e * _ThermalTemp + r * reflected;
                // LWIR attenuation by smoke/steam between sensor and surface: the image fades towards the gas temperature,
                // much more slowly than visible light (separate coefficients in SmokeSimulation)
                float trans = exp(-SmokeTau(_ThermalCamPos, i.wpos));
                t = lerp(_SmokeGasTemp, t, trans);
                return float4(t, 0, 0, 1);
            }
            ENDCG
        }
    }
}
