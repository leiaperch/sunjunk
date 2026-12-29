Shader "Coop/Scorch"
{
    // Sable brûlé : bords rongés, braises qui refroidissent. Alpha de la teinte : chaleur ; _Left : présence.
    Properties { _BaseColor ("Braise, chaleur", Color) = (1,0.5,0.12,1) _Ash ("Cendre", Color) = (0.42,0.16,0.5,1) _Left ("Présence", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-48" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -2,-2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Ash; float _Left;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            V Vert(float4 p : POSITION) { V o; float3 ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(ws); o.uv = p.xy; o.at = ws.xz; return o; }
            float4 Frag(V i) : SV_Target
            {
                float grain = CoopNoise(i.at * 1.7) * 0.6 + CoopNoise(i.at * 5.3 + 3) * 0.4;
                float shape = (1 - i.uv.x * i.uv.x) * saturate((1 - abs(i.uv.y)) * 5);
                float mask = smoothstep(0.1, 0.5, shape - (1 - grain) * 0.62 + 0.12) * _Left;
                float hot = saturate((_BaseColor.a * 1.5 - grain) * 2.2 + shape * 0.4 * _BaseColor.a);
                float3 c = lerp(_Ash.rgb, _BaseColor.rgb, smoothstep(0, 0.55, hot)); c = lerp(c, float3(1, 0.93, 0.6), smoothstep(0.6, 1, hot));
                float a = mask * lerp(0.6, 0.95, hot);
                return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
