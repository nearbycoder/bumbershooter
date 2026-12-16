// How an umbrella is built, folds and takes the light. See BrollyLook.cs for model space and the per-instance vector.
//
// Cloth knows where it is when open (POSITION) and where it was cut from: u across the panel (-1 rib .. 0 middle .. 1 rib), s along the
// rib (0 crown .. 1 rim, more for frills), mid = angle of the panel's middle. Folding bends the ribs as arcs of constant length, and what
// cloth is left over between two ribs first bellies out, then wraps round the shaft. At fold 0 the sums cancel and give POSITION exactly.
#ifndef BROLLY_INCLUDED
#define BROLLY_INCLUDED

CBUFFER_START(UnityPerMaterial) float4 _Dome, _Link, _Body; float _Src, _Dst, _ZW; CBUFFER_END
UNITY_INSTANCING_BUFFER_START(Brollies) UNITY_DEFINE_INSTANCED_PROP(float4, _Inst) UNITY_INSTANCING_BUFFER_END(Brollies)
float _BrollyTime;

#define CLOTH 0
#define RIB 1
#define STRETCHER 2
#define SOLID 3
#define RUNNER 4
#define RIBBON 5
#define STRAP 6
#define LIGHT 7                 // coloured light thrown by the panes: s of the hem, v = how far it has fallen

#define HUB 0.02                // canopy radius at the crown
#define SHUT_LENGTH 0.92        // ribs telescope a little so the handle stays clear of the roll

