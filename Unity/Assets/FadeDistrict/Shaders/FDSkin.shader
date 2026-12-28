// Skin with the scalp drawn from the hair length map: bare skin -> stubble shadow -> covered.
Shader "FadeDistrict/Skin"
{
    Properties
    {
        _BaseMap ("Skin", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma require compute : d3d11 metal vulkan
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FDCommon.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _Tint;
            float _FDShowMap;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 os : TEXCOORD1; float3 n : TEXCOORD2; float3 ws : TEXCOORD3; };

            V vert(A a)
            {
                V o;
                o.ws = TransformObjectToWorld(a.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.uv = a.uv;
                o.os = a.positionOS.xyz;
                o.n = TransformObjectToWorldNormal(a.normalOS);
                return o;
            }

            float Hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // One dot per follicle, in 3D so it never stretches.
            float Follicles(float3 p, float cellSize)
            {
                float3 q = p / cellSize, id = floor(q), f = q - id;
                float m = 4;
                [unroll] for (int z = -1; z <= 1; z++)
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float3 g = float3(x, y, z);
                    float3 o = float3(Hash3(id + g), Hash3(id + g + 19.1), Hash3(id + g + 47.7));
                    float3 r = g + o - f;
                    m = min(m, dot(r, r));
                }
                return 1 - smoothstep(0.10, 0.38, sqrt(m));
            }

            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 skin = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Tint.rgb;

                float2 suv = FDScalpUv(i.os);
                float density = SAMPLE_TEXTURE2D(_FDDensity, sampler_FDDensity, suv).r;
                // ears sit in front of the scalp in the map: keep them bare
                density *= saturate(1 - (length(float2(abs(i.os.x), 0)) - 0.079) * 260 * step(i.os.y, 0.012));
                // the scalp has no painted blotches under a fresh cut
                float3 even = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 2.0).rgb * _Tint.rgb;
                skin = lerp(skin, even, density * 0.8);

                // stray hairs soften a guard line by about a millimetre (drawing only; the haircut data is untouched)
                float o = 3.5 / _FDSize;
                float len = (FDHairLength(suv) * 2 + FDHairLength(suv + float2(o, o)) + FDHairLength(suv - float2(o, o))
                           + FDHairLength(suv + float2(o, -o)) + FDHairLength(suv - float2(o, -o))) / 6;
                // a trimmed line stays sharp
                float centre = FDHairLength(suv);
                if (centre < 0.0004) len = centre;
                float mm = len * 1000;

                float footprint = length(fwidth(i.os));
                float dots = Follicles(i.os, 0.0009);
                dots = lerp(dots, 0.28, saturate(footprint / 0.0006 - 0.6));   // average out when too small to see

                // Equal steps in guard size should look like equal steps in darkness, so the tone follows log(length).
                float tone = saturate(log2(1 + mm / 0.6) / log2(1 + 14 / 0.6));
                // 'seen' is the darkening the eye should get; the power converts it to a linear-light blend
                float seen = 0.97 * pow(tone, 1.35) * lerp(0.6, 1.0, smoothstep(0.4, 2.2, mm));
                float amount = 1 - pow(1 - seen, 2.2);
                float grain = lerp(1.0, 0.62 + dots * 1.35, 0.55 * (1 - smoothstep(3, 9, mm)));
                // thin stubble reads as a cool grey shadow, longer hair takes the hair colour
                float3 stubbleColour = lerp(float3(0.060, 0.052, 0.054), _FDHairColor.rgb, smoothstep(1.0, 8.0, mm));
                stubbleColour = min(stubbleColour, skin * 0.42);     // on dark skin hair is still the darker thing
                float cover = amount * density;
                float3 col = lerp(skin, stubbleColour, saturate(amount * grain) * density);

                Light key = GetMainLight();
                float shade = FDMainShadow(i.ws);
                float nl = dot(n, key.direction);
                float wrap = saturate((nl + 0.35) / 1.35);
                // cheap subsurface look: reddish where light turns away
                float3 sss = float3(0.16, 0.035, 0.012) * saturate(1 - abs(nl) * 2.2) * (1 - density);
                float3 light = key.color * (wrap * lerp(0.35, 1, shade) + sss * shade)
                             + _FDFillColor.rgb * saturate(dot(n, _FDFillDir.xyz) * 0.6 + 0.4)
                             + FDAmbient(n);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                float spec = pow(saturate(dot(n, normalize(key.direction + view))), 28) * 0.07 * shade * (1 - cover) * (1 - 0.75 * density);     // a scalp is not oiled
                float rim = pow(1 - saturate(dot(n, view)), 3) * saturate(dot(n, _FDRimDir.xyz) * 0.5 + 0.5);
                float3 result = col * light + spec * key.color + rim * _FDRimColor.rgb * (col + 0.05);

                if (_FDShowMap > 1.5 && density > 0.5)
                {
                    int2 cell = clamp((int2)(suv * _FDSize), 0, _FDSize - 1);
                    int k = cell.y * _FDSize + cell.x;
                    float l = FD_CELL(_FDLength, k);
                    float3 mark = l > FD_CELL(_FDHigh, k) * 1.2 + 0.0006 ? float3(0.85, 0.16, 0.05)
                                : l < FD_CELL(_FDLow, k) * 0.8 - 0.0006 ? float3(0.05, 0.22, 0.85) : float3(0.10, 0.45, 0.14);
                    result = mark * (0.35 + 0.65 * wrap);
                }
                else if (_FDShowMap > 0.5 && _FDShowMap < 1.5 && density > 0.05)
                {
                    float t = saturate(log2(1 + mm / 1.5) / log2(1 + 42 / 1.5));   // short steps stay distinct
                    float3 heat = saturate(float3(1.5 - abs(4 * t - 3), 1.5 - abs(4 * t - 2), 1.5 - abs(4 * t - 1)));
                    float band = frac(log2(1 + mm / 1.5) * 3) < 0.5 ? 1.0 : 0.80;
                    result = heat * band * (0.35 + 0.65 * wrap);
                }

                if (density > 0.5) result = lerp(result, float3(1.0, 0.36, 0.02), FDStillToCut(i.os, centre) * 0.5);
                result = lerp(result, float3(1.0, 0.92, 0.25), FDGuideLine(i.os, max(0.0016, footprint * 2.0)) * saturate(density * 3));
                result = lerp(result, float3(1.0, 0.72, 0.30), FDBrushOutline(i.os, n) * 0.9);
                return float4(result, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
