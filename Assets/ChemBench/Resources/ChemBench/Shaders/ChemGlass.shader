// Thin transparent glass: tint + fresnel rim + specular glint. Works in Built-in and URP.
Shader "ChemBench/Glass"
{
    Properties
    {
        _Color ("Tint", Color) = (0.85,0.95,1,0.08)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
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

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 l, LC, A; ChemLighting(l, LC, A);
                float fres = pow(1 - abs(dot(n, v)), 3);
                float spec = pow(saturate(dot(reflect(-l, n), v)), 48) + pow(saturate(dot(reflect(-l, -n), v)), 48);
                float3 c = _Color.rgb * (A + LC * 0.5) + fres * 0.45 + spec * LC;
                float a = saturate(_Color.a + fres * 0.75 + spec);
                return fixed4(c, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
