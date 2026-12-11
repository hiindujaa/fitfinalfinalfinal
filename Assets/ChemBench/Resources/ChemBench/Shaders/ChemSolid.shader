// Opaque lit shader that works in BOTH the Built-in and Universal (URP) render pipelines:
// no LightMode tag (URP draws it as SRPDefaultUnlit) and lighting comes from globals set by ChemBenchApp
// (_ChemLightDir, _ChemLightColor, _ChemAmbient), which follow AR light estimation.
Shader "ChemBench/Solid"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _Emission;
            float4 _ChemLightDir;    // xyz = direction towards the light
            float4 _ChemLightColor;  // rgb = colour * intensity
            float4 _ChemAmbient;     // rgb

            // Lighting comes from ChemBenchApp while playing; in the editor (globals not set yet) use a neutral default.
            void ChemLighting(out float3 dir, out float3 lightCol, out float3 amb)
            {
                float set = step(0.0001, dot(_ChemLightColor.rgb, float3(1,1,1)) + dot(_ChemAmbient.rgb, float3(1,1,1)));
                dir = normalize(lerp(float3(0.3, 0.8, -0.4), _ChemLightDir.xyz + float3(0, 0.0001, 0), set));
                lightCol = lerp(float3(0.85, 0.85, 0.82), _ChemLightColor.rgb, set);
                amb = lerp(float3(0.5, 0.52, 0.55), _ChemAmbient.rgb, set);
            }

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 L, LC, A; ChemLighting(L, LC, A);
                float3 n = normalize(i.n);
                float ndl = saturate(dot(n, L));
                float3 c = _Color.rgb * (A + LC * ndl) + _Emission.rgb;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
