Shader "Coop/Smoke"
{
    // Bouffée face caméra, éclairée par sa carte de relief. Alpha de la teinte : 1 à la naissance, 0 à la fin.
    Properties { [PerRendererData] _BaseColor ("Teinte, reste de vie", Color) = (1,1,1,1) _MainTex ("Relief (RG), épaisseur (B), présence (A)", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 sun : TEXCOORD1; float3 up : TEXCOORD2; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float4x4 m = GetObjectToWorldMatrix();
                float3 centre = m._m03_m13_m23, x = m._m00_m10_m20; float size = length(x);
                o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                // Le lacet de l'instance fixe le roulis de départ et le dessin choisi.
                float start = atan2(x.z, x.x), roll = start + (1 - o.c.a) * (frac(start * 5.1) > 0.5 ? 0.9 : -0.9), s, k; sincos(roll, s, k);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, back = UNITY_MATRIX_V[2].xyz;
                float3 rx = right * k + up * s, ry = up * k - right * s;
                float3 ws = centre + (rx * i.p.x + ry * i.p.y) * size * 1.55;
                float4 near = TransformWorldToHClip(ws + back * size);
                o.cs = TransformWorldToHClip(ws); o.cs.z = near.z / near.w * o.cs.w;
                float pick = floor(frac(abs(start) * 7.3) * 4);
                o.uv = (i.p.xy * 0.49 + 0.5 + float2(fmod(pick, 2), floor(pick * 0.5))) * 0.5;
                float3 sun = GetMainLight().direction;
                o.sun = float3(dot(sun, rx), dot(sun, ry), dot(sun, back)); o.up = float3(rx.y, ry.y, back.y); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float4 map = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 n; n.xy = (map.rg * 2 - 1) * 0.72; n.z = sqrt(saturate(1 - dot(n.xy, n.xy)));
                float gone = 1 - i.c.a;
                float a = map.a * saturate((map.b - gone * 0.8 + 0.06) * 2) * saturate(i.c.a * 2.4) * 0.92;
                float lit = smoothstep(-0.35, 0.9, dot(n, i.sun));
                float3 light = lerp(_CoopGround.rgb, _CoopSky.rgb, dot(n, i.up) * 0.5 + 0.5) + _CoopSun.rgb * lit;
                // Les bords minces laissent passer le soleil.
                float3 c = i.c.rgb * light + _CoopSun.rgb * i.c.rgb * (1 - map.b) * 0.22;
                return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
