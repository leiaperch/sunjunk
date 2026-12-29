Shader "Coop/Glow"
{
    // Lumière à bords fondus. Halo : carré dans le plan XY. Trait : carré étiré le long de l'axe Z, tourné vers la caméra.
    Properties { [PerRendererData] _BaseColor ("Teinte, force", Color) = (1,1,1,1) _Streak ("Trait", Range(0,1)) = 0 _Core ("Cœur blanc", Range(0,1)) = 0.5 _Pull ("Avancée vers la caméra", Float) = 0.5 _Cover ("Teinte posée sur le fond", Range(0,1)) = 0.7 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+80" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Streak, _Core, _Pull, _Cover;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float4x4 m = GetObjectToWorldMatrix();
                float3 centre = m._m03_m13_m23, along = m._m02_m12_m22, eye = _WorldSpaceCameraPos - centre;
                float3 side = cross(along, eye); side *= length(m._m00_m10_m20) / max(1e-4, length(side));
                float3 ws = _Streak > 0.5 ? centre + along * i.p.y + side * i.p.x : TransformObjectToWorld(i.p.xyz);
                float4 near = TransformWorldToHClip(ws + normalize(_WorldSpaceCameraPos - ws) * _Pull);
                o.cs = TransformWorldToHClip(ws); o.cs.z = near.z / near.w * o.cs.w;
                o.uv = i.p.xy; o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float glow, core;
                if (_Streak > 0.5)
                {
                    // Tête ronde vers +y, queue qui s'effile.
                    float t = i.uv.y * 0.5 + 0.5, wide = sqrt(t) * sqrt(saturate((1 - t) * 6));
                    float across = abs(i.uv.x) / max(0.02, wide);
                    glow = pow(saturate(1 - across), 1.6) * smoothstep(0, 0.55, t);
                    core = smoothstep(0.42, 0.08, across) * smoothstep(0.25, 0.85, t);
                }
                else
                {
                    float r = saturate(1 - length(i.uv));
                    glow = r * r * (0.55 + 0.45 * r); core = smoothstep(0.62, 1, r);
                }
                float a = saturate(glow * i.c.a);
                float3 c = lerp(i.c.rgb, float3(1, 0.98, 0.9), core * _Core);
                return float4(c * saturate(a * 1.35), a * _Cover);
            }
            ENDHLSL
        }
    }
}
