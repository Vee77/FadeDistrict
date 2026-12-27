// Real strands. Each one reads its own length from the map, so cutting never rebuilds any mesh.
Shader "FadeDistrict/Hair"
{
    Properties
    {
        _Width ("Strand width (m)", Float) = 0.00022
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FDCommon.hlsl"

            #define SEGMENTS 4

            struct Strand
            {
                float3 root; float rand;
                float3 normal; float density;
                float3 flow; float u;
                float3 clump; float v;
            };
            StructuredBuffer<Strand> _Strands;
            int _Offset;
            float _Width;
            float _FDShowMap;

            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float3 tangent : TEXCOORD1; float3 n : TEXCOORD2; float2 tr : TEXCOORD3; };

            float3 Curve(float3 root, float3 d0, float3 d1, float3 clump, float len, float t)
            {
                return root + len * (d0 * t + (d1 - d0) * (0.5 * t * t)) + clump * (t * t * saturate(len / 0.03) * 0.8);
            }

            V vert(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
            {
                Strand s = _Strands[_Offset + instanceId];
                V o = (V)0;

                float len = FDHairLength(float2(s.u, s.v));
                len *= 0.90 + 0.18 * frac(s.rand * 7.31);       // natural variation
                if (len < 0.00035 || _FDShowMap > 0.5)          // skin-level: the scalp shader draws it
                {
                    o.positionCS = float4(2, 2, 2, 1);
                    return o;
                }

                // short hair stands out from the skin, long hair lies along the growth direction
                float lay = saturate((len - 0.0025) / 0.022);
                float3 rnd = float3(frac(s.rand * 13.7), frac(s.rand * 71.3), frac(s.rand * 191.9)) - 0.5;
                float3 side = cross(s.normal, s.flow);
                float messy = rnd.x * lerp(1.0, 0.35, lay);
                float3 d0 = normalize(s.normal * lerp(0.95, 0.55, lay) + s.flow * lerp(0.55, 0.8, lay) + side * messy + rnd * 0.25);
                float3 d1 = normalize(s.flow + s.normal * (lerp(0.55, 0.05, lay) + rnd.y * 0.35) + side * rnd.z * 0.5);

                uint quad = vertexId / 6, corner = vertexId % 6;
                // corners of the two triangles of one ribbon segment
                uint end = (corner == 2 || corner == 4 || corner == 5) ? 1 : 0;
                float edge = (corner == 1 || corner == 3 || corner == 5) ? 1 : -1;
                if (corner == 3) end = 0;
                if (corner == 4) { end = 1; edge = -1; }
                float t = (quad + end) / (float)SEGMENTS;

                float3 p = Curve(s.root, d0, d1, s.clump, len, t);
                float3 ahead = Curve(s.root, d0, d1, s.clump, len, t + 0.08);
                float3 tangent = normalize(ahead - p);
                float3 ws = TransformObjectToWorld(p);
                float3 view = _WorldSpaceCameraPos - ws;
                float dist = length(view);
                float3 across = normalize(cross(tangent, view / dist));
                // never thinner than about a pixel, or short hair shimmers
                float pixel = dist * 2.0 / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y);
                // stubble is faint: the finest strands fade in so there is no hard edge at skin level
                float width = max(_Width, pixel * 0.65) * (1.0 - 0.8 * t * t) * lerp(0.3, 1.0, saturate((len - 0.0004) / 0.0028));
                ws += across * edge * width * 0.5;

                o.positionCS = TransformWorldToHClip(ws);
                o.ws = ws;
                o.tangent = TransformObjectToWorldDir(tangent);
                o.n = TransformObjectToWorldNormal(s.normal);
                o.tr = float2(t, s.rand);
                return o;
            }

            float4 frag(V i) : SV_Target
            {
                float3 t = normalize(i.tangent), n = normalize(i.n);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                Light key = GetMainLight();
                float shade = lerp(0.4, 1, FDMainShadow(i.ws));

                float3 base = _FDHairColor.rgb * lerp(0.75, 1.35, frac(i.tr.y * 3.17));
                float occlusion = lerp(0.45, 1.0, i.tr.x);
                float facing = saturate((dot(n, key.direction) + 0.4) / 1.4);

                float tl = dot(t, key.direction);
                float diffuse = sqrt(saturate(1 - tl * tl));
                // Kajiya-Kay highlights, kept soft
                float3 h = normalize(key.direction + view);
                float th1 = dot(normalize(t + n * 0.10), h), th2 = dot(normalize(t - n * 0.20), h);
                float spec1 = pow(saturate(sqrt(1 - th1 * th1)), 90) * 0.12;
                float spec2 = pow(saturate(sqrt(1 - th2 * th2)), 22) * 0.10;

                float3 col = base * (key.color * diffuse * facing * shade
                             + _FDFillColor.rgb * 0.45 + FDAmbient(n) * 0.75) * occlusion
                           + key.color * facing * shade * occlusion * (spec1 + spec2 * base * 6);
                float rim = pow(1 - saturate(dot(n, view)), 2) * saturate(dot(n, _FDRimDir.xyz) * 0.5 + 0.5);
                col += rim * _FDRimColor.rgb * (base * 2 + 0.015) * i.tr.x;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
