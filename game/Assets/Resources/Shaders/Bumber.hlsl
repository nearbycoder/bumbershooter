// BUMBER.HLSL: the light, air and weather every Bumbershooter shader shares. Place.cs sets all globals each frame.
//
//   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
//   #include "Bumber.hlsl"
//
// The short way, for anything opaque (albedo is linear, n and v are unit length, v points at the camera, ao 1 = open):
//   half3 c = BShade(albedo, n, v, posWS, ao, BShadow(posWS), BBrush(posOS), wet);   lit, rimmed, wet, with the waterline, NOT fogged
//   c = BFog(c, posWS);                                                              last thing you do to an opaque or alpha blended colour
//   Additive things (sparks, streaks) use c *= BAir(posWS) instead of BFog.
//
// The pieces:
//   BSky(dir)            painted base colour of the sky in a direction: bands and glow, no clouds
//   BAir(posWS)          0..1 how much of a thing the mist lets through
//   BTone(ndl, brush)    the two-and-a-half tone ramp, 0..1
//   BBrush(p)            0..1 gouache brush strokes (mean .5), one texture read. Object space for things that move, world space for scenery
//   BShadow(posWS)       main light shadow. Needs  #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS  (without it: 1, free)
//   BGust(xz)            0..1 the gust crossing the water at this spot. Grass, ripples and cloth all use it, so they agree
//   BLinear(rgb)         vertex colours and hex colours are sRGB: make them linear
//   BKeys(vc, a, b, c)   vertex colour to linear albedo, key colours swapped (docs/DESIGN.md). a, b, c linear
//   BThrough(v, l)       0..1 light coming through thin stuff (leaves, canopies) when you look towards the light
//
// Globals you may read:  _BTime.x = Clock.Now   _BTime.z = wetness 0..1   _BTime.w = Place.Clearing 0..1
//   _BWind.xy = wind direction (xz, unit)   _BWind.z = m/s   _BWind.w = gust 0..1
//   _KeyDir.xyz = towards the light   _KeyLight.rgb   _AmbSky.rgb   _AmbGround.rgb   _RimLight.rgb   _SunDir.xyz = towards the glow in the sky
#ifndef BUMBER_INCLUDED
#define BUMBER_INCLUDED

#define _SHADOWS_SOFT_LOW 1     // our soft shadow is always the cheap one: no extra variants
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float4 _BTime, _BWind;
half4 _SkyTop, _SkyMid, _SkyLow, _SkyHaze, _SunGlow;   // _SunGlow.a = strength of the tight glow
float4 _SunDir;                                        // w = strength of the wide glow
float4 _KeyDir;
half4 _KeyLight, _AmbSky, _AmbGround, _AoTint, _RimLight;
float4 _Fog;                                           // x = 1 / metres, y = height falloff, z = most, w = clear metres in front
half4 _Flash;                                          // lightning: rgb light from the sky

TEXTURE2D(_BPaint); SAMPLER(sampler_BPaint);           // r brush strokes, g long strokes, b paper grain, a soft blotches. All tile, mean .5

half3 BLinear(half3 c) { return c * (c * (c * 0.305306h + 0.682171h) + 0.012523h); }

half3 BSky(float3 d)
{
    half h = saturate(d.y);
    half3 c = lerp(_SkyHaze.rgb, _SkyLow.rgb, smoothstep(0.0h, 0.14h, h));
    c = lerp(c, _SkyMid.rgb, smoothstep(0.07h, 0.40h, h));
    c = lerp(c, _SkyTop.rgb, smoothstep(0.30h, 0.95h, h));
    float s = dot(d, _SunDir.xyz);
    half wide = pow(saturate(s * 0.5 + 0.5), 7.0) * _SunDir.w * exp2(-h * 2.2h);
    c = lerp(c, _SunGlow.rgb, saturate(wide));
    return c + _SunGlow.rgb * (pow(saturate(s), 60.0) * _SunGlow.a) + _Flash.rgb * (0.30h + 0.45h * (1 - h));
}

half BAir(float3 p)
{
    float3 to = p - _WorldSpaceCameraPos; float d = max(0, length(to) - _Fog.w);
    float low = exp2(-max(0, p.y) * _Fog.y);
    return 1 - min(_Fog.z, 1 - exp2(-d * _Fog.x * (0.45 + 0.55 * low)));
}
half3 BFog(half3 c, float3 p)
{
    float3 d = normalize(p - _WorldSpaceCameraPos); half cool = 0.34h * saturate(0.75h - 0.75h * (half)dot(d, _SunDir.xyz)); d.y = abs(d.y) * 0.6;       // away from the sun, distance goes cool
    return lerp(lerp(BSky(normalize(d)), _SkyTop.rgb, cool), c, BAir(p));
}

