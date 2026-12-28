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
            #pragma target 3.5
            #pragma require compute : d3d11 metal vulkan
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FDCommon.hlsl"

            #define SEGMENTS 4

            struct Strand
            {
                float3 root; float rand;
                float3 normal; float lock_;
                float3 flow; float u;
                float3 clump; float v;
            };
#if defined(SHADER_API_GLES3)
            Texture2D_float _StrandMap;             // four texels to a strand
            float4 Texel(uint i) { return _StrandMap.Load(int3(i % 1024u, i / 1024u, 0)); }
            Strand ReadStrand(uint k)
            {
                float4 a = Texel(k * 4u), b = Texel(k * 4u + 1u), c = Texel(k * 4u + 2u), d = Texel(k * 4u + 3u);
                Strand s;
                s.root = a.xyz; s.rand = a.w;
                s.normal = b.xyz; s.lock_ = b.w;
                s.flow = c.xyz; s.u = c.w;
                s.clump = d.xyz; s.v = d.w;
                return s;
            }
#else
            StructuredBuffer<Strand> _Strands;
            Strand ReadStrand(uint k) { return _Strands[k]; }
#endif
            int _Offset;
            float _Width;
            float _FDShowMap, _FDCurl;

            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float3 tangent : TEXCOORD1; float3 n : TEXCOORD2; float2 tr : TEXCOORD3; float2 look : TEXCOORD4; float guide : TEXCOORD5; float todo : TEXCOORD6; };

            float3 Curve(float3 root, float3 d0, float3 d1, float3 clump, float len, float t)
            {
                return root + len * (d0 * t + (d1 - d0) * (0.5 * t * t)) + clump * (t * t * saturate((len - 0.011) / 0.028) * 1.05);
            }

            float3 Coil(Strand s, float3 side, float t)
            {
                float phase = s.rand * 44.0;
                return (side * (sin(t * 8.5 + phase) - sin(phase)) + s.normal * (cos(t * 9.5 + phase) - cos(phase)) * 0.6) * saturate(t * 3);
            }

            V vert(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
            {
                Strand s = ReadStrand(_Offset + instanceId);
                V o = (V)0;

                // each tip reads the map a millimetre or two off its root, so guard lines are not ruled lines
                float len = FDHairLength(float2(s.u, s.v) + (float2(frac(s.rand * 29.3), frac(s.rand * 53.9)) - 0.5) * (6.0 / _FDSize));
                if (FDHairLength(float2(s.u, s.v)) < 0.0004) len = 0;   // trimmed edges stay sharp
                len *= 0.90 + 0.18 * frac(s.rand * 7.31);       // natural variation
                len *= lerp(1.0, 0.80 + 0.32 * s.lock_, saturate((len - 0.013) / 0.022));   // locks differ on longer hair
                if (len < 0.0008 || _FDShowMap > 0.5)          // skin-level: the scalp shader draws it
                {
                    o.positionCS = float4(2, 2, 2, 1);
                    return o;
                }

                // short hair stands out from the skin, long hair lies along the growth direction
                float lay = saturate((len - 0.0025) / 0.022) * (1.0 - 0.85 * _FDCurl);
                float3 rnd = float3(frac(s.rand * 13.7), frac(s.rand * 71.3), frac(s.rand * 191.9)) - 0.5;
                float3 side = cross(s.normal, s.flow);
                float messy = rnd.x * lerp(1.0, 0.35, lay);
                float3 d0 = normalize(s.normal * lerp(0.95, 0.55, lay) + s.flow * lerp(0.55, 0.8, lay) + side * messy + rnd * 0.25);
                float3 d1 = normalize(s.flow + s.normal * (lerp(0.55, 0.05, lay) + rnd.y * 0.35) + side * rnd.z * 0.5);

                uint quad = vertexId / 6, corner = vertexId % 6;
                // corners of the two triangles of one ribbon segment
                // a float on purpose: the browser compiler turns a whole-number 1 here into 0, and every strand loses its length
                float end = (corner == 2 || corner == 4 || corner == 5) ? 1.0 : 0.0;
                float edge = (corner == 1 || corner == 3 || corner == 5) ? 1 : -1;
                if (corner == 3) end = 0.0;
                if (corner == 4) { end = 1.0; edge = -1; }
                float t = ((float)quad + end) / (float)SEGMENTS;

                float3 p = Curve(s.root, d0, d1, s.clump, len, t);
                float3 ahead = Curve(s.root, d0, d1, s.clump, len, t + 0.08);
                // coiled hair winds round its own path
                float wind = min(len * 0.24, 0.0021) * _FDCurl;
                p += Coil(s, side, t) * wind;
                ahead += Coil(s, side, t + 0.08) * wind;
                float3 tangent = normalize(ahead - p);
                float3 ws = TransformObjectToWorld(p);
                float3 view = _WorldSpaceCameraPos - ws;
                float dist = length(view);
                float3 across = normalize(cross(tangent, view / dist));
                // never thinner than about a pixel, or short hair shimmers
                float pixel = dist * 2.0 / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y);
                // stubble is faint: the finest strands fade in so there is no hard edge at skin level
                float width = max(_Width, pixel * 0.65) * (1.0 - 0.8 * t * t) * lerp(0.14, 1.0, saturate((len - 0.001) / 0.007));
                ws += across * edge * width * 0.5;

                o.positionCS = TransformWorldToHClip(ws);
                o.ws = ws;
                o.tangent = TransformObjectToWorldDir(tangent);
                o.n = TransformObjectToWorldNormal(s.normal);
                o.tr = float2(t, s.rand);
                o.look = float2(saturate(len / 0.012), lerp(0.47, s.lock_, saturate((len - 0.013) / 0.022)));   // freshly cut hair is even
                o.guide = FDGuideLine(s.root, 0.0022);
                o.todo = FDStillToCut(s.root, FDHairLength(float2(s.u, s.v)));
                return o;
            }

            float4 frag(V i) : SV_Target
            {
                float3 t = normalize(i.tangent), n = normalize(i.n);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                Light key = GetMainLight();
                float shade = lerp(0.4, 1, FDMainShadow(i.ws));

                float3 base = _FDHairColor.rgb * lerp(0.75, 1.35, frac(i.tr.y * 3.17))
                            * lerp(0.6, 1.0, i.look.x) * lerp(1.0, 0.65 + 0.75 * i.look.y, i.look.x);
                float occlusion = lerp(0.45, 1.0, i.tr.x);
                float facing = saturate((dot(n, key.direction) + 0.4) / 1.4);

                float tl = dot(t, key.direction);
                float diffuse = sqrt(saturate(1 - tl * tl));
                // Kajiya-Kay highlights, kept soft
                float3 h = normalize(key.direction + view);
                float th1 = dot(normalize(t + n * 0.10), h), th2 = dot(normalize(t - n * 0.20), h);
                float spec1 = pow(saturate(sqrt(1 - th1 * th1)), 90) * 0.09 * i.look.x;
                float spec2 = pow(saturate(sqrt(1 - th2 * th2)), 22) * 0.10 * i.look.x;

                float3 col = base * (key.color * diffuse * facing * shade
                             + _FDFillColor.rgb * 0.45 + FDAmbient(n) * 0.75) * occlusion
                           + key.color * facing * shade * occlusion * (spec1 + spec2 * base * 6);
                float rim = pow(1 - saturate(dot(n, view)), 2) * saturate(dot(n, _FDRimDir.xyz) * 0.5 + 0.5);
                col += rim * _FDRimColor.rgb * (base * 2 + 0.015) * i.tr.x;
                col = lerp(col, float3(1.0, 0.33, 0.02), i.todo * 0.55);
                col = lerp(col, float3(1.0, 0.90, 0.20), i.guide * 0.95);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
