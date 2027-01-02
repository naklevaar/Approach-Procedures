// Cheap opaque sea: depth tint from vertex colour, analytic wave normals (faded with distance
// so they never shimmer), sun glint, sky fresnel and an animated shore foam band.
// COLOR = sRGB depth tint, UV0.x = foam amount.
Shader "IslandCity/Water"
{
    Properties
    {
        _SkyColor ("Sky Reflection", Color) = (0.55, 0.68, 0.85, 1)
        _WaveScale ("Wave Strength", Float) = 1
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
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "IslandCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _SkyColor;
            float _WaveScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float4 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  tint       : TEXCOORD1;
                float  foam       : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.tint = VertexTint(v.color.rgb);
                o.foam = v.uv.x;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float2 WaveSlope(float2 p, float t, float2 d, float k, float a, float s)
            {
                float ph = dot(d, p) * k + t * s;
                return d * (a * k * cos(ph));
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceViewDir(i.positionWS);
                float dist = length(view);
                float3 vdir = view / dist;
                float t = _Time.y;
                float2 p = i.positionWS.xz;

                // Short waves fade out with distance (anti-shimmer); long swells stay.
                float near = saturate(1.0 - dist / 900.0);
                float2 slope = WaveSlope(p, t, float2(0.8, 0.6), 0.021, 0.3, 0.9)
                             + WaveSlope(p, t, float2(-0.3, 0.95), 0.033, 0.2, 1.2)
                             + (WaveSlope(p, t, float2(0.95, -0.3), 0.11, 0.18, 2.1)
                             +  WaveSlope(p, t, float2(-0.7, -0.7), 0.23, 0.07, 2.9)) * near;
                float calm = lerp(1.0, 0.25, saturate(dist / 3000.0));
                float3 n = normalize(float3(-slope.x * _WaveScale * calm, 1.0, -slope.y * _WaveScale * calm));

                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, vdir)), 5.0);
                half3 body = i.tint * (SampleSH(float3(0, 1, 0)) * 0.9 + l.color * 0.35 * saturate(l.direction.y));
                half3 c = lerp(body, _SkyColor.rgb, fres * 0.75);
                float3 h = normalize(l.direction + vdir);
                float far01 = saturate(dist / 4000.0);
                c += l.color * l.shadowAttenuation * pow(saturate(dot(n, h)), lerp(350.0, 60.0, far01)) * lerp(6.0, 0.3, far01);

                // Foam: band at the shore, broken up by moving ripples.
                float ripple = 0.5 + 0.5 * sin(dot(p, float2(0.21, 0.17)) + t * 1.7) * sin(dot(p, float2(-0.13, 0.25)) - t * 1.1);
                half foam = saturate(i.foam * (0.55 + 0.6 * ripple));
                c = lerp(c, (SampleSH(float3(0, 1, 0)) + l.color * saturate(l.direction.y)) * 0.9, foam);

                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