struct A { float3 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V
{
    float4 p : SV_POSITION;
    float3 ws : TEXCOORD0;
    float4 cut : TEXCOORD1;             // metres from the panel's middle (or u on a ribbon), s, v (0 crown .. 1 hem), open radius
    float4 more : TEXCOORD2;            // mid, layer, part, showing (how far out of the fold above it this bit of a roll is)
    float4 inst : TEXCOORD3;
    half3 n : TEXCOORD4;
    float3 os : TEXCOORD5;
    half4 c : COLOR;
};

// the rib as an arc: radius and height at s
float2 Arc(float s, float f)
{
    float a0 = lerp(_Dome.x, 1.50, f), k = lerp(_Dome.y, 1.60, f) - a0; k = abs(k) < 0.03 ? 0.03 : k;
    float a = a0 + k * s, len = lerp(_Dome.z, SHUT_LENGTH, saturate(f));
    return float2(HUB, _Dome.w) + len / k * float2(sin(a) - sin(a0), cos(a) - cos(a0));
}
float Roll(float s) { float d = (s - 0.62) / 0.1; return 0.032 + 0.068 * smoothstep(0.0, 0.8, s) - 0.020 * exp(-d * d); }
float Wrap(float f) { return smoothstep(0.55, 1.0, f); }
// the hem is late: it trails behind the ribs when shutting (w >= 0) and lingers inside when opening (w < 0)
float Late(float f, float s, float w) { float g = saturate(f); return f - (w < 0 ? -1 : 1) * 1.3 * g * (1 - g) * s * s; }

float3 Bend(float3 open, float u, float s, float mid, float f, float4 inst)
{
    float t = _BrollyTime, loose = 1 - abs(u), w = abs(inst.w), half0 = _Link.z;
    float around = mid + u * half0; open.y += w * s * s * (0.018 + 0.05 * loose) * (sin(around * 3 + t * 6.1 + inst.z * 40) * 0.6 + sin(s * 7 - t * 9.3 + around * 5 + inst.z * 17) * 0.4);
    f = Late(f, s, inst.w);
    s = s > 1 ? 1 + (s - 1) * lerp(1, 0.45, saturate(f)) : s;
    float r0 = length(open.xz), keep = 1 - saturate(f); keep *= keep;
    float2 rib = Arc(s, f), was = Arc(s, 0);
    float r = rib.x + (r0 - was.x) * keep, y = rib.y + (open.y - was.y) * keep;
    float wrap = Wrap(f), roll = Roll(min(s, 1)), cut = r0 * sin(half0), now = max(r, roll) * sin(half0);
    float spare = sqrt(max(0, cut * cut - now * now)) * smoothstep(0, 0.25, f);
    r = max(r, roll) + spare * sin(loose * 1.5708) * (1 - wrap) * 0.85 + wrap * loose * (0.014 + 0.05 * s);
    float turn = wrap * loose * min(spare * 9, 2.3);
    float angle = mid + u * half0 + turn;
    return float3(sin(angle) * r, y - spare * loose * (1 - wrap) * 0.12, cos(angle) * r);
}

float RunnerY(float f) { float2 j = Arc(_Link.x, f); float x = j.x - 0.03; return j.y - sqrt(max(0.0004, _Link.y * _Link.y - x * x)); }

V vert(A i)
{
    UNITY_SETUP_INSTANCE_ID(i);
    V o; float4 inst = UNITY_ACCESS_INSTANCED_PROP(Brollies, _Inst); int part = (int)(i.a.w + 0.5);
    float u = i.a.x, s = i.a.y, mid = i.a.z, t = _BrollyTime, w = abs(inst.w), f = inst.x;
    float breath = sin(t * 2.7 + inst.z * 31); f += w * 0.03 * breath + _Body.z * (1 - saturate(f)) * (0.5 + 0.5 * sin(t * 3.1 + inst.z * 50)) * (0.4 + 0.6 * w);
    float3 p = i.p, n = i.n; float showing = 1;
    float4x4 m = GetObjectToWorldMatrix(); float size = length(m._m01_m11_m21);

    if (part == CLOTH)
    {
        float3 along = normalize(cross(i.t.xyz, i.n)) * _Dome.z; float e = 0.02;
        p = Bend(i.p, u, s, mid, f, inst);
        float side = u > 0.5 ? -e : e;                                                   // never step over the fold line at the panel's middle or past a rib
        float3 pu = (Bend(i.p + i.t.xyz * (i.t.w * side), u + side, s, mid, f, inst) - p) / side, ps = Bend(i.p + along * e, u, s + e, mid, f, inst) - p;
        n = normalize(cross(ps, pu)); if (dot(n, n) < 0.5) n = i.n;
        float fs = Late(f, s, inst.w), wrap = Wrap(fs), hidden = 1 - 0.785 / max(0.8, min(i.b.z * sin(_Link.z) * 9, 2.3));
        showing = lerp(1, (1 - abs(u) - hidden) / (1 - hidden), wrap);
    }
    else if (part == RIB)
    {
        float3 at = Bend(i.p, u, s, mid, f, inst), down = normalize(Bend(i.p, u, s + 0.03, mid, f, inst) - at); float g = mid + u * _Link.z; float3 side = float3(cos(g), 0, -sin(g)), under = cross(side, down);
        n = normalize(side * i.n.x + under * i.n.y); p = at + (side * i.n.x + under * (i.n.y + 1.0)) * i.b.z;                          // a little below the cloth, or its straight pieces would graze through the curve
    }
    else if (part == STRETCHER)
    {
        float2 j = Arc(_Link.x, f); float y = RunnerY(f); float3 dir = float3(sin(mid), 0, cos(mid)), side = float3(dir.z, 0, -dir.x);
        float3 a = dir * 0.03 + float3(0, y, 0), b = dir * max(j.x, 0.034) + float3(0, j.y - 0.012, 0), under = normalize(cross(b - a, side));
        n = normalize(side * i.n.x + under * i.n.y); p = lerp(a, b, s) + (side * i.n.x + under * i.n.y) * i.b.z;
    }
    else if (part == LIGHT)
    {   // away from the sun, though never upwards, and only while it is open
        float3 away = float3(dot(_KeyDir.xyz, m._m00_m10_m20), dot(_KeyDir.xyz, m._m01_m11_m21), dot(_KeyDir.xyz, m._m02_m12_m22)) / -size, fall = normalize(-float3(m._m10, m._m11, m._m12));
        showing = saturate(1 - f * 1.6); p = Bend(i.p, u, s, mid, f, inst); p += normalize(normalize(away) * 0.55 + fall + n * 0.22) * (i.b.x * 2.1 * showing);
    }
    else if (part == RUNNER) p.y += RunnerY(f) - RunnerY(0);
    else if (part == RIBBON)
    {   // hangs from the canopy at s = i.b.x: first away along the shaft, then wherever down is
        float3 root = Bend(float3(sin(mid) * i.b.z, i.b.w, cos(mid) * i.b.z), 1, i.b.x, mid - _Link.z, f, inst), out0 = float3(sin(mid), 0, cos(mid)), across = float3(out0.z, 0, -out0.x);
        float3 fall = normalize(-float3(m._m10, m._m11, m._m12)), dir = normalize(lerp(float3(0, -1, 0) + out0 * 0.12, fall + out0 * 0.5, saturate(s * 1.6) * (fall.y > 0 ? 1 : 0.35)));
        float shut = saturate(f), sway = s * (0.06 + 0.12 * w); dir = normalize(dir - out0 * (0.28 * shut));                        // rolled up they curl in beside the roll
        p = root + dir * (s * i.p.y * (1 - 0.6 * shut)) + (across * sin(t * 2.6 - s * 6 + mid * 2 + inst.z * 20) + out0 * sin(t * 2.1 - s * 5 + mid * 3 + inst.z * 9)) * sway + across * (u * i.p.x * (1 - 0.75 * s));
        n = normalize(out0 + across * u * 0.6);
    }
    else if (part == STRAP) p.xz *= smoothstep(0.82, 0.97, f);

    o.ws = mul(m, float4(p, 1)).xyz; o.p = TransformWorldToHClip(o.ws);
    o.c = half4(BLinear(i.c.rgb), i.c.a);
    if (part != CLOTH && part != RIBBON && part != LIGHT)
    {   // thin things never get thinner than a pixel; they fade into the air instead
        float pixel = o.p.w * 2 / (abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y) / size, need = pixel * 0.55 - i.b.z;
        if (need > 0 && i.b.z > 0) { p += n * need; o.ws = mul(m, float4(p, 1)).xyz; o.p = TransformWorldToHClip(o.ws); showing = saturate(i.b.z / (pixel * 0.55)); }
    }
    o.n = (half3)normalize(mul((float3x3)m, n)); o.os = p + inst.z * 7;
    o.cut = float4(part == CLOTH || part == LIGHT ? u * _Link.z * i.b.z : u, s, i.b.x, i.b.z); o.more = float4(mid, i.b.y, i.a.w, showing); o.inst = inst;
    return o;
}

#include "BrollyCloth.hlsl"

// Cloth: gouache outside, stained light inside.
half3 LightCloth(Cloth k, At a, half3 outward, half3 v, float3 ws, half shut, half showing)
{
    half facing = dot(outward, v); half under = smoothstep(0.02h, -0.02h, facing); half3 n = facing < 0 ? -outward : outward;
    half4 paint = SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, float2(a.x * 0.8 + a.panel * 0.37, a.y * 0.42 + a.panel * 0.21) + a.seed * 3); half brush = paint.g * 0.6h + paint.a * 0.4h;
    half rib = saturate((1 - abs(a.u)) * a.s * 9.0), crown = smoothstep(0.0h, 0.22h, a.s);
    half fold = lerp(1.0h, 0.38h + 0.62h * smoothstep(0.0h, 0.75h, showing), shut);

