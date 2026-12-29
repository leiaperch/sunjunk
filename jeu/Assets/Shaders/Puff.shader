Shader "Coop/Puff"
{
    Properties { [PerRendererData] _BaseColor ("Teinte", Color) = (1,1,1,1) _Unlit ("Sans ombre", Range(0,1)) = 0 [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Profondeur", Float) = 4 [Enum(UnityEngine.Rendering.CullMode)] _Side ("Faces", Float) = 2 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZTest [_Test] Cull [_Side]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Unlit, _Test, _Side;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.cs = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float lit = smoothstep(-0.3h, 0.8h, dot(n, GetMainLight().direction));
                float3 light = lerp(_CoopGround.rgb, _CoopSky.rgb, n.y * 0.5h + 0.5h) + _CoopSun.rgb * lit;
                return float4(i.c.rgb * lerp(light, float3(1.1, 1.1, 1.1), _Unlit), 1);
            }
            ENDHLSL
        }
    }
}