half BTone(half ndl, half brush)
{
    half t = ndl * 0.5h + 0.5h + (brush - 0.5h) * 0.10h;
    return smoothstep(0.40h, 0.62h, t) * 0.72h + smoothstep(0.70h, 0.96h, t) * 0.28h;
}

half BBrush(float3 p)
{   // a slanted projection: one read, no seams, stretches only on rare faces
    float2 uv = float2(p.x + p.z * 0.83, p.y * 1.07 + (p.x - p.z) * 0.31) * 0.43;
    return SAMPLE_TEXTURE2D(_BPaint, sampler_BPaint, uv).r;
}

half BShadow(float3 p)
{
#if defined(_MAIN_LIGHT_SHADOWS)
    half s = SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(p, false), false);
    float3 to = p - _WorldSpaceCameraPos; return lerp(s, 1.0h, saturate((dot(to, to) - 1100.0) / 900.0));
#else
    return 1.0h;
#endif
}

float BGust(float2 xz)
{
    float along = dot(xz, _BWind.xy), across = dot(xz, float2(-_BWind.y, _BWind.x)), t = _BTime.y;
    float a = sin((along - t) * 0.105 + sin(across * 0.07 + t * 0.011) * 1.7), b = sin((along - t * 1.31) * 0.273 + across * 0.12);
    return saturate(a * 0.42 + b * 0.22 + 0.10 + _BWind.w * 0.55);
}

half BThrough(half3 v, half3 l) { half d = saturate(dot(-v, l)); return d * d * d; }

half4 BKeys(half4 c, half3 a, half3 b, half3 k)
{
    half3 rgb = BLinear(c.rgb);
    half isA = step(c.g, 0.12h) * step(abs(c.r - c.b), 0.12h) * step(0.2h, c.r), isB = step(c.r + c.b, 0.2h) * step(0.2h, c.g), isC = step(c.r + c.g, 0.2h) * step(0.2h, c.b);
    rgb = lerp(rgb, a * c.r, isA); rgb = lerp(rgb, b * c.g, isB); rgb = lerp(rgb, k * c.b, isC);
    return half4(rgb, c.a);
}

// albedo lit by key, sky and ground; shadows keep their colour instead of going grey
half3 BLit(half3 albedo, half3 n, half ao, half shadow, half brush)
{
    half3 ambient = lerp(_AmbGround.rgb, _AmbSky.rgb, saturate(n.y * 0.5h + 0.5h)) + _Flash.rgb * saturate(n.y * 0.4h + 0.5h);
    half tone = BTone(dot(n, (half3)_KeyDir.xyz), brush) * shadow;
    half3 rich = albedo * lerp(albedo, 1.0h, 0.62h + 0.38h * tone);        // a touch more saturated in the shade
    half3 occ = lerp(_AoTint.rgb, 1.0h, ao);
    return rich * (ambient * occ + _KeyLight.rgb * (tone * lerp(ao, 1.0h, 0.35h))) * (0.90h + brush * 0.20h);
}

half3 BRim(half3 n, half3 v, half ao)
{
    half f = 1.0h - saturate(dot(n, v)); f *= f * f;
    half back = saturate(dot(n, (half3)_SunDir.xyz) * 0.55h + 0.45h + n.y * 0.25h);
    return _RimLight.rgb * (f * back * ao);
}

// rain on it: sky shine on what faces up, dark and rich at the waterline
half3 BWet(half3 c, half3 albedo, half3 n, half3 v, float3 p, half brush, half wet)
{
    half line0 = 1.0h - smoothstep(0.02h, 0.34h, (half)p.y + (brush - 0.5h) * 0.22h);
    c = lerp(c, c * (0.45h + albedo * 0.35h), line0);
    half3 r = reflect(-v, n); r.y = abs(r.y);
    half f = 1.0h - saturate(dot(n, v)); f = 0.05h + 0.95h * f * f * f * f;
    half shine = smoothstep(0.3h, 0.75h, brush) * saturate(n.y * 1.4h - 0.15h) * wet * _BTime.z;
    return lerp(c, BSky(r), saturate(f * shine * 0.8h));
}

half3 BShade(half3 albedo, half3 n, half3 v, float3 p, half ao, half shadow, half brush, half wet)
{
    half3 c = BLit(albedo, n, ao, shadow, brush) + BRim(n, v, ao);
    return BWet(c, albedo, n, v, p, brush, wet);
}
#endif
