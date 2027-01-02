Shader "Custom/GlowingShader"
{
    Properties
    {
        [HDR]
        _Color ("Glow Color", Color) = (0.0, 1.0, 1.0, 1.0)

        _Intensity ("Intensity", Range(0, 20)) = 5.0

        _CoreSize ("Core Size", Range(0.01, 1.0)) = 0.12

        _GlowSize ("Glow Size", Range(0.05, 1.5)) = 0.65

        _GlowPower ("Glow Power", Range(0.5, 8.0)) = 2.5

        _RingSize ("Ring Size", Range(0.01, 1.0)) = 0.35

        _RingWidth ("Ring Width", Range(0.005, 0.2)) = 0.025

        _RingSpeed ("Ring Speed", Range(0, 5)) = 0.8

        _RingIntensity ("Ring Intensity", Range(0, 10)) = 3.0

        _Ring2Offset ("Second Ring Offset", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha One
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "GlowingPoint"

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)

                float4 _Color;

                float _Intensity;

                float _CoreSize;
                float _GlowSize;
                float _GlowPower;

                float _RingSize;
                float _RingWidth;
                float _RingSpeed;
                float _RingIntensity;

                float _Ring2Offset;

            CBUFFER_END


            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);

                output.uv = input.uv;

                return output;
            }

            float RadialGlow(float2 uv)
            {
                float2 center = float2(0.5, 0.5);

                float2 p = uv - center;

                float distanceFromCenter = length(p) * 2.0;

                float glow = 1.0-smoothstep(_CoreSize,_GlowSize,distanceFromCenter);

                glow = pow(glow, _GlowPower);

                return glow;
            }

            float Core(float2 uv)
            {
                float2 center = float2(0.5, 0.5);

                float2 p = uv - center;

                float distanceFromCenter = length(p) * 2.0;

                float core = 1.0-smoothstep(0.0,_CoreSize,distanceFromCenter);

                return core;
            }

            float Ring(float2 uv,float radius,float width)
            {
                float2 center = float2(0.5, 0.5);

                float2 p = uv - center;

                float distanceFromCenter = length(p) * 2.0;

                float ringDistance = abs(distanceFromCenter - radius);

                float ring = 1.0-smoothstep(0.0,width,ringDistance);

                return ring;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                float time = _Time.y;

                float glow = RadialGlow(uv);

                float core = Core(uv);

                float ringProgress = frac(time * _RingSpeed);

                float ringRadius = ringProgress * _RingSize;


                float ring1 = Ring(uv,ringRadius,_RingWidth);

                ring1 *= 1.0 - ringProgress;

                float ringProgress2 = frac(time*_RingSpeed+_Ring2Offset);

                float ringRadius2 = ringProgress2 * _RingSize;


                float ring2 = Ring(uv,ringRadius2,_RingWidth);


                ring2 *= 1.0 - ringProgress2;

                float finalGlow = glow + core * 2.5 + ring1 * _RingIntensity + ring2 * _RingIntensity;


                float3 finalColor = _Color.rgb * finalGlow * _Intensity;

                float alpha = saturate(finalGlow);


                return half4( finalColor, alpha);
            }

            ENDHLSL
        }
    }
}