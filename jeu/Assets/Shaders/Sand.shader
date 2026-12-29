Shader "Coop/Sand"
{
    Properties
    {
        _Low ("Creux", Color) = (1,0.62,0.69,1)
        _High ("Crête", Color) = (1,0.85,0.54,1)
        _Deep ("Rides", Color) = (1,0.5,0.61,1)
        _Far ("Lointain", Color) = (0.65,0.42,0.88,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Low, _High, _Deep, _Far;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 p = i.ws.xz;
                float wide = CoopNoise(p * 0.085 + 7) * 0.65 + CoopNoise(p * 0.21) * 0.35;
                float warp = CoopNoise(p * 0.32) * 4.2 + CoopNoise(p * 0.9) * 0.7;
                float wave = dot(p, float2(1.15, 2.05)) + warp;
                float ripple = sin(wave * 1.55);
                float path = saturate(i.c.r);
                float soft = 1 - path * 0.65;
                float crest = smoothstep(0.35, 0.95, ripple) * soft * smoothstep(0.25, 0.6, CoopNoise(p * 0.13 + 3));
                float3 colour = lerp(_Low.rgb, _High.rgb, smoothstep(0.3, 0.72, wide + path * 0.22));
                colour = lerp(colour, _Deep.rgb, crest * 0.34h);
                colour = lerp(colour, _High.rgb * 1.08h, smoothstep(0.75, 1, sin(wave * 1.55 + 0.9)) * soft * 0.35h);
                colour = lerp(colour, _Far.rgb, saturate(i.c.g) * 0.75h);
                float grain = CoopHash(floor(p * 26));
                colour *= 0.985h + 0.03h * grain;
                float3 n = normalize(i.n + float3(-1.15, 0, -2.05) * cos(wave * 1.55) * 0.055h * soft);
                colour *= CoopLight(n, i.ws);
                return float4(CoopHaze(colour, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Profondeur" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Low, _High, _Deep, _Far;
            CBUFFER_END
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
