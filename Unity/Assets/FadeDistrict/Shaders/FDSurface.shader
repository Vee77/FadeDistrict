// Everything that is not skin or hair: eyes, brows, lashes, cape, backdrop, clipper, clippings.
Shader "FadeDistrict/Surface"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 0.1
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0
        _Unlit ("Unlit", Float) = 0
        _Metal ("Metal", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma require compute : d3d11 metal vulkan
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "FDCommon.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _BaseMap_ST, _Color;
            float _Gloss, _Cutoff, _Unlit, _Metal;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 ws : TEXCOORD2; float4 color : COLOR; };

            V vert(A a)
            {
                V o;
                o.ws = TransformObjectToWorld(a.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.uv = a.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.n = TransformObjectToWorldNormal(a.normalOS);
                o.color = a.color;
                return o;
            }

            float4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _Color;
                clip(tex.a - _Cutoff);
                if (_Unlit > 0.5) return tex;
                float3 n = normalize(i.n) * (front ? 1 : -1);
                Light key = GetMainLight();
                float shade = lerp(0.35, 1, FDMainShadow(i.ws));
                float3 light = key.color * saturate((dot(n, key.direction) + 0.2) / 1.2) * shade
                             + _FDFillColor.rgb * saturate(dot(n, _FDFillDir.xyz) * 0.6 + 0.4) + FDAmbient(n);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                float spec = pow(saturate(dot(n, normalize(key.direction + view))), lerp(8, 300, _Gloss)) * _Gloss * shade;
                float rim = pow(1 - saturate(dot(n, view)), 3) * saturate(dot(n, _FDRimDir.xyz) * 0.5 + 0.5);
                float3 col = tex.rgb * light + spec * key.color + rim * _FDRimColor.rgb * (tex.rgb + 0.02);
                if (_Metal > 0)
                {
                    // polished metal mirrors the room: dim floor, bright ceiling, one warm window strip
                    float3 r = reflect(-view, n);
                    float room = lerp(0.10, 0.95, smoothstep(-0.45, 0.75, r.y));
                    float strip = 1 - smoothstep(0.02, 0.14, abs(r.y - 0.28));
                    float3 env = room * float3(0.82, 0.85, 0.92) + strip * float3(1.1, 0.82, 0.55);
                    col = lerp(col, tex.rgb * env + spec * key.color * 1.6, _Metal);
                }
                return float4(col, tex.a);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
