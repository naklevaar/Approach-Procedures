// One material for every city object (buildings, roads, trees, props).
// UV0 = (u, v, atlas tile, ambient occlusion), COLOR = sRGB tint + gloss in alpha,
// UV2 = night emission (rgb, a = 1 to modulate by the atlas emission map, 0 for a constant glow).
Shader "IslandCity/AtlasLit"
{
    Properties
    {
        [NoScaleOffset] _AtlasAlbedo ("Atlas Albedo", 2DArray) = "" {}
        [NoScaleOffset] _AtlasEmission ("Atlas Emission", 2DArray) = "" {}
        _EmissionScale ("Emission Scale", Float) = 0
        _DepthOffsetFactor ("Depth Offset Factor", Float) = 0
        _DepthOffsetUnits ("Depth Offset Units", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Offset [_DepthOffsetFactor], [_DepthOffsetUnits]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "IslandCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _EmissionScale;
            CBUFFER_END
            float _IslandNightEmission;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float4 uv         : TEXCOORD0;
                float4 emission   : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 uv         : TEXCOORD2;
                half4  tint       : TEXCOORD3;
                half4  emission   : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.tint = half4(VertexTint(v.color.rgb), v.color.a);
                o.emission = v.emission;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                half3 albedo = SampleAtlas(i.uv.xy, i.uv.z) * i.tint.rgb * 1.35h;
                half ao = i.uv.w;

                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = l.shadowAttenuation;
                half ndl = saturate(dot(n, l.direction));
                half3 ambient = SampleSH(n) * lerp(0.55h, 1.0h, ao) + half3(0.06h, 0.075h, 0.10h) * ao;
                half3 c = albedo * (l.color * (ndl * shadow) + ambient);

                // Glossy facades (glass towers, car paint): sun highlight + sky reflection.
                half gloss = i.tint.a;
                float3 vdir = normalize(GetWorldSpaceViewDir(i.positionWS));
                half fres = pow(1.0 - saturate(dot(n, vdir)), 4.0);
                float3 h = normalize(l.direction + vdir);
                c += gloss * (l.color * shadow * pow(saturate(dot(n, h)), 64.0) * 2.4h
                              + (SampleSH(reflect(-vdir, n)) + half3(0.12h, 0.18h, 0.28h)) * (0.14h + 0.75h * fres));

                half3 em = i.emission.rgb;
                if (i.emission.a > 0.5) em *= SampleAtlasEmission(i.uv.xy, i.uv.z);
                half emScale = max((half)_EmissionScale, (half)_IslandNightEmission);
                c += em * emScale;

                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _EmissionScale;
            CBUFFER_END
            float _IslandNightEmission;

            float3 _LightDirection;

            float4 vert (float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Offset [_DepthOffsetFactor], [_DepthOffsetUnits]
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _EmissionScale;
            CBUFFER_END
            float _IslandNightEmission;

            float4 vert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
