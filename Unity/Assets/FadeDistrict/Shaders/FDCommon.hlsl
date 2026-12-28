#ifndef FD_COMMON_INCLUDED
#define FD_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Studio fill and rim lights, set from script. The key light is URP's main light.
float4 _FDFillDir, _FDFillColor, _FDRimDir, _FDRimColor, _FDAmbientUp, _FDAmbientDown;
float4 _FDHairColor;
int _FDSize;

// Hair length map (see ScalpMap.cs / HairField.cs)
// One number per head cell: a buffer everywhere but the browser, which reads it from a texture (HairData.cs).
#if defined(SHADER_API_GLES3)
    #define FD_CELLS(name) Texture2D_float name
    #define FD_CELL(name, k) name.Load(int3((uint)(k) % (uint)_FDSize, (uint)(k) / (uint)_FDSize, 0)).r
#else
    #define FD_CELLS(name) StructuredBuffer<float> name
    #define FD_CELL(name, k) name[k]
#endif
FD_CELLS(_FDLength);
TEXTURE2D(_FDDensity); SAMPLER(sampler_FDDensity);

#define FD_THETA_MAX 2.6179939

float2 FDScalpUv(float3 p)
{
    float theta = acos(clamp(p.y / max(length(p), 1e-5), -1, 1));
    float phi = atan2(p.x, -p.z);
    float r = theta / FD_THETA_MAX * 0.5;
    return float2(0.5 + r * sin(phi), 0.5 + r * cos(phi));
}

// Smooth (bilinear) read of the length map. Only cells that have hair take part,
// so the edge of the map never reads as a cut.
float FDHairLength(float2 uv)
{
    float2 t = uv * _FDSize - 0.5;
    int2 i = (int2)floor(t);
    float2 f = t - i;
    i = clamp(i, 0, _FDSize - 2);
    float a = FD_CELL(_FDLength, i.y * _FDSize + i.x),       b = FD_CELL(_FDLength, i.y * _FDSize + i.x + 1);
    float c = FD_CELL(_FDLength, (i.y + 1) * _FDSize + i.x), d = FD_CELL(_FDLength, (i.y + 1) * _FDSize + i.x + 1);
    float4 w = float4((1 - f.x) * (1 - f.y), f.x * (1 - f.y), (1 - f.x) * f.y, f.x * f.y);
    float4 l = float4(a, b, c, d);
    w *= step(0.00001, l);
    return dot(w, l) / max(dot(w, 1), 1e-4);
}

float3 FDAmbient(float3 n)
{
    return lerp(_FDAmbientDown.rgb, _FDAmbientUp.rgb, n.y * 0.5 + 0.5);
}

float FDMainShadow(float3 positionWS)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    return GetMainLight(TransformWorldToShadowCoord(positionWS)).shadowAttenuation;
#else
    return 1;
#endif
}

// Coach: the line of the current step, and the hair below it that is still too long.
float4 _FDGuide;      // x line height, y wanted length (m), w = on
float FDGuideLine(float3 p, float width)
{
    if (_FDGuide.w < 0.5) return 0;
    return 1 - smoothstep(width * 0.6, width, abs(p.y - _FDGuide.x));
}

float FDStillToCut(float3 p, float len)
{
    if (_FDGuide.w < 0.5 || p.y > _FDGuide.x - 0.001) return 0;
    return smoothstep(0.0016, 0.0024, len - _FDGuide.y);
}

// Allowed range of the target haircut, for the mistake view.
FD_CELLS(_FDLow);
FD_CELLS(_FDHigh);

// Outline of the clipper blade on the head, so the player sees what will be cut.
float4 _FDBrushPos, _FDBrushAcross, _FDBrushAlong, _FDBrushNormal;   // w: on, half width, half depth, -
float FDBrushOutline(float3 p, float3 n)
{
    if (_FDBrushPos.w < 0.5) return 0;
    float3 d = p - _FDBrushPos.xyz;
    if (abs(dot(d, _FDBrushNormal.xyz)) > 0.02 || dot(n, _FDBrushNormal.xyz) < 0.4) return 0;
    float2 q = abs(float2(dot(d, _FDBrushAcross.xyz), dot(d, _FDBrushAlong.xyz)));
    float2 half_ = float2(_FDBrushAcross.w, _FDBrushAlong.w);
    float r = min(0.003, min(half_.x, half_.y));
    float sd = length(max(q - (half_ - r), 0)) - r;
    float px = max(fwidth(sd), 1e-5);
    return 1 - smoothstep(px * 0.6, px * 1.8, abs(sd));
}

#endif
