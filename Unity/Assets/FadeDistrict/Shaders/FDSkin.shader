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
            #pragma target 4.5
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
                float len = FDHairLength(suv);
                float mm = len * 1000;

                float footprint = length(fwidth(i.os));
                float dots = Follicles(i.os, 0.0009);
                dots = lerp(dots, 0.28, saturate(footprint / 0.0006 - 0.6));   // average out when too small to see

                float shadow = smoothstep(0.15, 1.5, mm) * 0.20;                  // bluish shaved-skin shadow
                float stubble = dots * smoothstep(0.3, 2.2, mm) * 0.80;           // visible follicles
                float cover = smoothstep(1.2, 11.0, mm) * 0.90;                   // hair hides the scalp
                float3 col = lerp(skin, skin * float3(0.55, 0.53, 0.55), shadow * density);
                col = lerp(col, _FDHairColor.rgb, saturate(max(stubble, cover)) * density);

                Light key = GetMainLight();
                float shade = FDMainShadow(i.ws);
                float nl = dot(n, key.direction);
                float wrap = saturate((nl + 0.35) / 1.35);
                // cheap subsurface look: reddish where light turns away
                float3 sss = float3(0.16, 0.035, 0.012) * saturate(1 - abs(nl) * 2.2) * (1 - cover * density);
                float3 light = key.color * (wrap * lerp(0.35, 1, shade) + sss * shade)
                             + _FDFillColor.rgb * saturate(dot(n, _FDFillDir.xyz) * 0.6 + 0.4)
                             + FDAmbient(n);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                float spec = pow(saturate(dot(n, normalize(key.direction + view))), 28) * 0.07 * shade * (1 - cover * density);
                float rim = pow(1 - saturate(dot(n, view)), 3) * saturate(dot(n, _FDRimDir.xyz) * 0.5 + 0.5);
                float3 result = col * light + spec * key.color + rim * _FDRimColor.rgb * (col + 0.05);

                if (_FDShowMap > 0.5 && density > 0.05)
                {
                    float t = saturate(mm / 30.0);
                    float3 heat = saturate(float3(1.5 - abs(4 * t - 3), 1.5 - abs(4 * t - 2), 1.5 - abs(4 * t - 1)));
                    float band = frac(mm / 1.5) < 0.5 ? 1.0 : 0.82;
                    result = heat * band * (0.35 + 0.65 * wrap);
                }

                result = lerp(result, float3(1.0, 0.72, 0.30), FDBrushOutline(i.os, n) * 0.9);
                return float4(result, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
