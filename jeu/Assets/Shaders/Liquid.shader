Shader "Coop/Liquid"
{
    // Peinture et eau : reflets nets, bord lumineux, nappe qui se déchire avec _Melt.
    Properties { [PerRendererData] _BaseColor ("Teinte", Color) = (1,1,1,1) _Melt ("Déchirure", Range(0,1)) = 0 _Clear ("Transparence du bord", Range(0,1)) = 0.35 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+25" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Melt, _Clear;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 at : TEXCOORD2; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float3 p = i.p.xyz; p += i.n * 0.02 * sin(p.y * 9 + p.x * 7 - _Time.y * 14);
                o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.at = i.p.xyz;
                o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor) * float4(i.c.rgb, 1); return o;
            }
            float4 Frag(V i, float face : VFACE) : SV_Target
            {
                float grain = CoopNoise(float2(atan2(i.at.x, i.at.z) * 5, i.at.y * 3 + 3));
                // Les trous s'ouvrent par le haut, où la nappe est la plus mince.
                clip(_Melt > 0 ? grain - _Melt * (0.55 + 0.75 * i.at.y) : 1);
                float3 view = normalize(GetWorldSpaceViewDir(i.ws)), n = normalize(i.n) * (face < 0 ? -1 : 1);
                n = normalize(n + (float3(CoopNoise(i.ws.xy * 3 + _Time.y * 2), CoopNoise(i.ws.yz * 3 + 9), CoopNoise(i.ws.zx * 3 - _Time.y * 2)) - 0.5) * 0.7);
                Light sun = GetMainLight();
                float f = saturate(dot(n, view)), through = pow(saturate(dot(-view, sun.direction) * 0.5 + 0.5), 2), shine = saturate(dot(n, normalize(sun.direction + view)));
                float3 c = i.c.rgb * CoopLight(n, i.ws) * (0.92 + 0.5 * through);
                c = lerp(c, lerp(i.c.rgb, 1, 0.55) * 1.05, pow(1 - f, 2.5) * _Clear * 1.6);
                c += (smoothstep(0.93, 0.965, shine) * 0.75 + pow(shine, 16) * 0.22) * _CoopSun.rgb;
                return float4(CoopHaze(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