    half3 top = BShade(k.col, n, v, ws, fold, 1, brush, 0.35h * k.gloss) + k.col * _AmbSky.rgb * (0.35h * shut * fold);
    half sky = saturate(outward.y * 0.5h + 0.55h), key = saturate(dot(outward, (half3)_KeyDir.xyz) * 0.8h + 0.2h), glow = pow(saturate(dot(-v, (half3)_SunDir.xyz)), 5.0h);
    half3 light = _AmbSky.rgb * (sky * 1.2h) + _KeyLight.rgb * (key * 0.8h) + _SunGlow.rgb * (glow * 1.1h) + _Flash.rgb;
    light = lerp(dot(light, half3(0.3h, 0.5h, 0.2h)), light, 0.5h);                                      // the cloth keeps its own colour whatever the sky does
    half3 dye = k.col * (0.5h + 0.5h * k.col) * half3(1.06h, 1.0h, 0.94h);
    half shadow = (0.50h + 0.50h * smoothstep(0.0h, 1.0h, rib)) * (0.55h + 0.45h * crown);
    half3 through = dye * light * (k.thin * shadow * lerp(1.15h, 0.25h, shut)) * (0.80h + 0.40h * brush);
    half white = min(through.r, min(through.g, through.b)); through -= max(0.0h, white - 0.5h) * 0.7h;          // pale cloth glows, it does not burn out
    half3 inside = through + k.col * (_AmbGround.rgb * (0.42h * fold) + 0.05h) + BRim(n, v, 0.6h);
    return lerp(top + through * 0.22h, inside, under);
}

half4 frag(V i) : SV_Target
{
    half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); int part = (int)(i.more.z + 0.5);
    half shut = saturate((i.inst.x - 0.5h) * 2.0h), alpha = 1; half3 c;
#if defined(K9)
    if (part == LIGHT) return half4(Thrown(i.cut.x / (_Link.z * i.cut.w), i.cut.z, round(i.more.x / (2 * _Link.z))) * (_KeyLight.rgb * 0.35h + 0.45h) * (smoothstep(0.0h, 0.7h, abs(dot(n, v))) * i.more.w * BAir(i.ws)), 0);
#endif
    if (part == CLOTH || part == RIBBON)
    {
        At a = Where(i.cut, i.more, i.inst, part == RIBBON, n, v); Cloth k = Cut(a);
        clip(k.alpha - 0.004h);
        c = LightCloth(k, a, n, v, i.ws, shut, i.more.w) + k.emit;
        alpha = k.alpha;
    }
    else
    {
        n = dot(n, v) < 0 ? -n : n; half gloss = i.c.a;
        c = BShade(i.c.rgb, n, v, i.ws, 1, 1, BBrush(i.os * 0.9), 0.5h);
        half spec = pow(saturate(dot(n, normalize(v + (half3)_KeyDir.xyz))), 24.0h); half3 r = reflect(-v, n);
        c += (_KeyLight.rgb * (spec * 0.9h) + BSky(r) * i.c.rgb * 0.5h) * gloss;
        c = lerp(BFog(half3(0, 0, 0), i.ws) + c * 0.55h, c, i.more.w);
    }
    half flash = saturate(i.inst.y); c = lerp(c * (1 + flash), half3(2.2h, 2.1h, 1.9h), flash * flash * flash * 0.92h);   // a little is a gleam, all of it is a bang
    c = BFog(c, i.ws);
    return half4(c * alpha, alpha);
}
#endif
