Shader "Coop/Energy"
{
    // Volume lumineux : cœur blanc, bord coloré qui se fond, matière qui bouillonne puis se troue.
    Properties
    {
        [PerRendererData] _BaseColor ("Teinte, présence", Color) = (1,1,1,1)
        _Boil ("Remous", Range(0,0.5)) = 0.12 _Soft ("Fondu du bord", Range(0.05,1)) = 0.55 _White ("Cœur blanc", Range(0,2)) = 1
        _Freq ("Grain", Vector) = (2.2,2.2,2.2,0) _Flow ("Courant le long de Z", Float) = 0 _Cover ("Opacité", Range(0,1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Freq; float _Boil, _Soft, _White, _Flow, _Cover;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 view : TEXCOORD1; float3 at : TEXCOORD2; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float t = _Time.y; float3 p = i.p.xyz;
                p += i.n * _Boil * (sin(p.x * 5 + t * 9) + sin(p.y * 6 - t * 8 + 2) + sin(p.z * 5.5 + t * 10 + 4)) / 3;
                float3 ws = TransformObjectToWorld(p);
                o.cs = TransformWorldToHClip(ws); o.n = TransformObjectToWorldNormal(i.n); o.view = GetWorldSpaceViewDir(ws);
                o.at = i.p.xyz * _Freq.xyz - float3(0, 0, _Flow * t); o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor) * float4(i.c.rgb, 1); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float f = saturate(dot(normalize(i.n), normalize(i.view))), t = _Time.y * 1.6;
                float grain = (CoopNoise(i.at.xy + i.at.z + t) + CoopNoise(i.at.zy * 1.7 - i.at.x + 7 - t)) * 0.5;
                float hold = saturate((grain - (1 - i.c.a) * 0.95 + 0.12) * 6);
                float heat = saturate((f * f + (grain - 0.5) * 1.1) * _White) * saturate(i.c.a * 1.6);
                // Bord des trous plus chaud que la matière.
                heat = max(heat, (1 - hold) * hold * 2.4 * _White);
                float3 c = lerp(i.c.rgb * lerp(i.c.rgb, 1, 0.55), i.c.rgb, f); c = lerp(c, float3(1, 0.98, 0.88), smoothstep(0.35, 0.95, heat));
                float a = smoothstep(0, _Soft, f * f * 0.6 + f * 0.4) * hold;
                return float4(c * a, a * _Cover);
            }
            ENDHLSL
        }
    }
}
