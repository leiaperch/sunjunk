#ifndef COOP_VISAGE
#define COOP_VISAGE
// Yeux dessinés et mimiques des champions. Repère de la tête en mètres : x vers sa droite, y vers le haut, z devant.

float3 FacePlace(float3 ws) { float4 p = float4(ws, 1); return float3(dot(_FaceX, p), dot(_FaceY, p), dot(_FaceZ, p)); }
float Near(float2 p, float2 c, float r) { float2 d = (p - c) / r; return exp(-dot(d, d)); }

/// 1 sur la peau du visage, 0 ailleurs : le relief s'y efface, il soulignerait les coutures de la texture.
float Skin(float3 q)
{
    float2 c = float2(0, (_Eye0.y + _Mouth.y) * 0.5), d = (q.xy - c) / float2(0.105, 0.115);
    return _Eye0.w > 0 ? smoothstep(1.15, 0.8, length(d)) * smoothstep(0, 0.035, q.z) : 0;
}

/// Déplacement d'un point de la peau, en monde : sourcils, coins de la bouche, menton.
float3 Grimace(float3 q)
{
    if (_Eye0.w <= 0) return 0;
    float front = smoothstep(0.03, 0.06, q.z);
    float3 d = 0;
    d.y += _BrowDo.x * Near(q.xy, _Brow0.xy, 0.017) + _BrowDo.y * Near(q.xy, _Brow0.zw, 0.017) + _BrowDo.z * Near(q.xy, _Brow1.xy, 0.017) + _BrowDo.w * Near(q.xy, _Brow1.zw, 0.017);
    d.xy += _MouthDo.x * Near(q.xy, _Mouth.xy, 0.018) * float2(0.45, 1) + _MouthDo.y * Near(q.xy, _Mouth.zw, 0.018) * float2(-0.45, 1);
    d.y -= _MouthDo.z * smoothstep(0, -0.03, q.y - (_Mouth.y + _Mouth.w) * 0.5 + 0.004);
    d *= front;
    return (_FaceX.xyz * d.x + _FaceY.xyz * d.y + _FaceZ.xyz * d.z) / max(1e-5, dot(_FaceY.xyz, _FaceY.xyz));
}

float4 Eye(float3 q, float4 at, float open, inout float3 n, inout float glint)
{
    float side = sign(at.x), hw = at.w, tall = _EyeTone.w, squint = _EyeDo.z, happy = _EyeDo.w;
    float u = (q.x - at.x) * side / hw, v = (q.y - at.y) / hw - 0.09 * u, aa = max(fwidth(v), 0.004) * 0.8;
    float3 ahead = normalize(_FaceZ.xyz);
    float gate = step(at.z - 0.05, q.z) * step(q.z, at.z + 0.022) * smoothstep(0.02, 0.2, dot(n, ahead));
    // Arrondi lisse à la place des paupières sculptées de l'œil d'origine.
    float round = smoothstep(1.75, 1.05, length(float2(u / 1.12, v / 0.95))) * gate;
    float3 ball = float3(side * (0.22 + 0.3 * u), 0.1 + 0.16 * v, 1);
    n = normalize(lerp(n, normalize(_FaceX.xyz * ball.x + _FaceY.xyz * ball.y + _FaceZ.xyz * ball.z), round * 0.88));
    if (gate <= 0 || abs(u) > 1.6 || abs(v) > 1.6) return 0;

    float s = saturate(1 - u * u), arch = pow(max(s, 1e-4), 0.6);
    float up = tall * arch, low = -tall * 0.72 * s * (1 - 0.55 * squint) + happy * 0.3 * tall * s;
    float shut = lerp(-tall * 0.42 * s, tall * 0.42 * s, happy), lid = lerp(shut, up * (1 - 0.32 * squint), open);
    float inside = smoothstep(-aa, aa, lid - v) * smoothstep(-aa, aa, v - low) * step(abs(u), 1);

    float2 g = float2(_Gaze.x * side * 0.25, _Gaze.y * 0.12 + 0.05 * open), d = float2(u, v) - g;
    float r = length(d), size = 0.14 + 0.667 * tall;
    float3 ink = float3(0.022, 0.008, 0.03);
    float3 iris = _EyeTone.rgb * lerp(1.45, 0.55, smoothstep(-size * 0.8, size * 0.8, d.y));
    iris = lerp(iris, _EyeTone.rgb * 0.22, smoothstep(size * 0.76, size * 0.98, r));
    iris = lerp(iris, ink, 1 - smoothstep(size * 0.5 - aa, size * 0.5 + aa, r));
    float3 ball3 = lerp(float3(0.42, 0.33, 0.42), float3(0.83, 0.79, 0.79), smoothstep(0, 0.5, lid - v)) * lerp(1, 0.72, u * u);
    float3 look = lerp(ball3, iris * lerp(0.45, 1, smoothstep(0.02, 0.42, lid - v)), 1 - smoothstep(size - aa, size + aa, r));
    look = lerp(look, float3(0.72, 0.36, 0.34), smoothstep(-0.84, -0.97, u));
    float2 spark = d - float2(-0.17 * side, 0.2);
    glint = max(glint, inside * gate * (1 - smoothstep(0.1 - aa, 0.1 + aa, length(spark))));
    glint = max(glint, inside * gate * 0.3 * (1 - smoothstep(0.06 - aa, 0.06 + aa, length(d - float2(0.2 * side, -0.2)))));

    // Trait de cils sur la paupière, prolongé vers la tempe, pli au-dessus et trait fin en bas.
    float wing = 1.02 + _Gaze.w, rise = max(0, u - 1) * 0.55, thick = _Gaze.z * lerp(0.55, 1.15, smoothstep(-0.9, 0.7, u)) * smoothstep(wing, 0.86, u) * smoothstep(-1.03, -0.8, u);
    float over = v - rise - lid, lash = smoothstep(-0.035 - aa, -0.035 + aa, over) * smoothstep(thick + aa, thick - aa, over) * step(0.012, thick);
    float fold = (1 - smoothstep(0.02, 0.05 + aa, abs(v - lid - 0.24 * arch))) * smoothstep(1, 0.6, abs(u)) * 0.2 * open;
    float rim = (1 - smoothstep(0.015, 0.045 + aa, abs(v - low))) * smoothstep(1.02, 0.7, abs(u)) * 0.3 * step(low, lid);
    float a = max(max(max(lash, inside), max(fold, rim)), 0.2 * smoothstep(1.45, 0.95, length(float2(u, (v - 0.1) / (tall + 0.2)))));
    float3 c = lerp(ink * 5, look, inside);
    c = lerp(c, ink, lash);
    return float4(c, a * gate);
}

float4 Eyes(float3 q, inout float3 n, inout float glint) { return q.x * _Eye0.x > 0 ? Eye(q, _Eye0, _EyeDo.x, n, glint) : Eye(q, _Eye1, _EyeDo.y, n, glint); }
#endif
