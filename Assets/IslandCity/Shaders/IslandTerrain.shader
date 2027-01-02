// Island ground: grass / sand / rock / paved blend from the city atlas, with a large-scale
// variation sample so tiling does not show from the air.
// UV0 = (world x, world z, sand weight, rock weight), COLOR = sRGB tint, alpha = paved (urban) weight.
Shader "IslandCity/Terrain"
{
    Properties
    {
        [NoScaleOffset] _AtlasAlbedo ("Atlas Albedo", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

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
            float _Unused;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float4 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 uv         : TEXCOORD2;
                half4  tint       : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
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
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // World space so the island ground lines up exactly with the airport's airfield grass.
                float2 w = i.positionWS.xz;
                half macro = saturate(SampleAtlasLod(w / 90.0, TILE_GRASS, 5.0).g * 1.6);
                half3 grass = GrassGround(w);
                half3 sand  = SampleAtlas(w / 4.0, TILE_SAND);
                half3 rock  = SampleAtlas(w / 7.0, TILE_ROCK);
                half3 paved = SampleAtlas(w / 5.0, TILE_CONCRETE) * (0.75 + 0.5 * macro);
                half3 albedo = lerp(grass, paved, i.tint.a);
                albedo = lerp(albedo, sand, i.uv.z);
                albedo = lerp(albedo, rock, i.uv.w);
                albedo *= i.tint.rgb;

                float3 n = normalize(i.normalWS);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 c = albedo * (l.color * (saturate(dot(n, l.direction)) * l.shadowAttenuation) + SampleSH(n));
                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Unused;
            CBUFFER_END

            float4 vert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
