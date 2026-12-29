Shader "Coop/Water"
{
    Properties
    {
        _Deep ("Fond", Color) = (0.05,0.62,0.76,1)
        _Shallow ("Bord", Color) = (0.36,0.93,0.84,1)
        _Foam ("Écume", Color) = (0.95,1,0.96,1)
        _Wet ("Sable mouillé", Color) = (0.94,0.52,0.46,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+11" }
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
                float4 _Deep, _Shallow, _Foam, _Wet;
            CBUFFER_END
            // uv.x : distance au centre, 1 sur la rive ; uv.y : tour.
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 p = i.ws.xz;
                float t = _Time.y;
                float lap = 0.02 * sin(t * 1.3 + i.uv.y * 19) + 0.015 * sin(t * 2.1 + i.uv.y * 31);
                float r = i.uv.x + lap;
                float3 colour = lerp(_Deep.rgb, _Shallow.rgb, smoothstep(0.35, 0.9, r + (CoopNoise(p * 0.6) - 0.5) * 0.3));
                float a = CoopNoise(p * 1.7 + float2(t * 0.35, -t * 0.22)), b = CoopNoise(p * 1.7 + float2(-t * 0.28, t * 0.31) + 9);
                float net = 1 - smoothstep(0.02, 0.09, abs(a - b));
                colour = lerp(colour, _Foam.rgb, net * 0.28 * smoothstep(0.1, 0.5, CoopNoise(p * 0.45 + 3)));
                float foam = smoothstep(0.915, 0.925, r) + (1 - smoothstep(0.006, 0.016, abs(r - 0.84 - 0.03 * sin(t * 0.9 + i.uv.y * 12.6)))) * 0.55;
                colour = lerp(colour, _Foam.rgb, saturate(foam));
                colour = lerp(colour, _Wet.rgb, step(0.985, r));
                colour *= CoopLight(float3(0, 1, 0), i.ws);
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
                float4 _Deep, _Shallow, _Foam, _Wet;
            CBUFFER_END
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
