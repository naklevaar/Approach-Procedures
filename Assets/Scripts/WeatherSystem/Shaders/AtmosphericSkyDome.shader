Shader "Weather System/Atmospheric Sky Dome"
{
    Properties
    {
        [Header(Sky Gradient)]
        _SkyZenithColor ("Zenith Sky Color", Color) = (0.12, 0.38, 0.72, 1.0)
        _SkyHorizonColor ("Horizon Sky Color", Color) = (0.65, 0.82, 0.96, 1.0)
        _SkyGroundColor ("Ground Atmosphere Color", Color) = (0.22, 0.28, 0.25, 1.0)
        _HorizonHazePower ("Horizon Haze Falloff", Float) = 3.2

        [Header(Sun Disc and Glow)]
        _SunDiscColor ("Sun Disc Tint", Color) = (1.0, 0.98, 0.90, 1.0)
        _SunDiscIntensity ("Sun Disc Intensity", Float) = 2.5
        _SunGlowIntensity ("Sun Atmospheric Glow", Float) = 0.65

        [Header(Dynamic Clouds)]
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.35
        _CloudDensity ("Cloud Density", Range(0, 1)) = 0.55
        _CloudColor ("Cloud Tint Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _CloudScale ("Cloud Noise Scale", Float) = 3.5
        _CloudOffset ("Cloud Offset", Vector) = (0, 0, 0, 0)
        _CloudSpeed ("Cloud Movement Speed", Float) = 1.0

        [Header(Space Transition)]
        _SpaceTransition ("Space Transition (0=Atmosphere, 1=Space)", Range(0, 1)) = 0.0
        _SpaceColor ("Deep Space Color", Color) = (0.012, 0.018, 0.035, 1.0)
        _StarDensity ("Star Density", Float) = 45.0
        _StarBrightness ("Star Brightness", Float) = 2.2

        [Header(Master Exposure)]
        _SkyExposure ("Master Exposure", Float) = 1.0
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "Queue" = "Background+100" 
            "RenderPipeline" = "UniversalPipeline" 
            "IgnoreProjector" = "True"
        }

        LOD 100
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "AtmosphericSkyForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 worldPos     : TEXCOORD1;
                float3 localDir     : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyZenithColor;
                float4 _SkyHorizonColor;
                float4 _SkyGroundColor;
                float _HorizonHazePower;

                float4 _SunDiscColor;
                float _SunDiscIntensity;
                float _SunGlowIntensity;

                float _CloudCoverage;
                float _CloudDensity;
                float _CloudScale;
                float _CloudSpeed;
                float4 _CloudOffset;
                float4 _CloudColor;

                float _SpaceTransition;
                float4 _SpaceColor;
                float _StarDensity;
                float _StarBrightness;

                float _SkyExposure;
            CBUFFER_END

            // Fast procedural hash noise for clouds
            float Hash2D(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash2D(i);
                float b = Hash2D(i + float2(1.0, 0.0));
                float c = Hash2D(i + float2(0.0, 1.0));
                float d = Hash2D(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FBM(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * ValueNoise(p);
                    p *= 2.05;
                    a *= 0.5;
                }
                return v;
            }

            // 3D hash for uniform spherical star distribution
            float Hash3D(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInputs.positionCS;
                output.worldPos = vertexInputs.positionWS;
                output.uv = input.uv;
                output.localDir = normalize(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.localDir);
                float elevation = dir.y;

                // 1. ATMOSPHERIC SKY GRADIENT (Zenith -> Horizon -> Ground)
                float3 atmosphericSky;
                if (elevation >= 0.0)
                {
                    float haze = exp(-elevation * _HorizonHazePower);
                    atmosphericSky = lerp(_SkyZenithColor.rgb, _SkyHorizonColor.rgb, haze);
                }
                else
                {
                    // Smooth ground blend eliminates black void below horizon
                    float groundFactor = saturate(-elevation * 2.8);
                    atmosphericSky = lerp(_SkyHorizonColor.rgb, _SkyGroundColor.rgb, groundFactor);
                }

                // 2. SUN DISC & ATMOSPHERIC SCATTERING
                Light mainLight = GetMainLight();
                float3 sunDir = -mainLight.direction;
                float sunDot = saturate(dot(dir, sunDir));

                float sunDisc = smoothstep(0.9992, 0.9998, sunDot) * _SunDiscIntensity;
                float sunGlow = pow(sunDot, 10.0) * _SunGlowIntensity;
                float3 sunAtmosphere = (mainLight.color * _SunDiscColor.rgb) * (sunDisc * 2.0 + sunGlow);
                atmosphericSky += sunAtmosphere;

                // 3. DYNAMIC PROCEDURAL CLOUDS LAYER
                float spaceFactor = saturate(_SpaceTransition);
                float effectiveCoverage = _CloudCoverage * (1.0 - spaceFactor);

                if (effectiveCoverage > 0.005)
                {
                    float cloudElevation = max(dir.y, 0.0);
                    float2 domeCoords = (dir.xz / (cloudElevation + 0.45)) * _CloudScale + _CloudOffset.xy;

                    float n1 = FBM(domeCoords);
                    float n2 = FBM(domeCoords * 2.1 + float2(0.35, 0.65) - _CloudOffset.xy * 0.4);
                    float combinedNoise = (n1 * 0.65 + n2 * 0.35);

                    float threshold = 1.0 - effectiveCoverage;
                    float alpha = saturate((combinedNoise - threshold) / (0.42 + (1.0 - _CloudDensity) * 0.4));
                    alpha = smoothstep(0.0, 1.0, alpha) * saturate(_CloudDensity * 1.35);

                    // Horizon fade for clouds so they feather gracefully
                    float cloudHorizonFade = saturate(dir.y * 3.8);
                    cloudHorizonFade = cloudHorizonFade * cloudHorizonFade * (3.0 - 2.0 * cloudHorizonFade);
                    alpha *= cloudHorizonFade;

                    // Volumetric lighting & silver lining
                    float lightAbsorption = lerp(0.65, 1.15, combinedNoise);
                    float3 shadedCloud = _CloudColor.rgb * lightAbsorption;
                    float silverLining = pow(sunDot, 5.0) * 0.65 * (1.0 - alpha * 0.5);
                    shadedCloud += mainLight.color * silverLining;

                    atmosphericSky = lerp(atmosphericSky, shadedCloud, alpha);
                }

                // 4. SPACE TRANSFORMATION (Stars + Void + Stellar Sun)
                float3 finalColor = atmosphericSky;
                if (spaceFactor > 0.001)
                {
                    // 3D grid hash stars with subtle twinkling
                    float3 grid = floor(dir * _StarDensity * 10.0);
                    float h = Hash3D(grid);
                    float star = 0.0;
                    if (h > 0.982)
                    {
                        float3 cell = frac(dir * _StarDensity * 10.0) - 0.5;
                        float dist = length(cell);
                        float twinkle = 0.82 + 0.18 * sin(_Time.y * 3.5 + h * 62.83);
                        star = smoothstep(0.18, 0.01, dist) * ((h - 0.982) / 0.018) * _StarBrightness * twinkle;
                    }

                    // Crisp stellar sun in vacuum
                    float spaceSunDisc = smoothstep(0.9995, 0.9999, sunDot) * 3.5;
                    float3 spaceSun = mainLight.color * spaceSunDisc;

                    float3 spaceVisual = _SpaceColor.rgb + float3(star, star, star * 1.05) + spaceSun;
                    finalColor = lerp(finalColor, spaceVisual, spaceFactor);
                }

                // 5. MASTER EXPOSURE MULTIPLIER
                finalColor *= _SkyExposure;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
