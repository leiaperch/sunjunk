Shader "Coop/Wave"
{
    // Onde au sol ou lame d'un coup. uv.x : du bord intérieur au bord extérieur ; uv.y : tour de l'arc.
    Properties { [PerRendererData] _BaseColor ("Teinte, présence", Color) = (1,1,1,1) [PerRendererData] _Band ("Épaisseur, demi-angle, tête, traîne", Vector) = (0.3,3.1416,2,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -3,-3
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Lumiere.hlsl"
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Band)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float2 lit : TEXCOORD1; float4 c : COLOR; };
            V Vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float4 band = UNITY_ACCESS_INSTANCED_PROP(Props, _Band);
                float whole = step(1.5, band.z);
                // La lame occupe tout le maillage, de la traîne à la tête : ses pointes restent lisses.
                float turn = lerp(lerp(band.w, band.z, i.uv.y), i.uv.y, whole), a = (turn * 2 - 1) * band.y;
                // Croissant : effilé côté traîne, ventru puis pointu à la tête.
                float rise = i.uv.y;
                float crescent = 2.3 * rise * rise * sqrt(1 - rise) + 0.35 * rise * (1 - rise);
                float wide = band.x * lerp(crescent, 0.86 + 0.14 * sin(a * 5 + band.x * 7), whole), u = i.uv.x;
                float r = 1 - wide * (1 - u);
                // L'onde se dresse en bourrelet penché vers l'avant ; la lame se bombe autour de son tranchant.
                float hump = lerp(sin(u * 3.1416) * 0.16, pow(u, 1.6) * saturate((1 - u) * 5) * 0.4, whole);
                float3 ws = TransformObjectToWorld(float3(sin(a) * r, hump * wide, cos(a) * r));
                float3 out_ = TransformObjectToWorldDir(float3(sin(a), 0, cos(a)));
                o.lit = float2(dot(normalize(out_ + float3(0, 0.7, 0)), GetMainLight().direction), whole);
                o.cs = TransformWorldToHClip(ws); o.uv = float4(u, a, rise, wide); o.c = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float u = i.uv.x, whole = i.lit.y;
                // Filaments : couchés le long de la lame, rayonnants dans l'onde.
                float2 grain = lerp(float2(u * 9, i.uv.y * 2.2 - _Time.y * 7), float2(u * 2.4 - _Time.y * 2, i.uv.y * 9), whole);
                grain += (CoopNoise(grain * 0.8 + 11) - 0.5) * 1.3;
                float fibre = CoopNoise(grain) * 0.5 + CoopNoise(grain * 2.1 + 5) * 0.32 + CoopNoise(grain * 4.7 + 2) * 0.18;
                float body = smoothstep(0, 0.9, u) * smoothstep(1, 0.955, u);
                float a = body * saturate((fibre - 0.62 + u * 0.75 + (i.c.a - 1) * 0.75) * 1.9) * lerp(smoothstep(0, 0.4, i.uv.z) * smoothstep(1, 0.86, i.uv.z), 1, whole) * saturate(i.c.a * 2);
                float edge = smoothstep(0.7, 0.93, u) * lerp(1, 0.6, whole);
                float3 c = i.c.rgb * lerp(1, 0.78 + 0.4 * smoothstep(-0.4, 0.8, i.lit.x), whole);
                c = lerp(c, float3(1, 0.98, 0.9), saturate(edge * (0.55 + fibre * 0.6)));
                return float4(c * a, a * 0.9);
            }
            ENDHLSL
        }
    }
}
