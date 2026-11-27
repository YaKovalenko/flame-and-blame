// Maps the temperature render target to a palette for display (device screen / enlarged view).
// Temperature → normalised by the camera's range → palette LUT. Sensor look: low-res pixels + light noise.
Shader "FlameAndBlame/ThermalDisplay"
{
    Properties
    {
        _MainTex ("Temperature (R, °C)", 2D) = "black" {}
        _Palette ("Palette LUT", 2D) = "white" {}
        _MinT ("Range Min", Float) = 10
        _MaxT ("Range Max", Float) = 60
        _Noise ("Noise", Range(0, 0.2)) = 0.03
        _Res ("Sensor Resolution", Vector) = (256, 192, 0, 0)
        _FlipY ("Flip Y", Float) = 0
        _Brightness ("Screen Brightness", Float) = 1
        _Gamma ("Contrast curve (<1 stretches warm end)", Range(0.2, 1)) = 1
        _EqLut ("AGC curve (R)", 2D) = "black" {}
        _UseEq ("Use AGC curve", Float) = 0
        _Mode ("0 palette, 1 fire, 2 search, 3 heat seeker", Float) = 0
        _C1 ("Colourise from (°C)", Float) = 150
        _C2 ("Orange from (°C)", Float) = 260
        _C3 ("Red at (°C)", Float) = 450
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Palette;
            sampler2D _EqLut;
            float _UseEq, _Mode, _C1, _C2, _C3;
            float _MinT, _MaxT, _Noise, _FlipY, _Brightness, _Gamma;
            float4 _Res;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_FlipY > 0.5) uv.y = 1.0 - uv.y;
                float2 px = floor(uv * _Res.xy);
                uv = (px + 0.5) / _Res.xy;
                float t = tex2D(_MainTex, uv).r;
                float lin = saturate((t - _MinT) / max(0.01, _MaxT - _MinT));
                float n = lerp(pow(lin, _Gamma), tex2D(_EqLut, float2(lin, 0.5)).r, _UseEq);
                n += (hash(px + floor(_Time.y * 15.0) * 7.31) - 0.5) * _Noise;
                float3 col;
                if (_Mode < 0.5)
                {
                    // plain palette (Ironbow etc.)
                    col = tex2D(_Palette, float2(saturate(n), 0.5)).rgb;
                }
                else
                {
                    // firefighting TIC look (NFPA 1801 style): white-hot greyscale...
                    float g = saturate(n);
                    col = float3(g, g, g);
                    if (_Mode < 1.5)
                    {
                        // FIRE: absolute-temperature colourisation of dangerous heat, same colours in every scene
                        float3 heat = t < _C2 ? lerp(float3(1, 0.95, 0.2), float3(1, 0.55, 0.05), saturate((t - _C1) / (_C2 - _C1)))
                                              : lerp(float3(1, 0.55, 0.05), float3(0.95, 0.05, 0.02), saturate((t - _C2) / (_C3 - _C2)));
                        col = lerp(col, heat, step(_C1, t));
                    }
                    else if (_Mode > 2.5)
                    {
                        // HEAT SEEKER: hottest part of the current range painted, so hot spots pop out of a grey scene
                        float k = saturate((lin - 0.85) / 0.15);
                        col = lerp(col, lerp(float3(1, 0.85, 0.1), float3(1, 0.15, 0.05), k), step(0.85, lin));
                    }
                    // _Mode 2 = SEARCH: pure white-hot in a narrow human-temperature window
                }
                col *= _Brightness;
                // slight vignette like a cheap sensor
                float2 d = i.uv - 0.5;
                col *= 1.0 - dot(d, d) * 0.6;
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
