Shader "Coop/Puddle"
{
    // Flaque épaisse : uv.x va du centre (0) au bord (1), au-delà vient l'ombre de contact ; la normale du maillage pointe vers l'extérieur.
    Properties { _BaseColor ("Teinte", Color) = (1,1,1,1) _Gloss ("Reflets", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -2,-2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Lumiere.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float _Gloss;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float r : TEXCOORD0; float3 ws : TEXCOORD1; float3 side : TEXCOORD2; };
            V Vert(float4 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0)
            {
                V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws);
                o.r = uv.x; o.side = TransformObjectToWorldDir(n, false); o.side /= max(length(TransformObjectToWorldDir(float3(1, 0, 0), false)), 1e-4); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float soft = max(fwidth(i.r), 1e-4), inside = saturate((1 - i.r) / soft + 0.5);
                float2 at = i.ws.xz; float t = _Time.y * 0.35;
                // Pente d'une somme de houles obliques : lisse, sans grille.
                float3 hump = cos(float3(dot(at, float2(1.7, 0.6)), dot(at, float2(-0.9, 2.1)), dot(at, float2(2.9, -1.8))) + float3(0, 1.7, 4.1) + sin(at.yxy * 1.3) + t * float3(1, -1.3, 1.7));
                float2 wave = (hump.x * float2(1.7, 0.6) + hump.y * float2(-0.9, 2.1) + hump.z * float2(2.9, -1.8)) * 0.055;
                // Dessus presque plat, bord bombé.
                float bend = pow(saturate(i.r), 7);
                float3 n = normalize(float3(0, 1, 0) + i.side * bend * 2.1 + float3(wave.x, 0, wave.y) * 0.75 * (1 - bend));
                float3 view = normalize(GetWorldSpaceViewDir(i.ws)); Light sun = GetMainLight();
                float shade = CoopShadow(i.ws), shine = saturate(dot(n, normalize(sun.direction + view)));
                float3 deep = _BaseColor.rgb * _BaseColor.rgb * 0.45 + _BaseColor.rgb * 0.55;
                float3 c = lerp(_BaseColor.rgb, deep, 0.3 + smoothstep(0.35, 0.95, i.r) * 0.7) * CoopLight(n, i.ws);
                float3 up = reflect(-view, n);
                float cloud = smoothstep(0.5, 0.78, CoopNoise(up.xz * 3.1 + at * 0.22));
                float bounce = 0.1 + 0.45 * pow(1 - saturate(dot(n, view)), 3);
                c += _CoopSky.rgb * (0.1 + cloud) * bounce * _Gloss;
                c += _CoopSun.rgb * (smoothstep(0.955, 0.985, shine) * 0.9 + pow(shine, 24) * 0.25) * _Gloss * shade;
                float cast = 0.3 * saturate((1.12 - i.r) / 0.12);
                float a = lerp(cast * cast * 3, 1, inside) * _BaseColor.a;
                return float4(CoopHaze(lerp(_CoopGround.rgb * 0.25, c, inside), i.ws), a);
            }
            ENDHLSL
        }
    }
}
