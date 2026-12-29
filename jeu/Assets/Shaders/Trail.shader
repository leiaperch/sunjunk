Shader "Coop/Trail"
{
    // Traînée d'un TrailRenderer : cœur clair, bords fondus. uv.y traverse le ruban.
    Properties { _BaseColor ("Teinte", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            V Vert(float4 p : POSITION, float2 uv : TEXCOORD0, float4 c : COLOR) { V o; o.cs = TransformObjectToHClip(p.xyz); o.uv = uv; o.c = c * _BaseColor; return o; }
            float4 Frag(V i) : SV_Target
            {
                float mid = saturate(1 - abs(i.uv.y * 2 - 1)), body = mid * mid * (3 - 2 * mid), core = pow(mid, 5) * i.c.a;
                float a = body * i.c.a;
                return float4(lerp(i.c.rgb, 1, core * 0.8) * a + core * 0.25, a * 0.85);
            }
            ENDHLSL
        }
    }
}
