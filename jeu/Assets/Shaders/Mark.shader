Shader "Coop/Mark"
{
    Properties { _BaseColor ("Teinte", Color) = (1,1,1,1) _Fill ("Remplissage", Range(0,1)) = 1 _Edge ("Bord", Color) = (1,0.96,0.76,1) }
    SubShader
    {
        // Marques au sol : uv.x suit le remplissage, uv.y vaut 1 sur le bord.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -2,-2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Edge; float _Fill;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            V Vert(A i) { V o; float3 ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(ws); o.uv = i.uv; o.c = i.c; return o; }
            float4 Frag(V i) : SV_Target
            {
                float4 c = i.c * _BaseColor;
                c.a *= lerp(0.45h, 1.0h, step(i.uv.x, _Fill));
                float rim = step(0.5h, i.uv.y) * _Edge.a;
                return float4(lerp(c.rgb, _Edge.rgb, rim), max(c.a, rim));
            }
            ENDHLSL
        }
    }
}
