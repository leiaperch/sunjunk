Shader "Coop/Paint"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [Normal] _BumpMap ("Relief des champions", 2D) = "bump" {}
        _Gloss ("Brillance", Range(0,1)) = 0.35
        [MainColor] _BaseColor ("Teinte", Color) = (1,1,1,1)
        _Flash ("Éclat (couleur, force)", Color) = (1,1,1,0)
        _Charge ("Soleil dans les cornes", Range(0,1)) = 0
        _Horn ("Couleur des cornes", Color) = (1,0.62,0.1,1)
        _Rim ("Liseré", Range(0,2)) = 1
        _Team ("Liseré de camp (couleur, force)", Color) = (1,0.23,0.36,0)
        _Fade ("Présence", Range(0,1)) = 1
        _Puff ("Airbags gonflés, vides sous 0", Range(-1,2)) = 0
        _SkinHair ("Tenue sur les cheveux", Range(0,1)) = 1
        _SkinFrom0 ("Tenue : de", Color) = (1,1,1,1)
        _SkinFrom1 ("de", Color) = (1,1,1,1)
        _SkinFrom2 ("de", Color) = (1,1,1,1)
        _SkinFrom3 ("de", Color) = (1,1,1,1)
        _SkinTo0 ("vers", Color) = (1,1,1,1)
        _SkinTo1 ("vers", Color) = (1,1,1,1)
        _SkinTo2 ("vers", Color) = (1,1,1,1)
        _SkinTo3 ("vers", Color) = (1,1,1,1)
        [HideInInspector] _FaceX ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _FaceY ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _FaceZ ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Eye0 ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Eye1 ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _EyeTone ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _EyeDo ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Gaze ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Brow0 ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Brow1 ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _BrowDo ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _Mouth ("Visage", Vector) = (0,0,0,0)
        [HideInInspector] _MouthDo ("Visage", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Lumiere.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseColor, _Flash, _Horn, _Team; float4 _SkinFrom0, _SkinFrom1, _SkinFrom2, _SkinFrom3, _SkinTo0, _SkinTo1, _SkinTo2, _SkinTo3; float _Charge, _Rim, _Fade, _SkinHair;
            float _Puff, _Gloss;
            // Visage : passage vers le repère de la tête, puis place et état des yeux, des sourcils et de la bouche (Face.cs).
            float4 _FaceX, _FaceY, _FaceZ, _Eye0, _Eye1, _EyeTone, _EyeDo, _Gaze, _Brow0, _Brow1, _BrowDo, _Mouth, _MouthDo;
        CBUFFER_END
        // Vert de sommet à 0 : tissu gonflable.
        // Vide, il rentre et se fripe.
        float3 Swell(float3 ws, float3 n, float4 c)
        {
            float crease = min(_Puff, 0) * 0.012 * sin(ws.y * 26 + ws.x * 9 + _Time.y * 34);
            return ws + n * ((_Puff * (_Puff < 0 ? 0.018 : 0.13) + crease) * (1 - step(0.5, c.g)) * (1 - c.a));
        }
        #include "Visage.hlsl"
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW
            #pragma shader_feature_local _ COOP_RELIEF
            #pragma multi_compile_local_fragment _ COOP_FADE
            #pragma multi_compile_local_fragment _ COOP_SKIN
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 horn : TEXCOORD1; float4 c : COLOR;
                #ifdef COOP_RELIEF
                    float4 t : TANGENT;
                #endif
            };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; float4 c : COLOR;
                #ifdef COOP_RELIEF
                    float4 t : TEXCOORD3; float3 face : TEXCOORD4;
                #endif
            };
            // Remplace une teinte en gardant l'écart de clarté du dessin.
            float3 Dye(float3 c, float3 source, float3 from, float3 to)
            {
                float a = max(max(source.r, source.g), source.b) + 0.001, b = max(max(from.r, from.g), from.b) + 0.001;
                float near = 1 - smoothstep(0.13, 0.22, distance(source / a, from / b));
                return lerp(c, to * clamp(a / b, 0.35, 1.3), near * smoothstep(0.02, 0.06, a));
            }
            V Vert(A i)
            {
                V o; o.n = TransformObjectToWorldNormal(i.n);
                o.ws = Swell(TransformObjectToWorld(i.p.xyz), o.n, i.c);
                #ifdef COOP_RELIEF
                    o.face = FacePlace(o.ws); o.ws += Grimace(o.face);
                #endif
                o.cs = TransformWorldToHClip(o.ws); o.uv = float4(TRANSFORM_TEX(i.uv, _BaseMap), i.horn); o.c = i.c;
                #ifdef COOP_RELIEF
                    o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                #endif
                return o;
            }
            float3 FacetNormal(float3 ws)
            {
                float3 view = GetWorldSpaceViewDir(ws), n = cross(ddx(ws), ddy(ws)) + view * 1e-6;
                return normalize(n * (dot(n, view) < 0 ? -1 : 1));
            }
            float3 Vivid(float3 c, float k) { return max(0, lerp(dot(c, float3(0.2126, 0.7152, 0.0722)).xxx, c, k)); }
            float4 Frag(V i) : SV_Target
            {
                #ifdef COOP_FADE
                    // Tramage à l'écran : la forme laisse voir l'action dessous sans transparence.
                    clip(_Fade - frac(52.9829189 * frac(dot(floor(i.cs.xy), float2(0.06711056, 0.00583715)))) * 0.999 - 0.0005);
                #endif
                // Une pointe repliée peut porter une normale nulle : celle de la facette la remplace.
                float3 n = dot(i.n, i.n) > 0.01 ? normalize(i.n) : FacetNormal(i.ws);
                #ifdef COOP_RELIEF
                    float3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy));
                    bump.xy *= 1 - 0.92 * Skin(i.face);
                    if (dot(i.t.xyz, i.t.xyz) > 0.01) n = normalize(i.t.xyz * bump.x + cross(n, i.t.xyz) * i.t.w * bump.y + n * max(bump.z, 0.2));
                #endif
                float4 eye = 0; float glint = 0;
                #ifdef COOP_RELIEF
                    if (_Eye0.w > 0) eye = Eyes(i.face, n, glint);
                #endif
                float3 cloth = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb;
                #ifdef COOP_SKIN
                    float3 raw = cloth;
                    cloth = Dye(cloth, raw, _SkinFrom0.rgb, _SkinTo0.rgb);
                    cloth = Dye(cloth, raw, _SkinFrom1.rgb, _SkinTo1.rgb);
                    cloth = Dye(cloth, raw, _SkinFrom2.rgb, _SkinTo2.rgb);
                    cloth = Dye(cloth, raw, _SkinFrom3.rgb, _SkinTo3.rgb);
                    // Rouge de sommet à 0 : visage et cheveux.
                    cloth = lerp(raw, cloth, max(_SkinHair, step(0.5, i.c.r)));
                #endif
                float3 albedo = lerp(cloth, i.c.rgb, i.c.a) * _BaseColor.rgb;
                albedo = lerp(albedo, eye.rgb, eye.a);
                float3 view = normalize(GetWorldSpaceViewDir(i.ws));
                #ifdef COOP_RELIEF
                    // Ombre plus saturée que la lumière, puis brillance en deux lobes et liseré teinté par la matière.
                    Light sun = GetMainLight();
                    float cast = CoopShadow(i.ws), lit = smoothstep(-0.18, 0.62, dot(n, sun.direction)) * cast;
                    float3 fill = lerp(_CoopGround.rgb, _CoopSky.rgb, n.y * 0.5 + 0.5);
                    float3 colour = Vivid(albedo, lerp(1.28, 1.1, lit)) * (fill * 1.04 + _CoopSun.rgb * lit);
                    float shine = saturate(dot(n, normalize(sun.direction + view)));
                    colour += _CoopSun.rgb * (pow(shine, 22) * 0.16 + pow(shine, 90) * 0.34) * _Gloss * (cast * 0.7 + 0.3);
                    float halo = smoothstep(0.42, 0.95, 1 - saturate(dot(n, view))) * saturate(n.y * 0.55 + 0.6);
                    colour += _CoopRim.rgb * halo * _Rim * (albedo * 0.55 + 0.16) * (1 - eye.a);
                    colour = lerp(colour, 1, glint);
                #else
                float3 colour = albedo * CoopLight(n, i.ws);
                float edge = pow(1 - saturate(dot(n, view)), 3) * saturate(n.y * 0.6h + 0.5h);
                colour += _CoopRim.rgb * edge * _Rim;
                #endif
                // Segments de corne : rang dans uv2.x, masque dans uv2.y.
                #ifndef COOP_RELIEF
                float on = step(0.5h, i.uv.w) * step(i.uv.z - 0.0167h, _Charge);
                colour = lerp(colour, _Horn.rgb * (1.15h + 0.25h * sin(_Time.y * 5 + i.uv.z * 6)), on * 0.86h);
                #endif
                // Camp : le contour du corps prend la couleur de l'adversaire, plus large que le liseré du soleil.
                colour = lerp(colour, _Team.rgb * 1.25, smoothstep(0.2, 0.62, 1 - saturate(dot(n, view))) * _Team.a);
                colour = lerp(colour, _Flash.rgb, _Flash.a);
                return float4(CoopHaze(colour, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Ombre" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float4 p : POSITION, float3 n : NORMAL, float4 c : COLOR) : SV_POSITION
            {
                float3 up = TransformObjectToWorldNormal(n);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(Swell(TransformObjectToWorld(p.xyz), up, c), up, _LightDirection));
                return ApplyShadowClamping(cs);
            }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Profondeur" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION, float3 n : NORMAL, float4 c : COLOR) : SV_POSITION { return TransformWorldToHClip(Swell(TransformObjectToWorld(p.xyz), TransformObjectToWorldNormal(n), c)); }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
