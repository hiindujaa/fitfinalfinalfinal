// Liquid inside a vessel. The mesh fills the whole vessel; everything above _FillY (world space) is clipped,
// so the surface stays level when the vessel is tilted. Back faces seen through the clip act as the surface.
// Works in Built-in and URP.
Shader "ChemBench/Liquid"
{
    Properties
    {
        _Color ("Colour", Color) = (0.86,0.93,1,0.2)
        _FillY ("Fill height (world Y)", Float) = 0
        _Cloud ("Cloudiness", Range(0,1)) = 0
        _CloudColor ("Precipitate colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _FillY;
            float _Cloud;
            fixed4 _CloudColor;
            float4 _ChemLightDir;
            float4 _ChemLightColor;
            float4 _ChemAmbient;

            // Lighting comes from ChemBenchApp while playing; in the editor (globals not set yet) use a neutral default.
            void ChemLighting(out float3 dir, out float3 lightCol, out float3 amb)
            {
                float set = step(0.0001, dot(_ChemLightColor.rgb, float3(1,1,1)) + dot(_ChemAmbient.rgb, float3(1,1,1)));
                dir = normalize(lerp(float3(0.3, 0.8, -0.4), _ChemLightDir.xyz + float3(0, 0.0001, 0), set));
                lightCol = lerp(float3(0.85, 0.85, 0.82), _ChemLightColor.rgb, set);
                amb = lerp(float3(0.5, 0.52, 0.55), _ChemAmbient.rgb, set);
            }

            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 wp : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i, float facing : VFACE) : SV_Target
            {
                clip(_FillY - i.wp.y);
                bool surface = facing < 0;
                float3 n = surface ? float3(0, 1, 0) : normalize(i.n);
                float3 L, LC, A; ChemLighting(L, LC, A);
                float ndl = saturate(dot(n, L)) * 0.6 + 0.4;
                float3 baseCol = lerp(_Color.rgb, _CloudColor.rgb, _Cloud);
                float a = lerp(_Color.a, 0.92, _Cloud);
                float3 c = baseCol * (A * 0.6 + LC * ndl);
                if (surface) { c *= 1.12; a = max(a, 0.3); }
                return fixed4(c, saturate(a + 0.05));
            }
            ENDCG
        }
    }
    FallBack Off
}
